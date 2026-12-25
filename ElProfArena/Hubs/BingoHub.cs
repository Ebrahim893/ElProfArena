using System.Collections.Concurrent;
using ElProfArena.Data;
using ElProfArena.Models;
using ElProfArena.Models.BingoGame;
using ElProfArena.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ElProfArena.Hubs
{
    [Authorize]
    public class BingoHub : Hub
    {
        private const int MatchSeconds = 45;
        private const int WinnerCoinsReward = 30;
        private const int AbandonTimeoutSeconds = 6;

        private static readonly ConcurrentDictionary<string, (Guid MatchId, string UserId)> ConnectionInfo = new();
        private static readonly ConcurrentDictionary<(Guid, string), int> ActiveConnections = new();
        private static readonly ConcurrentDictionary<Guid, DateTime> MatchStartedAt = new();
        private static readonly ConcurrentDictionary<Guid, HashSet<string>> FinishedUsers = new();
        private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> MatchLocks = new();

        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly BingoGridService _gridService;
        private readonly IHubContext<BingoHub> _hubContext;
        private readonly IServiceScopeFactory _scopeFactory;

        public BingoHub(ApplicationDbContext db, UserManager<ApplicationUser> userManager,
            BingoGridService gridService, IHubContext<BingoHub> hubContext, IServiceScopeFactory scopeFactory)
        {
            _db = db;
            _userManager = userManager;
            _gridService = gridService;
            _hubContext = hubContext;
            _scopeFactory = scopeFactory;
        }

        private string UserId => _userManager.GetUserId(Context.User)!;
        private static string GroupName(Guid matchId) => $"bingomatch-{matchId}";

        public async Task JoinMatch(Guid matchId)
        {
            var match = await _db.Matches.FindAsync(matchId);
            if (match == null || (match.Player1Id != UserId && match.Player2Id != UserId))
            {
                await Clients.Caller.SendAsync("ErrorMsg", "الماتش ده مش بتاعك.");
                return;
            }

            match.LastActivityUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(matchId));
            ConnectionInfo[Context.ConnectionId] = (matchId, UserId);
            ActiveConnections.AddOrUpdate((matchId, UserId), 1, (_, c) => c + 1);

            await EnsureGridExistsAsync(matchId);
            MatchStartedAt.GetOrAdd(matchId, _ => DateTime.UtcNow);

            var payload = await BuildGridPayload(matchId);
            await Clients.Caller.SendAsync("GridState", payload);
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            if (ConnectionInfo.TryRemove(Context.ConnectionId, out var info))
            {
                var key = (info.MatchId, info.UserId);
                var remaining = ActiveConnections.AddOrUpdate(key, 0, (_, c) => Math.Max(0, c - 1));
                if (remaining <= 0)
                {
                    _ = Task.Run(() => HandlePossibleAbandonmentAsync(info.MatchId, info.UserId));
                }
            }
            await base.OnDisconnectedAsync(exception);
        }

        private async Task HandlePossibleAbandonmentAsync(Guid matchId, string userId)
        {
            await Task.Delay(AbandonTimeoutSeconds * 1000);
            if (ActiveConnections.TryGetValue((matchId, userId), out var c) && c > 0) return;

            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await FinishDueToAbandonmentAsync(db, matchId, userId);
        }

        public async Task LeaveMatch(Guid matchId)
        {
            await FinishDueToAbandonmentAsync(_db, matchId, UserId);
        }

        public async Task SubmitAnswer(Guid matchId, int colIndex, int rowIndex, int guessedBingoPlayerId)
        {
            var match = await _db.Matches.FindAsync(matchId);
            if (match == null || (match.Player1Id != UserId && match.Player2Id != UserId)) return;
            if (match.Status == MatchStatus.Finished) return;
            if (FinishedUsers.TryGetValue(matchId, out var finished) && finished.Contains(UserId)) return;

            var cell = await _db.BingoMatchCells
                .FirstOrDefaultAsync(c => c.MatchId == matchId && c.ColIndex == colIndex && c.RowIndex == rowIndex);
            if (cell == null) return;

            var validIds = cell.ValidPlayerIdsCsv
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(int.Parse)
                .ToHashSet();

            bool isCorrect = validIds.Contains(guessedBingoPlayerId);

            if (isCorrect)
            {
                bool alreadyUsed = await _db.BingoMatchAnswers.AnyAsync(a =>
                    a.MatchId == matchId && a.UserId == UserId &&
                    a.GuessedBingoPlayerId == guessedBingoPlayerId && a.IsCorrect);
                if (alreadyUsed) isCorrect = false;
            }

            var existing = await _db.BingoMatchAnswers.FirstOrDefaultAsync(a =>
                a.MatchId == matchId && a.UserId == UserId && a.ColIndex == colIndex && a.RowIndex == rowIndex);

            if (existing != null)
            {
                if (existing.IsCorrect) return;
                existing.GuessedBingoPlayerId = guessedBingoPlayerId;
                existing.IsCorrect = isCorrect;
                existing.CreatedAtUtc = DateTime.UtcNow;
            }
            else
            {
                _db.BingoMatchAnswers.Add(new BingoMatchAnswer
                {
                    MatchId = matchId,
                    UserId = UserId,
                    ColIndex = colIndex,
                    RowIndex = rowIndex,
                    GuessedBingoPlayerId = guessedBingoPlayerId,
                    IsCorrect = isCorrect
                });
            }

            match.LastActivityUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            string? playerName = null;
            if (isCorrect)
            {
                var p = await _db.BingoPlayers.FindAsync(guessedBingoPlayerId);
                playerName = p?.Name;
            }

            int score = await _db.BingoMatchAnswers.CountAsync(a => a.MatchId == matchId && a.UserId == UserId && a.IsCorrect);

            await Clients.Group(GroupName(matchId)).SendAsync("AnswerResult", new
            {
                userId = UserId,
                colIndex,
                rowIndex,
                isCorrect,
                playerName,
                score
            });
        }

        public async Task ReportTimeUp(Guid matchId)
        {
            var match = await _db.Matches.FindAsync(matchId);
            if (match == null || match.Status == MatchStatus.Finished) return;

            if (MatchStartedAt.TryGetValue(matchId, out var startedAt) &&
                (DateTime.UtcNow - startedAt).TotalSeconds < MatchSeconds - 1) return;

            var set = FinishedUsers.GetOrAdd(matchId, _ => new HashSet<string>());
            bool bothFinished;
            lock (set)
            {
                set.Add(UserId);
                bothFinished = set.Contains(match.Player1Id) && set.Contains(match.Player2Id);
            }

            if (bothFinished)
            {
                await TryFinishMatchAsync(matchId);
            }
        }

        public async Task<object> RevealOpponentGrid(Guid matchId)
        {
            var match = await _db.Matches.FindAsync(matchId);
            if (match == null || (match.Player1Id != UserId && match.Player2Id != UserId))
                return new { error = "forbidden" };
            if (match.Status != MatchStatus.Finished)
                return new { error = "not_finished" };

            var opponentId = match.Player1Id == UserId ? match.Player2Id : match.Player1Id;

            var answers = await _db.BingoMatchAnswers
                .Where(a => a.MatchId == matchId && a.UserId == opponentId && a.IsCorrect)
                .Include(a => a.GuessedBingoPlayer)
                .Select(a => new
                {
                    colIndex = a.ColIndex,
                    rowIndex = a.RowIndex,
                    playerName = a.GuessedBingoPlayer!.Name,
                    playerImg = a.GuessedBingoPlayer.ImageUrl
                })
                .ToListAsync();

            return new { opponentId, answers };
        }

        /* ---------------- helpers ---------------- */

        private async Task EnsureGridExistsAsync(Guid matchId)
        {
            bool exists = await _db.BingoMatchHeaders.AnyAsync(h => h.MatchId == matchId);
            if (exists) return;

            var sem = MatchLocks.GetOrAdd(matchId, _ => new SemaphoreSlim(1, 1));
            await sem.WaitAsync();
            try
            {
                exists = await _db.BingoMatchHeaders.AnyAsync(h => h.MatchId == matchId);
                if (exists) return;

                var grid = await _gridService.GenerateGridAsync();

                for (int i = 0; i < 4; i++)
                {
                    _db.BingoMatchHeaders.Add(new BingoMatchHeader
                    {
                        MatchId = matchId,
                        Side = BingoHeaderSide.Column,
                        Index = i,
                        CriterionType = grid.Columns[i].Type,
                        DisplayName = grid.Columns[i].DisplayName,
                        LogoUrl = grid.Columns[i].LogoUrl
                    });
                    _db.BingoMatchHeaders.Add(new BingoMatchHeader
                    {
                        MatchId = matchId,
                        Side = BingoHeaderSide.Row,
                        Index = i,
                        CriterionType = grid.Rows[i].Type,
                        DisplayName = grid.Rows[i].DisplayName,
                        LogoUrl = grid.Rows[i].LogoUrl
                    });
                }

                foreach (var cell in grid.Cells)
                {
                    _db.BingoMatchCells.Add(new BingoMatchCell
                    {
                        MatchId = matchId,
                        ColIndex = cell.ColIndex,
                        RowIndex = cell.RowIndex,
                        ValidPlayerIdsCsv = string.Join(",", cell.ValidPlayerIds)
                    });
                }

                await _db.SaveChangesAsync();
            }
            finally
            {
                sem.Release();
            }
        }

        private async Task<object> BuildGridPayload(Guid matchId)
        {
            var headers = await _db.BingoMatchHeaders
                .Where(h => h.MatchId == matchId)
                .OrderBy(h => h.Side).ThenBy(h => h.Index)
                .Select(h => new { h.Side, h.Index, h.CriterionType, h.DisplayName, h.LogoUrl })
                .ToListAsync();

            var startedAt = MatchStartedAt.TryGetValue(matchId, out var s) ? s : DateTime.UtcNow;

            return new
            {
                columns = headers.Where(h => h.Side == BingoHeaderSide.Column)
                    .Select(h => new { h.CriterionType, h.DisplayName, h.LogoUrl }),
                rows = headers.Where(h => h.Side == BingoHeaderSide.Row)
                    .Select(h => new { h.CriterionType, h.DisplayName, h.LogoUrl }),
                matchSeconds = MatchSeconds,
                startedAtUtc = DateTime.SpecifyKind(startedAt, DateTimeKind.Utc)
            };
        }

        private async Task TryFinishMatchAsync(Guid matchId)
        {
            var sem = MatchLocks.GetOrAdd(matchId, _ => new SemaphoreSlim(1, 1));
            await sem.WaitAsync();
            try
            {
                var match = await _db.Matches.FindAsync(matchId);
                if (match == null || match.Status == MatchStatus.Finished) return;

                int p1Score = await _db.BingoMatchAnswers.CountAsync(a => a.MatchId == matchId && a.UserId == match.Player1Id && a.IsCorrect);
                int p2Score = await _db.BingoMatchAnswers.CountAsync(a => a.MatchId == matchId && a.UserId == match.Player2Id && a.IsCorrect);

                string? winnerUserId = p1Score > p2Score ? match.Player1Id : (p2Score > p1Score ? match.Player2Id : null);

                await FinalizeMatchAsync(_db, matchId, match, winnerUserId, p1Score, p2Score);
            }
            finally
            {
                sem.Release();
            }
        }

        private async Task FinishDueToAbandonmentAsync(ApplicationDbContext db, Guid matchId, string abandonerUserId)
        {
            var sem = MatchLocks.GetOrAdd(matchId, _ => new SemaphoreSlim(1, 1));
            await sem.WaitAsync();
            try
            {
                var match = await db.Matches.FindAsync(matchId);
                if (match == null || match.Status == MatchStatus.Finished) return;
                if (match.Player1Id != abandonerUserId && match.Player2Id != abandonerUserId) return;

                match.AbandonedByUserId = abandonerUserId;

                string? winnerUserId = match.Player1Id == abandonerUserId ? match.Player2Id : match.Player1Id;

                int p1Score = await db.BingoMatchAnswers.CountAsync(a => a.MatchId == matchId && a.UserId == match.Player1Id && a.IsCorrect);
                int p2Score = await db.BingoMatchAnswers.CountAsync(a => a.MatchId == matchId && a.UserId == match.Player2Id && a.IsCorrect);

                await _hubContext.Clients.Group(GroupName(matchId)).SendAsync("OpponentLeft", abandonerUserId);
                await FinalizeMatchAsync(db, matchId, match, winnerUserId, p1Score, p2Score);
            }
            finally
            {
                sem.Release();
            }
        }

        private async Task FinalizeMatchAsync(ApplicationDbContext db, Guid matchId, Match match, string? winnerUserId, int p1Score, int p2Score)
        {
            match.Status = MatchStatus.Finished;
            match.WinnerUserId = winnerUserId;
            match.FinishedAtUtc = DateTime.UtcNow;
            match.LastActivityUtc = DateTime.UtcNow;

            if (winnerUserId != null)
            {
                var winner = await db.Users.FindAsync(winnerUserId);
                if (winner != null)
                {
                    winner.Coins += WinnerCoinsReward;
                    db.CoinTransactions.Add(new CoinTransaction
                    {
                        UserId = winnerUserId,
                        Amount = WinnerCoinsReward,
                        CreatedAtUtc = DateTime.UtcNow,
                        Reason = "BingoWin"
                    });
                }
            }

            await db.SaveChangesAsync();
            FinishedUsers.TryRemove(matchId, out _);

            await _hubContext.Clients.Group(GroupName(matchId)).SendAsync("MatchResult", new
            {
                player1Id = match.Player1Id,
                player2Id = match.Player2Id,
                player1Score = p1Score,
                player2Score = p2Score,
                winnerUserId,
                coinsAwarded = winnerUserId != null ? WinnerCoinsReward : 0,
                abandonedByUserId = match.AbandonedByUserId
            });
        }
    }
}