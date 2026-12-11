using UnityEngine;

namespace YesterdaysMe
{
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 8f;
        [SerializeField] private float jumpForce = 6f;
        [SerializeField] private float groundRayLength = 0.18f;
        [SerializeField] private float maxStepHeight = 0.35f;
        [SerializeField] private LayerMask groundMask;
        [Header("View")]
        [SerializeField] private KeyCode viewToggleKey = KeyCode.Tab;
        [SerializeField] private Camera observationCamera;
        [SerializeField] private bool startInThirdPerson = false;

        private Rigidbody body;
        private Vector3 initialPosition;
        private Quaternion initialRotation;
        private bool inputEnabled = false;
        private bool endingInputLocked;
        private bool jumpRequested;
        private Camera firstPersonCamera;
        private Camera thirdPersonCamera;
        private AudioListener firstPersonAudio;
        private AudioListener thirdPersonAudio;
        private MouseLook firstPersonMouseLook;
        private bool firstPersonActive;

        internal Vector3 MovementIntent { get; private set; }
        internal int JumpSequence { get; private set; }
        internal float MoveSpeed => moveSpeed;
#if UNITY_EDITOR
        public Vector2? PreviewInput { get; set; }
        public Camera PreviewObservationCamera => thirdPersonCamera;
        public void SetPreviewView(bool firstPerson) => SetView(firstPerson);
        public void PreviewJump() => RequestJump();
        public bool ShowBodyInPreview { get; set; }
#endif

        private void Start()
        {
            if (TianCharacterMotion.IsFinalScene(gameObject) && GetComponent<GhostPlayback>() == null)
                gameObject.AddComponent<TianCharacterMotion>();
        }

        public bool IsFirstPersonActive => firstPersonActive;

        internal AudioListener SceneAudioListener => firstPersonAudio != null ? firstPersonAudio : thirdPersonAudio;

        public Camera EndingOverviewCamera => thirdPersonCamera;

        public void SetEndingInputLock(bool locked)
        {
            endingInputLocked = locked;
            jumpRequested = false;
            if (locked)
            {
                SetView(false);
                inputEnabled = false;
            }
            else inputEnabled = firstPersonActive;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            initialPosition = transform.position;
            initialRotation = transform.rotation;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            thirdPersonCamera = observationCamera != null ? observationCamera : Camera.main;
            foreach (Camera candidate in GetComponentsInChildren<Camera>(true))
            {
                if (candidate != thirdPersonCamera)
                {
                    firstPersonCamera = candidate;
                    break;
                }
            }
            if (firstPersonCamera != null)
            {
                firstPersonAudio = firstPersonCamera.GetComponent<AudioListener>();
                firstPersonMouseLook = firstPersonCamera.GetComponent<MouseLook>();
            }
            if (thirdPersonCamera != null)
                thirdPersonAudio = thirdPersonCamera.GetComponent<AudioListener>();
            SetView(!startInThirdPerson);

            // Install fall recovery on the real player instance; the scene-loaded hook
            // can run before a player prefab has been spawned.
            if (!GetComponent<YesterdaysMe.SignalLostDeath>())
                gameObject.AddComponent<YesterdaysMe.SignalLostDeath>();
        }

        private void Update()
        {
            if (MistInterface.Blocked || endingInputLocked) return;
            if (Input.GetKeyDown(viewToggleKey))
                SetView(!firstPersonActive);
            if (!inputEnabled)
                return;
            if (!DialogueDirector.OwnsSpace && Input.GetKeyDown(KeyCode.Space))
                RequestJump();
        }

        private void RequestJump()
        {
            if (inputEnabled && IsGrounded())
                jumpRequested = true;
        }

        private void SetView(bool useFirstPerson)
        {
            firstPersonActive = useFirstPerson && firstPersonCamera != null;
            // Third-person is an observation mode; player input resumes in first-person.
            inputEnabled = firstPersonActive;
            jumpRequested = false;
            if (firstPersonCamera != null)
            {
                firstPersonCamera.enabled = firstPersonActive;
                if (firstPersonAudio != null) firstPersonAudio.enabled = FinalSceneAudio.IsFinalScene(gameObject.scene) || firstPersonActive;
                if (firstPersonMouseLook != null) firstPersonMouseLook.enabled = firstPersonActive;
            }
            if (thirdPersonCamera != null)
            {
                thirdPersonCamera.enabled = !firstPersonActive;
                if (thirdPersonAudio != null) thirdPersonAudio.enabled = FinalSceneAudio.IsFinalScene(gameObject.scene)
                    ? firstPersonAudio == null : !firstPersonActive;
            }
        }

        private void FixedUpdate()
        {
            if (!inputEnabled)
            {
                MovementIntent = Vector3.zero;
                body.velocity = new Vector3(0f, body.velocity.y, 0f);
                return;
            }

            float horizontal = Input.GetAxisRaw("Horizontal");
            float depth = Input.GetAxisRaw("Vertical");
#if UNITY_EDITOR
            if (PreviewInput.HasValue)
            {
                horizontal = PreviewInput.Value.x;
                depth = PreviewInput.Value.y;
            }
#endif
            Vector3 input = new Vector3(horizontal, 0f, depth);
            Camera viewCamera = firstPersonActive && firstPersonCamera != null ? firstPersonCamera : thirdPersonCamera;
            if (viewCamera != null)
            {
                Vector3 forward = Vector3.ProjectOnPlane(viewCamera.transform.forward, Vector3.up).normalized;
                Vector3 right = Vector3.ProjectOnPlane(viewCamera.transform.right, Vector3.up).normalized;
                input = right * horizontal + forward * depth;
            }
            Vector3 planarVelocity = input.sqrMagnitude > 1f ? input.normalized * moveSpeed : input * moveSpeed;
            MovementIntent = planarVelocity;
            body.velocity = new Vector3(planarVelocity.x, body.velocity.y, planarVelocity.z);
            TryStepUp(planarVelocity);
            if (jumpRequested)
            {
                jumpRequested = false;
                body.velocity = new Vector3(body.velocity.x, 0f, body.velocity.z);
                ++JumpSequence;
                body.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            }
        }

        // Rigidbody characters cannot climb the low ledge of an UpPlate on their own.
        private void TryStepUp(Vector3 planarVelocity)
        {
            if (!inputEnabled || planarVelocity.sqrMagnitude < 0.01f || !IsGrounded())
                return;

            CapsuleCollider capsule = GetComponent<CapsuleCollider>();
            if (capsule == null)
                return;

            Vector3 direction = new Vector3(planarVelocity.x, 0f, planarVelocity.z).normalized;
            float feetY = body.position.y - capsule.bounds.extents.y;
            Vector3 probeOrigin = new Vector3(body.position.x, feetY + 0.1f, body.position.z) +
                direction * (capsule.radius * 0.9f);

            if (!Physics.Raycast(probeOrigin, direction, out RaycastHit blocker, capsule.radius * 0.5f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return;

            if (blocker.collider == null || blocker.collider.transform.IsChildOf(transform) ||
                blocker.collider.GetComponentInParent<GhostPlayback>() != null || blocker.normal.y > 0.35f)
                return;

            Vector3 topProbeOrigin = new Vector3(blocker.point.x, feetY + maxStepHeight + 0.15f, blocker.point.z) +
                direction * 0.2f;
            if (!Physics.Raycast(topProbeOrigin, Vector3.down, out RaycastHit ledge, maxStepHeight + 0.3f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return;

            float stepHeight = ledge.point.y - feetY;
            if (stepHeight <= 0.02f || stepHeight > maxStepHeight)
                return;

            body.position += Vector3.up * (stepHeight + 0.02f);
        }

        public bool IsGrounded() => TryGetGround(out _);

        internal bool TryGetGround(out RaycastHit hit)
        {
            CapsuleCollider capsule = GetComponent<CapsuleCollider>();
            float radius = capsule != null ? Mathf.Max(0.1f, capsule.radius * 0.85f) : 0.25f;
            float distance = capsule != null
                ? capsule.bounds.extents.y - radius + groundRayLength
                : groundRayLength;
            Vector3 origin = capsule != null ? capsule.bounds.center : transform.position;
            return Physics.SphereCast(origin, radius, Vector3.down, out hit, distance, groundMask,
                QueryTriggerInteraction.Ignore);
        }

        public void SetInputEnabled(bool enabled)
        {
            inputEnabled = enabled;
        }

        public void ResetState()
        {
            body.position = initialPosition;
            body.rotation = initialRotation;
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            GetComponent<TianCharacterMotion>()?.ResetMotion();
            inputEnabled = firstPersonActive;
        }
    }
}

