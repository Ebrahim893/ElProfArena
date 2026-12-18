namespace ElProfArena.Services
{
    public static class LevelCalculator
    {
        // Level 1 = 0 coins, Level 2 = 200, Level 3 = 600, Level 4 = 1200 ...
        // threshold(L) = 100 * (L-1) * L
        public static int ComputeLevel(int totalCoins)
        {
            if (totalCoins < 200) return 1;
            double n = (-1 + Math.Sqrt(1 + (4.0 * totalCoins / 100.0))) / 2.0;
            return (int)Math.Floor(n) + 1;
        }
    }
}