using UnityEngine;

namespace YesterdaysMe
{
    // Reveals objects only during the Layer2 revisit: the stairs already exist and the ground mirror
    // is put back on its place afterwards. A mirror installed before the stairs appeared
    // (first playthrough) does not reveal them.
    public class StairsMirrorReveal : MonoBehaviour
    {
        [SerializeField] private Transform stairs;
        [SerializeField] private PuzzlePlace mirrorPlace;
        [SerializeField] private GameObject[] targets;
        [SerializeField] private bool requireMirrorPlacedAfterStairs = true;

        private bool stairsSeen;
        private bool mirrorWasPlaced;
        private float stairsSeenAt = -1f;
        private float mirrorPlacedAt = -1f;
        private bool revealed;

        private void Update()
        {
            bool stairsVisible = stairs != null && stairs.gameObject.activeInHierarchy;
            if (stairsVisible && !stairsSeen)
            {
                stairsSeen = true;
                stairsSeenAt = Time.time;
            }

            bool mirrorPlaced = mirrorPlace != null && mirrorPlace.PlacedItem != null;
            if (mirrorPlaced && !mirrorWasPlaced)
                mirrorPlacedAt = Time.time;
            mirrorWasPlaced = mirrorPlaced;

            bool next = stairsVisible && mirrorPlaced;
            if (next && requireMirrorPlacedAfterStairs)
                next = stairsSeen && mirrorPlacedAt >= stairsSeenAt;

            if (next == revealed)
                return;

            revealed = next;
            if (targets == null)
                return;

            foreach (GameObject target in targets)
            {
                if (target != null)
                    target.SetActive(revealed);
            }
        }
    }
}
