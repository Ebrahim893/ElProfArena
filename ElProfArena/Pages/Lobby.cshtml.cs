using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ElProfArena.Pages
{
    [Authorize]
    public class LobbyModel : PageModel
    {
        public void OnGet()
        {
        }
    }
}