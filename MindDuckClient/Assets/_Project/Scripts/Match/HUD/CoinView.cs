using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MindDuck.Client.Match
{
    public enum CoinState
    {
        YourTurn,
        OpponentTurn,
        UseMindDuck,
        Block,
        ChooseTarget,
        Waiting,
        GameOver
    }

    // Bright when it's your move, dark when you wait for your op
    // During a MindDuck decision it shows a Skip button next to it
    public sealed class CoinView : MonoBehaviour
    {
        [SerializeField] private Image coinImage;
        [SerializeField] private TMP_Text coinText;
        [SerializeField] private Button skipButton;
        [SerializeField] private Color yourMoveColor = new Color(1f, 0.85f, 0.1f);
        [SerializeField] private Color waitColor = new Color(0.55f, 0.45f, 0.08f);

        public event Action SkipClicked;

        private void Awake()
        {
            skipButton.onClick.AddListener(() => SkipClicked?.Invoke());
            skipButton.gameObject.SetActive(false);
        }

        public void Show(CoinState state)
        {
            coinText.text = TextFor(state);
            coinImage.color = IsYourMove(state) ? yourMoveColor : waitColor;
            skipButton.gameObject.SetActive(state == CoinState.UseMindDuck);
        }

        private static bool IsYourMove(CoinState state)
        {
            return state == CoinState.YourTurn
                || state == CoinState.UseMindDuck
                || state == CoinState.Block
                || state == CoinState.ChooseTarget;
        }

        private static string TextFor(CoinState state)
        {
            switch (state)
            {
                case CoinState.YourTurn: return "Your Turn";
                case CoinState.OpponentTurn: return "Opponent's Turn";
                case CoinState.UseMindDuck: return "MindDuck?";
                case CoinState.Block: return "Block Attack";
                case CoinState.ChooseTarget: return "Choose Target";
                case CoinState.Waiting: return "Waiting...";
                default: return "Game Over";
            }
        }
    }
}