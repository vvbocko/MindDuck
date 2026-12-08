using MindDuck.Client.Cards;
using MindDuck.Contracts;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MindDuck.Client.Match
{
    public class BoardView : MonoBehaviour
    {
        [SerializeField] private CreatureView creaturePrefab;
        [SerializeField] private Transform layoutContainer;

        private readonly Dictionary<int, CreatureView> _views = new Dictionary<int, CreatureView>();

        private readonly HashSet<int> _idsInState = new HashSet<int>();
        private readonly List<int> _idsToRemove = new List<int>();

        public event Action<int> CreatureClicked;

        public event Action<CardView, bool> CardHoverChanged;

        private ICardCatalog _catalog;

        public void Initialize(ICardCatalog catalog)
        {
            _catalog = catalog;
        }

        public void Show(IReadOnlyList<CreatureDto> creatures, ICollection<int> highlightIds)
        {
            _idsInState.Clear();
            foreach (CreatureDto creature in creatures)
            {
                _idsInState.Add(creature.InstanceId);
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
                RemoveObject(_views[id].gameObject);
                _views.Remove(id);
            }

            for (int i = 0; i < creatures.Count; i++)
            {
                CreatureDto creature = creatures[i];

                if (!_views.TryGetValue(creature.InstanceId, out CreatureView view))
                {
                    view = CreateView(creature);
                    _views.Add(creature.InstanceId, view);
                }

                view.SetExhausted(creature.IsExhausted);
                view.SetHighlighted(highlightIds.Contains(creature.InstanceId));
                SetOrder(view.transform, i);
            }
        }

        private CreatureView CreateView(CreatureDto creature)
        {
            CreatureView view = Instantiate(creaturePrefab, layoutContainer);

            // Things that dont change only once
            _catalog.TryGet(creature.DefinitionId, out var definition);
            view.Show(creature, definition);

            view.Card.Clicked += OnCreatureClicked;
            view.Card.HoverChanged += OnCardHoverChanged;

            return view;
        }

        private void OnCreatureClicked(int instanceId)
        {
            CreatureClicked?.Invoke(instanceId);
        }

        private void OnCardHoverChanged(CardView card, bool isHovered)
        {
            CardHoverChanged?.Invoke(card, isHovered);
        }

        private static void SetOrder(Transform creatureTransform, int index)
        {
            if (creatureTransform.GetSiblingIndex() != index)
            {
                creatureTransform.SetSiblingIndex(index);
            }
        }

        private static void RemoveObject(GameObject creatureObject)
        {
            creatureObject.transform.SetParent(null, false);
            Destroy(creatureObject);
        }
    }
}