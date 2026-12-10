using System.Collections.Generic;
using UnityEngine;

namespace MindDuck.Client.Match
{
    // Arranges the children of this object in a curved fan
    // Every frame: reads the children in sibling order
    // this script only decides were children are drawn - just replaces Horizontal Layout
    [RequireComponent(typeof(RectTransform))]
    public class HandFanLayout : MonoBehaviour
    {
        [Tooltip("Distance between the centres of neighbouring cards along the arc (px). " +
                 "Smaller than the card width = cards overlap.")]
        [SerializeField] private float cardSpacing = 110f;

        [Tooltip("Radius of the circle the cards lie on (px). Smaller = stronger curve.")]
        [SerializeField] private float radius = 1000f;

        [Tooltip("Tick for the opponent's hand at the top of the screen: the fan opens downwards.")]
        [SerializeField] private bool flipVertically;

        [Tooltip("How fast cards slide to their place. 0 = jump there immediately.")]
        [SerializeField] private float moveSpeed = 12f;

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        private RectTransform _rect;
        private readonly List<RectTransform> _cards = new List<RectTransform>();

        private void Awake()
        {
            _rect = (RectTransform)transform;
        }

        // has to run after HandView has added/removed/ reordered cards
        private void LateUpdate()
        {
            CollectCards();

            int count = _cards.Count;
            if (count == 0) return;

            // squeeze objects closer together if too close
            float spacing = cardSpacing;
            float available = _rect.rect.width - _cards[0].rect.width;
            if (count > 1 && available > 0f)
            {
                spacing = Mathf.Min(spacing, available / (count - 1));
            }

            float angleStep = spacing / radius; // radians between two cards
            float middle = (count - 1) / 2f;    // index of the middle of the hand (2 for 5 cards, 1.5 for 4 ,itp)
            float sign = flipVertically ? -1f : 1f;

            float t = moveSpeed <= 0f ? 1f : 1f - Mathf.Exp(-moveSpeed * Time.unscaledDeltaTime);

            for (int i = 0; i < count; i++)
            {
                // angles: negative = left of the middle, positive = right
                float angle = (i - middle) * angleStep;

                // middle card has y=0, cards further out go lower
                Vector2 targetPosition = new Vector2(radius * Mathf.Sin(angle), sign * radius * (Mathf.Cos(angle) - 1f));

                // rotate the card so it points away from the middle
                Quaternion targetRotation = Quaternion.Euler(0f, 0f, -sign * angle * Mathf.Rad2Deg);

                RectTransform card = _cards[i];
                card.anchoredPosition = Vector2.Lerp(card.anchoredPosition, targetPosition, t);
                card.localRotation = Quaternion.Lerp(card.localRotation, targetRotation, t);
            }
        }

        private void CollectCards()
        {
            _cards.Clear();

            foreach (Transform child in transform)
            {
                if (!child.gameObject.activeSelf) continue;
                if (!(child is RectTransform card)) continue;

                // calculate postiion from the middle of the hand, so every card id anchored to the middle
                if (card.anchorMin != Center || card.anchorMax != Center)
                {
                    card.anchorMin = Center;
                    card.anchorMax = Center;
                    card.anchoredPosition = Vector2.zero; // a new card starts in the middle and slides out
                }

                _cards.Add(card);
            }
        }
    }
}
