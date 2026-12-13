using System.Text;
using ElProfArena.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace ElProfArena.Pages.Account
{
    public class ResetPasswordModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public ResetPasswordModel(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        [BindProperty(SupportsGet = true)]
        public string? UserId { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Code { get; set; }

        public bool LinkInvalid { get; set; }

        public void OnGet()
        {
            if (string.IsNullOrEmpty(UserId) || string.IsNullOrEmpty(Code))
            {
                LinkInvalid = true;
            }
        }

        public class ResetRequest
        {
            public string UserId { get; set; } = "";
            public string Code { get; set; } = "";
            public string Password { get; set; } = "";
            public string Confirm { get; set; } = "";
        }

        public async Task<IActionResult> OnPostAsync([FromBody] ResetRequest req)
        {
            var errors = new Dictionary<string, string>();

            if (string.IsNullOrEmpty(req.Password) || req.Password.Length < 8)
                errors["password"] = "كلمة السر لازم تكون 8 حروف على الأقل";

            if (req.Confirm != req.Password || string.IsNullOrEmpty(req.Confirm))
                errors["confirm"] = "كلمتين السر مش زي بعض";

            if (errors.Count > 0)
                return new JsonResult(new { success = false, errors }) { StatusCode = 400 };

            var user = await _userManager.FindByIdAsync(req.UserId);
            if (user == null)
            {
                return new JsonResult(new
                {
                    success = false,
                    errors = new { password = "اللينك مش صحيح أو خلصت صلاحيته" }
                })
                { StatusCode = 400 };
            }

            string decodedToken;
            try
            {
                decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(req.Code));
            }
            catch
            {
                return new JsonResult(new
                {
                    success = false,
                    errors = new { password = "اللينك مش صحيح أو خلصت صلاحيته" }
                })
                { StatusCode = 400 };
            }

            var result = await _userManager.ResetPasswordAsync(user, decodedToken, req.Password);

            if (!result.Succeeded)
            {
                return new JsonResult(new
                {
                    success = false,
                    errors = new { password = "اللينك مش صحيح أو خلصت صلاحيته" }
                })
                { StatusCode = 400 };
            }

            return new JsonResult(new { success = true });
        }
    }
}