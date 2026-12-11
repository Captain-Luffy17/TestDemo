using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using YesterdaysMe;

[InitializeOnLoad]
public static class TianFirstFloorRoute
{
    internal const string Mode = "TianFirstFloor.Mode";
    internal const string Result = "TianFirstFloor.Result";

    static TianFirstFloorRoute()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            int mode = SessionState.GetInt(Mode, 0);
            if (state == PlayModeStateChange.EnteredPlayMode && mode > 0)
                new GameObject("First Floor Check").AddComponent<TianFirstFloorRouteDriver>();
            if (state != PlayModeStateChange.EnteredEditMode || mode <= 0)
                return;
            SessionState.EraseInt(Mode);
            if (Application.isBatchMode)
                EditorApplication.Exit(SessionState.GetInt(Result, 1));
        };
    }

    public static void Check() => Open(2);

    [MenuItem("Tools/Yesterday Me/Step 5 - First Floor Route")]
    public static void Watch() => Open(2);

    private static void Open(int mode)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()))
            return;
        SessionState.SetInt(Mode, mode);
        SessionState.SetInt(Result, 1);
        EditorSceneManager.OpenScene("Assets/TestFinalScene.unity");
        EditorApplication.EnterPlaymode();
    }

    internal static void Finish(bool pass)
    {
        SessionState.SetInt(Result, pass ? 0 : 1);
        EditorApplication.ExitPlaymode();
    }
}

public sealed class TianFirstFloorRouteDriver : MonoBehaviour
{
    private static readonly WaitForFixedUpdate PhysicsTick = new WaitForFixedUpdate();
    private PlayerController player;
    private PlayerInteractor interactor;
    private Camera eye;
    private Rigidbody body;
    private PlaybackManager recorder;
    private BridgeMover bridge;
    private PressurePlateSwitch plate;
    private BoxBrace box;
    private MovingPlatform leftLift;
    private RenderTexture previewTarget;
    private Texture2D previewPixels;
    private Transform floor;
    private TianCharacterMotion motion;
    private string chapter;
    private bool routeOk = true;

    private IEnumerator Start()
    {
        yield return null;
        player = FindObjectsOfType<PlayerController>().Single(p => p.isActiveAndEnabled);
        interactor = player.GetComponent<PlayerInteractor>();
        eye = interactor.ViewCamera;
        body = player.GetComponent<Rigidbody>();
        recorder = FindObjectOfType<PlaybackManager>();
        floor = GameObject.Find("Layer1").transform;
        plate = floor.GetComponentInChildren<PressurePlateSwitch>();
        bridge = floor.GetComponentInChildren<BridgeMover>();
        box = floor.GetComponentInChildren<BoxBrace>();
        var rightLift = ReadRef<MovingPlatform>(box, "platform");
        leftLift = floor.GetComponentsInChildren<MovingPlatform>().Single(lift => lift != rightLift);
        eye.GetComponent<MouseLook>().enabled = false;
        foreach (AudioListener listener in FindObjectsOfType<AudioListener>())
            listener.enabled = false;
        yield return Wait(.30f);
        motion = player.GetComponent<TianCharacterMotion>();
        if (Application.isBatchMode)
        {
            Time.captureFramerate = Mathf.RoundToInt(1f / Time.fixedDeltaTime);
            Directory.CreateDirectory("/tmp/ym-tian-step5-route");
            previewTarget = new RenderTexture(768, 432, 24);
            previewPixels = new Texture2D(768, 432, TextureFormat.RGB24, false);
        }
        yield return FollowRoute();
    }

    private IEnumerator FollowRoute()
    {
        Debug.Log($"L1_STEP5 spawn={body.position:F3}");
        Snap("01-spawn", eye);
        Vector3 tabStart = body.position;
        SetView(false);
        recorder.StartRecording();
        player.PreviewInput = Vector2.up;
        yield return Wait(.16f);
        float mapDrift = Planar(body.position - tabStart).magnitude;
        Check("map ignores movement while recording", mapDrift < .015f, $"drift={mapDrift:F3}m");
        player.PreviewInput = Vector2.zero;
        recorder.StopRecording();
        SetView(true);

        Vector3 pad = plate.transform.position;
        Vector3 bridgeEntry = new Vector3(bridge.transform.position.x, 0f, -4.15f);
        Vector3 oppositeBank = new Vector3(bridgeEntry.x, 0f, -10.95f);

        chapter = "1 / From the normal spawn to the bridge switch";
        yield return MoveTo(pad);
        yield return Wait(.25f);
        Check("player occupies the first floor switch", plate.IsPressed);
        recorder.StartRecording();
        yield return Wait(18f);
        recorder.StopRecording();
        recorder.StartPlayback();
        yield return Wait(.25f);
        Check("switch recording is playing", recorder.IsPlaying);

        chapter = "2 / Cross the bridge held by the replay";
        yield return MoveTo(bridgeEntry);
        Check("replay keeps the bridge switch pressed after stepping off", plate.IsPressed);
        float deckBase = body.position.y;
        float bridgePeak = deckBase;
        yield return MoveTo(oppositeBank, observe: () => bridgePeak = Mathf.Max(bridgePeak, body.position.y));
        Check("crossed the real bridge on foot", body.position.z < -10.55f && body.position.y > 5.7f,
            $"at={body.position:F3}, bridgeRise={bridgePeak-deckBase:F2}m");
        Snap("02-crossed-bridge", eye);

        chapter = "3 / Pick up the first-floor flashlight and record a running jump";
        CarryablePuzzleItem lamp = floor.GetComponentsInChildren<CarryablePuzzleItem>()
            .Single(item => item.ItemKind == PuzzleItemKind.Flashlight && item.IsAvailable);
        Vector3 lampMark = lamp.transform.position + Vector3.forward * 1.04f;
        yield return MoveTo(new Vector3(-6.75f, 0f, -15.75f));
        yield return MoveTo(new Vector3(lampMark.x, 0f, -16.52f));
        yield return MoveTo(lampMark);
        AimAt(lamp.transform.position);
        interactor.PreviewInteract();
        yield return Wait(.48f);
        bool handBefore = motion.PreviewPaintedArm && interactor.HeldItem == lamp;
        Check("picked up the real lamp and sees the painted hand", handBefore);
        Snap("03-picked-up-lamp", eye);

        recorder.PreviewSelectSlot(1);
        Vector3 jumpStart = body.position;
        Aim(Vector3.right, 8f);
        recorder.StartRecording();
        yield return Wait(.38f);
        Check("holding the same lamp while recording switches the arm", interactor.HeldItem == lamp &&
            motion.PreviewArmMaterial != null && !motion.PreviewPaintedArm);
        Snap("04-recording-with-lamp", eye);
        player.PreviewJump();
        float playerPeak = body.position.y;
        yield return MoveTo(jumpStart + Vector3.right * 3.35f, .68f, () =>
            playerPeak = Mathf.Max(playerPeak, body.position.y));
        yield return Wait(.40f);
        recorder.StopRecording();
        yield return Wait(.12f);
        Check("run-jump and land with the same lamp", playerPeak - jumpStart.y > .42f &&
            player.IsGrounded() && interactor.HeldItem == lamp && motion.PreviewPaintedArm,
            $"rise={playerPeak-jumpStart.y:F2}m grounded={player.IsGrounded()} held={interactor.HeldItem == lamp} humanArm={motion.PreviewPaintedArm}");
        Snap("05-landed-and-stopped-recording", eye);

        chapter = "4 / Tab and F to inspect the live replay";
        SetView(false);
        recorder.StartPlayback();
        Vector3 playerAtTab = body.position;
        float ghostPeak = jumpStart.y;
        float closestKnees = float.PositiveInfinity;
        bool capturedJump = false;
        bool visibleGhost = false;
        bool touchedDown = false;
        float sawUntil = Time.fixedTime + 2.0f;
        player.PreviewInput = Vector2.up;
        while (Time.fixedTime < sawUntil)
        {
            yield return PhysicsTick;
            var ghost = FindObjectsOfType<GhostPlayback>().FirstOrDefault(g => g.IsPlaybackActive &&
                g.transform.position.z < -12f);
            if (ghost == null)
                continue;
            var pose = ghost.GetComponent<TianCharacterMotion>();
            if (pose == null || pose.PreviewBodyMaterial == null)
                continue;
            visibleGhost = true;
            float y = ghost.transform.position.y;
            ghostPeak = Mathf.Max(ghostPeak, y);
            if (ghostPeak - jumpStart.y > .40f && Mathf.Abs(y - jumpStart.y) < .11f)
                touchedDown = true;
            var animator = ghost.GetComponentInChildren<Animator>();
            if (animator == null)
                continue;
            var left = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            var right = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            if (y - jumpStart.y > .25f)
                closestKnees = Mathf.Min(closestKnees,
                    Vector3.Dot(right.position - left.position, ghost.transform.right));
            if (!capturedJump && y - jumpStart.y > .65f)
            {
                capturedJump = true;
                SnapMap("06-shadow-mid-jump", ghost.transform.position);
            }
        }
        player.PreviewInput = Vector2.zero;
        Check("real replay visibly jumps and lands while the map holds player still",
            visibleGhost && touchedDown && closestKnees > .025f &&
            Planar(body.position - playerAtTab).magnitude < .025f,
            $"ghostRise={ghostPeak-jumpStart.y:F2}m minLateralKneeGap={closestKnees:F2}m");
        SetView(true);

        chapter = "5 / Put the flashlight down, push the box, let go";
        Vector3 boxAt = box.transform.position;
        Vector3 approach = boxAt - Vector3.right * 1.45f;
        yield return MoveTo(new Vector3(approach.x, 0f, -16.35f));
        Aim(Vector3.forward, 15f);
        interactor.DropHeldItem();
        yield return Wait(.45f);
        Vector3 dropped = lamp.transform.position;
        yield return MoveTo(new Vector3(approach.x, 0f, boxAt.z));
        Aim(Vector3.right, 37f);
        player.PreviewInput = Vector2.up * .37f;
        yield return Wait(.73f);
        float boxPush = box.transform.position.x - boxAt.x;
        float palmError = motion.PreviewFirstPersonPalmError;
        Check("both hands push the real box", boxPush > .40f && motion.PreviewFirstPersonBothHands && palmError < .08f,
            $"boxMoved={boxPush:F2}m palmError={palmError:F3}m");
        Snap("07-pushing-box", eye);
        player.PreviewInput = Vector2.zero;
        yield return Wait(.30f);
        Check("the hands withdraw when releasing movement", !motion.PreviewFirstPersonBothHands &&
            !motion.PreviewFirstPersonRightHand);
        Snap("08-box-hands-released", eye);
        yield return MoveTo(new Vector3(approach.x, 0f, -16.35f));
        AimAt(dropped);
        interactor.PreviewInteract();
        yield return Wait(.50f);
        Check("retrieved same lamp after releasing box", interactor.HeldItem == lamp);
        Check("box began returning", box.transform.position.x < boxAt.x + 2.24f);

        chapter = "6 / Replay the bridge switch again to return and install the lamp";
        yield return MoveTo(new Vector3(approach.x - 1f, 0f, -15.50f));
        yield return MoveTo(new Vector3(-6.75f, 0f, -15.5f));
        yield return MoveTo(oppositeBank);
        recorder.PreviewSelectSlot(0);
        recorder.PreviewStopPlayback();
        recorder.StartPlayback();
        yield return Wait(1.6f);
        Check("same ghost opens the real bridge for the return", plate.IsPressed);
        yield return MoveTo(bridgeEntry);
        var socket = floor.GetComponentsInChildren<PuzzlePlace>().Single(p => p.FlashlightTarget != null &&
            ReadRef<Component>(p.FlashlightTarget, "powerTarget") == leftLift);
        yield return MoveTo(new Vector3(11.45f, 0f, -2.30f));
        yield return MoveTo(socket.ItemAnchor.position + Vector3.back * 1.05f);
        AimAt(socket.ItemAnchor.position);
        interactor.PreviewInteract();
        yield return Wait(.45f);
        Check("existing receiver opens the first lift from the installed lamp",
            socket.PlacedItem == lamp && leftLift.IsRaised);
        Snap("09-installed-lamp", eye);

        chapter = "7 / Step onto the real lift and let its movement stop recording";
        yield return MoveTo(new Vector3(leftLift.transform.position.x, 0f, -3.12f), .72f);
        float waitForLift = Time.fixedTime + 18f;
        float floorHeight = leftLift.transform.parent.position.y + .125f;
        while (Mathf.Abs(leftLift.transform.position.y - floorHeight) > .055f && Time.fixedTime < waitForLift)
            yield return PhysicsTick;
        bool atBottom = Mathf.Abs(leftLift.transform.position.y - floorHeight) < .06f;
        float beforeStep = body.position.y;
        yield return MoveTo(new Vector3(leftLift.transform.position.x, 0f, leftLift.transform.position.z), .50f);
        float stepped = body.position.y - beforeStep;
        Check("walked onto lift with a small step instead of jumping",
            atBottom && stepped > .12f && stepped < .55f && player.IsGrounded(), $"rise={stepped:F2}m");
        if (Application.isBatchMode)
        {
            Quaternion originalPitch = eye.transform.localRotation;
            eye.transform.localRotation = Quaternion.Euler(67f, 0f, 0f);
            Snap("10-stepped-onto-lift", eye);
            eye.transform.localRotation = originalPitch;
        }

        recorder.PreviewSelectSlot(2);
        recorder.StartRecording();
        bool startsOnStillDeck = recorder.State == PlaybackState.Recording;
        Vector3 rideStart = body.position;
        float platformStart = leftLift.transform.position.y;
        float rideUntil = Time.fixedTime + 4f;
        while (leftLift.transform.position.y < platformStart + 2f && Time.fixedTime < rideUntil)
            yield return PhysicsTick;
        float rode = body.position.y - rideStart.y;
        float platformTravel = leftLift.transform.position.y - platformStart;
        recorder.StartRecording();
        Check("ride carries player; moving deck ends recording and rejects new recording",
            startsOnStillDeck && recorder.State == PlaybackState.Saved && rode > 1.5f &&
            Mathf.Abs(rode - platformTravel) < .24f &&
            Planar(body.position - rideStart).magnitude < .10f,
            $"player={rode:F2}m deck={platformTravel:F2}m state={recorder.State}");
        Snap("11-riding-lift", eye);
        chapter = "Done / Step 5 first-floor route";
        Debug.Log($"L1_STEP5 RESULT={routeOk}");
        if (Application.isBatchMode)
            TianFirstFloorRoute.Finish(routeOk);
        else
        {
            player.PreviewInput = null;
            var look = eye.GetComponent<MouseLook>();
            look.SetPreviewHeading(body.rotation.eulerAngles.y);
            look.enabled = player.IsFirstPersonActive;
        }
    }

    private void Check(string label, bool pass, string detail = "")
    {
        routeOk &= pass;
        Debug.Log($"L1_STEP5 {(pass ? "PASS" : "FAIL")} {label}. {detail}");
    }

    private void SetView(bool firstPerson)
    {
        player.SetPreviewView(firstPerson);
        eye.GetComponent<MouseLook>().enabled = false;
    }

    private void AimAt(Vector3 target)
    {
        Vector3 direction = target - eye.transform.position;
        Aim(direction, 0f);
        eye.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
    }

    private void Aim(Vector3 direction, float pitch)
    {
        Vector3 forward = Planar(direction);
        if (forward.sqrMagnitude < .0001f)
            return;
        Quaternion heading = Quaternion.LookRotation(forward, Vector3.up);
        body.rotation = heading;
        player.transform.rotation = heading;
        eye.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private IEnumerator MoveTo(Vector3 target, float throttle = .95f, Action observe = null)
    {
        float deadline = Time.fixedTime + 2f + Planar(target - body.position).magnitude / (throttle * 3f);
        while (Planar(target - body.position).magnitude > .11f && Time.fixedTime < deadline && body.position.y > 4.6f)
        {
            Vector3 direction = target - body.position;
            Aim(direction, 17f);
            player.PreviewInput = new Vector2(0f, Mathf.Min(throttle, Planar(direction).magnitude * 2.4f));
            yield return PhysicsTick;
            observe?.Invoke();
        }
        player.PreviewInput = Vector2.zero;
        if (Planar(target - body.position).magnitude > .30f)
            Check("reached waypoint", false, $"at={body.position:F3}, wanted={target:F3}");
    }

    private static Vector3 Planar(Vector3 vector) => Vector3.ProjectOnPlane(vector, Vector3.up);

    private void OnGUI()
    {
        if (!string.IsNullOrEmpty(chapter))
            GUI.Box(new Rect(12f, Screen.height - 52f, 530f, 37f), chapter);
    }

    private static IEnumerator Wait(float duration)
    {
        float until = Time.fixedTime + duration;
        while (Time.fixedTime < until)
            yield return PhysicsTick;
    }

    private static T ReadRef<T>(Component component, string name) where T : UnityEngine.Object =>
        new SerializedObject(component).FindProperty(name)?.objectReferenceValue as T;

    private void SnapMap(string label, Vector3 focus)
    {
        if (previewTarget == null)
            return;
        Camera map = player.PreviewObservationCamera;
        Vector3 position = map.transform.position;
        Quaternion rotation = map.transform.rotation;
        float fov = map.fieldOfView;
        map.transform.position = focus + new Vector3(2.8f, 1.6f, -3.4f);
        map.transform.LookAt(focus - Vector3.up * .13f);
        map.fieldOfView = 40f;
        Snap(label, map);
        map.transform.SetPositionAndRotation(position, rotation);
        map.fieldOfView = fov;
    }

    private void Snap(string label, Camera camera)
    {
        if (previewTarget == null)
            return;
        RenderTexture oldTarget = camera.targetTexture;
        RenderTexture active = RenderTexture.active;
        camera.targetTexture = previewTarget;
        camera.Render();
        RenderTexture.active = previewTarget;
        previewPixels.ReadPixels(new Rect(0, 0, previewTarget.width, previewTarget.height), 0, 0);
        previewPixels.Apply();
        File.WriteAllBytes($"/tmp/ym-tian-step5-route/{label}.png", previewPixels.EncodeToPNG());
        RenderTexture.active = active;
        camera.targetTexture = oldTarget;
    }
}
