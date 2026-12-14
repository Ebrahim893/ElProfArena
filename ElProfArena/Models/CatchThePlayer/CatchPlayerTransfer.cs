namespace ElProfArena.Models.CatchThePlayer
{
    public class CatchPlayerTransfer
    {
        public int Id { get; set; }

        public int CatchPlayerId { get; set; }
        public CatchPlayer? CatchPlayer { get; set; }

        public int Order { get; set; }
        public string Season { get; set; } = "";

        public string ClubFromName { get; set; } = "";
        public string ClubFromLogo { get; set; } = "";

        public string ClubToName { get; set; } = "";
        public string ClubToLogo { get; set; } = "";

        public string Fee { get; set; } = "";
    }
}