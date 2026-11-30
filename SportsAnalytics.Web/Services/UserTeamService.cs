// Reads and writes team snapshots for the authenticated SportsAnalytics account.
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using SportsAnalytics.Web.Data;
using SportsAnalytics.Web.Models;

namespace SportsAnalytics.Web.Services;

public sealed class UserTeamService(
    AuthenticationStateProvider authentication,
    IDbContextFactory<SportsDbContext> dbFactory)
{
    public async Task<SavedTeam[]> ListAsync()
    {
        var userId = await GetUserIdAsync();
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.SavedTeams.AsNoTracking()
            .Where(team => team.UserId == userId)
            .OrderByDescending(team => team.SavedAt)
            .ToArrayAsync();
    }

    public async Task SaveAsync(string name, SavedTeamSlot[] slots)
    {
        var userId = await GetUserIdAsync();
        await using var db = await dbFactory.CreateDbContextAsync();
        db.SavedTeams.Add(new SavedTeam(Guid.NewGuid(), userId, name, DateTimeOffset.UtcNow, slots));
        await db.SaveChangesAsync();
    }

    // Derive ownership from the authenticated principal for both operations.
    private async Task<Guid> GetUserIdAsync()
    {
        var user = (await authentication.GetAuthenticationStateAsync()).User;
        if (user.Identity?.IsAuthenticated != true ||
            !Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            throw new UnauthorizedAccessException("A signed-in account is required to access saved teams.");
        }

        return userId;
    }
}
