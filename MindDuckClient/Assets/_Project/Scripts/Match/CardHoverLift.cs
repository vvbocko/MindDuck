using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Unity.VisualScripting.AnnotationUtility;

namespace MindDuck.Client.Match
{
    // hovered card in hand lides slightly forward and rotates towards identity rotation
    // when hovered:
    // - create separate canvas so the card can be drawn on top every other card
    // - only move visual parts of card so the card wont flicker up and down (that happens when collision box moves with visual)
    public class CardHoverLift : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("Child that holds all the card's graphics (Highlight, Background, texts, Art).")]
        [SerializeField] private RectTransform visual;

        [Tooltip("How far the card slides out of the fan (px).")]
        [SerializeField] private float liftDistance = 30f;

        [Tooltip("Size while hovered. 1 = no change, 1.08 = 8% bigger.")]
        [SerializeField] private float hoverScale = 1f;

        [Tooltip("How fast the card slides. 0 = jump immediately.")]
        [SerializeField] private float moveSpeed = 18f;

        private bool _isActive; // true for cards in hand
        private bool _isHovered;
        private Canvas _canvas; // new canvas so the hovered card can be drawn on top
        private int _onTopSortingOrder;

        private void Start()
        {
            _isActive = visual != null && GetComponentInParent<HandFanLayout>() != null;
            if (!_isActive) return;

            Canvas rootCanvas = GetComponentInParent<Canvas>().rootCanvas;
            _onTopSortingOrder = rootCanvas.sortingOrder + 1;

            // nested Canvas so the draw order of this one card can be changd without touching its other cards indexes
            _canvas = gameObject.AddComponent<Canvas>();
            gameObject.AddComponent<GraphicRaycaster>();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!_isActive) return;
            _isHovered = true;
            _canvas.overrideSorting = true;
            _canvas.sortingOrder = _onTopSortingOrder;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!_isActive) return;
            _isHovered = false;
            _canvas.overrideSorting = false;
        }

        private void OnDisable()
        {
            _isHovered = false;
            if (_canvas != null) _canvas.overrideSorting = false;
            if (visual != null)
            {
                visual.anchoredPosition = Vector2.zero;
                visual.localRotation = Quaternion.identity;
                visual.localScale = Vector3.one;
            }
        }

        private void Update()
        {
            if (!_isActive) return;

            Quaternion fanRotation = visual.parent.localRotation;

            Vector2 targetPosition = _isHovered ? new Vector2(0.0f, liftDistance) : Vector2.zero;
            Quaternion targetRotation = _isHovered ? Quaternion.Inverse(fanRotation) : Quaternion.identity;
            Vector3 targetScale = Vector3.one * (_isHovered ? hoverScale : 1.0f);

            float t = moveSpeed <= 0f ? 1f : 1f - Mathf.Exp(-moveSpeed * Time.unscaledDeltaTime);

            visual.anchoredPosition = Vector2.Lerp(visual.anchoredPosition, targetPosition, t);
            visual.localRotation = Quaternion.Lerp(visual.localRotation, targetRotation, t);
            visual.localScale = Vector3.Lerp(visual.localScale, targetScale, t);
        }
    }
}
