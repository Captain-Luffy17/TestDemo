using UnityEngine;

public class MouseLook : MonoBehaviour
{
    public static MouseLook instance;

    [Header("Settings")]
    public Vector2 clampInDegrees = new Vector2(360, 180);
    public bool lockCursor = true;
    [Space]
    private Vector2 sensitivity = new Vector2(2, 2);
    [Space]
    public Vector2 smoothing = new Vector2(3, 3);

    [Header("First Person")]
    public GameObject characterBody;

    private Vector3 targetDirection;
    private Vector3 targetCharacterDirection;

    private Vector2 _mouseAbsolute;
    private Vector2 _smoothMouse;

    private Vector2 mouseDelta;
    private float pitch;
    private float yaw;

    [HideInInspector]
    public bool scoped;

    void Start()
    {
        instance = this;

        // Set target direction to the camera's initial orientation.
        targetDirection = transform.localRotation.eulerAngles;
        pitch = NormalizeAngle(targetDirection.x);
        yaw = targetDirection.y;

        // Set target direction for the character body to its inital state.
        if (characterBody)
            targetCharacterDirection = characterBody.transform.localRotation.eulerAngles;
        
        if (lockCursor && !YesterdaysMe.MistInterface.Blocked)
            LockCursor();

    }

    public void LockCursor()
    {
        // make the cursor hidden and locked
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void OnEnable()
    {
        if (lockCursor && !YesterdaysMe.MistInterface.Blocked)
            LockCursor();
    }

    void Update()
    {
        if (YesterdaysMe.MistInterface.Blocked) return;
        // Allow the script to clamp based on a desired target value.
        var targetOrientation = Quaternion.Euler(targetDirection);
        var targetCharacterOrientation = Quaternion.Euler(targetCharacterDirection);

        // Get raw mouse input for a cleaner reading on more sensitive mice.
        mouseDelta = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));

        // Scale input against the sensitivity setting and multiply that against the smoothing value.
        mouseDelta = Vector2.Scale(mouseDelta, new Vector2(sensitivity.x * smoothing.x, sensitivity.y * smoothing.y));

        // Interpolate mouse movement over time to apply smoothing delta.
        _smoothMouse.x = Mathf.Lerp(_smoothMouse.x, mouseDelta.x, 1f / smoothing.x);
        _smoothMouse.y = Mathf.Lerp(_smoothMouse.y, mouseDelta.y, 1f / smoothing.y);

        // Find the absolute mouse movement value from point zero.
        _mouseAbsolute += _smoothMouse;

        yaw += _smoothMouse.x;
        pitch -= _smoothMouse.y;
        if (clampInDegrees.x < 360) yaw = Mathf.Clamp(yaw, -clampInDegrees.x * 0.5f, clampInDegrees.x * 0.5f);
        if (clampInDegrees.y < 360) pitch = Mathf.Clamp(pitch, -clampInDegrees.y * 0.5f, clampInDegrees.y * 0.5f);

        transform.localRotation = Quaternion.Euler(pitch, targetDirection.y, targetDirection.z);

        // If there's a character body that acts as a parent to the camera
        if (characterBody)
        {
            characterBody.transform.localRotation = Quaternion.Euler(targetCharacterDirection.x, yaw, targetCharacterDirection.z);
        }
        else
        {
            transform.localRotation = Quaternion.Euler(pitch, yaw, targetDirection.z);
        }
    }

    // Stores the camera look state as well as its visible transforms so a checkpoint
    // restore cannot be overwritten by stale mouse-look values on the next Update.
    public struct ViewState
    {
        public Vector3 targetDirection;
        public Vector3 targetCharacterDirection;
        public Vector2 smoothMouse;
        public float pitch;
        public float yaw;
        public Quaternion cameraLocalRotation;
        public Quaternion characterLocalRotation;
        public bool hasCharacterBody;
    }

    public ViewState CaptureViewState()
    {
        return new ViewState
        {
            targetDirection = targetDirection,
            targetCharacterDirection = targetCharacterDirection,
            smoothMouse = _smoothMouse,
            pitch = pitch,
            yaw = yaw,
            cameraLocalRotation = transform.localRotation,
            characterLocalRotation = characterBody ? characterBody.transform.localRotation : Quaternion.identity,
            hasCharacterBody = characterBody != null
        };
    }

    public void RestoreViewState(ViewState state)
    {
        targetDirection = state.targetDirection;
        pitch = state.pitch;
        _smoothMouse = Vector2.zero;
        mouseDelta = Vector2.zero;
        transform.localRotation = state.cameraLocalRotation;

        if (state.hasCharacterBody && characterBody)
        {
            Transform body = characterBody.transform;
            if (body == transform.root)
            {
                // The player root has already been restored from its checkpoint/carrier.
                // Re-applying its old local rotation here can undo the carrier-relative pose.
                targetCharacterDirection = body.localRotation.eulerAngles;
                yaw = NormalizeAngle(targetCharacterDirection.y);
            }
            else
            {
                targetCharacterDirection = state.targetCharacterDirection;
                yaw = state.yaw;
                body.localRotation = state.characterLocalRotation;
            }
        }
        else
        {
            targetCharacterDirection = state.targetCharacterDirection;
            yaw = state.yaw;
        }
    }
#if UNITY_EDITOR
    public void SetPreviewHeading(float heading)
    {
        yaw = heading;
        pitch = 7f;
        if (characterBody != null)
            characterBody.transform.localRotation = Quaternion.Euler(0f, heading, 0f);
        transform.localRotation = Quaternion.Euler(pitch, characterBody != null ? targetDirection.y : heading, targetDirection.z);
        _smoothMouse = Vector2.zero;
    }
#endif

    private static float NormalizeAngle(float angle)
    {
        while (angle > 180f) angle -= 360f;
        while (angle < -180f) angle += 360f;
        return angle;
    }
}
