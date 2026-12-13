namespace ElProfArena.Services
{
    public interface IAppEmailSender
    {
        Task SendPasswordResetAsync(string toEmail, string resetLink);
    }
}