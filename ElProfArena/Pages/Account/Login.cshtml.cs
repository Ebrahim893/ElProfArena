using ElProfArena.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ElProfArena.Pages.Account
{
    public class LoginModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;

        public LoginModel(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
        }

        public void OnGet()
        {
        }

        public class LoginRequest
        {
            public string Id { get; set; } = "";
            public string Password { get; set; } = "";
            public bool Remember { get; set; }
        }

        public async Task<IActionResult> OnPostAsync([FromBody] LoginRequest req)
        {
            var errors = new Dictionary<string, string>();

            var id = (req.Id ?? "").Trim();
            var password = req.Password ?? "";

            if (id.Length < 3)
                errors["id"] = "اكتب الإيميل أو اسم اللاعب";

            if (string.IsNullOrEmpty(password))
                errors["password"] = "اكتب كلمة السر";

            if (errors.Count > 0)
                return new JsonResult(new { success = false, errors }) { StatusCode = 400 };

            ApplicationUser? user = id.Contains('@')
                ? await _userManager.FindByEmailAsync(id)
                : await _userManager.Users.FirstOrDefaultAsync(u => u.DisplayName == id);

            if (user == null)
            {
                return new JsonResult(new
                {
                    success = false,
                    errors = new { password = "البيانات مش صح، جرّب تاني" }
                })
                { StatusCode = 400 };
            }

            var result = await _signInManager.PasswordSignInAsync(user, password, req.Remember, lockoutOnFailure: false);

            if (!result.Succeeded)
            {
                return new JsonResult(new
                {
                    success = false,
                    errors = new { password = "البيانات مش صح، جرّب تاني" }
                })
                { StatusCode = 400 };
            }

            if (user.IsBanned)
            {
                await _signInManager.SignOutAsync();
                return new JsonResult(new
                {
                    success = false,
                    errors = new { password = "الحساب ده متوقف حاليًا." }
                })
                { StatusCode = 403 };
            }

            return new JsonResult(new { success = true, redirectUrl = "/" });
        }
    }
}