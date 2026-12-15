using ElProfArena.Data;
using ElProfArena.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ElProfArena.Areas.Admin.Pages.Games
{
    public class EditModel : PageModel
    {
        private readonly ApplicationDbContext _db;
        public EditModel(ApplicationDbContext db) { _db = db; }

        [BindProperty]
        public GameDefinition Game { get; set; } = new();

        public int MatchCount { get; set; }
        public List<LiveMatchRow> LiveMatches { get; set; } = new();

        public class LiveMatchRow
        {
            public Guid Id { get; set; }
            public string Player1Name { get; set; } = "";
            public string Player2Name { get; set; } = "";
            public DateTime StartedLocal { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var game = await _db.GameDefinitions.FindAsync(id);
            if (game == null) return RedirectToPage("Index");
            Game = game;

            MatchCount = await _db.Matches.CountAsync(m => m.GameDefinitionId == id);

            var activeThreshold = DateTime.UtcNow.AddMinutes(-3);
            var rawMatches = await _db.Matches
                .Where(m => m.GameDefinitionId == id && m.Status == MatchStatus.Active && m.LastActivityUtc >= activeThreshold)
                .Include(m => m.Player1)
                .Include(m => m.Player2)
                .OrderByDescending(m => m.LastActivityUtc)
                .ToListAsync();

            LiveMatches = rawMatches.Select(m => new LiveMatchRow
            {
                Id = m.Id,
                Player1Name = m.Player1?.DisplayName ?? "",
                Player2Name = m.Player2?.DisplayName ?? "",
                StartedLocal = ToCairoTime(m.CreatedAtUtc)
            }).ToList();

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var game = await _db.GameDefinitions.FindAsync(Game.Id);
            if (game == null) return RedirectToPage("Index");

            game.Name = Game.Name;
            game.ImageUrl = Game.ImageUrl ?? "";
            game.Description = Game.Description ?? "";
            game.Href = string.IsNullOrWhiteSpace(Game.Href) ? null : Game.Href;
            game.Visible = Game.Visible;
            game.Locked = Game.Locked;
            game.SortOrder = Game.SortOrder;

            await _db.SaveChangesAsync();
            return RedirectToPage("Index");
        }

        private static DateTime ToCairoTime(DateTime utc)
        {
            try
            {
                var tz = TimeZoneInfo.FindSystemTimeZoneById(OperatingSystem.IsWindows() ? "Egypt Standard Time" : "Africa/Cairo");
                return TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), tz);
            }
            catch
            {
                return utc.AddHours(2);
            }
        }
    }
}