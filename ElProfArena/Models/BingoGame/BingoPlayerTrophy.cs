namespace ElProfArena.Models.BingoGame
{
    public class BingoPlayerTrophy
    {
        public int Id { get; set; }

        public int BingoPlayerId { get; set; }
        public BingoPlayer? BingoPlayer { get; set; }

        public string TrophyName { get; set; } = "";
        public int TitlesCount { get; set; }
    }
}