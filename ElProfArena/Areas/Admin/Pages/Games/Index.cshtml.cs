using ElProfArena.Data;
using ElProfArena.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ElProfArena.Areas.Admin.Pages.Games
{
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _db;
        public IndexModel(ApplicationDbContext db) { _db = db; }

        public class GameRow
        {
            public int Id { get; set; }
            public string Name { get; set; } = "";
            public string ImageUrl { get; set; } = "";
            public bool Visible { get; set; }
            public bool Locked { get; set; }
            public int SortOrder { get; set; }
            public int MatchCount { get; set; }
            public int ActiveNow { get; set; }
        }

        public List<GameRow> Games { get; set; } = new();

        public async Task OnGetAsync()
        {
            var matchCounts = await _db.Matches
                .Where(m => m.GameDefinitionId != null)
                .GroupBy(m => m.GameDefinitionId)
                .Select(g => new { GameId = g.Key!.Value, Count = g.Count() })
                .ToDictionaryAsync(x => x.GameId, x => x.Count);

            var activeThreshold = DateTime.UtcNow.AddMinutes(-3);
            var activeCounts = await _db.Matches
                .Where(m => m.GameDefinitionId != null && m.Status == MatchStatus.Active && m.LastActivityUtc >= activeThreshold)
                .GroupBy(m => m.GameDefinitionId)
                .Select(g => new { GameId = g.Key!.Value, Count = g.Count() })
                .ToDictionaryAsync(x => x.GameId, x => x.Count);

            Games = await _db.GameDefinitions
                .OrderBy(g => g.SortOrder)
                .Select(g => new GameRow
                {
                    Id = g.Id,
                    Name = g.Name,
                    ImageUrl = g.ImageUrl,
                    Visible = g.Visible,
                    Locked = g.Locked,
                    SortOrder = g.SortOrder
                })
                .ToListAsync();

            foreach (var g in Games)
            {
                g.MatchCount = matchCounts.TryGetValue(g.Id, out var c) ? c : 0;
                g.ActiveNow = activeCounts.TryGetValue(g.Id, out var a) ? a : 0;
            }
        }

        public async Task<IActionResult> OnPostToggleVisibleAsync(int id)
        {
            var game = await _db.GameDefinitions.FindAsync(id);
            if (game != null) { game.Visible = !game.Visible; await _db.SaveChangesAsync(); }
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostToggleLockedAsync(int id)
        {
            var game = await _db.GameDefinitions.FindAsync(id);
            if (game != null) { game.Locked = !game.Locked; await _db.SaveChangesAsync(); }
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostDeleteAsync(int id)
        {
            var game = await _db.GameDefinitions.FindAsync(id);
            if (game != null) { _db.GameDefinitions.Remove(game); await _db.SaveChangesAsync(); }
            return RedirectToPage();
        }
    }
}