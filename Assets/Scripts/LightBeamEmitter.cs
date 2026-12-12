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
        private BeamOptics optics;
        private Collider lampHousing;
        private Collider visualEndTarget;
        private Vector3 visualEndNormal;
        private bool erasedThisFrame;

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
            lampHousing = GetComponent<Collider>();
            if (beamOrigin == null)
            {
                beamOrigin = transform;
                usingDefaultBeamOrigin = true;
            }
            if (beamRenderer == null)
                beamRenderer = GetComponent<LineRenderer>();
            if (beamRenderer) beamRenderer.enabled = false;
        }

        private void Update()
        {
            currentReceivers.Clear();
            beamPoints.Clear();
            visualEndTarget = null;
            visualEndNormal = Vector3.zero;
            erasedThisFrame = false;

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
                        ghost.EraseByLight(hit.point);
                        erasedThisFrame = true;
                        continue;
                    }

                    MirrorSurface mirror = hit.collider.GetComponentInParent<MirrorSurface>();
                    if (mirror != null)
                    {
                        visualEndTarget = hit.collider;
                        visualEndNormal = hit.normal;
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

                    visualEndTarget = hit.collider;
                    visualEndNormal = hit.normal;
                    beamPoints.Add(hit.point);
                    remaining = 0f;
                    continued = true;
                    break;
                }

                if (!continued)
                {
                    visualEndTarget = null;
                    visualEndNormal = Vector3.zero;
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
                // A receiver can be hidden and restored between beam updates, clearing its sources.
                if (receiver != null && receiver.isActiveAndEnabled && !receiver.IsLitBy(this))
                {
                    receiver.SetSource(this, true);
                    if (!litReceivers.Contains(receiver) && puzzleItem && puzzleItem.CurrentPlace && puzzleItem.ItemKind == PuzzleItemKind.Flashlight)
                        DialogueDirector.Current?.Trigger("onReceiverLit");
                }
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
            if (beamRenderer) beamRenderer.enabled = false;
            if (beamPoints.Count < 2) { SetBeamVisible(false); return; }
            if (!optics) optics = BeamOptics.Create(this);
            // Some legacy lamps launch the physics ray half a metre above the mesh.
            // Draw from the lens to the actual first contact. Physics keeps its original launch point.
            Vector3 lens = beamPoints[0];
            if (usingDefaultBeamOrigin && puzzleItem && lampHousing && lampHousing.enabled)
            {
                Bounds housing = lampHousing.bounds;
                Vector3 aim = transform.forward;
                float reach = Vector3.Dot(new Vector3(Mathf.Abs(aim.x), Mathf.Abs(aim.y), Mathf.Abs(aim.z)), housing.extents);
                lens = housing.center + aim * Mathf.Min(reach, .22f);
            }
            optics.Show(beamPoints, lens, visualEndTarget, visualEndNormal, erasedThisFrame);
        }

        private void SetBeamVisible(bool visible)
        {
            if (beamRenderer) beamRenderer.enabled = false;
            if (!visible && optics) optics.Extinguish();
        }

        private void OnDisable()
        {
            ClearOldReceivers();
            SetBeamVisible(false);
        }
    }
}
