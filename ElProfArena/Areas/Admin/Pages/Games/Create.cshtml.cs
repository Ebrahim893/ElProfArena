using ElProfArena.Data;
using ElProfArena.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ElProfArena.Areas.Admin.Pages.Games
{
    public class CreateModel : PageModel
    {
        private readonly ApplicationDbContext _db;
        public CreateModel(ApplicationDbContext db) { _db = db; }

        [BindProperty]
        public GameDefinition Game { get; set; } = new() { Visible = true, Locked = true };

        public async Task OnGetAsync()
        {
            var maxSort = await _db.GameDefinitions.MaxAsync(g => (int?)g.SortOrder) ?? 0;
            Game.SortOrder = maxSort + 1;
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (string.IsNullOrWhiteSpace(Game.Name))
            {
                ModelState.AddModelError("Game.Name", "لازم تكتب اسم للعبة");
                return Page();
            }

            Game.ImageUrl ??= "";
            Game.Description ??= "";
            Game.Href = string.IsNullOrWhiteSpace(Game.Href) ? null : Game.Href;

            _db.GameDefinitions.Add(Game);
            await _db.SaveChangesAsync();

            return RedirectToPage("Edit", new { id = Game.Id });
        }
    }
}