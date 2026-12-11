using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using YesterdaysMe;

[InitializeOnLoad]
public static class RightBankBoxPreview
{
    private const string ScenePath = "Assets/TestFinalScene.unity";
    private const string ModeKey = "RightBankBoxPreview.Mode";
    private const string ResultKey = "RightBankBoxPreview.Result";

    static RightBankBoxPreview()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            int mode = SessionState.GetInt(ModeKey, 0);
            if (mode != 0 && state == PlayModeStateChange.EnteredPlayMode)
                new GameObject("Right Bank Preview").AddComponent<RightBankBoxPreviewDriver>().Mode = mode;
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseInt(ModeKey);
                if (mode == 3)
                    EditorApplication.Exit(SessionState.GetInt(ResultKey, 1));
            }
        };
    }

    [MenuItem("Tools/Yesterday Me/Right Bank Box - Watch Route")]
    private static void Watch() => Open(1);

    [MenuItem("Tools/Yesterday Me/Right Bank Box - Try Controls")]
    private static void TryControls() => Open(2);

    public static void Check() => Open(3);

    private static void Open(int mode)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        SessionState.SetInt(ModeKey, mode);
        SessionState.SetInt(ResultKey, 1);
        EditorSceneManager.OpenScene(ScenePath);
        EditorApplication.EnterPlaymode();
    }

    internal static void Complete(bool passed)
    {
        SessionState.SetInt(ResultKey, passed ? 0 : 1);
        EditorApplication.ExitPlaymode();
    }
}

public class RightBankBoxPreviewDriver : MonoBehaviour
{
    public int Mode { get; set; }

    private PlayerController player;
    private PlaybackManager playback;
    private MouseLook look;
    private Rigidbody actor, box;
    private Camera eye, closeup;
    private Light previewLight;
    private Vector3 home, axis, side, spawn;
    private bool useCloseup = true, busy;
    private string cue = "";
    private float peak, vPush, vReturn, vHeld, vHoldDrift, vFinal;
    private float pushBlend, releaseBlend, braceBlend;
    private int frameIndex;
    private RenderTexture target;
    private Texture2D pixels;
    private const string Frames = "/tmp/ym-tian-right-bank-frames";

    private IEnumerator Start()
    {
        yield return null;
        player = FindObjectsOfType<PlayerController>().Single(candidate =>
            candidate.isActiveAndEnabled && candidate.GetComponent<GhostPlayback>() == null);
        playback = FindObjectOfType<PlaybackManager>();
        actor = player.GetComponent<Rigidbody>();
        eye = player.GetComponentInChildren<Camera>();
        look = eye.GetComponent<MouseLook>();
        var mechanism = FindObjectsOfType<BoxBrace>().Single();
        box = mechanism.GetComponent<Rigidbody>();
        var platform = (Component)new SerializedObject(mechanism).FindProperty("platform").objectReferenceValue;
        home = box.position;
        axis = Vector3.right * Mathf.Sign(platform.transform.position.x - home.x);
        side = Vector3.Cross(axis, Vector3.up);
        Bounds bounds = mechanism.GetComponent<Collider>().bounds;
        Bounds playerBounds = player.GetComponent<CapsuleCollider>().bounds;
        spawn = home - axis * (bounds.extents.x + playerBounds.extents.x + .35f);
        spawn.y = bounds.min.y + playerBounds.extents.y + .025f;

        closeup = new GameObject("Box close-up").AddComponent<Camera>();
        closeup.transform.SetParent(transform);
        closeup.transform.position = home - axis * 1.7f + side * 3.65f + Vector3.up * 1.5f;
        closeup.transform.LookAt(home + axis * .27f + Vector3.up * .42f);
        closeup.orthographic = true;
        closeup.orthographicSize = 1.55f;
        closeup.nearClipPlane = .05f;
        closeup.farClipPlane = 25f;
        closeup.depth = 18f;
        closeup.clearFlags = CameraClearFlags.SolidColor;
        closeup.backgroundColor = new Color(.11f, .12f, .15f);
        closeup.cullingMask = eye.cullingMask | (1 << 8) | (1 << 9);

        var fill = new GameObject("Box preview fill").AddComponent<Light>();
        fill.transform.SetParent(closeup.transform, false);
        fill.transform.localPosition = new Vector3(-1.2f, .6f, .55f);
        fill.type = LightType.Point;
        fill.range = 9f;
        fill.intensity = 2.1f;
        fill.color = new Color(.83f, .91f, 1f);
        fill.renderMode = LightRenderMode.ForcePixel;
        fill.shadows = LightShadows.None;
        previewLight = fill;

        if (Mode == 3)
        {
            Time.captureFramerate = Mathf.RoundToInt(1f / Time.fixedDeltaTime);
            Directory.CreateDirectory(Frames);
            target = new RenderTexture(768, 432, 24);
            pixels = new Texture2D(768, 432, TextureFormat.RGB24, false);
            closeup.targetTexture = target;
            foreach (AudioListener listener in FindObjectsOfType<AudioListener>())
                listener.enabled = false;
        }

        if (Mode == 2)
        {
            Place(spawn);
            cue = "W push   /   release W and A step aside   /   R record, F play";
        }
        else
            yield return Route();
    }

    private void Update()
    {
        if (closeup == null)
            return;

        if (Input.GetKeyDown(KeyCode.F2))
            useCloseup = !useCloseup;
        closeup.enabled = useCloseup && player.IsFirstPersonActive;
        player.ShowBodyInPreview = closeup.enabled;
        previewLight.enabled = closeup.enabled;
        look.enabled = Mode == 2 && player.IsFirstPersonActive && !closeup.enabled;
        if (closeup.enabled)
            eye.enabled = false;
        else if (player.IsFirstPersonActive)
            eye.enabled = true;

        if (Input.GetKeyDown(KeyCode.F4) && Mode == 1 && !busy)
            StartCoroutine(Route());
    }

    private void Place(Vector3 position)
    {
        actor.position = position;
        actor.rotation = Quaternion.LookRotation(axis);
        actor.velocity = Vector3.zero;
        player.transform.SetPositionAndRotation(position, actor.rotation);
        look.SetPreviewHeading(actor.rotation.eulerAngles.y);
        Physics.SyncTransforms();
    }

    private IEnumerator Route()
    {
        busy = true;
        player.PreviewInput = Vector2.zero;
        playback.StopRecording();
        foreach (var ghost in FindObjectsOfType<GhostPlayback>())
            ghost.StopPlayback();
        box.position = home;
        box.velocity = Vector3.zero;
        Place(spawn);

        cue = "1 / PLAYER PUSH";
        yield return Move(Vector2.zero, .38f);
        yield return Move(Vector2.up * .40f, .70f);
        vPush = Offset();
        pushBlend = player.GetComponent<TianCharacterMotion>().PreviewBoxBlend;
        Vector3 bracePoint = actor.position - axis * .40f;

        cue = "2 / HANDS OFF - BOX RETURNS";
        peak = vPush;
        yield return Move(Vector2.left * .40f, .67f, true);
        yield return Move(Vector2.zero, 3.8f, true);
        vReturn = Offset();
        releaseBlend = player.GetComponent<TianCharacterMotion>().PreviewBoxBlend;

        cue = "3 / RECORD A STATIONARY GHOST";
        Place(bracePoint);
        yield return Move(Vector2.zero, .22f);
        playback.StartRecording();
        yield return Move(Vector2.zero, 5.0f, false, false);
        playback.StopRecording();
        Place(spawn);

        cue = "4 / PUSH, LEAVE THE RAIL, PLAY THE GHOST";
        yield return Move(Vector2.zero, .18f);
        yield return Move(Vector2.up * .40f, .86f);
        float secondPush = Offset();
        yield return Move(Vector2.left * .55f, .50f);
        playback.StartPlayback();
        yield return Move(Vector2.zero, 3.25f);
        vHeld = Offset();
        yield return Move(Vector2.zero, .70f);
        vHoldDrift = Mathf.Abs(Offset() - vHeld);
        var playingGhost = FindObjectsOfType<GhostPlayback>().FirstOrDefault(ghost => ghost.IsPlaybackActive);
        bool active = playingGhost != null;
        var ghostMotion = playingGhost != null ? playingGhost.GetComponent<TianCharacterMotion>() : null;
        bool hasModel = ghostMotion != null && ghostMotion.IsReady;
        braceBlend = hasModel ? ghostMotion.PreviewBoxBlend : 0f;

        cue = "5 / REPLAY ENDS - BOX RETURNS";
        yield return Move(Vector2.zero, 2.55f);
        vFinal = Offset();
        busy = false;
        cue = "F4 replay route   /   F2 close-up   /   Tab original map";
        Debug.Log($"RIGHT_BANK push={vPush:F3} peak={peak:F3} return={vReturn:F3} second={secondPush:F3} held={vHeld:F3} drift={vHoldDrift:F3} ghost={active} model={hasModel} final={vFinal:F3} blend(push/release/brace)={pushBlend:F2}/{releaseBlend:F2}/{braceBlend:F2}");
        if (Mode == 3)
            RightBankBoxPreview.Complete(vPush > .35f && vReturn < .08f && secondPush > .55f &&
                hasModel && pushBlend > .85f && releaseBlend < .02f && braceBlend > .85f && vHeld > .20f && vHoldDrift < .07f && vFinal < .08f);
    }

    private float Offset() => Vector3.Dot(box.position - home, axis);

    private IEnumerator Move(Vector2 input, float duration, bool trackPeak = false, bool capture = true)
    {
        player.PreviewInput = input;
        float end = Time.fixedTime + duration;
        while (Time.fixedTime + .0005f < end)
        {
            yield return new WaitForFixedUpdate();
            if (trackPeak)
                peak = Mathf.Max(peak, Offset());
            if (Mode == 3 && capture && Mathf.RoundToInt(Time.fixedTime / Time.fixedDeltaTime) % 4 == 0)
            {
                yield return null;
                closeup.Render();
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                pixels.Apply();
                File.WriteAllBytes(Path.Combine(Frames, $"{frameIndex:D4}.png"), pixels.EncodeToPNG());
                File.AppendAllText(Path.Combine(Frames, "captions.txt"), $"{frameIndex++:D4} {cue}\n");
                RenderTexture.active = previous;
            }
        }
    }

    private void OnGUI()
    {
        if (closeup == null || !closeup.enabled || Mode == 3)
            return;
        GUI.Box(new Rect(12f, Screen.height - 46f, 510f, 32f), cue);
    }
}
