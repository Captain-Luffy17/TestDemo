using UnityEngine;

namespace YesterdaysMe
{
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 8f;
        [SerializeField] private float jumpForce = 12f;
        [SerializeField] private float groundRayLength = 0.18f;
        [SerializeField] private LayerMask groundMask;
        [Header("View")]
        [SerializeField] private KeyCode viewToggleKey = KeyCode.E;
        [SerializeField] private bool startInThirdPerson = false;

        private Rigidbody body;
        private Vector3 initialPosition;
        private Quaternion initialRotation;
        private bool inputEnabled = false;
        private bool jumpRequested;
        private Camera firstPersonCamera;
        private Camera thirdPersonCamera;
        private AudioListener firstPersonAudio;
        private AudioListener thirdPersonAudio;
        private MouseLook firstPersonMouseLook;
        private bool firstPersonActive;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            initialPosition = transform.position;
            initialRotation = transform.rotation;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            thirdPersonCamera = Camera.main;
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
            // Always begin in first-person so startup movement is deterministic.
            SetView(true);
        }

        private void Update()
        {
            if (Input.GetKeyDown(viewToggleKey))
                SetView(!firstPersonActive);
            if (!inputEnabled)
                return;
            if (Input.GetKeyDown(KeyCode.Space) && IsGrounded())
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
                if (firstPersonAudio != null) firstPersonAudio.enabled = firstPersonActive;
                if (firstPersonMouseLook != null) firstPersonMouseLook.enabled = firstPersonActive;
            }
            if (thirdPersonCamera != null)
            {
                thirdPersonCamera.enabled = !firstPersonActive;
                if (thirdPersonAudio != null) thirdPersonAudio.enabled = !firstPersonActive;
            }
        }

        private void FixedUpdate()
        {
            if (!inputEnabled)
            {
                body.velocity = new Vector3(0f, body.velocity.y, 0f);
                return;
            }

            float horizontal = Input.GetAxisRaw("Horizontal");
            float depth = Input.GetAxisRaw("Vertical");
            Vector3 input = new Vector3(horizontal, 0f, depth);
            Camera viewCamera = firstPersonActive && firstPersonCamera != null ? firstPersonCamera : Camera.main;
            if (viewCamera != null)
            {
                Vector3 forward = Vector3.ProjectOnPlane(viewCamera.transform.forward, Vector3.up).normalized;
                Vector3 right = Vector3.ProjectOnPlane(viewCamera.transform.right, Vector3.up).normalized;
                input = right * horizontal + forward * depth;
            }
            Vector3 planarVelocity = input.sqrMagnitude > 1f ? input.normalized * moveSpeed : input * moveSpeed;
            body.velocity = new Vector3(planarVelocity.x, body.velocity.y, planarVelocity.z);
            if (jumpRequested)
            {
                jumpRequested = false;
                body.velocity = new Vector3(body.velocity.x, 0f, 0f);
                body.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            }
        }

        public bool IsGrounded()
        {
            return Physics.Raycast(transform.position, Vector3.down, groundRayLength, groundMask, QueryTriggerInteraction.Ignore);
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
            inputEnabled = true;
        }
    }
}
