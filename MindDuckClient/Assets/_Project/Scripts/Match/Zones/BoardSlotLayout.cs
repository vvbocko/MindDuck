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

        [Tooltip("How fast creatures slide to a new slot. 0 = jump there immediately.")]
        [SerializeField] private float moveSpeed = 12f;

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        private readonly Dictionary<RectTransform, int> _slotOf = new Dictionary<RectTransform, int>();
        private readonly HashSet<int> _usedSlots = new HashSet<int>();
        private readonly List<RectTransform> _gone = new List<RectTransform>();
        private readonly List<RectTransform> _row = new List<RectTransform>();

        private void LateUpdate()
        {
            if (ClearRemovedCreatures())
            {
                CloseUpRow();
            }

            float t = moveSpeed <= 0f ? 1f : 1f - Mathf.Exp(-moveSpeed * Time.unscaledDeltaTime);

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

                    creature.anchorMin = Center;
                    creature.anchorMax = Center;
                    creature.anchoredPosition = SlotPosition(slot);
                    continue;
                }

                creature.anchoredPosition = Vector2.Lerp(creature.anchoredPosition, SlotPosition(slot), t);
            }
        }

        private Vector2 SlotPosition(int slot) => new Vector2(slot * slotSpacing, 0f);

        private bool ClearRemovedCreatures()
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

            return _gone.Count > 0;
        }

        private void CloseUpRow()
        {
            _row.Clear();
            _row.AddRange(_slotOf.Keys);
            if (_row.Count == 0)
            {
                return;
            }

            _row.Sort((a, b) => _slotOf[a].CompareTo(_slotOf[b]));

            int count = _row.Count;
            int rightStart = -((count - 1) / 2);
            int leftStart = -(count / 2);

            int start = MovesNeeded(leftStart) < MovesNeeded(rightStart) ? leftStart : rightStart;

            _usedSlots.Clear();
            for (int i = 0; i < count; i++)
            {
                _slotOf[_row[i]] = start + i;
                _usedSlots.Add(start + i);
            }
        }

        private int MovesNeeded(int start)
        {
            int moves = 0;
            for (int i = 0; i < _row.Count; i++)
            {
                if (_slotOf[_row[i]] != start + i)
                {
                    moves++;
                }
            }
            return moves;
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