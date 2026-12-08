using System.Collections.Generic;
using UnityEngine;

namespace YesterdaysMe
{
    public class LightBeamEmitter : MonoBehaviour
    {
        [SerializeField] private Transform beamOrigin;
        [SerializeField] private LineRenderer beamRenderer;
        [SerializeField] private float maximumDistance = 80f;
        [SerializeField] private int maximumReflections = 4;

        private readonly HashSet<LightReceiver> litReceivers = new HashSet<LightReceiver>();
        private readonly HashSet<LightReceiver> currentReceivers = new HashSet<LightReceiver>();
        private readonly List<Vector3> beamPoints = new List<Vector3>();
        private CarryablePuzzleItem puzzleItem;
        private bool usingDefaultBeamOrigin;

        public void AimAt(LightReceiver target)
        {
            if (target == null)
                return;

            Collider targetCollider = target.GetComponent<Collider>();
            Vector3 targetPosition = targetCollider != null
                ? targetCollider.bounds.center
                : target.transform.position;
            Vector3 origin = beamOrigin.position;
            if (usingDefaultBeamOrigin)
                origin += Vector3.up * 0.5f;

            Vector3 direction = targetPosition - origin;
            if (direction.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        }

        private void Awake()
        {
            puzzleItem = GetComponent<CarryablePuzzleItem>();
            if (beamOrigin == null)
            {
                beamOrigin = transform;
                usingDefaultBeamOrigin = true;
            }
            if (beamRenderer == null)
                beamRenderer = GetComponent<LineRenderer>();
        }

        private void Update()
        {
            currentReceivers.Clear();
            beamPoints.Clear();

            if (puzzleItem != null && (puzzleItem.IsCarried || puzzleItem.CurrentPlace == null))
            {
                ClearOldReceivers();
                SetBeamVisible(false);
                return;
            }

            PowerVisibilityTarget visibility = GetComponent<PowerVisibilityTarget>();
            if (visibility != null && !visibility.IsVisible)
            {
                ClearOldReceivers();
                SetBeamVisible(false);
                return;
            }

            // Bridge and sliding-stand mounts keep the direction they were installed with.
            if (puzzleItem != null && puzzleItem.CurrentPlace != null &&
                puzzleItem.CurrentPlace.GetComponentInParent<BridgeMover>() == null &&
                puzzleItem.CurrentPlace.GetComponentInParent<MovingPuzzlePlace>() == null)
                AimAt(puzzleItem.CurrentPlace.FlashlightTarget);

            Vector3 origin = beamOrigin.position;
            if (usingDefaultBeamOrigin)
                origin += Vector3.up * 0.5f;
            Vector3 direction = transform.forward;
            float remaining = maximumDistance;
            beamPoints.Add(origin);

            for (int reflection = 0; reflection <= maximumReflections && remaining > 0.05f; reflection++)
            {
                RaycastHit[] hits = Physics.RaycastAll(origin, direction, remaining,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                bool continued = false;

                for (int hitIndex = 0; hitIndex < hits.Length; hitIndex++)
                {
                    RaycastHit hit = hits[hitIndex];
                    if (hit.collider == null || hit.transform == transform || hit.transform.IsChildOf(transform))
                        continue;

                    if (hit.collider.GetComponent<PuzzlePlace>() != null)
                        continue;

                    // A receiver or mirror mounted on a bridge/platform still interacts with the beam;
                    // only the structure itself lets light through.
                    if (hit.collider.GetComponentInParent<LightReceiver>() == null &&
                        hit.collider.GetComponentInParent<MirrorSurface>() == null &&
                        (hit.collider.GetComponentInParent<BridgeMover>() != null ||
                         hit.collider.GetComponentInParent<MovingPlatform>() != null))
                        continue;

                    if (IsPlane(hit.collider))
                        continue;

                    GhostPlayback ghost = hit.collider.GetComponentInParent<GhostPlayback>();
                    if (ghost != null && ghost.IsPlaybackActive)
                    {
                        ghost.EraseByLight();
                        continue;
                    }

                    MirrorSurface mirror = hit.collider.GetComponentInParent<MirrorSurface>();
                    if (mirror != null)
                    {
                        if (!mirror.IsInstalled)
                        {
                            beamPoints.Add(hit.point);
                            remaining = 0f;
                            continued = true;
                            break;
                        }

                        beamPoints.Add(hit.point);
                        remaining -= hit.distance;
                        direction = mirror.Reflect(direction);
                        origin = hit.point + direction * 0.025f;
                        continued = true;
                        break;
                    }

                    LightReceiver receiver = hit.collider.GetComponentInParent<LightReceiver>();
                    if (receiver != null)
                    {
                        // A mirror mounted on the receiver stand must not cut the receiver's power:
                        // the beam still powers the receiver and reflects further on.
                        currentReceivers.Add(receiver);
                        if (HasInstalledMirrorBehindReceiver(hits, hitIndex))
                            continue;
                    }

                    beamPoints.Add(hit.point);
                    remaining = 0f;
                    continued = true;
                    break;
                }

                if (!continued)
                {
                    beamPoints.Add(origin + direction * remaining);
                    break;
                }
            }

            foreach (LightReceiver receiver in litReceivers)
            {
                if (receiver != null && !currentReceivers.Contains(receiver))
                    receiver.SetSource(this, false);
            }

            foreach (LightReceiver receiver in currentReceivers)
            {
                if (receiver != null && !litReceivers.Contains(receiver))
                    receiver.SetSource(this, true);
            }

            litReceivers.Clear();
            litReceivers.UnionWith(currentReceivers);
            UpdateBeamRenderer();
        }

        // Only Plane geometry lets the beam through; every other collider blocks it.
        private static bool IsPlane(Collider collider)
        {
            for (Transform current = collider.transform; current != null; current = current.parent)
            {
                if (current.name.StartsWith("Plane"))
                    return true;
            }

            return false;
        }

        private static bool HasInstalledMirrorBehindReceiver(RaycastHit[] hits, int receiverHitIndex)
        {
            // Mirrors mounted on the same stand as a receiver sit slightly behind it.
            const float overlapDistance = 1.2f;
            float receiverDistance = hits[receiverHitIndex].distance;

            for (int i = receiverHitIndex + 1; i < hits.Length; i++)
            {
                if (hits[i].distance - receiverDistance > overlapDistance)
                    return false;
                if (hits[i].collider == null)
                    continue;

                MirrorSurface mirror = hits[i].collider.GetComponentInParent<MirrorSurface>();
                if (mirror != null && mirror.IsInstalled)
                    return true;
            }

            return false;
        }

        private void ClearOldReceivers()
        {
            foreach (LightReceiver receiver in litReceivers)
            {
                if (receiver != null)
                    receiver.SetSource(this, false);
            }
            litReceivers.Clear();
        }

        private void UpdateBeamRenderer()
        {
            if (beamRenderer == null)
                return;

            beamRenderer.positionCount = beamPoints.Count;
            if (beamPoints.Count > 0)
                beamRenderer.SetPositions(beamPoints.ToArray());
            SetBeamVisible(beamPoints.Count > 1);
        }

        private void SetBeamVisible(bool visible)
        {
            if (beamRenderer != null)
                beamRenderer.enabled = visible;
        }

        private void OnDisable()
        {
            ClearOldReceivers();
            SetBeamVisible(false);
        }
    }
}
