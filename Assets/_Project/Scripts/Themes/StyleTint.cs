using UnityEngine;
using UnityEngine.UI;

namespace Curlaway.Themes
{
    public enum StyleRole
    {
        Background,
        Backdrop,
        UiText,
    }

    // Recolours the Graphic beside it from the current style, so a screen never hard-codes a colour.
    [RequireComponent(typeof(Graphic))]
    public sealed class StyleTint : MonoBehaviour
    {
        [SerializeField] StyleRole role;
        [SerializeField] float alpha = 1f;

        public StyleRole Role => role;
        public float Alpha => alpha;

        public void Apply(StyleAsset style)
        {
            Graphic graphic = GetComponent<Graphic>();
            Color color = Color.white;
            switch (role)
            {
                case StyleRole.Backdrop:
                    if (graphic is Image image) image.sprite = style.backdrop;
                    break;
                case StyleRole.Background:
                    color = style.Background;
                    break;
                default:
                    color = style.UiText;
                    break;
            }
            color.a = alpha;
            graphic.color = color;
        }
    }
}
