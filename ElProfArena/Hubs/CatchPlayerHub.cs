using System.Collections.Concurrent;
using ElProfArena.Data;
using ElProfArena.Models;
using ElProfArena.Models.CatchThePlayer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ElProfArena.Hubs
{
    [Authorize]
    public class CatchPlayerHub : Hub
    {
        private const int RoundsPerMatch = 5;
        private const int MaxStrikes = 3;
        private const int RoundSeconds = 60;
        private const int ReadyTimeoutSeconds = 10;

        private static readonly ConcurrentDictionary<int, SemaphoreSlim> RoundLocks = new();
        private static readonly ConcurrentDictionary<int, HashSet<string>> ReadyUsers = new();
        private static readonly ConcurrentDictionary<string, (Guid MatchId, string UserId)> ConnectionInfo = new();
        private static readonly ConcurrentDictionary<(Guid, string), int> ActiveConnections = new();

        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IHubContext<CatchPlayerHub> _hubContext;
        private readonly IServiceScopeFactory _scopeFactory;

        public CatchPlayerHub(ApplicationDbContext db, UserManager<ApplicationUser> userManager,
            IHubContext<CatchPlayerHub> hubContext, IServiceScopeFactory scopeFactory)
        {
            _db = db;
            _userManager = userManager;
            _hubContext = hubContext;
            _scopeFactory = scopeFactory;
        }

        private string UserId => _userManager.GetUserId(Context.User)!;
        private static string GroupName(Guid matchId) => $"catchmatch-{matchId}";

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

            var round = await GetOrCreateRoundAsync(_db, matchId, 1);
            var payload = await BuildRoundPayload(_db, round);
            await Clients.Caller.SendAsync("RoundState", payload);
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
            await Task.Delay(6000);
            if (ActiveConnections.TryGetValue((matchId, userId), out var c) && c > 0) return;

            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var match = await db.Matches.FindAsync(matchId);
            if (match == null || match.AbandonedByUserId != null) return;

            match.AbandonedByUserId = userId;
            await db.SaveChangesAsync();

            await _hubContext.Clients.Group(GroupName(matchId)).SendAsync("OpponentLeft", userId);
        }

        public async Task SubmitGuess(Guid matchId, int guessedCatchPlayerId)
        {
            var match = await _db.Matches.FindAsync(matchId);
            if (match == null || (match.Player1Id != UserId && match.Player2Id != UserId)) return;

            var round = await _db.CatchMatchRounds
                .Where(r => r.MatchId == matchId)
                .OrderByDescending(r => r.RoundNumber)
                .FirstOrDefaultAsync();

            if (round == null || round.EndedAtUtc != null) return;

            bool isCorrect = guessedCatchPlayerId == round.CatchPlayerId;

            _db.CatchMatchGuesses.Add(new CatchMatchGuess
            {
                CatchMatchRoundId = round.Id,
                UserId = UserId,
                GuessedCatchPlayerId = guessedCatchPlayerId,
                IsCorrect = isCorrect
            });
            await _db.SaveChangesAsync();

            if (!isCorrect)
            {
                int strikesUsed = await _db.CatchMatchGuesses
                    .CountAsync(g => g.CatchMatchRoundId == round.Id && g.UserId == UserId && !g.IsCorrect);

                await Clients.Group(GroupName(matchId)).SendAsync("StrikeUpdate", UserId, Math.Min(strikesUsed, MaxStrikes));

                bool bothExhausted = await BothPlayersExhaustedStrikesAsync(_db, match, round.Id);
                if (bothExhausted)
                {
                    await TryEndRoundAsync(matchId, round.Id, null, CatchRoundEndReason.AllStrikesUsed);
                }
                return;
            }

            await TryEndRoundAsync(matchId, round.Id, UserId, CatchRoundEndReason.Won);
        }

        public async Task ReportTimeUp(Guid matchId)
        {
            var round = await _db.CatchMatchRounds
                .Where(r => r.MatchId == matchId)
                .OrderByDescending(r => r.RoundNumber)
                .FirstOrDefaultAsync();

            if (round == null || round.EndedAtUtc != null) return;

            if ((DateTime.UtcNow - round.StartedAtUtc).TotalSeconds >= RoundSeconds - 1)
            {
                await TryEndRoundAsync(matchId, round.Id, null, CatchRoundEndReason.TimeUp);
            }
        }
        public async Task LeaveMatch(Guid matchId)
        {
            var match = await _db.Matches.FindAsync(matchId);
            if (match == null || (match.Player1Id != UserId && match.Player2Id != UserId)) return;
            if (match.AbandonedByUserId != null) return;

            match.AbandonedByUserId = UserId;
            await _db.SaveChangesAsync();

            await Clients.Group(GroupName(matchId)).SendAsync("OpponentLeft", UserId);
        }

        public async Task ReadyForNextRound(Guid matchId)
        {
            var match = await _db.Matches.FindAsync(matchId);
            if (match == null) return;

            var round = await _db.CatchMatchRounds
                .Where(r => r.MatchId == matchId)
                .OrderByDescending(r => r.RoundNumber)
                .FirstOrDefaultAsync();

            if (round == null || round.EndedAtUtc == null) return;

            var set = ReadyUsers.GetOrAdd(round.Id, _ => new HashSet<string>());
            bool bothReady;
            lock (set)
            {
                set.Add(UserId);
                bothReady = set.Contains(match.Player1Id) && set.Contains(match.Player2Id);
            }

            await Clients.Group(GroupName(matchId)).SendAsync("ReadyUpdate", UserId);

            if (bothReady)
            {
                await AdvanceFromRoundAsync(_db, _hubContext, matchId, round.RoundNumber);
            }
        }

        /* ---------------- helpers ---------------- */

        private static async Task<bool> BothPlayersExhaustedStrikesAsync(ApplicationDbContext db, Match match, int roundId)
        {
            int p1 = await db.CatchMatchGuesses.CountAsync(g => g.CatchMatchRoundId == roundId && g.UserId == match.Player1Id && !g.IsCorrect);
            int p2 = await db.CatchMatchGuesses.CountAsync(g => g.CatchMatchRoundId == roundId && g.UserId == match.Player2Id && !g.IsCorrect);
            return p1 >= MaxStrikes && p2 >= MaxStrikes;
        }

        private async Task TryEndRoundAsync(Guid matchId, int roundId, string? winnerUserId, CatchRoundEndReason reason)
        {
            var sem = RoundLocks.GetOrAdd(roundId, _ => new SemaphoreSlim(1, 1));
            await sem.WaitAsync();
            try
            {
                var round = await _db.CatchMatchRounds.Include(r => r.CatchPlayer).FirstOrDefaultAsync(r => r.Id == roundId);
                if (round == null || round.EndedAtUtc != null) return;

                round.EndedAtUtc = DateTime.UtcNow;
                round.WinnerUserId = winnerUserId;
                round.EndReason = reason;

                var match = await _db.Matches.FindAsync(matchId);
                if (match != null) match.LastActivityUtc = DateTime.UtcNow;

                await _db.SaveChangesAsync();

                await BroadcastRoundEnded(matchId, round);

                _ = Task.Run(() => AutoAdvanceAfterDelayAsync(matchId, round.RoundNumber));
            }
            finally
            {
                sem.Release();
                RoundLocks.TryRemove(roundId, out _);
            }
        }

        private async Task AutoAdvanceAfterDelayAsync(Guid matchId, int roundNumber)
        {
            await Task.Delay(ReadyTimeoutSeconds * 1000);
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await AdvanceFromRoundAsync(db, _hubContext, matchId, roundNumber);
        }

        private async Task AdvanceFromRoundAsync(ApplicationDbContext db, IHubContext<CatchPlayerHub> hubContext, Guid matchId, int fromRoundNumber)
        {
            var match = await db.Matches.FindAsync(matchId);
            if (match == null) return;
            if (match.Status == MatchStatus.Finished) return;

            var lastRound = await db.CatchMatchRounds
                .Where(r => r.MatchId == matchId)
                .OrderByDescending(r => r.RoundNumber)
                .FirstOrDefaultAsync();

            if (lastRound == null || lastRound.RoundNumber != fromRoundNumber || lastRound.EndedAtUtc == null) return;

            ReadyUsers.TryRemove(lastRound.Id, out _);

            if (lastRound.RoundNumber >= RoundsPerMatch)
            {
                await SendMatchResultAsync(db, hubContext, matchId, match);
                return;
            }

            var nextRound = await GetOrCreateRoundAsync(db, matchId, lastRound.RoundNumber + 1);
            var payload = await BuildRoundPayload(db, nextRound);
            await hubContext.Clients.Group(GroupName(matchId)).SendAsync("RoundState", payload);
        }

        private static async Task<CatchMatchRound> GetOrCreateRoundAsync(ApplicationDbContext db, Guid matchId, int roundNumber)
        {
            var existing = await db.CatchMatchRounds.FirstOrDefaultAsync(r => r.MatchId == matchId && r.RoundNumber == roundNumber);
            if (existing != null) return existing;

            var usedPlayerIds = await db.CatchMatchRounds
                .Where(r => r.MatchId == matchId)
                .Select(r => r.CatchPlayerId)
                .ToListAsync();

            var candidateIds = await db.CatchPlayerTransfers
                .Select(t => t.CatchPlayerId)
                .Distinct()
                .Where(id => !usedPlayerIds.Contains(id))
                .ToListAsync();

            if (candidateIds.Count == 0)
            {
                candidateIds = await db.CatchPlayerTransfers.Select(t => t.CatchPlayerId).Distinct().ToListAsync();
            }

            var chosenId = candidateIds[Random.Shared.Next(candidateIds.Count)];

            var round = new CatchMatchRound
            {
                MatchId = matchId,
                RoundNumber = roundNumber,
                CatchPlayerId = chosenId,
                StartedAtUtc = DateTime.UtcNow
            };

            db.CatchMatchRounds.Add(round);

            try
            {
                await db.SaveChangesAsync();
                return round;
            }
            catch (DbUpdateException)
            {
                db.Entry(round).State = EntityState.Detached;
                return await db.CatchMatchRounds.FirstAsync(r => r.MatchId == matchId && r.RoundNumber == roundNumber);
            }
        }

        private static async Task<object> BuildRoundPayload(ApplicationDbContext db, CatchMatchRound round)
        {
            var transfers = await db.CatchPlayerTransfers
                .Where(t => t.CatchPlayerId == round.CatchPlayerId)
                .OrderBy(t => t.Order)
                .Select(t => new
                {
                    order = t.Order,
                    season = t.Season,
                    clubFromName = t.ClubFromName,
                    clubFromLogo = t.ClubFromLogo,
                    clubToName = t.ClubToName,
                    clubToLogo = t.ClubToLogo,
                    fee = t.Fee
                })
                .ToListAsync();

            var strikes = await db.CatchMatchGuesses
                .Where(g => g.CatchMatchRoundId == round.Id && !g.IsCorrect)
                .GroupBy(g => g.UserId)
                .Select(g => new { UserId = g.Key, Count = g.Count() })
                .ToListAsync();

            var match = await db.Matches.FindAsync(round.MatchId);

            var scores = await db.CatchMatchRounds
                .Where(r => r.MatchId == round.MatchId && r.EndedAtUtc != null && r.WinnerUserId != null)
                .GroupBy(r => r.WinnerUserId)
                .Select(g => new { UserId = g.Key!, Count = g.Count() })
                .ToListAsync();

            var scoresDict = scores.ToDictionary(s => s.UserId, s => s.Count);
            if (match?.AbandonedByUserId != null)
            {
                scoresDict[match.AbandonedByUserId] = 0;
            }

            return new
            {
                roundNumber = round.RoundNumber,
                totalRounds = RoundsPerMatch,
                startedAtUtc = DateTime.SpecifyKind(round.StartedAtUtc, DateTimeKind.Utc),
                roundSeconds = RoundSeconds,
                maxStrikes = MaxStrikes,
                transfers,
                strikes = strikes.ToDictionary(s => s.UserId, s => Math.Min(s.Count, MaxStrikes)),
                scores = scoresDict,
                abandonedByUserId = match?.AbandonedByUserId
            };
        }

        private async Task BroadcastRoundEnded(Guid matchId, CatchMatchRound round)
        {
            var player = round.CatchPlayer ?? await _db.CatchPlayers.FindAsync(round.CatchPlayerId);

            await Clients.Group(GroupName(matchId)).SendAsync("RoundEnded", new
            {
                roundNumber = round.RoundNumber,
                reason = round.EndReason.ToString(),
                winnerUserId = round.WinnerUserId,
                answer = new { name = player!.Name, img = player.ImageUrl },
                isFinalRound = round.RoundNumber >= RoundsPerMatch,
                readyTimeoutSeconds = ReadyTimeoutSeconds
            });
        }

        private static async Task SendMatchResultAsync(ApplicationDbContext db, IHubContext<CatchPlayerHub> hubContext, Guid matchId, Match match)
        {
            var rounds = await db.CatchMatchRounds
                .Where(r => r.MatchId == matchId && r.EndedAtUtc != null)
                .Include(r => r.CatchPlayer)
                .OrderBy(r => r.RoundNumber)
                .ToListAsync();

            int p1Wins = rounds.Count(r => r.WinnerUserId == match.Player1Id);
            int p2Wins = rounds.Count(r => r.WinnerUserId == match.Player2Id);

            if (match.AbandonedByUserId == match.Player1Id) p1Wins = 0;
            if (match.AbandonedByUserId == match.Player2Id) p2Wins = 0;

            string? winnerUserId = p1Wins > p2Wins ? match.Player1Id : (p2Wins > p1Wins ? match.Player2Id : null);

            match.Status = MatchStatus.Finished;
            match.WinnerUserId = winnerUserId;
            match.FinishedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync();

            const int WinnerCoinsReward = 50;
            if (winnerUserId != null)
            {
                var winnerUser = await db.Users.FindAsync(winnerUserId);
                if (winnerUser != null)
                {
                    winnerUser.Coins += WinnerCoinsReward;

                    db.CoinTransactions.Add(new CoinTransaction
                    {
                        UserId = winnerUserId,
                        Amount = WinnerCoinsReward,
                        CreatedAtUtc = DateTime.UtcNow,
                        Reason = "CatchPlayerWin"
                    });

                    await db.SaveChangesAsync();
                }
            }

            var roundsPayload = rounds.Select(r => new
            {
                roundNumber = r.RoundNumber,
                playerName = r.CatchPlayer?.Name ?? "",
                playerImg = r.CatchPlayer?.ImageUrl ?? "",
                winnerUserId = r.WinnerUserId,
                reason = r.EndReason.ToString()
            }).ToList();

            await hubContext.Clients.Group(GroupName(matchId)).SendAsync("MatchResult", new
            {
                player1Id = match.Player1Id,
                player2Id = match.Player2Id,
                player1Wins = p1Wins,
                player2Wins = p2Wins,
                winnerUserId,
                coinsAwarded = winnerUserId != null ? WinnerCoinsReward : 0,
                rounds = roundsPayload
            });
        }
    }
}