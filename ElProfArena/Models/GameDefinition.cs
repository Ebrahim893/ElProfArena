namespace ElProfArena.Models
{
    public class GameDefinition
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string ImageUrl { get; set; } = "";
        public string Description { get; set; } = "";
        public string? Href { get; set; }
        public bool Visible { get; set; } = true;
        public bool Locked { get; set; } = true;
        public int SortOrder { get; set; } = 0;
        public string MatchRoutePrefix { get; set; } = "/catch-player";
    }
}