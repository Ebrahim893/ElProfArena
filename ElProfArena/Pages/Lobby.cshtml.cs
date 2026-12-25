using ElProfArena.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ElProfArena.Pages
{
    [Authorize]
    public class LobbyModel : PageModel
    {
        private readonly ApplicationDbContext _db;
        public LobbyModel(ApplicationDbContext db) { _db = db; }

        public int GameId { get; set; }
        public string MatchRoutePrefix { get; set; } = "/catch-player";

        public async Task OnGetAsync(int gameId)
        {
            GameId = gameId;
            var def = await _db.GameDefinitions.FindAsync(gameId);
            if (def != null) MatchRoutePrefix = def.MatchRoutePrefix;
        }
    }
}