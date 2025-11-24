using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DataAnalyticsPlatform.Data;

[ApiController]
[Route("api/[controller]")]
public class AnalyticsController : ControllerBase
{
    private readonly AnalyticsDbContext _context;

    public AnalyticsController(AnalyticsDbContext context)
    {
        _context = context;
    }

    // GET: /api/analytics/sales-trend
    [HttpGet("sales-trend")]
    public async Task<IActionResult> GetSalesTrend()
    {
        var trend = await _context.Sales
            .GroupBy(s => new { s.SaleDate.Year, s.SaleDate.Month })
            .Select(g => new
            {
                year = g.Key.Year,
                month = g.Key.Month,
                totalSales = g.Sum(x => x.Amount),
                orderCount = g.Count()
            })
            .OrderBy(x => x.year).ThenBy(x => x.month)
            .ToListAsync();

        return Ok(trend);
    }

    // GET: /api/analytics/summary
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary()
    {
        var customers = await _context.Customers.CountAsync();
        var products = await _context.Products.CountAsync();
        var salesCount = await _context.Sales.CountAsync();
        var totalRevenue = await _context.Sales.SumAsync(s => s.Amount);

        return Ok(new
        {
            customers,
            products,
            salesCount,
            totalRevenue
        });
    }
}
