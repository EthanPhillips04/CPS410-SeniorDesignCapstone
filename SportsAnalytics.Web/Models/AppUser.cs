// Stores the sign-in identifier and password hash for a SportsAnalytics account.
namespace SportsAnalytics.Web.Models;

public sealed class AppUser
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = "";
    public string NormalizedUserName { get; set; } = "";
    public string PasswordHash { get; set; } = "";
}
