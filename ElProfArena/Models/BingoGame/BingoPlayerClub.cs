namespace ElProfArena.Models.BingoGame
{
    public class BingoPlayerClub
    {
        public int Id { get; set; }

        public int BingoPlayerId { get; set; }
        public BingoPlayer? BingoPlayer { get; set; }

        public int ClubId { get; set; }
        public string ClubName { get; set; } = "";
        public string ClubLogo { get; set; } = "";
    }
}