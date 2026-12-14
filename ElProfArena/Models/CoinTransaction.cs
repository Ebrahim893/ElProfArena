using System;

namespace ElProfArena.Models
{
    // سجل بكل مرة لاعب ياخد فيها كوينز (مكافأة فوز، إلخ)
    // ده اللي هيتحسب منه ترتيب الأسبوع/الشهر/الكل - مش رصيد اللاعب نفسه
    public class CoinTransaction
    {
        public int Id { get; set; }
        public string UserId { get; set; } = null!;
        public int Amount { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public string Reason { get; set; } = "";
    }
}