using ElProfArena.Models;

namespace ElProfArena.Models.BingoGame
{
    public class BingoMatchAnswer
    {
        public int Id { get; set; }

        public Guid MatchId { get; set; }
        public Match? Match { get; set; }

        public string UserId { get; set; } = "";
        public ApplicationUser? User { get; set; }

        public int ColIndex { get; set; }
        public int RowIndex { get; set; }

        public int? GuessedBingoPlayerId { get; set; }
        public BingoPlayer? GuessedBingoPlayer { get; set; }

        public bool IsCorrect { get; set; }
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    }
}