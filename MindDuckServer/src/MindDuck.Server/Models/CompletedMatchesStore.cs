namespace MindDuck.Server.Models
{
    public sealed class CompletedMatchesStore
    {
        private readonly HashSet<string> _finishedMatches = new HashSet<string>();
        private readonly object _lock = new object();

        public bool RegisterFinishedMatch(string matchId)
        {
            lock (_lock)
            {
                if (_finishedMatches.Contains(matchId))
                {
                    return false;
                }

                _finishedMatches.Add(matchId);
                return true;
            }
        }

        public bool IsMatchActive(string matchId)
        {
            lock (_lock)
            {
                return !_finishedMatches.Contains(matchId);
            }
        }
    }
}