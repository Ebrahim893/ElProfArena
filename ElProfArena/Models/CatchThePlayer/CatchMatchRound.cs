using ElProfArena.Models;

namespace ElProfArena.Models.CatchThePlayer
{
    public enum CatchRoundEndReason
    {
        None = 0,
        Won = 1,
        TimeUp = 2,
        AllStrikesUsed = 3
    }

    public class CatchMatchRound
    {
        public int Id { get; set; }

        public Guid MatchId { get; set; }
        public Match? Match { get; set; }

        public int RoundNumber { get; set; }

        public int CatchPlayerId { get; set; }
        public CatchPlayer? CatchPlayer { get; set; }

        public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime? EndedAtUtc { get; set; }

        public string? WinnerUserId { get; set; }
        public CatchRoundEndReason EndReason { get; set; } = CatchRoundEndReason.None;
    }
}