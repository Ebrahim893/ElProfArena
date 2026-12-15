namespace ElProfArena.Services
{
    public class WaitingPlayer
    {
        public string UserId { get; set; } = "";
        public string ConnectionId { get; set; } = "";
        public int GameId { get; set; }
    }

    public class MatchmakingQueueService
    {
        private readonly object _lock = new();
        private readonly List<WaitingPlayer> _waiting = new();

        // لو لقى خصم مستني لنفس اللعبة، بيرجعه ويشيل الاتنين من الطابور. لو مفيش، بيضيف اللاعب في الطابور ويرجع null.
        public WaitingPlayer? JoinAndTryPair(string userId, string connectionId, int gameId)
        {
            lock (_lock)
            {
                // شيل أي دخول قديم لنفس اليوزر (لو فاتح أكتر من تاب مثلاً)
                _waiting.RemoveAll(w => w.UserId == userId);

                var opponent = _waiting.FirstOrDefault(w => w.UserId != userId && w.GameId == gameId);
                if (opponent != null)
                {
                    _waiting.Remove(opponent);
                    return opponent;
                }

                _waiting.Add(new WaitingPlayer { UserId = userId, ConnectionId = connectionId, GameId = gameId });
                return null;
            }
        }

        public void Leave(string connectionId)
        {
            lock (_lock)
            {
                _waiting.RemoveAll(w => w.ConnectionId == connectionId);
            }
        }
    }
}