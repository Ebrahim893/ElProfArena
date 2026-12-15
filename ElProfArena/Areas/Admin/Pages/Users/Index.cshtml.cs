using ElProfArena.Data;
using ElProfArena.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;


namespace ElProfArena.Areas.Admin.Pages.Users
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

        public class UserRow
        {
            public string Id { get; set; } = "";
            public string DisplayName { get; set; } = "";
            public string Email { get; set; } = "";
            public int Coins { get; set; }
            public bool IsBanned { get; set; }
            public DateTime CreatedAtUtc { get; set; }
        }

        public List<UserRow> Users { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public string? Q { get; set; }

        public async Task OnGetAsync()
        {
            var query = _db.Users.AsQueryable();
            if (!string.IsNullOrWhiteSpace(Q))
            {
                var q = Q.Trim();
                query = query.Where(u => u.DisplayName.Contains(q) || (u.Email != null && u.Email.Contains(q)));
            }

            Users = await query
                .OrderByDescending(u => u.CreatedAtUtc)
                .Select(u => new UserRow
                {
                    Id = u.Id,
                    DisplayName = u.DisplayName,
                    Email = u.Email ?? "",
                    Coins = u.Coins,
                    IsBanned = u.IsBanned,
                    CreatedAtUtc = u.CreatedAtUtc
                })
                .Take(200)
                .ToListAsync();
        }

        public async Task<IActionResult> OnPostToggleBanAsync(string id)
        {
            var user = await _db.Users.FindAsync(id);
            if (user != null)
            {
                user.IsBanned = !user.IsBanned;
                await _db.SaveChangesAsync();

                if (user.IsBanned)
                {
                    // بيلغي صلاحية أي جلسة دخول شغالة بتاعته دلوقتي
                    await _userManager.UpdateSecurityStampAsync(user);
                }
            }
            return RedirectToPage(new { Q });
        }

        public async Task<IActionResult> OnPostAdjustCoinsAsync(string id, int amount)
        {
            if (amount == 0) return RedirectToPage(new { Q });

            var user = await _db.Users.FindAsync(id);
            if (user != null)
            {
                user.Coins += amount;
                if (user.Coins < 0) user.Coins = 0;

                _db.CoinTransactions.Add(new CoinTransaction
                {
                    UserId = id,
                    Amount = amount,
                    CreatedAtUtc = DateTime.UtcNow,
                    Reason = "AdminAdjustment"
                });

                await _db.SaveChangesAsync();
            }
            return RedirectToPage(new { Q });
        }
    }
}