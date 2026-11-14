using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ASLSpaceDefense
{
    public sealed class EnemyView : MonoBehaviour
    {
        [SerializeField] private Image marker;
        [SerializeField] private TMP_Text word;
        private int shownProgress = -1;
        private bool shownTarget;

        public RectTransform Rect => (RectTransform)transform;

        public void Draw(Enemy enemy, bool targeted)
        {
            if (shownProgress == enemy.Progress && shownTarget == targeted) return;
            shownProgress = enemy.Progress;
            shownTarget = targeted;
            marker.enabled = targeted;
            word.color = targeted ? Palette.White : Palette.Muted;
            word.text = enemy.Progress == 0 ? enemy.Word :
                $"<color=#6EEEF1>{enemy.Word[..enemy.Progress]}</color>{enemy.Word[enemy.Progress..]}";
        }
    }
}
