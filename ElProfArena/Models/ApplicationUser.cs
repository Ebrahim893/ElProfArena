using Microsoft.AspNetCore.Identity;

namespace ElProfArena.Models
{
    // بيضيف خصائص إضافية لحساب اللاعب فوق IdentityUser الأساسي.
    // لما نبدأ نبني الألعاب والمنافسات هنضيف هنا بيانات زي Level / Points / Rank.
    public class ApplicationUser : IdentityUser
    {
        public string DisplayName { get; set; } = string.Empty;

        public int Coins { get; set; } = 0;

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public bool IsBanned { get; set; } = false;
    }
}