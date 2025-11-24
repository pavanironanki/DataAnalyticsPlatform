using System.Data;
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DataAnalyticsPlatform.Data;
using DataAnalyticsPlatform.Services;

namespace DataAnalyticsPlatform.Controllers;

[ApiController]
[Route("api/[controller]")]

public class TestController : ControllerBase
{
    private readonly AnalyticsDbContext _db;
    private readonly AiQueryService _ai;

    public TestController(AnalyticsDbContext db, AiQueryService ai)
    {
        _db = db;
        _ai = ai;
    }

    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            message = "🧠 AI-Powered Data Analytics Platform is running!",
            timestamp = DateTime.UtcNow,
            status = "success",
            version = "1.0.0",
            framework = ".NET 10.0"
        });
    }

    [HttpPost("query")]
    public async Task<IActionResult> ProcessQuery([FromBody] QueryRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Query))
        {
            return BadRequest(new { error = "Query cannot be empty" });
        }

        string generatedSql;
        bool usedAi = true;

        try
        {
            var schemaDescription = @"
Tables:
- Customers(Id, Name)
- Products(Id, Name, CategoryId, Price)
- Sales(Id, CustomerId, ProductId, Amount, Quantity, SaleDate)
";

            generatedSql = await _ai.GenerateSqlFromQueryAsync(
                request.Query,
                schemaDescription);
        }
        catch (Exception ex)
        {
            usedAi = false;
            generatedSql = GenerateDemoSQL(request.Query)
                           + $"\n-- OpenAI SQL error: {ex.Message}";
        }

        if (!generatedSql.TrimStart()
                .StartsWith("select", StringComparison.OrdinalIgnoreCase))
        {
            return Ok(new
            {
                originalQuery = request.Query,
                generatedSQL = generatedSql,
                insights = DefaultInsights(),
                executionTime = "0.00 seconds",
                confidence = usedAi ? 0.87 : 0.5,
                rowsReturned = 0,
                warning = "Only SELECT queries are executed. The SQL was generated but not run."
            });
        }

        int totalRows = 0;
        List<Dictionary<string, object?>> previewRows = new();
        double elapsedSeconds = 0.0;
        string? executionError = null;

        try
        {
            var sw = Stopwatch.StartNew();
            (totalRows, previewRows) = await ExecuteSqlQueryAsync(generatedSql);
            sw.Stop();
            elapsedSeconds = sw.Elapsed.TotalSeconds;
        }
        catch (Exception ex)
        {
            executionError = ex.Message;
        }

        // 🔥 NEW: real AI insights from real data
        string[] insights;
        try
        {
            insights = await _ai.GenerateInsightsFromDataAsync(previewRows, request.Query);
        }
        catch (Exception ex)
        {
            // Fall back to generic demo insights if AI insight generation fails
            insights = DefaultInsights();
            executionError = (executionError == null)
                ? $"Insight generation error: {ex.Message}"
                : executionError + $" | Insight error: {ex.Message}";
        }

        return Ok(new
        {
            originalQuery = request.Query,
            generatedSQL = generatedSql,
            insights,
            executionTime = $"{elapsedSeconds:0.00} seconds",
            confidence = usedAi ? 0.87 : 0.5,
            rowsReturned = totalRows,
            previewRows,
            executionError
        });
    }

    [HttpGet("test-db")]
    public async Task<IActionResult> TestDatabase()
    {
        try
        {
            bool canConnect = await _db.Database.CanConnectAsync();
            if (!canConnect)
            {
                return BadRequest(new { error = "Cannot connect to database" });
            }

            await _db.Database.EnsureCreatedAsync();

            var customerCount = await _db.Customers.CountAsync();
            var productCount = await _db.Products.CountAsync();
            var salesCount = await _db.Sales.CountAsync();

            return Ok(new
            {
                message = "Database connection successful!",
                database = _db.Database.GetDbConnection().Database,
                server = _db.Database.GetDbConnection().DataSource,
                customers = customerCount,
                products = productCount,
                sales = salesCount,
                connectionState = _db.Database.GetDbConnection().State.ToString()
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new
            {
                error = "Database connection failed",
                message = ex.Message,
                innerException = ex.InnerException?.Message
            });
        }
    }

    // ---------- helpers as before ----------

    private async Task<(int totalRows, List<Dictionary<string, object?>> rows)>
        ExecuteSqlQueryAsync(string sql)
    {
        var resultRows = new List<Dictionary<string, object?>>();
        int totalRows = 0;

        var connection = _db.Database.GetDbConnection();
        await using (connection)
        {
            if (connection.State != ConnectionState.Open)
            {
                await connection.OpenAsync();
            }

            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.CommandType = CommandType.Text;

            await using var reader = await command.ExecuteReaderAsync();

            var fieldCount = reader.FieldCount;
            while (await reader.ReadAsync())
            {
                totalRows++;

                if (resultRows.Count < 50)
                {
                    var row = new Dictionary<string, object?>(fieldCount);
                    for (int i = 0; i < fieldCount; i++)
                    {
                        var name = reader.GetName(i);
                        var value = await reader.IsDBNullAsync(i)
                            ? null
                            : reader.GetValue(i);
                        row[name] = value;
                    }
                    resultRows.Add(row);
                }
            }
        }

        return (totalRows, resultRows);
    }

    private static string[] DefaultInsights() => new[]
    {
        "💡 AI Insight: Strong upward trend detected in the data (demo).",
        "📈 Pattern Analysis: 23% growth over the analyzed period (demo).",
        "🎯 Recommendation: Focus on high-performing segments (demo).",
        "🔍 Data Quality: 95% completeness score (demo)."
    };

    private string GenerateDemoSQL(string query)
    {
        var lowerQuery = query.ToLowerInvariant();

        if (lowerQuery.Contains("sales") && lowerQuery.Contains("trend"))
        {
            return @"SELECT 
    YEAR(SaleDate) as Year,
    MONTH(SaleDate) as Month, 
    SUM(Amount) as TotalSales,
    COUNT(*) as OrderCount
FROM Sales 
WHERE SaleDate >= DATEADD(MONTH, -6, GETDATE())
GROUP BY YEAR(SaleDate), MONTH(SaleDate)
ORDER BY Year, Month;";
        }
        else if (lowerQuery.Contains("product") || lowerQuery.Contains("category"))
        {
            return @"SELECT 
    pc.CategoryName,
    SUM(s.Amount) as Revenue,
    COUNT(s.Id) as Orders,
    AVG(s.Amount) as AvgOrderValue
FROM Sales s
JOIN Products p ON s.ProductId = p.Id
JOIN ProductCategories pc ON p.CategoryId = pc.Id
GROUP BY pc.CategoryName
ORDER BY Revenue DESC;";
        }
        else
        {
            return $"SELECT * FROM Sales WHERE 1 = 0; -- demo fallback, no rows";
        }
    }
}

public class QueryRequest
{
    public string Query { get; set; } = string.Empty;
}
