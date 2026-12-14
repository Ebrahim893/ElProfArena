namespace ElProfArena.Models.CatchThePlayer
{
    public class CatchPlayer
    {
        public int Id { get; set; }
        public int TmPlayerId { get; set; }

        public string Name { get; set; } = "";
        public string ImageUrl { get; set; } = "";
    }
}