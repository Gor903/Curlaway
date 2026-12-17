using UnityEngine;

namespace Curlaway.Themes
{
    // Pushes a style onto everything that is not the board: the camera, its backdrop and every tinted UI graphic.
    public sealed class StyleApplier : MonoBehaviour
    {
        [SerializeField] Camera boardCamera;
        [SerializeField] SpriteRenderer backdrop;
        [SerializeField] Transform uiRoot;

        public StyleAsset Current { get; private set; }

        public void Apply(StyleAsset style)
        {
            Current = style;
            boardCamera.backgroundColor = style.Background;
            backdrop.sprite = style.backdrop;
            // Inactive screens are included, so a screen shown later is already in the new style.
            foreach (StyleTint tint in uiRoot.GetComponentsInChildren<StyleTint>(true)) tint.Apply(style);
        }
    }
}
