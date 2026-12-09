
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsAnalytics.Web.Models;

public class NbaPlayerGameStat
{
    public int Id { get; set; }

    // Reference to the stored player
    public int NbaPlayerId { get; set; }

    public NbaPlayer Player { get; set; } = null!;

    // Reference to the stored game
    public int NbaGameId { get; set; }

    public NbaGame Game { get; set; } = null!;

    // Team represented during this game
    public int BallDontLieTeamId { get; set; }

    // Playing time
    public string Minutes { get; set; } = "";

    // Main box-score statistics
    public int? Points { get; set; }

    public int? Rebounds { get; set; }

    public int? Assists { get; set; }

    public int? Steals { get; set; }

    public int? Blocks { get; set; }

    public int? Turnovers { get; set; }

    // Rebounding statistics
    public int? OffensiveRebounds { get; set; }

    public int? DefensiveRebounds { get; set; }

    // Field goal statistics
    public int? FieldGoalsMade { get; set; }

    public int? FieldGoalsAttempted { get; set; }

    // Three-point shooting statistics
    public int? ThreePointersMade { get; set; }

    public int? ThreePointersAttempted { get; set; }

    // Free throw statistics
    public int? FreeThrowsMade { get; set; }

    public int? FreeThrowsAttempted { get; set; }

    // Additional statistics
    public int? PersonalFouls { get; set; }

    public int? PlusMinus { get; set; }

    [NotMapped]
    public double ParsedMinutes
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Minutes))
                return 0;

            // Handles "MM:SS" format (e.g., "32:30" -> 32.5)
            var parts = Minutes.Split(':');
            if (parts.Length == 2 &&
                double.TryParse(parts[0], out var mins) &&
                double.TryParse(parts[1], out var secs))
            {
                return mins + (secs / 60.0);
            }

            // Fallback for plain numeric strings (e.g., "32" or "32.5")
            return double.TryParse(Minutes, out var numericMins) ? numericMins : 0;
        }
    }

    [NotMapped]
    public int? PowerRanking
    {
        get
        {
            // Return null if core box-score stats haven't been populated yet
            if (Points is null || Rebounds is null || Assists is null ||
                Blocks is null || Steals is null || Turnovers is null)
            {
                return null;
            }

            double score = (ParsedMinutes / 15.0) * (Points.Value + (Assists.Value * Rebounds.Value) / 2.0)
                           + 5.0 * (Blocks.Value + Steals.Value - Turnovers.Value);

            return (int)Math.Round(score);
        }
    }

}
