using ElProfArena.Data;
using ElProfArena.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ElProfArena.Pages.Games
{
    [Authorize]
    public class BingoModel : PageModel
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public BingoModel(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        public bool RoomNotFound { get; set; }
        public Guid MatchId { get; set; }
        public string MyUserId { get; set; } = "";
        public string DisplayName { get; set; } = "";
        public int Coins { get; set; }
        public string OpponentUserId { get; set; } = "";
        public string OpponentName { get; set; } = "لاعب";

        public async Task<IActionResult> OnGetAsync(Guid id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var match = await _db.Matches
                .Include(m => m.Player1)
                .Include(m => m.Player2)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (match == null || (match.Player1Id != user.Id && match.Player2Id != user.Id))
            {
                RoomNotFound = true;
                return Page();
            }

            MatchId = match.Id;
            MyUserId = user.Id;
            DisplayName = user.DisplayName;
            Coins = user.Coins;

            if (match.Player1Id == user.Id)
            {
                OpponentUserId = match.Player2Id;
                OpponentName = match.Player2?.DisplayName ?? "لاعب";
            }
            else
            {
                OpponentUserId = match.Player1Id;
                OpponentName = match.Player1?.DisplayName ?? "لاعب";
            }

            return Page();
        }

        public async Task<JsonResult> OnGetSearchAsync(string q)
        {
            if (string.IsNullOrWhiteSpace(q) || q.Trim().Length < 2)
                return new JsonResult(Array.Empty<object>());

            var text = q.Trim();

            var results = await _db.BingoPlayers
                .Where(p => p.Name.Contains(text))
                .OrderBy(p => p.Name)
                .Take(6)
                .Select(p => new { id = p.Id, name = p.Name, img = p.ImageUrl })
                .ToListAsync();

            return new JsonResult(results);
        }
    }
}