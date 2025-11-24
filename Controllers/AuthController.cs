// Controllers/AuthController.cs
using DataAnalyticsPlatform.Data;
using DataAnalyticsPlatform.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DataAnalyticsPlatform.Controllers
{
    public class LoginRequest
    {
        public string UserName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AnalyticsDbContext _context;
        private readonly JwtService _jwt;

        public AuthController(AnalyticsDbContext context, JwtService jwt)
        {
            _context = context;
            _jwt = jwt;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.UserName) ||
                string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest(new { error = "Username and password are required" });
            }

            var user = await _context.Users.SingleOrDefaultAsync(u => u.UserName == request.UserName);

            if (user == null || user.Password != request.Password)
            {
                return Unauthorized(new { error = "Invalid username or password" });
            }

            var token = _jwt.GenerateToken(user);

            return Ok(new
            {
                token,
                user = new
                {
                    user.Id,
                    user.UserName,
                    user.FullName,
                    user.Email
                }
            });
        }
    }
}
