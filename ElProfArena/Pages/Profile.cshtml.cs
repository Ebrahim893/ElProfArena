using ElProfArena.Data;
using ElProfArena.Models;
using ElProfArena.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ElProfArena.Pages
{
    [Authorize]
    public class ProfileModel : PageModel
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public ProfileModel(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        public bool IsOwnProfile { get; set; }
        public bool ProfileNotFound { get; set; }
        public string DisplayName { get; set; } = "";
        public string? Email { get; set; }
        public int? Coins { get; set; }
        public int Level { get; set; }
        public int MatchesPlayed { get; set; }
        public int Wins { get; set; }
        public double WinRate { get; set; }

        [BindProperty]
        public ChangePasswordInput PasswordInput { get; set; } = new();
        public string? PasswordError { get; set; }
        public string? PasswordSuccess { get; set; }

        public class ChangePasswordInput
        {
            public string CurrentPassword { get; set; } = "";
            public string NewPassword { get; set; } = "";
            public string ConfirmPassword { get; set; } = "";
        }

        public async Task<IActionResult> OnGetAsync(string? id)
        {
            var me = await _userManager.GetUserAsync(User);
            if (me == null) return RedirectToPage("/Account/Login");

            var targetId = string.IsNullOrEmpty(id) ? me.Id : id;
            IsOwnProfile = targetId == me.Id;

            var target = IsOwnProfile ? me : await _userManager.FindByIdAsync(targetId);
            if (target == null)
            {
                ProfileNotFound = true;
                return Page();
            }

            await LoadStatsAsync(target);
            return Page();
        }
        public async Task<IActionResult> OnGetJsonAsync(string? id)
        {
            var me = await _userManager.GetUserAsync(User);
            if (me == null) return new JsonResult(new { success = false });

            var targetId = string.IsNullOrEmpty(id) ? me.Id : id;
            IsOwnProfile = targetId == me.Id;

            var target = IsOwnProfile ? me : await _userManager.FindByIdAsync(targetId);
            if (target == null) return new JsonResult(new { success = false });

            await LoadStatsAsync(target);

            return new JsonResult(new
            {
                success = true,
                displayName = DisplayName,
                level = Level,
                matchesPlayed = MatchesPlayed,
                winRate = WinRate,
                isOwnProfile = IsOwnProfile,
                coins = IsOwnProfile ? Coins : null
            });
        }
        public async Task<IActionResult> OnPostChangePasswordAsync()
        {
            var me = await _userManager.GetUserAsync(User);
            if (me == null) return RedirectToPage("/Account/Login");

            IsOwnProfile = true;
            await LoadStatsAsync(me);

            if (string.IsNullOrWhiteSpace(PasswordInput.NewPassword) || PasswordInput.NewPassword.Length < 8)
            {
                PasswordError = "كلمة السر الجديدة لازم تكون 8 حروف على الأقل.";
                return Page();
            }

            if (PasswordInput.NewPassword != PasswordInput.ConfirmPassword)
            {
                PasswordError = "تأكيد كلمة السر مش مطابق.";
                return Page();
            }

            var result = await _userManager.ChangePasswordAsync(me, PasswordInput.CurrentPassword, PasswordInput.NewPassword);
            if (!result.Succeeded)
            {
                PasswordError = "كلمة السر الحالية غلط.";
                return Page();
            }

            PasswordSuccess = "تم تغيير كلمة السر بنجاح.";
            return Page();
        }

        private async Task LoadStatsAsync(ApplicationUser target)
        {
            DisplayName = string.IsNullOrWhiteSpace(target.DisplayName) ? "Player" : target.DisplayName;

            if (IsOwnProfile)
            {
                Email = target.Email;
                Coins = target.Coins;
            }

            var lifetimeCoins = await _db.CoinTransactions
                .Where(c => c.UserId == target.Id)
                .SumAsync(c => (int?)c.Amount) ?? 0;
            Level = LevelCalculator.ComputeLevel(lifetimeCoins);

            MatchesPlayed = await _db.Matches.CountAsync(m =>
                (m.Player1Id == target.Id || m.Player2Id == target.Id) && m.Status == MatchStatus.Finished);

            Wins = await _db.Matches.CountAsync(m => m.WinnerUserId == target.Id);

            WinRate = MatchesPlayed > 0 ? Math.Round((double)Wins / MatchesPlayed * 100, 1) : 0;
        }
    }
}