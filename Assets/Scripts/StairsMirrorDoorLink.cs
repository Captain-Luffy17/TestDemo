using UnityEngine;

namespace YesterdaysMe
{
    // Opens a door once the stairs exist and a mirror is back on its place.
    public class StairsMirrorDoorLink : MonoBehaviour
    {
        [SerializeField] private PuzzlePlace mirrorPlace;
        [SerializeField] private Transform stairs;
        [SerializeField] private DoorMover door;

        private void Update()
        {
            bool stairsVisible = stairs == null || stairs.gameObject.activeInHierarchy;
            bool mirrorPlaced = mirrorPlace != null && mirrorPlace.PlacedItem != null;
            if (door != null)
                door.SetOpen(stairsVisible && mirrorPlaced);
        }
    }
}
