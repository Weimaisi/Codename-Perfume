using Perfume.Core;
using UnityEngine;

namespace Perfume.Presentation
{
    public sealed class PlayerView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body = null;
        public bool HasBody => body != null && body.sprite != null && body.transform.IsChildOf(transform);

        internal void Render(Transform anchor, Direction heading, ColorMask mask)
        {
            float angle = 0f;
            switch (heading)
            {
                case Direction.Right: angle = -90f; break;
                case Direction.Down: angle = 180f; break;
                case Direction.Left: angle = 90f; break;
            }
            transform.SetPositionAndRotation(anchor.position, anchor.rotation * Quaternion.Euler(0f, 0f, angle));
            body.color = mask == ColorMask.None ? Color.white : LayoutColors.ForMask(mask);
        }
    }
}
