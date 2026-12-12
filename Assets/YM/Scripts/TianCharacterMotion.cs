using UnityEngine;
using YesterdaysMe.Game;

namespace YesterdaysMe
{
    public struct TianMotionFrame
    {
        public float phase, turnPhase, turnRate, stop, airAge, landAge, verticalSpeed;
        public Vector2 localVelocity;
        internal TianReplayItemFrame flashlight, mirror, rightMirror;
        public int jumpSequence;
        public bool grounded;

        public static TianMotionFrame Idle => new TianMotionFrame { stop = -1f, airAge = -1f, landAge = -1f };

        public static TianMotionFrame Interpolate(TianMotionFrame a, TianMotionFrame b, float t)
        {
            var result = t < .5f ? a : b;
            result.phase = Mathf.Lerp(a.phase, b.phase, t);
            result.turnPhase = Mathf.Lerp(a.turnPhase, b.turnPhase, t);
            result.turnRate = Mathf.Lerp(a.turnRate, b.turnRate, t);
            result.localVelocity = Vector2.Lerp(a.localVelocity, b.localVelocity, t);
            result.verticalSpeed = Mathf.Lerp(a.verticalSpeed, b.verticalSpeed, t);
            // Item changes belong to the recorded frame where the interaction completed.
            result.flashlight = TianReplayItemFrame.Interpolate(a.flashlight, b.flashlight, t);
            result.mirror = TianReplayItemFrame.Interpolate(a.mirror, b.mirror, t);
            result.rightMirror = TianReplayItemFrame.Interpolate(a.rightMirror, b.rightMirror, t);
            return result;
        }
    }

    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class TianCharacterMotion : MonoBehaviour
    {
        private const float WalkSpeed = 1.1f;
        private const float StopDuration = .30f;
        private GhostPlaybackMotion visual;
        private TianInteractionMotion interactions;
        private TianFirstPersonArms firstPerson;
        private TianReplayCarry replayCarry;
        private SkinnedMeshRenderer skin;
        private Renderer placeholder;
        private Material playerMaterial, shadowMaterial;
        private Mesh paintedMesh, shadowMesh;
        private Transform feet;
        private CapsuleCollider capsule;
        private Rigidbody body;
        private PlayerController player;
        private GhostPlayback ghost;
        private TianMotionFrame motion = TianMotionFrame.Idle;
        private Vector3 lastPosition;
        private float lastYaw, boxWeight;
        private Collider contactBox;
        private BoxBrace brace;
        private Vector3 boxFace;
        private float contactTime = float.NegativeInfinity;

        public TianMotionFrame Motion => interactions.CaptureCarry(motion);
        public bool IsReady => visual != null;
#if UNITY_EDITOR
        public float PreviewBoxBlend => boxWeight;
        public float PreviewFootBlend => interactions?.FootWeight ?? 0f;
        public float PreviewHandBlend => interactions?.HandWeight ?? 0f;
        public float PreviewMirrorHands => interactions?.MirrorWeight ?? 0f;
        public bool PreviewFirstPersonBothHands => firstPerson?.HandsVisible == true;
        public bool PreviewFirstPersonRightHand => firstPerson?.RightVisible == true;
        public float PreviewFirstPersonPalmError => firstPerson?.PalmError ?? 0f;
        public float PreviewPushWristBend => firstPerson?.PushWristBend ?? 0f;
        public Vector3 PreviewLeftGripViewport => firstPerson?.LeftViewport ?? Vector3.zero;
        public Vector3 PreviewRightGripViewport => firstPerson?.RightViewport ?? Vector3.zero;
        public Material PreviewArmMaterial => firstPerson?.VisibleRightMaterial;
        public Transform PreviewReplayFlashlight => replayCarry?.VisibleFlashlight;
        public Transform PreviewReplayMirror => replayCarry?.VisibleMirror;
        public float PreviewReplayFlashlightReach => replayCarry?.FlashlightReach ?? 0f;
        public float PreviewReplayMirrorReach => replayCarry?.MirrorReach ?? 0f;
        public bool PreviewPaintedArm => firstPerson?.PaintedArmVisible == true;
        public bool PreviewPaintedBody => skin != null && skin.enabled && paintedMesh != null &&
            skin.sharedMesh == paintedMesh;
        public Material PreviewBodyMaterial => skin != null && skin.enabled ? skin.sharedMaterial : null;
#endif

        internal static bool IsFinalScene(GameObject actor) => actor.scene.name == "TestFinalScene";

        private void Start()
        {
            player = GetComponent<PlayerController>();
            ghost = GetComponent<GhostPlayback>();
            if (ghost != null)
                player = null;
            interactions = new TianInteractionMotion(player != null ? GetComponent<PlayerInteractor>() : null);
            capsule = GetComponent<CapsuleCollider>();
            body = GetComponent<Rigidbody>();
            placeholder = GetComponent<Renderer>();
            feet = new GameObject("ModelB Feet").transform;
            feet.SetParent(transform, false);
            feet.gameObject.layer = gameObject.layer;
            feet.localPosition = capsule.center - Vector3.up * (capsule.height * .5f);
            if (!GhostPlaybackMotion.TryCreate(feet, out visual))
            {
                Destroy(feet.gameObject);
                Debug.LogError("ModelB motion assets could not be loaded.", this);
                return;
            }
            skin = visual.GetComponent<SkinnedMeshRenderer>();
            skin.gameObject.layer = gameObject.layer;
            shadowMaterial = skin.sharedMaterial;
            shadowMesh = skin.sharedMesh;
            if (ghost != null)
                replayCarry = new TianReplayCarry(feet, shadowMaterial);
            if (player != null)
            {
                playerMaterial = new Material(skin.sharedMaterial) { name = "ModelB Player" };
                playerMaterial.SetOverrideTag("RenderType", "Opaque");
                playerMaterial.SetFloat("_Mode", 0f);
                playerMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                playerMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                playerMaterial.SetInt("_ZWrite", 1);
                playerMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                playerMaterial.DisableKeyword("_EMISSION");
                playerMaterial.SetFloat("_Metallic", .02f);
                playerMaterial.SetFloat("_Glossiness", .20f);
                playerMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;
                firstPerson = TianFirstPersonArms.Create(GetComponent<PlayerInteractor>()?.ViewCamera, playerMaterial);
                ConfigurePaintedPlayer();
                ApplyPlayerAppearance();
            }
            ResetMotion();
        }

        private void OnDestroy()
        {
            if (playerMaterial != null)
                Destroy(playerMaterial);
        }

        internal void ResetMotion()
        {
            lastPosition = body != null ? body.position : transform.position;
            lastYaw = transform.eulerAngles.y;
            motion = TianMotionFrame.Idle;
            boxWeight = 0f;
            contactTime = float.NegativeInfinity;
            contactBox = null;
            interactions?.Reset();
            replayCarry?.Reset();
        }

        internal void LiftItem(CarryablePuzzleItem lamp, Pose origin, bool right) => interactions?.Lift(lamp, origin, right);

        internal void ReleaseItem(CarryablePuzzleItem lamp, Pose from, bool placed, bool right) =>
            interactions?.Release(from, lamp, placed, right);

        internal void TrackPlate(PressurePlateSwitch plate, bool occupied) => interactions?.TrackPlate(plate, occupied);

        private void FixedUpdate()
        {
            if (player == null || visual == null)
                return;

            float dt = Time.fixedDeltaTime;
            Vector3 displacement = body.position - lastPosition;
            lastPosition = body.position;
            float yaw = transform.eulerAngles.y;
            float turn = Mathf.DeltaAngle(lastYaw, yaw);
            lastYaw = yaw;
            if (displacement.sqrMagnitude > 1f)
            {
                motion = TianMotionFrame.Idle;
                return;
            }

            Vector3 local = Quaternion.Inverse(Quaternion.Euler(0f, yaw, 0f)) * displacement / dt;
            Vector2 velocity = Vector2.ClampMagnitude(new Vector2(local.x, local.z), player.MoveSpeed);
            float previousSpeed = motion.localVelocity.magnitude;
            motion.localVelocity = Vector2.Lerp(motion.localVelocity, velocity, 1f - Mathf.Exp(-dt / .075f));
            motion.turnRate = Mathf.Lerp(motion.turnRate, turn / dt, 1f - Mathf.Exp(-dt / .065f));
            motion.turnPhase += Mathf.Abs(turn) / 100f;
            motion.verticalSpeed = body.velocity.y;
            bool launched = motion.jumpSequence != player.JumpSequence;
            motion.jumpSequence = player.JumpSequence;
            motion.grounded = !launched && body.velocity.y <= .25f && player.IsGrounded();
            if (motion.grounded)
            {
                if (motion.airAge > .10f)
                    motion.landAge = 0f;
                else if (motion.landAge >= 0f)
                    motion.landAge += dt;
                motion.airAge = -1f;
            }
            else
            {
                motion.airAge = Mathf.Max(0f, motion.airAge + dt);
                motion.landAge = -1f;
            }

            if (motion.grounded && velocity.magnitude < .08f)
            {
                if (motion.stop >= 0f)
                    motion.stop = Mathf.Min(1f, motion.stop + dt / StopDuration);
                else if (previousSpeed > .64f * player.MoveSpeed)
                    motion.stop = 0f;
            }
            else
                motion.stop = -1f;

            if (motion.grounded && motion.stop < 0f)
                motion.phase += dt * visual.Cadence(motion.localVelocity.magnitude, WalkSpeed, player.MoveSpeed, motion.localVelocity);
        }

        private void LateUpdate()
        {
            if (visual == null)
                return;

            bool active = ghost == null || ghost.IsPlaybackActive;
            if (placeholder != null)
                placeholder.enabled = false;

            bool showPlayer = player != null && !player.IsFirstPersonActive;
#if UNITY_EDITOR
            showPlayer |= player != null && player.ShowBodyInPreview;
#endif
            skin.enabled = active && (ghost != null || showPlayer);
            if (player != null)
                ApplyPlayerAppearance();
            firstPerson?.Begin(active && player != null && player.IsFirstPersonActive && !showPlayer);
            if (!active)
                return;

            bool replaying = ghost != null;
            TianMotionFrame state = replaying ? ghost.CurrentMotion : motion;
            float time = replaying ? ghost.MotionTime : Time.time;
            float runSpeed = replaying ? ghost.SourceMoveSpeed : player.MoveSpeed;
            float jumpTime = 0f;
            float jumpWeight = 0f;
            if (replaying)
                ghost.GetJumpPose(out jumpTime, out jumpWeight);

            bool touching = TryGetBoxTargets(out Vector3 left, out Vector3 right, out Vector3 towardBox);
            boxWeight = Mathf.MoveTowards(boxWeight, touching ? 1f : 0f, Time.deltaTime / (touching ? .14f : .18f));
            float blend = Mathf.SmoothStep(0f, 1f, boxWeight);
            feet.localRotation = Quaternion.identity;
            if (blend > 0f && towardBox.sqrMagnitude > .0001f)
                feet.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(towardBox), .78f * blend);
            float speed = state.localVelocity.magnitude;
            visual.Sample(time, state.phase, speed, WalkSpeed, runSpeed, state.stop, state.localVelocity,
                state.turnPhase, state.turnRate, state.airAge, state.landAge, state.verticalSpeed, jumpTime, jumpWeight);
            if (blend > 0f && towardBox.sqrMagnitude > .0001f)
                visual.ApplyBoxContact(left, right, towardBox, blend);
            firstPerson?.Push(left, right, towardBox, blend);
            interactions.Apply(visual, feet, showPlayer, firstPerson, speed, state.airAge >= .08f);
            replayCarry?.Apply(state, visual, time, speed);
        }

        private void ConfigurePaintedPlayer()
        {
            const string folder = "GhostLocomotion/";
            Mesh bodyMesh = Resources.Load<Mesh>(folder + "ModelB_PaintedBody");
            Texture2D albedo = Resources.Load<Texture2D>(folder + "ModelB_PaintedColor");
            if (bodyMesh == null || albedo == null || (firstPerson != null && !firstPerson.HasPaintedMeshes))
            {
                Debug.LogError("The painted ModelB geometry or textures could not be loaded.", this);
                playerMaterial.color = new Color(.37f, .52f, .55f);
                return;
            }

            paintedMesh = bodyMesh;
            playerMaterial.color = Color.white;
            playerMaterial.mainTexture = albedo;
            // A small albedo-based light floor keeps the painted fabric readable in unlit areas.
            // Using the same map keeps the team's original skin, hair and fabric colors.
            playerMaterial.EnableKeyword("_EMISSION");
            playerMaterial.SetTexture("_EmissionMap", albedo);
            playerMaterial.SetColor("_EmissionColor", Color.white * .38f);
            Texture2D normal = Resources.Load<Texture2D>(folder + "ModelB_PaintedNormal");
            if (normal != null)
            {
                playerMaterial.EnableKeyword("_NORMALMAP");
                playerMaterial.SetTexture("_BumpMap", normal);
                playerMaterial.SetFloat("_BumpScale", .55f);
            }
        }

        private void ApplyPlayerAppearance()
        {
            PlaybackManager playback = PlaybackManager.Instance;
            bool shadow = playback != null && playback.State == PlaybackState.Recording;
            Material appearance = shadow ? shadowMaterial : playerMaterial;
            if (skin.sharedMaterial == appearance)
                return;

            bool painted = !shadow && paintedMesh != null;
            skin.sharedMesh = painted ? paintedMesh : shadowMesh;
            skin.sharedMaterial = appearance;
            firstPerson?.SetAppearance(appearance, painted);
        }

        private void OnCollisionEnter(Collision collision) => ReadBoxContact(collision);
        private void OnCollisionStay(Collision collision) => ReadBoxContact(collision);

        private void ReadBoxContact(Collision collision)
        {
            if (collision.collider == null || !collision.collider.TryGetComponent(out BoxBrace box))
                return;

            for (int i = 0; i < collision.contactCount; i++)
            {
                ContactPoint hit = collision.GetContact(i);
                if (Vector3.Dot(hit.normal, box.OutboundDirection) > -.75f)
                    continue;

                contactBox = collision.collider;
                brace = box;
                boxFace = -box.OutboundDirection;
                contactTime = Time.fixedTime;
                return;
            }
        }

        private bool TryGetBoxTargets(out Vector3 left, out Vector3 right, out Vector3 towardBox)
        {
            left = right = towardBox = Vector3.zero;
            if (contactBox == null)
                return false;

            towardBox = -boxFace;
            Bounds bounds = contactBox.bounds;
            Vector3 side = Vector3.Cross(Vector3.up, towardBox);
            Vector3 center = bounds.center;
            center.x += boxFace.x * (bounds.extents.x + .035f);
            center.y = Mathf.Clamp(feet.position.y + .94f, bounds.min.y + .18f, bounds.max.y - .09f);
            float spread = Mathf.Min(.19f, bounds.extents.z * .54f);
            center.z = Mathf.Clamp(transform.position.z, bounds.min.z + spread + .025f, bounds.max.z - spread - .025f);
            left = center - side * spread;
            right = center + side * spread;

            bool near = Time.fixedTime - contactTime <= .085f &&
                Mathf.Abs(transform.position.x - center.x) < capsule.radius + .13f &&
                Mathf.Abs(transform.position.z - center.z) < .36f;
            if (!near)
                return false;
            if (ghost != null)
                return ghost.IsPlaybackActive && brace.Displacement > .035f;

            return Vector3.Dot(player.MovementIntent, towardBox) > .15f;
        }
    }
}
