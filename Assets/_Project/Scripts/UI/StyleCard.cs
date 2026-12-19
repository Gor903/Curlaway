using Curlaway.Core;
using Curlaway.Gameplay;
using Curlaway.Themes;
using UnityEngine;
using UnityEngine.UI;

namespace Curlaway.UI
{
    // One style on the Styles screen, drawn in its own colours so the card is the preview; the lock text stays at full strength.
    public sealed class StyleCard : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] StylePreview preview;
        [SerializeField] Text nameLabel;
        [SerializeField] Text lockLabel;
        [SerializeField] Image chosenMark;

        public Button Button => button;
        public string LockText => lockLabel.text;

        // pressable lets a locked card take a press too, for the rewarded-ad unlock.
        public void Show(StyleAsset style, bool unlocked, bool pressable, bool chosen, string lockText, Board sample, GameplayConfig config, float lockedAlpha)
        {
            float alpha = unlocked ? 1f : lockedAlpha;
            button.interactable = unlocked || pressable;
            button.targetGraphic.color = style.Background;
            preview.Set(style, sample, config);
            preview.color = new Color(1f, 1f, 1f, alpha);
            nameLabel.text = style.Name;
            Color text = style.UiText;
            text.a = alpha;
            nameLabel.color = text;
            lockLabel.gameObject.SetActive(!unlocked);
            lockLabel.text = lockText;
            lockLabel.color = style.UiText;
            chosenMark.gameObject.SetActive(chosen);
            chosenMark.color = style.UiText;
        }
    }
}
