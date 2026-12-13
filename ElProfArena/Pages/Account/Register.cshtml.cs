using System.ComponentModel.DataAnnotations;
using ElProfArena.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ElProfArena.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public RegisterModel(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        public void OnGet()
        {
        }

        public class RegisterRequest
        {
            public string Username { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
            public string Confirm { get; set; } = string.Empty;
            public bool AgreeTerms { get; set; }
        }

        public async Task<IActionResult> OnPostAsync([FromBody] RegisterRequest req)
        {
            var errors = new Dictionary<string, string>();

            var username = (req.Username ?? string.Empty).Trim();
            var email = (req.Email ?? string.Empty).Trim();

            if (username.Length < 3)
                errors["username"] = "اسم اللاعب لازم 3 حروف على الأقل";

            if (!new EmailAddressAttribute().IsValid(email))
                errors["email"] = "اكتب إيميل صحيح";

            if (string.IsNullOrEmpty(req.Password) || req.Password.Length < 8)
                errors["password"] = "كلمة السر لازم تكون 8 حروف على الأقل";

            if (string.IsNullOrEmpty(req.Confirm) || req.Confirm != req.Password)
                errors["confirm"] = "كلمتين السر مش زي بعض";

            if (!req.AgreeTerms)
                errors["terms"] = "لازم توافق على الشروط الأول";

            if (errors.Count > 0)
                return new JsonResult(new { success = false, errors }) { StatusCode = StatusCodes.Status400BadRequest };

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                DisplayName = username,
            };

            var result = await _userManager.CreateAsync(user, req.Password);

            if (!result.Succeeded)
            {
                var isDuplicate = result.Errors.Any(e =>
                    e.Code.Contains("DuplicateUserName", StringComparison.OrdinalIgnoreCase) ||
                    e.Code.Contains("DuplicateEmail", StringComparison.OrdinalIgnoreCase));

                var message = isDuplicate
                    ? "الإيميل ده مستخدم قبل كده"
                    : string.Join(" - ", result.Errors.Select(e => e.Description));

                return new JsonResult(new { success = false, errors = new Dictionary<string, string> { ["email"] = message } })
                {
                    StatusCode = StatusCodes.Status400BadRequest
                };
            }

            await _signInManager.SignInAsync(user, isPersistent: false);

            return new JsonResult(new { success = true, redirectUrl = "/" });
        }
    }
}