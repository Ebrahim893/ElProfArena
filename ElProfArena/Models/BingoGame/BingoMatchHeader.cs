using ElProfArena.Models;

namespace ElProfArena.Models.BingoGame
{
    public enum BingoHeaderSide
    {
        Column = 0,
        Row = 1
    }

    public class BingoMatchHeader
    {
        public int Id { get; set; }

        public Guid MatchId { get; set; }
        public Match? Match { get; set; }

        public BingoHeaderSide Side { get; set; }
        public int Index { get; set; } // 0..3

        public string CriterionType { get; set; } = ""; // "Club" or "Trophy"
        public string DisplayName { get; set; } = "";
        public string LogoUrl { get; set; } = "";
    }
}