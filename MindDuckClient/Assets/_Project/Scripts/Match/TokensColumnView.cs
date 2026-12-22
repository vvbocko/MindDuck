using System;
using UnityEngine;

namespace MindDuck.Client.Match
{
    // A player's column of MindDuck tokens.
    // The server only sends how many are left, so this view remembers which token was clicked
    // and hides exactly that one when the count goes down.
    public sealed class TokensColumnView : MonoBehaviour
    {
        private const int NoToken = -1;

        [SerializeField] private MindDuckTokenView[] tokens;

        public event Action Clicked;

        private bool[] _used;
        private int _lastClicked = NoToken;

        private void Awake()
        {
            _used = new bool[tokens.Length];

            for (int i = 0; i < tokens.Length; i++)
            {
                int index = i; // copy: each lambda must remember its own token number
                tokens[i].Clicked += () => OnTokenClicked(index);
            }
        }

        public void Show(int tokensLeft, bool clickable)
        {
            int usedNeeded = Mathf.Clamp(tokens.Length - tokensLeft, 0, tokens.Length);
            int usedNow = CountUsed();

            // The server says a MindDuck was used: hide the clicked token,
            // or the last visible one if we don't know which (panel, opponent).
            while (usedNow < usedNeeded)
            {
                bool clickedStillVisible = _lastClicked != NoToken && !_used[_lastClicked];
                int index = clickedStillVisible ? _lastClicked : LastUnused();

                _used[index] = true;
                _lastClicked = NoToken;
                usedNow++;
            }

            // The server says there are more tokens than we show (e.g. a new match): bring them back.
            while (usedNow > usedNeeded)
            {
                _used[FirstUsed()] = false;
                usedNow--;
            }

            for (int i = 0; i < tokens.Length; i++)
            {
                tokens[i].Show(available: !_used[i], clickable: clickable);
            }
        }

        private void OnTokenClicked(int index)
        {
            _lastClicked = index;
            Clicked?.Invoke();
        }

        private int CountUsed()
        {
            int count = 0;
            foreach (bool used in _used)
            {
                if (used) count++;
            }
            return count;
        }

        private int LastUnused()
        {
            for (int i = tokens.Length - 1; i >= 0; i--)
            {
                if (!_used[i]) return i;
            }
            return 0;
        }

        private int FirstUsed()
        {
            for (int i = 0; i < tokens.Length; i++)
            {
                if (_used[i]) return i;
            }
            return 0;
        }
    }
}