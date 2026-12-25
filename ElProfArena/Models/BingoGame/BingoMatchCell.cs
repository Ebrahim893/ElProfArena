using ElProfArena.Models;

namespace ElProfArena.Models.BingoGame
{
    public class BingoMatchCell
    {
        public int Id { get; set; }

        public Guid MatchId { get; set; }
        public Match? Match { get; set; }

        public int ColIndex { get; set; } // 0..3
        public int RowIndex { get; set; } // 0..3

        // أرقام BingoPlayer.Id بتاعة كل اللاعبين الصح للخلية دي، مفصولين بفاصلة
        public string ValidPlayerIdsCsv { get; set; } = "";
    }
}