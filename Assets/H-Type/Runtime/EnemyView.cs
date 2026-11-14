using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ASLSpaceDefense
{
    public sealed class EnemyView : MonoBehaviour
    {
        [SerializeField] private Image marker;
        [SerializeField] private TMP_Text word;

        public RectTransform Rect => (RectTransform)transform;

        public void ShowWord(string label)
        {
            marker.enabled = false;
            word.color = Palette.White;
            word.text = label;
        }

        public void MarkDefeated()
        {
            marker.enabled = true;
            word.color = Palette.Cyan;
        }
    }
}
