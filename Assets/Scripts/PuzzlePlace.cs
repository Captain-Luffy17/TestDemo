using UnityEngine;

namespace YesterdaysMe
{
    [RequireComponent(typeof(Collider))]
    public class PuzzlePlace : MonoBehaviour, IGameplayInteractable
    {
        [SerializeField] private PuzzleItemKind acceptedItem = PuzzleItemKind.Flashlight;
        [SerializeField] private Transform itemAnchor;
        [SerializeField] private LightReceiver flashlightTarget;
        [SerializeField] private bool allowRemoval = true;

        [SerializeField] private string removePrompt = "E：取下道具";
        [SerializeField] private string placePrompt = "E：放置道具";
        private CarryablePuzzleItem placedItem;

        public Transform ItemAnchor => itemAnchor != null ? itemAnchor : transform;
        public LightReceiver FlashlightTarget => flashlightTarget;
        public CarryablePuzzleItem PlacedItem => placedItem;

        public bool Accepts(CarryablePuzzleItem item)
        {
            return item != null && item.ItemKind == acceptedItem;
        }

        // Prefer the selected hand when both hands hold a compatible item.
        public CarryablePuzzleItem FindEquippedItem(PlayerInteractor player)
        {
            if (Accepts(player.HeldItem)) return player.HeldItem;
            var other = player.inventory.hands.Get(!player.RightActive);
            return Accepts(other) ? other : null;
        }

        private void Awake()
        {
            if (itemAnchor == null)
                itemAnchor = transform;
        }

        public string GetInteractionPrompt(PlayerInteractor player)
        {
            if (placedItem != null)
                return allowRemoval ? removePrompt : string.Empty;
            return FindEquippedItem(player) ? placePrompt : string.Empty;
        }

        public void Interact(PlayerInteractor player)
        {
            if (placedItem != null)
            {
                if (allowRemoval)
                    player.TryHold(placedItem);
                return;
            }

            CarryablePuzzleItem item = FindEquippedItem(player);
            if (item == null)
                return;

            Pose origin = player.GetItemVisualPose(item);
            bool right = item == player.RightHandItem;
            if (item.PlaceAt(this))
            {
                placedItem = item;
                player.NotifyItemReleased(item, origin, true, right);
            }
        }

        public void Release(CarryablePuzzleItem item)
        {
            if (placedItem == item)
                placedItem = null;
        }
    }
}

