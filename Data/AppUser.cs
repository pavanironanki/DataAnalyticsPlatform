// Data/AppUser.cs
namespace DataAnalyticsPlatform.Data
{
    public class AppUser
    {
        public int Id { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;

        // For demo only – plain text. In real apps use a password hash!
        public string Password { get; set; } = string.Empty;
    }
}
