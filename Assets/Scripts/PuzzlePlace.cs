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

        private void Awake()
        {
            if (itemAnchor == null)
                itemAnchor = transform;
        }

        public string GetInteractionPrompt(PlayerInteractor player)
        {
            if (placedItem != null)
                return allowRemoval && player.HeldItem == null ? removePrompt : string.Empty;
            if (player.HeldItem == null)
                return string.Empty;
            return player.HeldItem.ItemKind == acceptedItem ? placePrompt : string.Empty;
        }

        public void Interact(PlayerInteractor player)
        {
            if (placedItem != null)
            {
                if (allowRemoval && player.HeldItem == null)
                    placedItem.RemoveFromPlace(player, player.ViewCamera.transform, new Vector3(0.35f, -0.25f, 0.75f));
                return;
            }

            CarryablePuzzleItem item = player.HeldItem;
            if (item == null || item.ItemKind != acceptedItem)
                return;

            if (item.PlaceAt(this))
                placedItem = item;
        }

        public void Release(CarryablePuzzleItem item)
        {
            if (placedItem == item)
                placedItem = null;
        }
    }
}

