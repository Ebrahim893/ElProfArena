using ElProfArena.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ElProfArena.Pages
{
    [Authorize]
    public class GamesModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public GamesModel(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        public string DisplayName { get; set; } = "Player";
        public int Coins { get; set; } = 0;

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToPage("/Account/Login");
            }

            DisplayName = string.IsNullOrWhiteSpace(user.DisplayName) ? "Player" : user.DisplayName;
            Coins = user.Coins;

            return Page();
        }
    }
}