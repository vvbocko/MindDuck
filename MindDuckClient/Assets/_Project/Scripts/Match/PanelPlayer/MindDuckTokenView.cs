using System;
using UnityEngine;
using UnityEngine.UI;

namespace MindDuck.Client.Match
{
    // One MindDuck token. A used token is hidden; clickable (green ring) only while you decide about a MindDuck.
    public sealed class MindDuckTokenView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private GameObject highlight;
        [SerializeField] private Button button;

        public event Action Clicked;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke());
            Show(available: true, clickable: false);
        }

        public void Show(bool available, bool clickable)
        {
            // Hidden, but the object stays active, so it keeps its place in the column
            // and the other token doesn't move.
            canvasGroup.alpha = available ? 1f : 0f;
            canvasGroup.blocksRaycasts = available;

            bool canClick = available && clickable;
            highlight.SetActive(canClick);
            button.interactable = canClick;
        }
    }
}