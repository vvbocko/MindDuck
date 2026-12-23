using System.Collections.Generic;
using UnityEngine;

namespace MindDuck.Client.Match
{
    // Places creatures in fixed slots on a board
    // new card takes the free slot nearest the middle: middle, next to middle (right, then left), and so on

    [RequireComponent(typeof(RectTransform))]
    public sealed class BoardSlotLayout : MonoBehaviour
    {
        [Tooltip("Distance between the centres of two neighbouring slots (px): card width + gap.")]
        [SerializeField] private float slotSpacing = 172f;

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        private readonly Dictionary<RectTransform, int> _slotOf = new Dictionary<RectTransform, int>();
        private readonly HashSet<int> _usedSlots = new HashSet<int>();
        private readonly List<RectTransform> _gone = new List<RectTransform>();

        private void LateUpdate()
        {
            ClearRemovedCreatures();

            foreach (Transform child in transform)
            {
                if (!child.gameObject.activeSelf || !(child is RectTransform creature))
                {
                    continue;
                }

                if (!_slotOf.TryGetValue(creature, out int slot))
                {
                    slot = NearestFreeSlot();
                    _slotOf.Add(creature, slot);
                    _usedSlots.Add(slot);
                }

                creature.anchorMin = Center;
                creature.anchorMax = Center;
                creature.anchoredPosition = new Vector2(slot * slotSpacing, 0f);
            }
        }

        private void ClearRemovedCreatures()
        {
            _gone.Clear();
            foreach (RectTransform creature in _slotOf.Keys)
            {
                if (creature == null || creature.parent != transform)
                {
                    _gone.Add(creature);
                }
            }

            foreach (RectTransform creature in _gone)
            {
                _usedSlots.Remove(_slotOf[creature]);
                _slotOf.Remove(creature);
            }
        }

        // slots numbered from middle: 0 -> middle, 1 = one to the right, -1 = one to the left..
        // Checks 0, 1, -1, 2, -2, ... and returns the first free one
        private int NearestFreeSlot()
        {
            for (int distance = 0; ; distance++)
            {
                if (!_usedSlots.Contains(distance))
                {
                    return distance;
                }
                if (distance > 0 && !_usedSlots.Contains(-distance))
                { 
                    return -distance; 
                }
            }
        }
    }
}