namespace ElProfArena.Models.BingoGame
{
    public class BingoPlayer
    {
        public int Id { get; set; }
        public int TmPlayerId { get; set; }

        public string Name { get; set; } = "";
        public string ImageUrl { get; set; } = "";
    }
}