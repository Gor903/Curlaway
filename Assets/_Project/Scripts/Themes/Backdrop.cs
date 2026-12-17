using UnityEngine;

namespace Curlaway.Themes
{
    // Scales the backdrop sprite, uniformly, to cover whatever the camera sees at the current zoom and aspect.
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class Backdrop : MonoBehaviour
    {
        [SerializeField] Camera view;

        SpriteRenderer sprite;

        void LateUpdate()
        {
            if (sprite == null) sprite = GetComponent<SpriteRenderer>();
            if (sprite.sprite == null) return;
            float height = 2f * view.orthographicSize;
            float width = height * view.aspect;
            Vector2 size = sprite.sprite.bounds.size;
            float scale = Mathf.Max(width / size.x, height / size.y);
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
