using UnityEngine;
using YesterdaysMe;

namespace YesterdaysMe.FinalExterior
{
    [DisallowMultipleComponent]
    public sealed class ReservoirFinaleView : MonoBehaviour
    {
        [SerializeField] private Material duskSky;
        [SerializeField] private PlayerController player;
        [SerializeField] private Camera puzzleView;

        private Camera playerView;
        private Skybox playerSky;
        private Material previousSky;
        private bool previousSkyEnabled;
        private bool addedSky;
        private CameraClearFlags previousClear;
        private float previousFarClip;
        private int previousPuzzleMask;

        private void OnEnable()
        {
            if (puzzleView)
            {
                previousPuzzleMask = puzzleView.cullingMask;
                puzzleView.cullingMask &= ~(1 << gameObject.layer);
            }

            if (!player)
                return;

            playerView = player.GetComponentInChildren<Camera>(true);
            if (!playerView || playerView == puzzleView)
            {
                playerView = null;
                return;
            }

            previousFarClip = playerView.farClipPlane;
            playerView.farClipPlane = Mathf.Max(previousFarClip, 600f);
            previousClear = playerView.clearFlags;
            if (duskSky)
            {
                playerSky = playerView.GetComponent<Skybox>();
                addedSky = !playerSky;
                if (addedSky)
                    playerSky = playerView.gameObject.AddComponent<Skybox>();
                previousSky = playerSky.material;
                previousSkyEnabled = playerSky.enabled;
                playerSky.material = duskSky;
                playerSky.enabled = true;
                playerView.clearFlags = CameraClearFlags.Skybox;
            }
        }

        private void OnDisable()
        {
            if (puzzleView)
                puzzleView.cullingMask = previousPuzzleMask;
            if (playerView)
            {
                playerView.farClipPlane = previousFarClip;
                playerView.clearFlags = previousClear;
            }

            if (playerSky)
            {
                if (addedSky)
                    Destroy(playerSky);
                else
                {
                    playerSky.material = previousSky;
                    playerSky.enabled = previousSkyEnabled;
                }
            }
            playerSky = null;
            playerView = null;
        }
    }
}
