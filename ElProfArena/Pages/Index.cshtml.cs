using ElProfArena.Data;
using ElProfArena.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ElProfArena.Pages
{
    [Authorize]
    public class IndexModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _db;

        public IndexModel(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, ApplicationDbContext db)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _db = db;
        }

        public string DisplayName { get; set; } = "Player";
        public int Coins { get; set; } = 0;
        public int? GlobalRank { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToPage("/Account/Login");
            }

            DisplayName = string.IsNullOrWhiteSpace(user.DisplayName) ? "Player" : user.DisplayName;
            Coins = user.Coins;

            var totals = await _db.CoinTransactions
    .GroupBy(c => c.UserId)
    .Select(g => new { UserId = g.Key, Points = g.Sum(c => c.Amount) })
    .OrderByDescending(x => x.Points)
    .ToListAsync();

            var idx = totals.FindIndex(t => t.UserId == user.Id);
            GlobalRank = idx >= 0 ? idx + 1 : (int?)null;
            return Page();
        }

        public async Task<IActionResult> OnPostLogoutAsync()
        {
            await _signInManager.SignOutAsync();
            return new JsonResult(new { success = true, redirectUrl = "/Account/Login" });
        }

        // period: "week" | "month" | "all"
        public async Task<JsonResult> OnGetRanksAsync(string period = "week")
        {
            var currentUser = await _userManager.GetUserAsync(User);
            string? currentUserId = currentUser?.Id;

            DateTime? start = period switch
            {
                "week" => StartOfWeekUtc(DateTime.UtcNow),
                "month" => new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc),
                _ => (DateTime?)null // "all"
            };

            var query = _db.CoinTransactions.AsQueryable();
            if (start.HasValue)
            {
                query = query.Where(c => c.CreatedAtUtc >= start.Value);
            }

            var totals = await query
                .GroupBy(c => c.UserId)
                .Select(g => new { UserId = g.Key, Points = g.Sum(c => c.Amount) })
                .OrderByDescending(x => x.Points)
                .ToListAsync();

            // مجموع الكوينز من أول ما اللاعب سجل (مستقل عن الفترة) - ده اللي بيحدد اللفل
            var lifetimeTotals = await _db.CoinTransactions
                .GroupBy(c => c.UserId)
                .Select(g => new { UserId = g.Key, Points = g.Sum(c => c.Amount) })
                .ToDictionaryAsync(x => x.UserId, x => x.Points);

            var userIds = totals.Select(t => t.UserId).ToList();
            var names = await _db.Users
                .Where(u => userIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.DisplayName);

            var ranked = totals.Select((t, i) => new
            {
                rank = i + 1,
                userId = t.UserId,
                name = string.IsNullOrWhiteSpace(names.GetValueOrDefault(t.UserId)) ? "Player" : names[t.UserId],
                points = t.Points,
                level = ComputeLevel(lifetimeTotals.GetValueOrDefault(t.UserId, 0))
            }).ToList();

            var top = ranked.Take(20).ToList();

            object? me = null;
            if (currentUserId != null)
            {
                var mine = ranked.FirstOrDefault(r => r.userId == currentUserId);
                if (mine != null)
                {
                    me = mine;
                }
                else
                {
                    me = new
                    {
                        rank = ranked.Count + 1,
                        userId = currentUserId,
                        name = string.IsNullOrWhiteSpace(currentUser!.DisplayName) ? "Player" : currentUser.DisplayName,
                        points = 0,
                        level = ComputeLevel(lifetimeTotals.GetValueOrDefault(currentUserId, 0))
                    };
                }
            }

            return new JsonResult(new { top, me });
        }

        private static DateTime StartOfWeekUtc(DateTime utcNow)
        {
            int diff = ((int)utcNow.DayOfWeek - (int)DayOfWeek.Saturday + 7) % 7;
            return DateTime.SpecifyKind(utcNow.Date.AddDays(-diff), DateTimeKind.Utc);
        }

        // Level 1 = 0 coins, Level 2 = 200, Level 3 = 600, Level 4 = 1200 ...
        // threshold(L) = 100 * (L-1) * L
        private static int ComputeLevel(int totalCoins)
        {
            if (totalCoins < 200) return 1;
            double n = (-1 + Math.Sqrt(1 + (4.0 * totalCoins / 100.0))) / 2.0;
            return (int)Math.Floor(n) + 1;
        }
    }
}