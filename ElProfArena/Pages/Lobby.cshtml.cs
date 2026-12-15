using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ElProfArena.Pages
{
    [Authorize]
    public class LobbyModel : PageModel
    {
        public int GameId { get; set; }

        public void OnGet(int gameId)
        {
            GameId = gameId;
        }
    }
}