using ElProfArena.Data;
using Microsoft.EntityFrameworkCore;

namespace ElProfArena.Services
{
    public class BingoCriterion
    {
        public string Type { get; set; } = "";
        public string Key { get; set; } = "";
        public string DisplayName { get; set; } = "";
        public string LogoUrl { get; set; } = "";
        public HashSet<int> PlayerIds { get; set; } = new();
    }

    public class BingoGridCell
    {
        public int ColIndex { get; set; }
        public int RowIndex { get; set; }
        public List<int> ValidPlayerIds { get; set; } = new();
    }

    public class BingoGrid
    {
        public List<BingoCriterion> Columns { get; set; } = new();
        public List<BingoCriterion> Rows { get; set; } = new();
        public List<BingoGridCell> Cells { get; set; } = new();
    }

    public class BingoGridService
    {
        private readonly ApplicationDbContext _db;

        private static List<BingoCriterion>? _cachedCriteria;
        private static DateTime _cachedAtUtc;
        private static readonly object _lock = new();

        private const int MaxAttempts = 100;
        private const int MinPlayersPerTrophy = 4;

        public BingoGridService(ApplicationDbContext db)
        {
            _db = db;
        }

        private static readonly string[] KnownClubTokens =
        {
            "real madrid","barcelona","atletico madrid","atlético madrid","sevilla fc","valencia","athletic bilbao",
            "manchester united","manchester city","liverpool","chelsea","arsenal fc","tottenham","everton","newcastle","aston villa","west ham","leicester city","leeds united",
            "bayern","borussia dortmund"
        };

        private static bool IsKnownClub(string name)
        {
            var n = name.ToLowerInvariant();
            return KnownClubTokens.Any(t => n.Contains(t));
        }

        public async Task WarmupAsync() => await GetCriteriaAsync();

        private async Task<List<BingoCriterion>> GetCriteriaAsync()
        {
            lock (_lock)
            {
                if (_cachedCriteria != null && DateTime.UtcNow - _cachedAtUtc < TimeSpan.FromMinutes(30))
                    return _cachedCriteria;
            }

            var clubRows = await _db.BingoPlayersClub
                .Select(c => new { c.BingoPlayerId, c.ClubId, c.ClubName, c.ClubLogo })
                .ToListAsync();

            var trophyRows = await _db.BingoPlayersTrophies
                .Select(t => new { t.BingoPlayerId, t.TrophyName })
                .ToListAsync();

            var criteria = new List<BingoCriterion>();

            foreach (var g in clubRows.GroupBy(c => c.ClubId))
            {
                var first = g.First();
                if (!IsKnownClub(first.ClubName)) continue;

                var ids = g.Select(x => x.BingoPlayerId).ToHashSet();
                if (ids.Count < 5) continue; // فلتر أمان بسيط بس

                criteria.Add(new BingoCriterion
                {
                    Type = "Club",
                    Key = "club:" + g.Key,
                    DisplayName = first.ClubName,
                    LogoUrl = first.ClubLogo,
                    PlayerIds = ids
                });
            }

            foreach (var g in trophyRows.GroupBy(t => t.TrophyName))
            {
                var ids = g.Select(x => x.BingoPlayerId).ToHashSet();
                if (ids.Count < MinPlayersPerTrophy) continue;

                criteria.Add(new BingoCriterion
                {
                    Type = "Trophy",
                    Key = "trophy:" + g.Key,
                    DisplayName = g.Key,
                    LogoUrl = "",
                    PlayerIds = ids
                });
            }

            lock (_lock)
            {
                _cachedCriteria = criteria;
                _cachedAtUtc = DateTime.UtcNow;
            }

            return criteria;
        }

        public async Task<BingoGrid> GenerateGridAsync()
        {
            var pool = await GetCriteriaAsync();
            if (pool.Count < 8)
                throw new InvalidOperationException("مفيش معايير (أندية/بطولات) كفاية لتوليد جدول.");

            //var weightedSource = pool
            //    .Concat(pool.Where(c => c.Type == "Trophy"))
            //    .Concat(pool.Where(c => c.Type == "Trophy"))
            //    .ToList();

            var weightedSource = pool;

            var rnd = Random.Shared;

            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                var shuffled = weightedSource.OrderBy(_ => rnd.Next()).ToList();

                // الصف الأول (seed): نفضّل معيار عنده لاعبين كتير عشان يسهّل باقي البناء
                var seed = shuffled
                    .OrderByDescending(c => c.PlayerIds.Count)
                    .Take(Math.Max(10, pool.Count / 4))
                    .OrderBy(_ => rnd.Next())
                    .First();

                var rows = new List<BingoCriterion> { seed };
                var columns = new List<BingoCriterion>();

                // اختار 4 أعمدة، كل واحد لازم يتقاطع مع الصف الأول
                foreach (var cand in shuffled)
                {
                    if (columns.Count == 4) break;
                    if (cand.Key == seed.Key) continue;
                    if (seed.PlayerIds.Overlaps(cand.PlayerIds))
                        columns.Add(cand);
                }
                if (columns.Count < 4) continue;

                // اختار باقي 3 صفوف، كل واحد لازم يتقاطع مع الأعمدة الأربعة كلهم
                foreach (var cand in shuffled)
                {
                    if (rows.Count == 4) break;
                    if (rows.Any(r => r.Key == cand.Key) || columns.Any(c => c.Key == cand.Key)) continue;
                    if (columns.All(c => c.PlayerIds.Overlaps(cand.PlayerIds)))
                        rows.Add(cand);
                }
                if (rows.Count < 4) continue;

                // تأكيد نهائي + بناء الخلايا
                var cells = new List<BingoGridCell>();
                bool valid = true;
                for (int r = 0; r < 4 && valid; r++)
                {
                    for (int c = 0; c < 4; c++)
                    {
                        var common = rows[r].PlayerIds.Intersect(columns[c].PlayerIds).ToList();
                        if (common.Count == 0) { valid = false; break; }
                        cells.Add(new BingoGridCell { ColIndex = c, RowIndex = r, ValidPlayerIds = common });
                    }
                }

                if (valid)
                    return new BingoGrid { Columns = columns, Rows = rows, Cells = cells };
            }

            throw new InvalidOperationException("فشل توليد جدول صالح، جرب تاني.");
        }
    }
}