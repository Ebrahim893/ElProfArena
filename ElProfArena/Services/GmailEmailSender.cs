using System.Net;
using System.Net.Mail;

namespace ElProfArena.Services
{
    public class GmailEmailSender : IAppEmailSender
    {
        private readonly IConfiguration _config;
        private readonly ILogger<GmailEmailSender> _logger;

        public GmailEmailSender(IConfiguration config, ILogger<GmailEmailSender> logger)
        {
            _config = config;
            _logger = logger;
        }

        public async Task SendPasswordResetAsync(string toEmail, string resetLink)
        {
            var senderEmail = _config["Email:Gmail:SenderEmail"];
            var senderName = _config["Email:Gmail:SenderName"] ?? "El Prof Arena";
            var appPassword = _config["Email:Gmail:AppPassword"];

            using var client = new SmtpClient("smtp.gmail.com", 587)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(senderEmail, appPassword)
            };

            var mail = new MailMessage
            {
                From = new MailAddress(senderEmail!, senderName),
                Subject = "استعادة كلمة السر - El Prof Arena",
                Body = $@"
                    <div style='font-family:Tahoma,Arial;direction:rtl;text-align:right;background:#120a0a;color:#f4ead9;padding:24px;border-radius:16px'>
                        <h2 style='color:#ffac00'>استعادة كلمة السر</h2>
                        <p>عملت طلب استعادة كلمة السر لحسابك في El Prof Arena.</p>
                        <p>دوس على الرابط ده عشان تحط كلمة سر جديدة:</p>
                        <p><a href='{resetLink}' style='color:#ffac00;font-weight:bold'>إعادة تعيين كلمة السر</a></p>
                        <p style='color:#b79c9c;font-size:13px'>لو مطلبتش الحاجة دي، تجاهل الإيميل ده.</p>
                    </div>",
                IsBodyHtml = true
            };
            mail.To.Add(toEmail);

            try
            {
                await client.SendMailAsync(mail);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send password reset email to {Email}", toEmail);
                throw;
            }
        }
    }
}