using UnityEngine;
using YesterdaysMe.FinalMap;

namespace YesterdaysMe.FinalExterior
{
    [DisallowMultipleComponent]
    public sealed class ReservoirFinaleView : MonoBehaviour
    {
        [SerializeField] private Material duskSky = null;
        private Camera playerView;
        private CharacterController playerController;
        private float indoorSlopeLimit;
        private float indoorStepOffset;
        private bool walkingOutside;

        private void OnEnable() => Camera.onPreCull += KeepOverviewClear;
        private void OnDisable() => Camera.onPreCull -= KeepOverviewClear;

        private void LateUpdate()
        {
            var rig = FinalPlayerRig.Instance;
            if (!rig || !rig.ViewCamera || rig.gameObject.scene != gameObject.scene)
                return;

            if (playerView != rig.ViewCamera)
                AttachToPlayer(rig);

            // Switch movement settings on the surface the player actually lands on.
            if (rig.GroundSurface)
                walkingOutside = rig.GroundSurface.gameObject.layer == gameObject.layer;

            if (playerController)
            {
                float slope = walkingOutside ? Mathf.Max(indoorSlopeLimit, 68f) : indoorSlopeLimit;
                float step = walkingOutside ? Mathf.Max(indoorStepOffset, .43f) : indoorStepOffset;
                if (playerController.slopeLimit != slope) playerController.slopeLimit = slope;
                if (playerController.stepOffset != step) playerController.stepOffset = step;
            }
        }

        private void AttachToPlayer(FinalPlayerRig rig)
        {
            playerView = rig.ViewCamera;
            playerController = rig.GetComponent<CharacterController>();
            if (playerController)
            {
                indoorSlopeLimit = playerController.slopeLimit;
                indoorStepOffset = playerController.stepOffset;
            }
            walkingOutside = false;
            playerView.farClipPlane = Mathf.Max(playerView.farClipPlane, 600f);
            if (duskSky)
            {
                var sky = playerView.GetComponent<Skybox>();
                if (!sky) sky = playerView.gameObject.AddComponent<Skybox>();
                sky.material = duskSky;
                playerView.clearFlags = CameraClearFlags.Skybox;
            }
            if (rig.OverviewCamera) KeepOverviewClear(rig.OverviewCamera);
        }

        private void KeepOverviewClear(Camera camera)
        {
            if (camera.orthographic && camera.cameraType == CameraType.Game && camera.gameObject.scene == gameObject.scene)
                camera.cullingMask &= ~(1 << gameObject.layer);
        }
    }
}
