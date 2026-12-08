using MindDuck.Client.Cards;
using MindDuck.Contracts;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MindDuck.Client.Match
{
    public class HandView : MonoBehaviour
    {
        [SerializeField] private CardView cardPrefab;      // for players hand
        [SerializeField] private GameObject cardBackPrefab; // for oponents hand (backs of cards)
        [SerializeField] private Transform layoutContainer;

        private readonly Dictionary<int, CardView> _views = new Dictionary<int, CardView>();
        private readonly List<GameObject> _backs = new List<GameObject>();

        // for reusing instead of creating new ones every update
        private readonly HashSet<int> _idsInState = new HashSet<int>();
        private readonly List<int> _idsToRemove = new List<int>();

        public event Action<int> CardClicked;

        public event Action<CardView, bool> CardHoverChanged;

        private ICardCatalog _catalog;

        public void Initialize(ICardCatalog catalog)
        {
            _catalog = catalog;
        }

        public void ShowCards(IReadOnlyList<CardRefDto> cards, ICollection<int> playableIds)
        {
            _idsInState.Clear();

            foreach (CardRefDto card in cards)
            {
                _idsInState.Add(card.InstanceId);
            }

            _idsToRemove.Clear();

            foreach (int id in _views.Keys)
            {
                if (!_idsInState.Contains(id))
                {
                    _idsToRemove.Add(id);
                }
            }
            foreach (int id in _idsToRemove)
            {
                RemoveCardObject(_views[id].gameObject);
                _views.Remove(id);
            }

            // create views for new caeds
            for (int i = 0; i < cards.Count; i++)
            {
                CardRefDto card = cards[i];

                if (!_views.TryGetValue(card.InstanceId, out CardView view))
                {
                    view = CreateView(card);
                    _views.Add(card.InstanceId, view);
                }

                view.SetHighlighted(playableIds.Contains(card.InstanceId));
                SetOrder(view.transform, i);
            }
        }

        public void ShowHidden(int count)
        {
            while (_backs.Count < count)
            {
                _backs.Add(Instantiate(cardBackPrefab, layoutContainer));
            }

            while (_backs.Count > count)
            {
                int last = _backs.Count - 1;
                RemoveCardObject(_backs[last]);
                _backs.RemoveAt(last);
            }
        }

        private CardView CreateView(CardRefDto card)
        {
            CardView view = Instantiate(cardPrefab, layoutContainer);

            _catalog.TryGet(card.DefinitionId, out var definition);
            view.Show(card.InstanceId, definition);

            view.Clicked += OnCardClicked;
            view.HoverChanged += OnCardHoverChanged;

            return view;
        }

        private void OnCardClicked(int instanceId)
        {
            CardClicked?.Invoke(instanceId);
        }

        private void OnCardHoverChanged(CardView card, bool isHovered)
        {
            CardHoverChanged?.Invoke(card, isHovered);
        }

        private static void SetOrder(Transform cardTransform, int index)
        {
            if (cardTransform.GetSiblingIndex() != index)
            {
                cardTransform.SetSiblingIndex(index);
            }
        }

        private static void RemoveCardObject(GameObject cardObject)
        {
            //Destroy() happens at the end of the frame
            // Till Destroy it messes up the sibling indexes so it has to be detached first
            cardObject.transform.SetParent(null, false);
            Destroy(cardObject);
        }
    }
}