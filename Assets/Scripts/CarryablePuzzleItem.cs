using UnityEngine;

namespace YesterdaysMe
{
    [RequireComponent(typeof(Collider))]
    public class CarryablePuzzleItem : MonoBehaviour, IGameplayInteractable
    {
        [SerializeField] private PuzzleItemKind itemKind;
        [SerializeField] private Vector3 handRotation;

        [Header("交互提示")]
        [SerializeField] private string pickupPrefix = "E：拿起";
        [SerializeField] private string flashlightLabel = "手电筒";
        [SerializeField] private string mirrorLabel = "镜子";
        [SerializeField] private string receiverLabel = "接收器";
        private Collider[] colliders;
        private Rigidbody body;
        private PuzzlePlace currentPlace;
        private PlayerInteractor carrier;
        private LightBeamEmitter beamEmitter;
        private bool isCarried;
        private Transform itemVisual;
        private Vector3 ownWorldScale = Vector3.one;

        [SerializeField, Min(0), Tooltip("0 使用类型默认重量（kg）")] float weightOverride;
        [SerializeField, Range(0, 1)] float durability = 1;
        public float Weight => weightOverride > 0 ? weightOverride : itemKind == PuzzleItemKind.Flashlight ? .6f : itemKind == PuzzleItemKind.Mirror ? 1.2f : .9f;
        public float Durability => durability;
        public PuzzleItemKind ItemKind => itemKind;
        public PuzzlePlace CurrentPlace => currentPlace;
        public bool IsCarried => isCarried;

        private void Awake()
        {
            colliders = GetComponentsInChildren<Collider>(true);
            body = GetComponent<Rigidbody>();
            beamEmitter = GetComponent<LightBeamEmitter>();
            ownWorldScale = transform.lossyScale;
        }

        internal Transform ItemVisual()
        {
            if (itemVisual != null)
                return itemVisual;

            itemVisual = new GameObject("Held Item Visual").transform;
            int childCount = transform.childCount;
            itemVisual.SetParent(transform, false);
            for (int i = childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child.childCount == 0 && child.TryGetComponent(out MeshRenderer _) &&
                    !child.TryGetComponent(out Collider _))
                    child.SetParent(itemVisual, false);
            }
            return itemVisual;
        }

        public string GetInteractionPrompt(PlayerInteractor player)
        {
            if (isCarried || !IsAvailable || !player.CanHold(this))
                return string.Empty;
            string itemName = itemKind == PuzzleItemKind.Flashlight
                ? flashlightLabel
                : itemKind == PuzzleItemKind.Mirror ? mirrorLabel : receiverLabel;
            return pickupPrefix + itemName;
        }

        public void Interact(PlayerInteractor player)
        {
            if (!isCarried && currentPlace == null && IsAvailable && player.TryHold(this))
                DialogueDirector.Current?.Trigger("onPickup");
        }

        public bool IsAvailable
        {
            get
            {
                PowerVisibilityTarget visibility = GetComponent<PowerVisibilityTarget>();
                return visibility == null || visibility.IsVisible;
            }
        }

        public void PickUp(PlayerInteractor player, Transform hand, Vector3 carryOffset)
        {
            bool acquiredFromWorld = !isCarried;
            bool fromSocket = currentPlace != null;
            Vector3 audioPosition = fromSocket ? currentPlace.ItemAnchor.position : transform.position;
            if (currentPlace != null)
            {
                currentPlace.Release(this);
                currentPlace = null;
            }

            carrier = player;
            isCarried = true;
            transform.SetParent(hand, false);
            transform.localPosition = carryOffset;
            transform.localRotation = Quaternion.Euler(handRotation);
            ApplyOwnScale();
            SetColliders(false, false);
            if (body != null)
            {
                if (!body.isKinematic)
                {
                    body.velocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }
                body.isKinematic = true;
            }

            if (acquiredFromWorld)
                FinalSceneAudio.PlayItem(this, fromSocket ? "OpticalRemove" : "OpticalPickup", audioPosition);
        }

        public bool PlaceAt(PuzzlePlace place)
        {
            if (place == null || !isCarried || carrier == null)
                return false;

            if (carrier.inventory.hands.left != this && carrier.inventory.hands.right != this) return false;
            carrier.inventory.installed.Add(this);
            carrier.ReleaseHeldItem(this);
            carrier = null;
            isCarried = false;
            currentPlace = place;
            transform.SetParent(place.ItemAnchor, true);
            transform.position = place.ItemAnchor.position;
            transform.rotation = place.ItemAnchor.rotation;
            ApplyOwnScale();
            if (itemKind == PuzzleItemKind.Flashlight)
            {
                // Sliding-stand mounts fire straight ahead so stopping them at the right spot matters.
                bool fixedDirection = place.GetComponentInParent<MovingPuzzlePlace>() != null;
                if (beamEmitter == null)
                    Debug.LogWarning("Placed flashlight has no LightBeamEmitter.", this);
                else if (place.FlashlightTarget == null && !fixedDirection)
                    Debug.LogWarning("PuzzlePlace has no flashlight target assigned.", place);
                else if (!fixedDirection)
                    beamEmitter.AimAt(place.FlashlightTarget);
            }
            SetColliders(true, true);
            if (body != null)
                body.isKinematic = true;
            FinalSceneAudio.PlayItem(this, "OpticalInstall", place.ItemAnchor.position);
            return true;
        }

        // Some install sockets carry a non-uniform scale; keep the item looking the same after re-parenting.
        private void ApplyOwnScale()
        {
            Vector3 parentScale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(
                SafeDivide(ownWorldScale.x, parentScale.x),
                SafeDivide(ownWorldScale.y, parentScale.y),
                SafeDivide(ownWorldScale.z, parentScale.z));
        }

        private static float SafeDivide(float value, float divisor)
        {
            return Mathf.Abs(divisor) < 0.0001f ? value : value / divisor;
        }

        public void Drop(Vector3 position, Quaternion rotation)
        {
            if (currentPlace != null)
            {
                currentPlace.Release(this);
                currentPlace = null;
            }

            if (carrier != null)
                carrier.ReleaseHeldItem(this);

            carrier = null;
            isCarried = false;
            transform.SetParent(null, true);
            transform.SetPositionAndRotation(position, rotation);
            ApplyOwnScale();
            SetColliders(true, false);
            if (body != null)
                body.isKinematic = false;
        }

        private void SetColliders(bool enabled, bool trigger)
        {
            foreach (Collider itemCollider in colliders)
            {
                if (itemCollider == null)
                    continue;
                itemCollider.enabled = enabled;
                itemCollider.isTrigger = trigger;
            }
        }
    }
}

