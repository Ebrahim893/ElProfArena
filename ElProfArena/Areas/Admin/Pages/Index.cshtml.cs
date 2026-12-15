using ElProfArena.Data;
using ElProfArena.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ElProfArena.Areas.Admin.Pages
{
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public IndexModel(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        public int TotalUsers { get; set; }
        public int TotalGames { get; set; }
        public int VisibleGames { get; set; }
        public int TotalMatches { get; set; }
        public int ActiveMatches { get; set; }
        public int TotalCoinsAwarded { get; set; }

        public async Task OnGetAsync()
        {
            TotalUsers = await _db.Users.CountAsync();
            TotalGames = await _db.GameDefinitions.CountAsync();
            VisibleGames = await _db.GameDefinitions.CountAsync(g => g.Visible);
            TotalMatches = await _db.Matches.CountAsync();
            var activeThreshold = DateTime.UtcNow.AddMinutes(-3);
            ActiveMatches = await _db.Matches.CountAsync(m => m.Status == MatchStatus.Active && m.LastActivityUtc >= activeThreshold);
            TotalCoinsAwarded = await _db.CoinTransactions.SumAsync(c => (int?)c.Amount) ?? 0;
        }
    }
}