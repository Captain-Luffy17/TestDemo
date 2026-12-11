using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using YesterdaysMe;

[InitializeOnLoad]
public static class TianInteractionPreview
{
    private const string ModeKey = "TianInteractionPreview.Mode";
    private const string ResultKey = "TianInteractionPreview.Result";

    static TianInteractionPreview()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            int mode = SessionState.GetInt(ModeKey, 0);
            if (mode != 0 && state == PlayModeStateChange.EnteredPlayMode)
                new GameObject("Tian interaction preview").AddComponent<TianInteractionPreviewDriver>().Capture = mode == 2;
            if (state != PlayModeStateChange.EnteredEditMode)
                return;
            SessionState.EraseInt(ModeKey);
            if (mode == 2)
                EditorApplication.Exit(SessionState.GetInt(ResultKey, 1));
        };
    }

    [MenuItem("Tools/Yesterday Me/Flashlight and Floor Switch - Watch Route")]
    private static void Watch() => Open(1);

    public static void Check() => Open(2);

    private static void Open(int mode)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()))
            return;
        SessionState.SetInt(ModeKey, mode);
        SessionState.SetInt(ResultKey, 1);
        EditorSceneManager.OpenScene("Assets/TestFinalScene.unity");
        EditorApplication.EnterPlaymode();
    }

    public static void Finish(bool ok)
    {
        SessionState.SetInt(ResultKey, ok ? 0 : 1);
        EditorApplication.ExitPlaymode();
    }
}

public sealed class TianInteractionPreviewDriver : MonoBehaviour
{
    private const string Frames = "/tmp/ym-tian-interaction-frames";
    public bool Capture { get; set; }
    private PlayerController player;
    private PlayerInteractor interactor;
    private TianCharacterMotion motion;
    private Rigidbody actor;
    private CapsuleCollider capsule;
    private Camera eye, closeup;
    private Light fill;
    private CarryablePuzzleItem lamp;
    private PuzzlePlace socket;
    private PressurePlateSwitch plate;
    private MovingPuzzlePlace stand;
    private PlaybackManager recording;
    private RenderTexture frame;
    private Texture2D pixels;
    private Vector3 lampOrigin;
    private Quaternion lampRotation;
    private int index;
    private int chapter;
    private bool running;
    private bool closeupActive = true;
    private Vector3 platePosition;
    private const string Legend = "F4 replay   /   F2 close-up   /   Tab map";

    private IEnumerator Start()
    {
        yield return null;
        player = FindObjectsOfType<PlayerController>().Single(p => p.isActiveAndEnabled);
        interactor = player.GetComponent<PlayerInteractor>();
        motion = player.GetComponent<TianCharacterMotion>();
        actor = player.GetComponent<Rigidbody>();
        capsule = player.GetComponent<CapsuleCollider>();
        eye = interactor.ViewCamera;
        eye.GetComponent<MouseLook>().enabled = false;
        recording = FindObjectOfType<PlaybackManager>();
        plate = FindObjectsOfType<PressurePlateSwitch>().Single(p =>
            new SerializedObject(p).FindProperty("target").objectReferenceValue is MovingPuzzlePlace);
        stand = (MovingPuzzlePlace)new SerializedObject(plate).FindProperty("target").objectReferenceValue;
        socket = stand.GetComponentInChildren<PuzzlePlace>();
        lamp = FindObjectsOfType<CarryablePuzzleItem>().Single(x => x.ItemKind == PuzzleItemKind.Flashlight &&
            x.transform.parent != null && x.transform.parent.name == "Layer3");
        lampOrigin = lamp.transform.position;
        lampRotation = lamp.transform.rotation;
        platePosition = plate.transform.position;

        closeup = new GameObject("Interaction close-up").AddComponent<Camera>();
        closeup.transform.SetParent(transform);
        closeup.orthographic = true;
        closeup.orthographicSize = 1.40f;
        closeup.farClipPlane = 20f;
        closeup.depth = 18f;
        closeup.clearFlags = CameraClearFlags.SolidColor;
        closeup.backgroundColor = new Color(.11f, .12f, .15f);
        closeup.cullingMask = eye.cullingMask | (1 << 8) | (1 << 9);
        fill = new GameObject("Interaction preview fill").AddComponent<Light>();
        fill.transform.SetParent(closeup.transform, false);
        fill.transform.localPosition = new Vector3(-1.15f, .55f, .45f);
        fill.type = LightType.Point;
        fill.range = 9f;
        fill.intensity = 2.1f;
        fill.color = new Color(.83f, .91f, 1f);
        fill.renderMode = LightRenderMode.ForcePixel;
        if (Capture)
        {
            Time.captureFramerate = Mathf.RoundToInt(1f / Time.fixedDeltaTime);
            Directory.CreateDirectory(Frames);
            frame = new RenderTexture(768, 432, 24);
            pixels = new Texture2D(768, 432, TextureFormat.RGB24, false);
            closeup.targetTexture = frame;
            foreach (AudioListener listener in FindObjectsOfType<AudioListener>())
                listener.enabled = false;
        }
        yield return Route();
    }

    private void Update()
    {
        if (closeup == null)
            return;
        if (Input.GetKeyDown(KeyCode.F2))
            closeupActive = !closeupActive;
        closeup.enabled = closeupActive && player.IsFirstPersonActive;
        fill.enabled = closeup.enabled;
        if (running && chapter == 2)
        {
            Vector3 midpoint = (socket.ItemAnchor.position + actor.position) * .5f + Vector3.up * .18f;
            Shot(midpoint, new Vector3(-2.85f, 1.18f, 2.30f), 1.38f);
        }
        player.ShowBodyInPreview = closeup.enabled;
        eye.enabled = player.IsFirstPersonActive && !closeup.enabled;
        if (Input.GetKeyDown(KeyCode.F4) && !running)
            StartCoroutine(Route());
    }

    private IEnumerator Route()
    {
        running = true;
        player.PreviewInput = Vector2.zero;
        RouteStopGhosts();
        if (lamp.IsCarried || lamp.CurrentPlace != null || Vector3.Distance(lamp.transform.position, lampOrigin) > .35f)
        {
            lamp.Drop(lampOrigin, lampRotation);
            var lampBody = lamp.GetComponent<Rigidbody>();
            if (lampBody != null)
            {
                lampBody.velocity = Vector3.zero;
                lampBody.angularVelocity = Vector3.zero;
            }
        }

        chapter = 1;
        Vector3 pickupPosition = lampOrigin + Vector3.right * .78f;
        Place(pickupPosition, Vector3.left, lamp.transform.position);
        Vector3 pickupFocus = new Vector3(pickupPosition.x + .12f, actor.position.y - .04f, pickupPosition.z);
        Shot(pickupFocus, new Vector3(.15f, 1.12f, 3.5f), 1.37f);
        yield return Move(Vector2.zero, .40f);
        LookAt(lamp.transform.position);
        interactor.PreviewInteract();
        bool lifted = interactor.HeldItem == lamp && lamp.IsCarried;
        yield return Move(Vector2.zero, .52f);
        float liftBlend = motion.PreviewHandBlend;
        Vector3 walkStart = actor.position;
        // Carrying uses the same movement input path as normal play.
        yield return Move(Vector2.down * .26f, .67f);
        float travel = Vector3.ProjectOnPlane(actor.position - walkStart, Vector3.up).magnitude;
        bool carryHeld = lamp.IsCarried && motion.PreviewHandBlend > .95f;
        yield return Move(Vector2.zero, .36f);

        chapter = 2;
        Vector3 mount = socket.ItemAnchor.position;
        Place(mount + Vector3.forward * .88f, Vector3.back, mount);
        Shot((mount + actor.position) * .5f + Vector3.up * .18f, new Vector3(-2.85f, 1.18f, 2.30f), 1.38f);
        yield return Move(Vector2.zero, .23f);
        LookAt(socket.ItemAnchor.position);
        interactor.PreviewInteract();
        bool mounted = socket.PlacedItem == lamp && lamp.CurrentPlace == socket && interactor.HeldItem == null;
        yield return Move(Vector2.zero, .16f);
        float placeBlend = motion.PreviewHandBlend;
        yield return Move(Vector2.zero, .50f);
        bool released = motion.PreviewHandBlend < .05f;
        // Take the lamp back using its existing E action. The empty stand can stop and resume for this sample.
        LookAt(socket.ItemAnchor.position);
        interactor.PreviewInteract();
        bool removed = lamp.IsCarried && interactor.HeldItem == lamp && socket.PlacedItem == null;
        yield return Move(Vector2.zero, .42f);
        if (removed)
            interactor.DropHeldItem();

        chapter = 3;
        Vector3 routeForward = Vector3.left;
        Vector3 approach = platePosition - routeForward * 1.45f;
        Place(approach, routeForward, null);
        Shot(platePosition + Vector3.up * .62f, new Vector3(2.65f, 1.55f, 2.80f), 1.55f);
        yield return Move(Vector2.zero, .25f);
        recording.StartRecording();
        yield return Move(Vector2.up * .40f, .69f);
        yield return Move(Vector2.zero, .61f);
        bool playerPressed = plate.IsPressed && stand.IsStopped;
        float playerFoot = motion.PreviewFootBlend;
        Vector3 stopped = stand.transform.position;
        yield return Move(Vector2.zero, .54f);
        float stoppedTravel = Vector3.Distance(stand.transform.position, stopped);
        yield return Move(Vector2.down * .40f, .79f);
        yield return Move(Vector2.zero, .32f);
        recording.StopRecording();
        bool playerReleased = !plate.IsPressed && !stand.IsStopped;

        chapter = 4;
        // The player leaves the switch. Only the genuine recording can trigger it on this pass.
        Place(approach + Vector3.forward * .80f, routeForward, null);
        recording.StartPlayback();
        yield return Move(Vector2.zero, 1.27f);
        var ghost = FindObjectsOfType<GhostPlayback>().FirstOrDefault(g => g.IsPlaybackActive);
        bool ghostPressed = ghost != null && plate.IsPressed && stand.IsStopped;
        float ghostFoot = ghost != null ? ghost.GetComponent<TianCharacterMotion>().PreviewFootBlend : 0f;
        yield return Move(Vector2.zero, 2.12f);
        bool ghostReleased = !plate.IsPressed && !stand.IsStopped;
        Vector3 resumeOrigin = stand.transform.position;
        yield return Move(Vector2.zero, .32f);
        float resumed = Vector3.Distance(resumeOrigin, stand.transform.position);

        running = false;
        Debug.Log($"TIAN_INTERACTIONS lift={lifted} carry={carryHeld} traveled={travel:F3} hand={liftBlend:F2} " +
            $"mount={mounted} placeHand={placeBlend:F2} handsOff={released} remove={removed} " +
            $"playerPlate={playerPressed}/{playerReleased} playerFoot={playerFoot:F2} stopped={stoppedTravel:F3} " +
            $"ghostPlate={ghostPressed}/{ghostReleased} ghostFoot={ghostFoot:F2} resumed={resumed:F3}");
        if (Capture)
            TianInteractionPreview.Finish(lifted && carryHeld && travel > .25f && mounted && placeBlend > .55f &&
                released && removed && playerPressed && playerReleased && playerFoot > .85f &&
                ghostPressed && ghostReleased && ghostFoot > .85f && stoppedTravel < .025f && resumed > .08f);
    }

    private void RouteStopGhosts()
    {
        recording.StopRecording();
        foreach (var ghost in FindObjectsOfType<GhostPlayback>())
            ghost.StopPlayback();
    }

    private void Place(Vector3 horizontal, Vector3 heading, Vector3? target)
    {
        if (Physics.Raycast(horizontal + Vector3.up * 1.35f, Vector3.down, out RaycastHit floor, 3f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            horizontal.y = floor.point.y + capsule.height * .5f + .022f;
        else
            horizontal.y += 1.02f;
        Quaternion facing = Quaternion.LookRotation(heading);
        actor.position = horizontal;
        actor.rotation = facing;
        actor.velocity = Vector3.zero;
        player.transform.SetPositionAndRotation(horizontal, facing);
        eye.transform.localRotation = Quaternion.identity;
        Physics.SyncTransforms();
        if (target.HasValue)
            LookAt(target.Value);
    }

    private void LookAt(Vector3 target)
    {
        eye.transform.rotation = Quaternion.LookRotation(target - eye.transform.position, Vector3.up);
    }

    private void Shot(Vector3 target, Vector3 offset, float size)
    {
        closeup.transform.position = target + offset;
        closeup.transform.LookAt(target);
        closeup.orthographicSize = size;
    }

    private IEnumerator Move(Vector2 input, float duration)
    {
        player.PreviewInput = input;
        float end = Time.fixedTime + duration;
        while (Time.fixedTime + .0005f < end)
        {
            yield return new WaitForFixedUpdate();
            if (!Capture || Mathf.RoundToInt(Time.fixedTime / Time.fixedDeltaTime) % 4 != 0)
                continue;

            yield return null;
            closeup.Render();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = frame;
            pixels.ReadPixels(new Rect(0, 0, frame.width, frame.height), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(Path.Combine(Frames, $"{index:D4}.png"), pixels.EncodeToPNG());
            File.AppendAllText(Path.Combine(Frames, "captions.txt"), $"{index++:D4} {chapter} {(stand.IsStopped ? 1 : 0)}\n");
            RenderTexture.active = previous;
        }
    }

    private void OnGUI()
    {
        if (Capture || closeup == null || !closeup.enabled)
            return;
        string label = chapter == 1 ? "Pick up and carry the flashlight" : chapter == 2 ? "Mount and remove the flashlight"
            : chapter == 3 ? "Player presses and releases the floor switch" : "Recorded ghost presses the same switch";
        if (running && chapter >= 3)
            label += stand.IsStopped ? "   [Stand stopped]" : "   [Stand moving]";
        GUI.Box(new Rect(12f, Screen.height - 50f, 525f, 36f), running ? label : Legend);
    }
}
