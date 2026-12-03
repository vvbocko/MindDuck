using MindDuck.Client.Networking;
using MindDuck.Contracts;

namespace MindDuck.Client.Match
{
    // Remembers the latest match messages
    // So a scene that starts listening late, after it fully loads can catch up to tle latest updates form server
    // lives as long as the connection
    public sealed class MatchMessageCache
    {
        public MatchStarted LastMatchStarted { get; private set; }
        public StateUpdate LastStateUpdate { get; private set; }
        public DecisionRequired LastDecision { get; private set; }

        public MatchMessageCache(IGameConnection connection)
        {
            connection.MatchStarted += OnMatchStarted;
            connection.StateUpdated += OnStateUpdated;
            connection.DecisionRequired += OnDecisionRequired;
        }

        // means a new match started
        private void OnMatchStarted(MatchStarted started)
        {
            LastMatchStarted = started;
            LastStateUpdate = null;
            LastDecision = null;
        }

        private void OnStateUpdated(StateUpdate update)
        {
            if (LastStateUpdate == null || update.Sequence > LastStateUpdate.Sequence)
            {
                LastStateUpdate = update;
            }
        }

        private void OnDecisionRequired(DecisionRequired decision)
        {
            LastDecision = decision;
        }
    }
}