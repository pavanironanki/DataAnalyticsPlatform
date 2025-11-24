using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DataAnalyticsPlatform.Services
{
    public class OpenAiSettings
    {
        public string ApiKey { get; set; } = string.Empty;
        public string ModelName { get; set; } = "gpt-4o-mini";
        public int MaxTokens { get; set; } = 2000;
        public double Temperature { get; set; } = 0.7;
    }

    public class AiQueryService
    {
        private readonly HttpClient _httpClient;
        private readonly OpenAiSettings _settings;
        private readonly ILogger<AiQueryService> _logger;

        public AiQueryService(
            HttpClient httpClient,
            IOptions<OpenAiSettings> options,
            ILogger<AiQueryService> logger)
        {
            _httpClient = httpClient;
            _settings = options.Value;
            _logger = logger;

            if (!_httpClient.DefaultRequestHeaders.Contains("Authorization"))
            {
                _httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", _settings.ApiKey);
            }
        }

        // ---------- 1. Natural language -> SQL ----------
        public async Task<string> GenerateSqlFromQueryAsync(
            string naturalLanguageQuery,
            string schemaDescription)
        {
            var userPrompt = $@"
You are an expert SQL assistant for a SQL Server database.

Database schema:
{schemaDescription}

Task:
Write a single T-SQL query that answers this question:

""{naturalLanguageQuery}""

Requirements:
- Use SQL Server syntax.
- Return a single SELECT statement.
- Don't use variables or parameters.
- Don't explain, just output the SQL.
";

            var requestBody = new
            {
                model = _settings.ModelName,
                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content = "You convert natural language questions into safe, single-statement SQL Server queries."
                    },
                    new
                    {
                        role = "user",
                        content = userPrompt
                    }
                },
                max_tokens = _settings.MaxTokens,
                temperature = _settings.Temperature
            };

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                "https://api.openai.com/v1/chat/completions");

            var json = JsonSerializer.Serialize(requestBody);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.SendAsync(request);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "OpenAI SQL API error {StatusCode}: {Body}",
                    (int)response.StatusCode,
                    responseContent);

                throw new Exception(
                    $"OpenAI API error {(int)response.StatusCode} {response.StatusCode}: {responseContent}");
            }

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var completion =
                JsonSerializer.Deserialize<ChatCompletionResponse>(responseContent, options);

            var sql = completion?
                .Choices?
                .FirstOrDefault()?
                .Message?
                .Content;

            if (string.IsNullOrWhiteSpace(sql))
            {
                _logger.LogError("OpenAI returned empty SQL. Raw response: {Body}", responseContent);
                throw new Exception("OpenAI returned empty SQL content");
            }

            sql = sql.Trim();

            // Strip code fences ```sql ... ```
            if (sql.StartsWith("```"))
            {
                var firstNewLine = sql.IndexOf('\n');
                var lastFence = sql.LastIndexOf("```", StringComparison.Ordinal);

                if (firstNewLine >= 0 && lastFence > firstNewLine)
                {
                    sql = sql.Substring(firstNewLine + 1, lastFence - firstNewLine - 1).Trim();
                }
            }

            return sql;
        }

        // ---------- 2. Generate REAL insights from REAL data ----------
        public async Task<string[]> GenerateInsightsFromDataAsync(
            List<Dictionary<string, object?>> previewRows,
            string originalQuery)
        {
            // Safety: if no data, just return a simple message
            if (previewRows == null || previewRows.Count == 0)
            {
                return new[]
                {
                    "No data rows were returned for this query, so no insights could be generated."
                };
            }

            // Build a compact text representation of the rows
            // Example: "Row 1: Year=2024, Month=10, TotalSales=1234.56; ..."
            var sb = new StringBuilder();

            // Include up to 20 rows to keep token usage reasonable
            int maxRows = Math.Min(20, previewRows.Count);

            for (int i = 0; i < maxRows; i++)
            {
                var row = previewRows[i];
                sb.Append($"Row {i + 1}: ");

                foreach (var kvp in row)
                {
                    sb.Append($"{kvp.Key}={kvp.Value}, ");
                }

                sb.AppendLine();
            }

            var dataSummary = sb.ToString();

            var userPrompt = $@"
You are a data analyst AI.

The user asked this question about their data:
""{originalQuery}""

Here is a sample of the query result rows (tabular data):
{dataSummary}

Task:
- Analyze this data and produce 3–5 SHORT, clear business insights.
- Focus on trends, patterns, top/bottom values, growth/decline, or interesting anomalies.
- DO NOT restate the raw numbers; interpret them.
- Be specific but concise.
- Return the insights as a numbered list, each on its own line.
";

            var requestBody = new
            {
                model = _settings.ModelName,
                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content = "You are a senior data analyst who writes concise, business-friendly insights."
                    },
                    new
                    {
                        role = "user",
                        content = userPrompt
                    }
                },
                max_tokens = 400,
                temperature = 0.5
            };

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                "https://api.openai.com/v1/chat/completions");

            var json = JsonSerializer.Serialize(requestBody);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.SendAsync(request);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "OpenAI Insights API error {StatusCode}: {Body}",
                    (int)response.StatusCode,
                    responseContent);

                // Fall back to a generic message
                return new[]
                {
                    "AI insights are temporarily unavailable. Showing generic demo insights instead."
                };
            }

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var completion =
                JsonSerializer.Deserialize<ChatCompletionResponse>(responseContent, options);

            var content = completion?
                .Choices?
                .FirstOrDefault()?
                .Message?
                .Content?
                .Trim();

            if (string.IsNullOrWhiteSpace(content))
            {
                return new[]
                {
                    "AI could not generate insights from the current data sample."
                };
            }

            // Split into separate insights by line
            var lines = content
                .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(l => l.Trim())
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .ToList();

            // Clean up possible "1. " or "- " prefixes
            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];

                // Remove leading list markers like "1. ", "- ", "* "
                var idxDot = line.IndexOf('.');
                if (idxDot > 0 && idxDot <= 3)
                {
                    // Something like "1. " or "2) "
                    line = line.Substring(idxDot + 1).TrimStart();
                }
                else if (line.StartsWith("- ") || line.StartsWith("* "))
                {
                    line = line.Substring(2).TrimStart();
                }

                lines[i] = line;
            }

            return lines.Take(5).ToArray();
        }

        // ---------- OpenAI response DTOs ----------
        private class ChatCompletionResponse
        {
            public List<Choice> Choices { get; set; } = new();
        }

        private class Choice
        {
            public Message Message { get; set; } = new();
        }

        private class Message
        {
            public string Content { get; set; } = string.Empty;
        }
    }
}
