using DataAnalyticsPlatform.Data;
using DataAnalyticsPlatform.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Controllers
builder.Services.AddControllers();

// EF Core
builder.Services.AddDbContext<AnalyticsDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ✅ Bind OpenAI settings from configuration to OpenAiSettings (for IOptions<OpenAiSettings>)
builder.Services.Configure<OpenAiSettings>(
    builder.Configuration.GetSection("OpenAI"));

// ✅ Register AiQueryService with HttpClient
builder.Services.AddHttpClient<AiQueryService>();

var app = builder.Build();

// DB setup & seed (DEV)
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AnalyticsDbContext>();
    context.Database.EnsureCreated();

    if (!context.Sales.Any())
    {
        var random = new Random();
        var sales = new List<Sale>();

        for (int i = 0; i < 100; i++)
        {
            sales.Add(new Sale
            {
                CustomerId = random.Next(1, 5),
                ProductId = random.Next(1, 6),
                Amount = random.Next(10, 1000),
                Quantity = random.Next(1, 5),
                SaleDate = DateTime.Now.AddDays(-random.Next(0, 365))
            });
        }

        context.Sales.AddRange(sales);
        context.SaveChanges();
    }
}

// No HTTPS redirect for now to avoid warning in dev
// app.UseHttpsRedirection();

// Serve UI
app.UseDefaultFiles();  // maps / to index.html
app.UseStaticFiles();

app.UseRouting();

// No auth at all
// app.UseAuthentication();
// app.UseAuthorization();

app.MapControllers()
Console.WriteLine("🚀 AI-Powered Data Analytics Platform Starting...");
Console.WriteLine("📍 Dashboard: http://localhost:5240/");
Console.WriteLine("📍 API Test: http://localhost:5240/api/test");
Console.WriteLine("📍 Query:    http://localhost:5240/api/test/query");

app.Run();  
