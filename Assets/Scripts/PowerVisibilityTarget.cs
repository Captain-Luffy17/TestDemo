using UnityEngine;

namespace YesterdaysMe
{
    public class PowerVisibilityTarget : MonoBehaviour, ILightPowerTarget
    {
        [SerializeField] private bool startsVisible = true;

        private Renderer[] renderers;
        private Collider[] colliders;

        public bool IsVisible { get; private set; }

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            colliders = GetComponentsInChildren<Collider>(true);
            SetVisible(startsVisible);
        }

        public void SetPowered(bool powered)
        {
            SetVisible(powered);
        }

        private void SetVisible(bool visible)
        {
            IsVisible = visible;
            if (renderers != null)
            {
                foreach (Renderer itemRenderer in renderers)
                {
                    if (itemRenderer != null)
                        itemRenderer.enabled = visible;
                }
            }

            if (colliders == null)
                return;

            foreach (Collider itemCollider in colliders)
            {
                if (itemCollider != null)
                    itemCollider.enabled = visible;
            }
        }
    }
}
