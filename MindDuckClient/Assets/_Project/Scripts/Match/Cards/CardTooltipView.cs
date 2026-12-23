using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MindDuck.Client.Match
{
    // One shared tooltip for the whole Match screen
    [RequireComponent(typeof(CanvasGroup))]
    public class CardTooltipView : MonoBehaviour
    {
        [SerializeField] private TMP_Text text;
        [SerializeField] private float showDelaySeconds = 0.4f;
        [SerializeField] private float gap = 12f;

        private RectTransform _rect;
        private RectTransform _canvasRect;
        private CanvasGroup _group;
        private RectTransform _target;
        private float _showAt = -1f;
        private readonly Vector3[] _corners = new Vector3[4];

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _canvasRect = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
            _group = GetComponent<CanvasGroup>();
            _group.blocksRaycasts = false;   // the tooltip cannot steal the mouse input from the card
            _group.interactable = false;
            _group.alpha = 0f;
        }

        public void Show(string content, RectTransform target)
        {
            bool alreadyVisible = _group.alpha > 0f;
            text.text = content;
            _target = target;
            // Moving from one card straight to the next: switch at once, no second delay
            _showAt = alreadyVisible ? Time.unscaledTime : Time.unscaledTime + showDelaySeconds;
        }

        public void Hide(RectTransform target)
        {
            // A late "exit" from the previous card must not hide the tooltip of the new one
            if (target != _target) return;

            _target = null;
            _showAt = -1f;
            _group.alpha = 0f;
        }

        private void Update()
        {
            if (_target == null || _showAt < 0f || Time.unscaledTime < _showAt) return;

            _showAt = -1f;
            _group.alpha = 1f;
            PlaceNextTo(_target);
        }

        private void PlaceNextTo(RectTransform target)
        {
            // Let the layout compute the tooltip's height for the new text first.
            LayoutRebuilder.ForceRebuildLayoutImmediate(_rect);
            Vector2 size = _rect.rect.size;
            Vector2 half = _canvasRect.rect.size / 2f;

            // Corners of the card: 0 bottom-left, 1 top-left, 2 top-right, 3 bottom-right.
            target.GetWorldCorners(_corners);
            Vector2 topLeft = _canvasRect.InverseTransformPoint(_corners[1]);
            Vector2 topRight = _canvasRect.InverseTransformPoint(_corners[2]);

            float x = topRight.x + gap;                 // to the right of the card...
            if (x + size.x > half.x)
            {
                x = topLeft.x - gap - size.x;           // ...or to the left when there's no room
            }

            // Top edge level with the card's top, but never outside the screen.
            float y = Mathf.Clamp(topRight.y, -half.y + size.y, half.y);

            _rect.anchoredPosition = new Vector2(x, y);
        }
    }
}
