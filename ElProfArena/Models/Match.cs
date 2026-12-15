namespace ElProfArena.Models
{
    public enum MatchStatus
    {
        Waiting = 0,
        Active = 1,
        Finished = 2
    }

    public class Match
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string Player1Id { get; set; } = "";
        public ApplicationUser? Player1 { get; set; }

        public string Player2Id { get; set; } = "";
        public ApplicationUser? Player2 { get; set; }

        public MatchStatus Status { get; set; } = MatchStatus.Active;
        public string? AbandonedByUserId { get; set; }
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public string? WinnerUserId { get; set; }
        public DateTime? FinishedAtUtc { get; set; }
        public int? GameDefinitionId { get; set; }
        public GameDefinition? GameDefinition { get; set; }
        public DateTime LastActivityUtc { get; set; } = DateTime.UtcNow;
    }
}