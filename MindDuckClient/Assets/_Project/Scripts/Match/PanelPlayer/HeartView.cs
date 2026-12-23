using TMPro;
using UnityEngine;

namespace MindDuck.Client.Match
{
    //player's heart with their HP number
    public sealed class HeartView : MonoBehaviour
    {
        [SerializeField] private TMP_Text lifeText;

        public void Show(int life)
        {
            lifeText.text = life.ToString();
        }
    }
}