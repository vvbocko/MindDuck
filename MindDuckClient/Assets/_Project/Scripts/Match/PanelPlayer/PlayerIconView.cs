using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MindDuck.Client.Match
{
    // icon is clickable when player has to block
    public sealed class PlayerIconView : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text initialText;
        [SerializeField] private GameObject highlight;
        [SerializeField] private Button button;

        public event Action Clicked;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke());
            SetClickable(false);
        }

        public void Show(string nickname)
        {
            string displayName = string.IsNullOrEmpty(nickname) ? "?" : nickname;
            nameText.SetText(displayName);
            initialText.SetText(displayName.Substring(0, 1).ToUpperInvariant());
        }

        public void SetClickable(bool clickable)
        {
            highlight.SetActive(clickable);
            button.interactable = clickable;
        }
    }
}