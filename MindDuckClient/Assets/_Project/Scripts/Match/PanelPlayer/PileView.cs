using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MindDuck.Client.Match
{
    // A card pile (draw or discard) - shows number of cards on the pile
    public sealed class PileView : MonoBehaviour
    {
        [SerializeField] private TMP_Text countText;
        [SerializeField] private Image cardImage;

        public void Show(int count)
        {
            countText.text = count.ToString();

            Color color = cardImage.color;
            color.a = count > 0 ? 1f : 0.6f;
            cardImage.color = color;
        }
    }
}