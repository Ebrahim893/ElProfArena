using ElProfArena.Models;
using ElProfArena.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace ElProfArena.Pages.Account
{
    public class ForgotPasswordModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IAppEmailSender _emailSender;

        public ForgotPasswordModel(UserManager<ApplicationUser> userManager, IAppEmailSender emailSender)
        {
            _userManager = userManager;
            _emailSender = emailSender;
        }

        public void OnGet()
        {
        }

        public class ForgotRequest
        {
            public string Email { get; set; } = "";
        }

        public async Task<IActionResult> OnPostAsync([FromBody] ForgotRequest req)
        {
            var email = (req.Email ?? "").Trim();

            if (string.IsNullOrEmpty(email) || !new EmailAddressAttribute().IsValid(email))
            {
                return new JsonResult(new
                {
                    success = false,
                    errors = new { email = "اكتب إيميل صحيح" }
                })
                { StatusCode = 400 };
            }

            var user = await _userManager.FindByEmailAsync(email);

            // لو المستخدم موجود فعلاً، نبعتله الرابط. لو مش موجود، منقولش له عشان محدش يعرف
            // أي إيميلات متسجلة عندنا، لكن برضو نرجع "success" عادي للفرونت.
            if (user != null)
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

                var resetLink = Url.Page(
                    "/Account/ResetPassword",
                    pageHandler: null,
                    values: new { userId = user.Id, code = encodedToken },
                    protocol: Request.Scheme);

                await _emailSender.SendPasswordResetAsync(email, resetLink!);
            }

            return new JsonResult(new { success = true });
        }
    }
}