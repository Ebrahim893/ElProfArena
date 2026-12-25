using CsvHelper;
using CsvHelper.Configuration.Attributes;
using ElProfArena.Data;
using ElProfArena.Models.BingoGame;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace ElProfArena.Areas.Admin.Pages.Import
{
    public class BingoPlayerModel : PageModel
    {
        private readonly ApplicationDbContext _db;

        public BingoPlayerModel(ApplicationDbContext db)
        {
            _db = db;
        }

        public string? ResultMessage { get; set; }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync(IFormFile playersFile, IFormFile transfersFile, IFormFile trophiesFile)
        {
            if (playersFile == null || transfersFile == null || trophiesFile == null)
            {
                ResultMessage = "لازم ترفع التلات ملفات.";
                return Page();
            }

            // csvInternalId (عمود id في player-full) -> BingoPlayer.Id في الداتابيز
            var csvIdToDbId = new Dictionary<int, int>();
            // tm_player_id -> BingoPlayer.Id في الداتابيز
            var tmIdToDbId = new Dictionary<int, int>();

            int playersAdded = 0, playersUpdated = 0;

            using (var reader = new StreamReader(playersFile.OpenReadStream()))
            using (var csv = new CsvReader(reader, CultureInfo.InvariantCulture))
            {
                var rows = csv.GetRecords<BingoPlayerCsvRow>().ToList();

                foreach (var row in rows)
                {
                    var existing = await _db.BingoPlayers
                        .FirstOrDefaultAsync(p => p.TmPlayerId == row.TmPlayerId);

                    if (existing == null)
                    {
                        var newPlayer = new BingoPlayer
                        {
                            TmPlayerId = row.TmPlayerId,
                            Name = row.PlayerName,
                            ImageUrl = row.PlayerImg
                        };
                        _db.BingoPlayers.Add(newPlayer);
                        await _db.SaveChangesAsync();
                        csvIdToDbId[row.Id] = newPlayer.Id;
                        tmIdToDbId[row.TmPlayerId] = newPlayer.Id;
                        playersAdded++;
                    }
                    else
                    {
                        existing.Name = row.PlayerName;
                        existing.ImageUrl = row.PlayerImg;
                        csvIdToDbId[row.Id] = existing.Id;
                        tmIdToDbId[row.TmPlayerId] = existing.Id;
                        playersUpdated++;
                    }
                }
                await _db.SaveChangesAsync();
            }

            // أسماء مش حقيقية كنادي، بنتجاهلها
            var ignoredClubNames = new HashSet<string> { "Retired", "Without Club", "Unknown" };

            int clubsAdded = 0, clubsSkipped = 0;

            using (var reader = new StreamReader(transfersFile.OpenReadStream()))
            using (var csv = new CsvReader(reader, CultureInfo.InvariantCulture))
            {
                var rows = csv.GetRecords<BingoTransferCsvRow>().ToList();

                // منع تكرار نفس (لاعب+نادي) حتى لو جه من club_from وclub_to في صفوف مختلفة
                var seen = new HashSet<(int playerDbId, int clubId)>();

                foreach (var row in rows)
                {
                    if (!csvIdToDbId.TryGetValue(row.PlayerId, out var dbPlayerId))
                        continue;

                    void AddClub(int clubId, string clubName, string clubLogo)
                    {
                        if (clubId == 0 || ignoredClubNames.Contains(clubName)) return;
                        if (!seen.Add((dbPlayerId, clubId))) { clubsSkipped++; return; }

                        _db.BingoPlayersClub.Add(new BingoPlayerClub
                        {
                            BingoPlayerId = dbPlayerId,
                            ClubId = clubId,
                            ClubName = clubName,
                            ClubLogo = clubLogo
                        });
                        clubsAdded++;
                    }

                    AddClub(row.ClubFromId, row.ClubFrom, row.ClubFromLogo);
                    AddClub(row.ClubToId, row.ClubTo, row.ClubToLogo);
                }

                await _db.SaveChangesAsync();
            }

            int trophiesAdded = 0, trophiesSkipped = 0;

            using (var reader = new StreamReader(trophiesFile.OpenReadStream()))
            using (var csv = new CsvReader(reader, CultureInfo.InvariantCulture))
            {
                var rows = csv.GetRecords<BingoTrophyCsvRow>().ToList();

                foreach (var row in rows)
                {
                    if (!tmIdToDbId.TryGetValue(row.PlayerId, out var dbPlayerId))
                        continue;

                    bool exists = await _db.BingoPlayersTrophies.AnyAsync(t =>
                        t.BingoPlayerId == dbPlayerId && t.TrophyName == row.TrophyName);

                    if (exists)
                    {
                        trophiesSkipped++;
                        continue;
                    }

                    _db.BingoPlayersTrophies.Add(new BingoPlayerTrophy
                    {
                        BingoPlayerId = dbPlayerId,
                        TrophyName = row.TrophyName,
                        TitlesCount = row.TitlesCount
                    });
                    trophiesAdded++;
                }

                await _db.SaveChangesAsync();
            }

            ResultMessage = $"تم ✅ — لاعبين جداد: {playersAdded}, لاعبين اتحدثوا: {playersUpdated}, أندية جديدة: {clubsAdded} (متجاهلة: {clubsSkipped}), بطولات جديدة: {trophiesAdded} (متجاهلة: {trophiesSkipped})";
            return Page();
        }
    }

    public class BingoPlayerCsvRow
    {
        [Name("id")] public int Id { get; set; }
        [Name("tm_player_id")] public int TmPlayerId { get; set; }
        [Name("player_name")] public string PlayerName { get; set; } = "";
        [Name("player_img")] public string PlayerImg { get; set; } = "";
    }

    public class BingoTransferCsvRow
    {
        [Name("player_id")] public int PlayerId { get; set; }
        [Name("club_from")] public string ClubFrom { get; set; } = "";
        [Name("club_from_id")] public int ClubFromId { get; set; }
        [Name("club_from_logo")] public string ClubFromLogo { get; set; } = "";
        [Name("club_to")] public string ClubTo { get; set; } = "";
        [Name("club_to_id")] public int ClubToId { get; set; }
        [Name("club_to_logo")] public string ClubToLogo { get; set; } = "";
    }

    public class BingoTrophyCsvRow
    {
        [Name("player_id")] public int PlayerId { get; set; }
        [Name("trophy_name")] public string TrophyName { get; set; } = "";
        [Name("titles_count")] public int TitlesCount { get; set; }
    }
}