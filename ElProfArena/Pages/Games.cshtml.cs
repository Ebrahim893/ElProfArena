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
    public class GamesModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _db;

        public GamesModel(UserManager<ApplicationUser> userManager, ApplicationDbContext db)
        {
            _userManager = userManager;
            _db = db;
        }

        public string DisplayName { get; set; } = "Player";
        public int Coins { get; set; } = 0;
        public List<GameDefinition> Games { get; set; } = new();

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToPage("/Account/Login");
            }

            DisplayName = string.IsNullOrWhiteSpace(user.DisplayName) ? "Player" : user.DisplayName;
            Coins = user.Coins;

            Games = await _db.GameDefinitions
                .Where(g => g.Visible)
                .OrderBy(g => g.SortOrder)
                .ToListAsync();

            return Page();
        }
    }
}