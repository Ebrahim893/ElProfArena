using ElProfArena.Models;

namespace ElProfArena.Models.CatchThePlayer
{
    public class CatchMatchGuess
    {
        public int Id { get; set; }

        public int CatchMatchRoundId { get; set; }
        public CatchMatchRound? CatchMatchRound { get; set; }

        public string UserId { get; set; } = "";
        public ApplicationUser? User { get; set; }

        public int? GuessedCatchPlayerId { get; set; }
        public CatchPlayer? GuessedCatchPlayer { get; set; }

        public bool IsCorrect { get; set; }

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    }
}