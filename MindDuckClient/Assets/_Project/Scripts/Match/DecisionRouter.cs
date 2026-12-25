using System;
using System.Collections.Generic;
using MindDuck.Client.Networking;
using MindDuck.Contracts;

namespace MindDuck.Client.Match
{
    public enum DecisionMode
    {
        None,
        UseMindDuck,
        Block,
        ChooseTarget,
        Other
    }

    public sealed class DecisionRouter
    {
        // mindduck options have no target so they are told apart by the ids tha the server sends
        public const string AcceptOptionId = "accept";
        public const string DeclineOptionId = "decline";

        private readonly IGameConnection _connection;
        private readonly HashSet<int> _targetIds = new HashSet<int>();

        public DecisionRequired Current { get; private set; }
        public DecisionMode Mode { get; private set; } = DecisionMode.None;

        // cards that the player can click to make decision
        public ICollection<int> TargetIds => _targetIds;

        public event Action<DecisionMode> ModeChanged;

        public DecisionRouter(IGameConnection connection)
        {
            _connection = connection;
        }

        public void Begin(DecisionRequired decision)
        {
            Current = decision;
            Mode = ToMode(decision.Kind);

            _targetIds.Clear();
            foreach (DecisionOptionDto option in decision.Options)
            {
                if (option.TargetInstanceId.HasValue)
                {
                    _targetIds.Add(option.TargetInstanceId.Value);
                }
            }

            ModeChanged?.Invoke(Mode);
        }

        public void Clear()
        {
            if (Current == null) return;

            Current = null;
            Mode = DecisionMode.None;
            _targetIds.Clear();
            ModeChanged?.Invoke(Mode);
        }

        public bool UseMindDuck() => Submit(DecisionMode.UseMindDuck, o => o.OptionId == AcceptOptionId);

        public bool SkipMindDuck() => Submit(DecisionMode.UseMindDuck, o => o.OptionId == DeclineOptionId);

        public bool BlockWith(int creatureInstanceId) => Submit(DecisionMode.Block, o => o.TargetInstanceId == creatureInstanceId);

        public bool TakeHit() => Submit(DecisionMode.Block, o => o.TargetInstanceId == null);

        public bool ChooseTarget(int creatureInstanceId) => Submit(DecisionMode.ChooseTarget, o => o.TargetInstanceId == creatureInstanceId);

        public bool SubmitOption(int decisionId, string optionId)
        {
            if (Current == null || Current.DecisionId != decisionId) return false;
            return Submit(Mode, o => o.OptionId == optionId);
        }

        private bool Submit(DecisionMode expectedMode, Predicate<DecisionOptionDto> matches)
        {
            if (Current == null || Mode != expectedMode)
            {
                return false;
            }

            DecisionOptionDto option = Current.Options.Find(matches);
            if (option == null)
            {
                return false;
            }

            int decisionId = Current.DecisionId;
            Clear();
            _connection.SubmitDecision(decisionId, option.OptionId);
            return true;
        }

        private static DecisionMode ToMode(DecisionKind kind)
        {
            switch (kind)
            {
                case DecisionKind.UseMindbug: return DecisionMode.UseMindDuck;
                case DecisionKind.Block: return DecisionMode.Block;
                case DecisionKind.ChooseTarget: return DecisionMode.ChooseTarget;
                default: return DecisionMode.Other;
            }
        }
    }
}