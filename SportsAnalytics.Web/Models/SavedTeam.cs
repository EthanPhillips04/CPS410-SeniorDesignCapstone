// Represents a named lineup snapshot owned by a SportsAnalytics account.
namespace SportsAnalytics.Web.Models;

public sealed record SavedTeam(Guid Id, Guid UserId, string Name, DateTimeOffset SavedAt, SavedTeamSlot[] Slots);

public sealed record SavedTeamSlot(string Position, string? PlayerName);
