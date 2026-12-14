using CsvHelper;
using CsvHelper.Configuration.Attributes;
using ElProfArena.Data;
using ElProfArena.Models.CatchThePlayer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace ElProfArena.Pages.Admin
{
    [Authorize]
    public class CatchPlayerImportModel : PageModel
    {
        private readonly ApplicationDbContext _db;

        public CatchPlayerImportModel(ApplicationDbContext db)
        {
            _db = db;
        }

        public string? ResultMessage { get; set; }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync(IFormFile playersFile, IFormFile transfersFile)
        {
            if (playersFile == null || transfersFile == null)
            {
                ResultMessage = "لازم ترفع الملفين الاثنين.";
                return Page();
            }

            var csvIdToDbId = new Dictionary<int, int>();
            int playersAdded = 0, playersUpdated = 0;

            using (var reader = new StreamReader(playersFile.OpenReadStream()))
            using (var csv = new CsvReader(reader, CultureInfo.InvariantCulture))
            {
                var rows = csv.GetRecords<PlayerCsvRow>().ToList();

                foreach (var row in rows)
                {
                    var existing = await _db.CatchPlayers
                        .FirstOrDefaultAsync(p => p.TmPlayerId == row.TmPlayerId);

                    if (existing == null)
                    {
                        var newPlayer = new CatchPlayer
                        {
                            TmPlayerId = row.TmPlayerId,
                            Name = row.PlayerName,
                            ImageUrl = row.PlayerImg
                        };
                        _db.CatchPlayers.Add(newPlayer);
                        await _db.SaveChangesAsync();
                        csvIdToDbId[row.Id] = newPlayer.Id;
                        playersAdded++;
                    }
                    else
                    {
                        existing.Name = row.PlayerName;
                        existing.ImageUrl = row.PlayerImg;
                        csvIdToDbId[row.Id] = existing.Id;
                        playersUpdated++;
                    }
                }
                await _db.SaveChangesAsync();
            }

            int transfersAdded = 0, transfersSkipped = 0;

            using (var reader = new StreamReader(transfersFile.OpenReadStream()))
            using (var csv = new CsvReader(reader, CultureInfo.InvariantCulture))
            {
                var rows = csv.GetRecords<TransferCsvRow>().ToList();

                foreach (var row in rows)
                {
                    if (!csvIdToDbId.TryGetValue(row.PlayerId, out var dbPlayerId))
                        continue;

                    bool exists = await _db.CatchPlayerTransfers.AnyAsync(t =>
                        t.CatchPlayerId == dbPlayerId && t.Order == row.TransferOrder);

                    if (exists)
                    {
                        transfersSkipped++;
                        continue;
                    }

                    _db.CatchPlayerTransfers.Add(new CatchPlayerTransfer
                    {
                        CatchPlayerId = dbPlayerId,
                        Order = row.TransferOrder,
                        Season = row.Season,
                        ClubFromName = row.ClubFrom,
                        ClubFromLogo = row.ClubFromLogo,
                        ClubToName = row.ClubTo,
                        ClubToLogo = row.ClubToLogo,
                        Fee = row.Fee
                    });
                    transfersAdded++;
                }

                await _db.SaveChangesAsync();
            }

            ResultMessage = $"تم ✅ — لاعبين جداد: {playersAdded}, لاعبين اتحدثوا: {playersUpdated}, انتقالات جديدة: {transfersAdded}, انتقالات متجاهلة (موجودة قبل كده): {transfersSkipped}";
            return Page();
        }
    }

    public class PlayerCsvRow
    {
        [Name("id")] public int Id { get; set; }
        [Name("tm_player_id")] public int TmPlayerId { get; set; }
        [Name("player_name")] public string PlayerName { get; set; } = "";
        [Name("player_img")] public string PlayerImg { get; set; } = "";
    }

    public class TransferCsvRow
    {
        [Name("player_id")] public int PlayerId { get; set; }
        [Name("transfer_order")] public int TransferOrder { get; set; }
        [Name("season")] public string Season { get; set; } = "";
        [Name("club_from")] public string ClubFrom { get; set; } = "";
        [Name("club_from_logo")] public string ClubFromLogo { get; set; } = "";
        [Name("club_to")] public string ClubTo { get; set; } = "";
        [Name("club_to_logo")] public string ClubToLogo { get; set; } = "";
        [Name("fee")] public string Fee { get; set; } = "";
    }
}