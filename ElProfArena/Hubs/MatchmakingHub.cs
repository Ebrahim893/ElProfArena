using ElProfArena.Data;
using ElProfArena.Models;
using ElProfArena.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;

namespace ElProfArena.Hubs
{
    [Authorize]
    public class MatchmakingHub : Hub
    {
        private readonly MatchmakingQueueService _queue;
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public MatchmakingHub(MatchmakingQueueService queue, ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            _queue = queue;
            _db = db;
            _userManager = userManager;
        }

        public async Task JoinQueue(int gameId)
        {
            var userId = Context.UserIdentifier;
            if (string.IsNullOrEmpty(userId)) return;

            var opponent = _queue.JoinAndTryPair(userId, Context.ConnectionId, gameId);

            if (opponent == null)
            {
                await Clients.Caller.SendAsync("Waiting");
                return;
            }

            var match = new Match
            {
                Player1Id = opponent.UserId,
                Player2Id = userId,
                Status = MatchStatus.Active,
                GameDefinitionId = gameId
            };
            _db.Matches.Add(match);
            await _db.SaveChangesAsync();

            var me = await _userManager.FindByIdAsync(userId);
            var them = await _userManager.FindByIdAsync(opponent.UserId);

            var myName = me?.DisplayName ?? "لاعب";
            var theirName = them?.DisplayName ?? "لاعب";

            await Clients.Client(opponent.ConnectionId).SendAsync("MatchFound", match.Id, myName);
            await Clients.Caller.SendAsync("MatchFound", match.Id, theirName);
        }

        public Task LeaveQueue()
        {
            _queue.Leave(Context.ConnectionId);
            return Task.CompletedTask;
        }

        public override Task OnDisconnectedAsync(Exception? exception)
        {
            _queue.Leave(Context.ConnectionId);
            return base.OnDisconnectedAsync(exception);
        }
    }
}