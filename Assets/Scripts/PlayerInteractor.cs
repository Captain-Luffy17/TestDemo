using UnityEngine;

namespace YesterdaysMe
{
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField] private float interactionDistance = 3f;
        [SerializeField] private KeyCode interactKey = KeyCode.E;
        [SerializeField] private KeyCode dropKey = KeyCode.Q;
        [SerializeField] private Vector3 carryOffset = new Vector3(0.35f, -0.25f, 0.75f);
        [SerializeField] private float aimRadius = 0.2f;

        [SerializeField] private KeyCode switchHandKey = KeyCode.X;
        public readonly PlayerInventory inventory = new PlayerInventory();
        public bool RightActive { get; private set; }
        private float fullUntil;
        private IGameplayInteractable aimedInteractable;
        private PlayerController viewController;

        public CarryablePuzzleItem HeldItem => inventory.hands.Get(RightActive);
        public string InteractionHint => Time.unscaledTime < fullUntil ? "FULL" : aimedInteractable?.GetInteractionPrompt(this) ?? string.Empty;
        public CarryablePuzzleItem LeftHandItem => inventory.hands.left;
        public CarryablePuzzleItem RightHandItem => inventory.hands.right;
        public Camera ViewCamera => viewCamera;

        private void Awake()
        {
            if (viewCamera == null)
                viewCamera = GetComponentInChildren<Camera>(true);
            viewController = GetComponent<PlayerController>();
        }

        private void Update()
        {
            if (MistInterface.Blocked) return;
            // Watching through the observation camera must not move or interact with the player body.
            if (viewController != null && !viewController.IsFirstPersonActive)
            {
                aimedInteractable = null;
                return;
            }

            if (Input.GetKeyDown(switchHandKey)) RightActive = !RightActive;
            aimedInteractable = FindAimedInteractable();

            if (Input.GetKeyDown(interactKey))
            {
                if (aimedInteractable != null)
                {
                    var source = aimedInteractable as Component;
                    aimedInteractable.Interact(this);
                    if (source) source.GetComponentInParent<DialogueInteraction>()?.Notify();
                }
            }

            if (Input.GetKeyDown(dropKey) && HeldItem != null)
                DropHeldItem();
        }

        public CarryablePuzzleItem GetHeldItem(PuzzleItemKind kind)
        {
            bool preferRight = kind != PuzzleItemKind.Mirror;
            var preferred = inventory.hands.Get(preferRight);
            if (preferred != null && preferred.ItemKind == kind)
                return preferred;
            var other = inventory.hands.Get(!preferRight);
            return other != null && other.ItemKind == kind ? other : null;
        }

        public bool CanHold(CarryablePuzzleItem item) => item != null && !item.IsCarried &&
            (LeftHandItem == null || RightHandItem == null || inventory.FirstFree() >= 0);

        public bool TryHold(CarryablePuzzleItem item)
        {
            if (!item || item.IsCarried || !viewCamera) return false;
            var hands = inventory.hands;
            if (!hands.left || !hands.right)
            {
                bool animate = TianInteractionMotion.Animates(item);
                bool preferred = item.ItemKind != PuzzleItemKind.Mirror;
                bool right = animate && hands.Get(preferred) == null ? preferred : hands.left != null;
                Pose origin = animate ? GetItemVisualPose(item) : default;
                EquipInHand(item, right);
                if (animate && (item.ItemKind == PuzzleItemKind.Mirror || GetHeldItem(item.ItemKind) == item))
                    GetComponent<TianCharacterMotion>()?.LiftItem(item, origin, right);
            }
            else
            {
                int slot = inventory.FirstFree();
                if (slot < 0) return Full();
                Stow(item, slot);
            }
            inventory.installed.Remove(item);
            return true;
        }

        bool Full()
        {
            fullUntil = Time.unscaledTime + 1.4f;
            return false;
        }

        void EquipInHand(CarryablePuzzleItem item, bool right)
        {
            inventory.hands.Set(right, item);
            RightActive = right;
            Vector3 offset = carryOffset;
            offset.x = Mathf.Abs(offset.x) * (right ? 1 : -1);
            item.PickUp(this, viewCamera.transform, offset);
            item.gameObject.SetActive(true);
        }

        void Stow(CarryablePuzzleItem item, int slot)
        {
            if (TianInteractionMotion.Animates(item))
                item.ItemVisual().SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            inventory.slots[slot] = item;
            item.PickUp(this, transform, Vector3.zero);
            item.gameObject.SetActive(false);
        }

        public bool EquipSlot(int slot, bool right)
        {
            if (slot < 0 || slot >= inventory.slots.Length || !inventory.slots[slot]) return false;
            var incoming = inventory.slots[slot];
            var outgoing = inventory.hands.Get(right);
            inventory.slots[slot] = null;
            if (outgoing) Stow(outgoing, slot);
            EquipInHand(incoming, right);
            if (TianInteractionMotion.Animates(incoming) &&
                (incoming.ItemKind == PuzzleItemKind.Mirror || GetHeldItem(incoming.ItemKind) == incoming))
                GetComponent<TianCharacterMotion>()?.LiftItem(incoming, GetItemVisualPose(incoming), right);
            return true;
        }

        public bool Unequip(bool right)
        {
            var item = inventory.hands.Get(right);
            if (!item) return false;
            int slot = inventory.FirstFree();
            if (slot < 0) return Full();
            ReleaseHeldItem(item);
            Stow(item, slot);
            return true;
        }

        public void ReleaseHeldItem(CarryablePuzzleItem item)
        {
            if (!item) return;
            if (inventory.hands.left == item) inventory.hands.left = null;
            if (inventory.hands.right == item) inventory.hands.right = null;
            if (!HeldItem && inventory.hands.Get(!RightActive)) RightActive = !RightActive;
        }

        public void DropHeldItem() => DropItem(HeldItem);

        private void DropItem(CarryablePuzzleItem item)
        {
            if (!item || !viewCamera) return;
            Pose origin = GetItemVisualPose(item);
            Transform eye = viewCamera.transform;
            Vector3 position = eye.position + eye.forward * 1.25f;
            if (LeftHandItem != null && RightHandItem != null)
                position += eye.right * (item == LeftHandItem ? -.24f : .24f);
            bool right = item == RightHandItem;
            item.Drop(position, Quaternion.LookRotation(eye.forward, Vector3.up));
            NotifyItemReleased(item, origin, false, right);
        }

        internal Pose GetItemVisualPose(CarryablePuzzleItem item) =>
            TianInteractionMotion.Animates(item) && GetComponent<TianCharacterMotion>() != null
                ? TianInteractionMotion.VisualPose(item) : default;

        internal void NotifyItemReleased(CarryablePuzzleItem item, Pose origin, bool placed, bool right)
        {
            if (TianInteractionMotion.Animates(item))
                GetComponent<TianCharacterMotion>()?.ReleaseItem(item, origin, placed, right);
        }

#if UNITY_EDITOR
        public void DropHeldItem(bool leftHand) => DropItem(leftHand ? LeftHandItem : RightHandItem);
        public void PreviewInteract() => FindAimedInteractable()?.Interact(this);
#endif

        private IGameplayInteractable FindAimedInteractable()
        {
            if (viewCamera == null)
                return null;

            // A sphere cast instead of a thin ray: the install sockets are small and often move,
            // so a slightly forgiving aim keeps "press E to place" a single press.
            Ray ray = new Ray(viewCamera.transform.position, viewCamera.transform.forward);
            RaycastHit[] hits = Physics.SphereCastAll(ray, aimRadius, interactionDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            IGameplayInteractable fallback = null;
            foreach (RaycastHit hit in hits)
            {
                if (hit.transform.IsChildOf(transform))
                    continue;

                MonoBehaviour[] behaviours = hit.collider.GetComponentsInParent<MonoBehaviour>();
                foreach (MonoBehaviour behaviour in behaviours)
                {
                    if (!(behaviour is IGameplayInteractable interactable))
                        continue;

                    // Holding an item makes the socket that accepts it win over anything else
                    // the cast brushed past, so the first press always places.
                    if (interactable is PuzzlePlace place && (place.PlacedItem || place.FindEquippedItem(this)))
                        return interactable;

                    if (interactable is CarryablePuzzleItem mounted && mounted.CurrentPlace)
                        return mounted.CurrentPlace;
                    if (fallback == null)
                        fallback = interactable;
                    break;
                }
            }

            return fallback;
        }

        private void OnGUI()
        {
            if (MistInterface.Current) return;
            if (viewCamera == null)
                return;

            if (aimedInteractable != null)
            {
                string prompt = aimedInteractable.GetInteractionPrompt(this);
                if (!string.IsNullOrEmpty(prompt))
                {
                    GUI.Box(new Rect(Screen.width * 0.5f - 250f, Screen.height * 0.72f, 500f, 34f),
                        prompt);
                }
            }

            GUI.Label(new Rect(16f, 16f, 560f, 72f),
                "WASD 移动  Space 跳跃  E 交互/放置  Q 丢下道具  Tab 切换视角\nR 录制/停止  F 播放/停止残影  1-9 选择录制槽");
            GUI.Label(new Rect(Screen.width * 0.5f - 4f, Screen.height * 0.5f - 10f, 12f, 20f), "+");
        }
    }
}
