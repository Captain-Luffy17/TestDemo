using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using YesterdaysMe;

[InitializeOnLoad]
public static class TianFirstPersonPreview
{
    private const string ModeKey = "TianFirstPerson.Mode";
    private const string ResultKey = "TianFirstPerson.Result";

    static TianFirstPersonPreview()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            int mode = SessionState.GetInt(ModeKey, 0);
            if (mode != 0 && state == PlayModeStateChange.EnteredPlayMode)
            {
                var driver = new GameObject("Character preview route").AddComponent<TianFirstPersonPreviewDriver>();
                driver.Capture = mode % 2 == 0;
                driver.MirrorRoute = mode == 3 || mode == 4;
                driver.RecordingRoute = mode == 5 || mode == 6;
                driver.CompareColors = mode == 7 || mode == 8;
                driver.HandsRoute = mode == 9 || mode == 10;
                driver.ReplayCarryRoute = mode >= 11 && mode <= 14;
                driver.ReplayInstallRoute = mode == 13 || mode == 14;
            }
            if (state != PlayModeStateChange.EnteredEditMode)
                return;
            SessionState.EraseInt(ModeKey);
            if (mode > 0 && mode % 2 == 0)
                EditorApplication.Exit(SessionState.GetInt(ResultKey, 1));
        };
    }

    [MenuItem("Tools/Yesterday Me/First Person - Box and Flashlight")]
    private static void Watch() => Open(1);
    public static void Check() => Open(2);

    [MenuItem("Tools/Yesterday Me/Mirror - Carry and Install")]
    private static void WatchMirror() => Open(3);
    public static void CheckMirror() => Open(4);

    [MenuItem("Tools/Yesterday Me/Recording Form - Flashlight")]
    private static void WatchRecording() => Open(5);
    public static void CheckRecording() => Open(6);

    [MenuItem("Tools/Yesterday Me/ModelB - Compare Human and Shadow")]
    public static void WatchColors() => Open(7);
    public static void CheckColors() => Open(8);

    [MenuItem("Tools/Yesterday Me/First Person - Left and Right Hands")]
    public static void WatchHands() => Open(9);
    public static void CheckHands() => Open(10);

    [MenuItem("Tools/Yesterday Me/Tab - Shadow Carry Replay")]
    public static void WatchReplayCarry() => Open(11);
    public static void CheckReplayCarry() => Open(12);

    [MenuItem("Tools/Yesterday Me/Tab - Shadow Item Interactions")]
    public static void WatchReplayInstall() => Open(13);
    public static void CheckReplayInstall() => Open(14);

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

    public static void Finish(bool passed)
    {
        SessionState.SetInt(ResultKey, passed ? 0 : 1);
        EditorApplication.ExitPlaymode();
    }
}

public sealed class TianFirstPersonPreviewDriver : MonoBehaviour
{
    private string Frames => ReplayInstallRoute ? "/tmp/ym-tian-replay-install" : ReplayCarryRoute ? "/tmp/ym-tian-replay-carry" : HandsRoute ? "/tmp/ym-tian-dual-hands" : CompareColors ? "/tmp/ym-tian-modelb-colors" :
        RecordingRoute ? "/tmp/ym-tian-recording-frames" :
        MirrorRoute ? "/tmp/ym-tian-mirror-frames" : "/tmp/ym-tian-first-person-frames";
    public bool Capture { get; set; }
    public bool MirrorRoute { get; set; }
    public bool RecordingRoute { get; set; }
    public bool CompareColors { get; set; }
    public bool HandsRoute { get; set; }
    public bool ReplayCarryRoute { get; set; }
    public bool ReplayInstallRoute { get; set; }
    private PlayerController player;
    private PlayerInteractor interactor;
    private TianCharacterMotion characterMotion;
    private Rigidbody actor, box;
    private CapsuleCollider capsule;
    private Camera eye, sideCamera, observation;
    private PlaybackManager recorder;
    private CarryablePuzzleItem lamp, mirror;
    private PuzzlePlace socket, mirrorSocket;
    private Pose mirrorStart;
    private bool sideView;
    private Light fill;
    private Vector3 lampOrigin, boxHome, boxDirection;
    private Quaternion lampRotation;
    private RenderTexture target;
    private Texture2D pixels;
    private int index, chapter;
    private bool running;
    private Transform lookTarget;
    private Vector3 aimOffset;

    private IEnumerator Start()
    {
        yield return null;
        if (MistInterface.Current != null)
            MistInterface.Current.Show(MistPage.Field);
        yield return null;
        player = FindObjectsOfType<PlayerController>().Single(p => p.isActiveAndEnabled);
        interactor = player.GetComponent<PlayerInteractor>();
        characterMotion = player.GetComponent<TianCharacterMotion>();
        actor = player.GetComponent<Rigidbody>();
        capsule = player.GetComponent<CapsuleCollider>();
        eye = interactor.ViewCamera;
        eye.GetComponent<MouseLook>().enabled = false;
        fill = new GameObject("Preview fill").AddComponent<Light>();
        fill.type = LightType.Point;
        fill.range = 6f;
        fill.color = new Color(.89f, .94f, 1f);
        fill.renderMode = LightRenderMode.ForcePixel;
        SetSideView(false);

        if (RecordingRoute || CompareColors || ReplayCarryRoute)
        {
            observation = player.PreviewObservationCamera;
            recorder = FindObjectOfType<PlaybackManager>();
        }

        var brace = FindObjectsOfType<BoxBrace>().Single();
        box = brace.GetComponent<Rigidbody>();
        boxHome = box.position;
        var platform = (Component)new SerializedObject(brace).FindProperty("platform").objectReferenceValue;
        boxDirection = Vector3.right * Mathf.Sign(platform.transform.position.x - boxHome.x);

        lamp = FindObjectsOfType<CarryablePuzzleItem>().Single(item => item.ItemKind == PuzzleItemKind.Flashlight &&
            item.transform.parent != null && item.transform.parent.name == "Layer3");
        lampOrigin = lamp.transform.position;
        lampRotation = lamp.transform.rotation;
        socket = FindObjectsOfType<MovingPuzzlePlace>().Single().GetComponentInChildren<PuzzlePlace>();

        if (HandsRoute || ReplayCarryRoute)
        {
            var layer = GameObject.Find("Layer1").transform;
            var items = layer.GetComponentsInChildren<CarryablePuzzleItem>();
            lamp = items.Single(item => item.ItemKind == PuzzleItemKind.Flashlight && item.IsAvailable);
            mirror = items.Single(item => item.ItemKind == PuzzleItemKind.Mirror);
            mirrorStart = new Pose(mirror.transform.position, mirror.transform.rotation);
            lampOrigin = lamp.transform.position;
            lampRotation = lamp.transform.rotation;
            socket = layer.GetComponentsInChildren<PuzzlePlace>().Single(place =>
                place.name == "LighterPlace" && place.transform.parent == layer);
            mirrorSocket = FindObjectsOfType<PuzzlePlace>().Single(place => place.name == "MirrorPlace" &&
                place.transform.parent != null && place.transform.parent.name == "Receipter&Mirror");
        }

        if (MirrorRoute)
        {
            mirror = FindObjectsOfType<CarryablePuzzleItem>().Single(item => item.ItemKind == PuzzleItemKind.Mirror &&
                item.name == "Mirror" && item.transform.parent != null && item.transform.parent.name == "Layer2");
            mirrorSocket = FindObjectsOfType<PuzzlePlace>().Single(place => place.name == "MirrorPlace" &&
                place.transform.parent != null && place.transform.parent.name == "Receipter&Mirror");
            mirrorStart = new Pose(mirror.transform.position, mirror.transform.rotation);
            sideCamera = new GameObject("Mirror close-up").AddComponent<Camera>();
            sideCamera.transform.SetParent(transform);
            sideCamera.orthographic = true;
            sideCamera.orthographicSize = 1.34f;
            sideCamera.nearClipPlane = .05f;
            sideCamera.farClipPlane = 16f;
            sideCamera.depth = 18f;
            sideCamera.clearFlags = CameraClearFlags.SolidColor;
            sideCamera.backgroundColor = new Color(.11f, .12f, .15f);
            sideCamera.cullingMask = eye.cullingMask | (1 << 8) | (1 << 9);
            sideCamera.enabled = false;
        }

        if (Capture)
        {
            Time.captureFramerate = Mathf.RoundToInt(1f / Time.fixedDeltaTime);
            Directory.CreateDirectory(Frames);
            target = new RenderTexture(768, 432, 24);
            pixels = new Texture2D(768, 432, TextureFormat.RGB24, false);
            eye.targetTexture = target;
            if (observation != null)
                observation.targetTexture = target;
            if (sideCamera != null)
                sideCamera.targetTexture = target;
            foreach (AudioListener listener in FindObjectsOfType<AudioListener>())
                listener.enabled = false;
        }
        yield return CurrentRoute();
    }

    private void Update()
    {
        if (player == null)
            return;
        if (sideCamera != null && Input.GetKeyDown(KeyCode.F2))
            SetSideView(!sideView);
        if (sideCamera != null)
        {
            sideCamera.enabled = sideView && player.IsFirstPersonActive;
            player.ShowBodyInPreview = sideCamera.enabled;
            eye.enabled = player.IsFirstPersonActive && !sideView;
        }
        if (lookTarget != null)
            AimAt(lookTarget.position + aimOffset);
        if (Input.GetKeyDown(KeyCode.F4) && !running && (RecordingRoute || CompareColors || ReplayCarryRoute || player.IsFirstPersonActive))
            StartCoroutine(CurrentRoute());
    }

    private IEnumerator CurrentRoute()
    {
        if (ReplayInstallRoute)
            return WatchReplayInstall();
        if (ReplayCarryRoute)
            return WatchReplayCarry();
        if (HandsRoute)
            return WatchDualHands();
        if (CompareColors)
            return WatchColorComparison();
        if (RecordingRoute)
            return WatchRecordingForm();
        return MirrorRoute ? WatchMirror() : Route();
    }

    private IEnumerator WatchReplayInstall()
    {
        running = true;
        yield return CheckReplaySocket(lamp, socket, false);
        bool lampPassed = socketReplayPassed;
        yield return CheckReplaySocket(mirror, mirrorSocket, true);
        running = false;
        if (Capture)
            TianFirstPersonPreview.Finish(lampPassed && socketReplayPassed);
    }

    private bool socketReplayPassed;

    private IEnumerator CheckReplaySocket(CarryablePuzzleItem item, PuzzlePlace mount, bool isMirror)
    {
        chapter = isMirror ? 3 : 1;
        recorder.PreviewStopPlayback();
        SetRecordingView(true);
        player.PreviewInput = Vector2.zero;
        Vector3 approach = isMirror ? Vector3.forward : Vector3.back;
        Vector3 worldAnchor = mount.ItemAnchor.position;
        Place(worldAnchor + approach * .92f, -approach);
        item.Drop(worldAnchor + approach * .21f, mount.ItemAnchor.rotation);
        AimAt(worldAnchor + Vector3.up * .06f);
        yield return Move(Vector2.zero, .17f);
        interactor.TryHold(item);
        yield return Move(Vector2.zero, .60f);

        recorder.StartRecording();
        yield return Move(Vector2.zero, .40f);
        mount.Interact(interactor);
        bool placed = mount.PlacedItem == item && !item.IsCarried;
        yield return Move(Vector2.zero, .91f);
        mount.Interact(interactor);
        bool removed = mount.PlacedItem == null && item.IsCarried;
        yield return Move(Vector2.zero, .85f);
        recorder.StopRecording();
        interactor.DropHeldItem(isMirror);
        yield return Move(Vector2.zero, .50f);
        Transform owner = item.transform.parent;

        Vector3 focus = actor.position;
        Place(focus + approach * 1.6f, -approach);
        SetRecordingView(false);
        observation.transform.position = focus - approach * 1.70f + player.transform.right * 2.25f + Vector3.up * 1.4f;
        observation.transform.LookAt(focus);
        observation.fieldOfView = 43f;
        recorder.StartPlayback();
        chapter++;
        yield return Move(Vector2.zero, .25f);
        var ghost = FindObjectsOfType<GhostPlayback>().SingleOrDefault(g => g.IsPlaybackActive);
        var motion = ghost != null ? ghost.GetComponent<TianCharacterMotion>() : null;
        Transform Prop() => isMirror ? motion?.PreviewReplayMirror : motion?.PreviewReplayFlashlight;
        float Reach() => (isMirror ? motion?.PreviewReplayMirrorReach : motion?.PreviewReplayFlashlightReach) ?? 0f;
        bool carried = Prop() != null && Reach() > .98f;
        Vector3 before = carried ? Prop().position : Vector3.zero;
        yield return Move(Vector2.zero, .38f);
        bool reachingMount = VisibleReplayProp(Prop()) && Reach() > .8f && Vector3.Distance(before, Prop().position) > .05f;
        yield return Move(Vector2.zero, .20f);
        bool handWithdraws = Prop() == null && Reach() > .05f && Reach() < .9f;
        yield return Move(Vector2.zero, .29f);
        bool settled = Prop() == null && Reach() < .01f;
        yield return Move(Vector2.zero, .29f);
        float takeDistance = Prop() != null ? Vector3.Distance(Prop().position, worldAnchor) : -1f;
        bool taking = VisibleReplayProp(Prop()) && Reach() > .3f &&
            takeDistance >= 0f && takeDistance < .28f;
        float takeWeight = Reach();
        yield return Move(Vector2.zero, .54f);
        bool recoveredHold = VisibleReplayProp(Prop()) && Reach() > .98f;
        recorder.PreviewStopPlayback();
        bool gameplay = mount.PlacedItem == null && !item.IsCarried && item.transform.parent == owner;
        socketReplayPassed = placed && removed && carried && reachingMount && handWithdraws &&
            settled && taking && recoveredHold && gameplay;
        Debug.Log($"TIAN_REPLAY_INSTALL {item.ItemKind} place={placed}/{removed} hold={carried} " +
            $"reach={reachingMount} withdraw={handWithdraws} settled={settled} take={taking}/{takeDistance:F2}m/{takeWeight:F2} carry={recoveredHold} gameplay={gameplay}");
    }

    private IEnumerator WatchReplayCarry()
    {
        running = true;
        chapter = 0;
        recorder.PreviewStopPlayback();
        SetRecordingView(true);
        lamp.Drop(lampOrigin, lampRotation);
        mirror.Drop(mirrorStart.position, mirrorStart.rotation);
        yield return AimAndInteract(lamp.transform.position, Vector3.forward);
        yield return Move(Vector2.zero, .38f);
        bool initiallyHeld = interactor.RightHandItem == lamp;

        Vector3 start = actor.position;
        Vector3 heading = player.transform.forward;
        recorder.StartRecording();
        yield return Move(Vector2.zero, .68f);
        bool pickedMirror = interactor.TryHold(mirror);
        yield return Move(Vector2.down * .18f, .48f);
        yield return Move(Vector2.zero, .36f);
        interactor.DropHeldItem();
        yield return Move(Vector2.zero, .80f);
        interactor.DropHeldItem(true);
        yield return Move(Vector2.zero, .77f);
        recorder.StopRecording();
        bool actualEmpty = interactor.HeldItem == null;
        Transform lampParent = lamp.transform.parent;
        Transform mirrorParent = mirror.transform.parent;

        Vector3 sideways = Vector3.Cross(Vector3.up, heading);
        Place(start - sideways * 1.15f, sideways);
        SetRecordingView(false);
        Vector3 focus = start - sideways * .35f;
        observation.transform.position = focus + heading * 2.8f + sideways * 1.5f + Vector3.up * 1.65f;
        observation.transform.LookAt(focus);
        observation.fieldOfView = 44f;
        recorder.StartPlayback();
        chapter = 1;
        yield return Move(Vector2.zero, .40f);
        var ghost = FindObjectsOfType<GhostPlayback>().SingleOrDefault(g => g.IsPlaybackActive);
        var motion = ghost != null ? ghost.GetComponent<TianCharacterMotion>() : null;
        bool lampOnly = VisibleReplayProp(motion?.PreviewReplayFlashlight) && motion.PreviewReplayMirror == null;
        chapter = 2;
        yield return Move(Vector2.zero, .84f);
        bool both = VisibleReplayProp(motion?.PreviewReplayFlashlight) && VisibleReplayProp(motion?.PreviewReplayMirror) &&
            ghost.transform.InverseTransformPoint(motion.PreviewReplayFlashlight.position).x >
            ghost.transform.InverseTransformPoint(motion.PreviewReplayMirror.position).x;
        chapter = 3;
        yield return Move(Vector2.zero, .64f);
        bool mirrorOnly = VisibleReplayProp(motion?.PreviewReplayMirror) && motion.PreviewReplayFlashlight == null;
        chapter = 4;
        yield return Move(Vector2.zero, .70f);
        bool empty = motion != null && ghost.IsPlaybackActive && motion.PreviewReplayFlashlight == null &&
            motion.PreviewReplayMirror == null;
        recorder.PreviewStopPlayback();
        bool stopped = ghost != null && !ghost.IsPlaybackActive && motion.PreviewReplayFlashlight == null &&
            motion.PreviewReplayMirror == null;
        bool gameplay = actualEmpty && interactor.HeldItem == null && !lamp.IsCarried && !mirror.IsCarried &&
            lamp.transform.parent == lampParent && mirror.transform.parent == mirrorParent;
        running = false;
        Debug.Log($"TIAN_REPLAY_CARRY input={initiallyHeld}/{pickedMirror} lamp={lampOnly} both={both} " +
            $"mirror={mirrorOnly} empty={empty} stopped={stopped} gameplay={gameplay}");
        if (Capture)
            TianFirstPersonPreview.Finish(initiallyHeld && pickedMirror && lampOnly && both && mirrorOnly &&
                empty && stopped && gameplay);
    }

    private bool VisibleReplayProp(Transform prop) =>
        prop != null && IsInView(observation, prop.position) &&
        prop.GetComponentsInChildren<MeshRenderer>().Any(r => (observation.cullingMask & (1 << r.gameObject.layer)) != 0) &&
        prop.GetComponentsInChildren<Collider>().Length == 0 &&
        prop.GetComponentsInChildren<Rigidbody>().Length == 0;

    private IEnumerator WatchDualHands()
    {
        running = true;
        player.PreviewInput = Vector2.zero;
        box.position = boxHome;
        box.velocity = Vector3.zero;
        if (lamp.IsCarried || lamp.CurrentPlace != null || Vector3.Distance(lamp.transform.position, lampOrigin) > .10f)
            lamp.Drop(lampOrigin, lampRotation);
        if (mirror.IsCarried || mirror.CurrentPlace != null || Vector3.Distance(mirror.transform.position, mirrorStart.position) > .10f)
            mirror.Drop(mirrorStart.position, mirrorStart.rotation);

        chapter = 1;
        yield return AimAndInteract(mirror.transform.position, Vector3.forward);
        yield return Move(Vector2.zero, .65f);
        Vector3 soloLeft = characterMotion.PreviewLeftGripViewport;
        Vector3 soloRight = characterMotion.PreviewRightGripViewport;
        bool solo = interactor.LeftHandItem == mirror && interactor.RightHandItem == null &&
            characterMotion.PreviewFirstPersonBothHands && GripInFrame(soloLeft) && GripInFrame(soloRight);

        chapter = 2;
        yield return AimAndInteract(lamp.transform.position, Vector3.forward);
        yield return Move(Vector2.zero, .56f);
        yield return Move(Vector2.down * .17f, .52f);
        Vector3 left = characterMotion.PreviewLeftGripViewport;
        Vector3 right = characterMotion.PreviewRightGripViewport;
        Vector3 mirrorScreen = eye.WorldToViewportPoint(VisualPivot(mirror));
        Vector3 lampScreen = eye.WorldToViewportPoint(VisualPivot(lamp));
        bool dual = interactor.LeftHandItem == mirror && interactor.RightHandItem == lamp &&
            characterMotion.PreviewFirstPersonBothHands && GripInFrame(left) && GripInFrame(right) &&
            left.x < .5f && right.x > .5f && mirrorScreen.x < .50f && lampScreen.x > .55f;

        chapter = 3;
        yield return AimAndInteract(mirrorSocket.ItemAnchor.position, Vector3.forward);
        yield return Move(Vector2.zero, .62f);
        bool mirrorPlaced = mirrorSocket.PlacedItem == mirror && interactor.LeftHandItem == null &&
            interactor.RightHandItem == lamp && characterMotion.PreviewFirstPersonRightHand;
        AimAt(mirrorSocket.ItemAnchor.position + Vector3.up * .06f);
        interactor.PreviewInteract();
        yield return Move(Vector2.zero, .57f);
        bool mirrorRemoved = interactor.LeftHandItem == mirror && interactor.RightHandItem == lamp;

        chapter = 4;
        yield return AimAndInteract(socket.ItemAnchor.position, Vector3.back);
        yield return Move(Vector2.zero, .57f);
        bool lampPlaced = socket.PlacedItem == lamp && interactor.RightHandItem == null && interactor.LeftHandItem == mirror;
        AimAt(socket.ItemAnchor.position + Vector3.up * .06f);
        interactor.PreviewInteract();
        yield return Move(Vector2.zero, .56f);
        bool lampRemoved = interactor.LeftHandItem == mirror && interactor.RightHandItem == lamp;
        interactor.DropHeldItem(true);
        bool droppedLeft = !mirror.IsCarried && interactor.RightHandItem == lamp;
        interactor.DropHeldItem();
        bool droppedRight = !lamp.IsCarried && interactor.HeldItem == null;

        chapter = 5;
        var bounds = box.GetComponent<Collider>().bounds;
        Vector3 start = boxHome - boxDirection * (bounds.extents.x + capsule.radius + .41f);
        start.y = bounds.min.y;
        Place(start, boxDirection);
        eye.transform.localRotation = Quaternion.Euler(38f, 0f, 0f);
        yield return Move(Vector2.zero, .36f);
        yield return Move(Vector2.up * .36f, .76f);
        float palmError = characterMotion.PreviewFirstPersonPalmError;
        float wristBend = characterMotion.PreviewPushWristBend;
        bool push = characterMotion.PreviewFirstPersonBothHands && wristBend < 58.5f && palmError < .075f &&
            Vector3.Dot(box.position - boxHome, boxDirection) > .35f;

        chapter = 6;
        yield return Move(Vector2.zero, .43f);
        bool handsOff = !characterMotion.PreviewFirstPersonBothHands && !characterMotion.PreviewFirstPersonRightHand;
        yield return Move(Vector2.left * .36f, .52f);
        running = false;
        Debug.Log($"TIAN_DUAL_HANDS solo={solo} soloGrips={soloLeft:F2}/{soloRight:F2} dual={dual} " +
            $"dualGrips={left:F2}/{right:F2} mirrorX={mirrorScreen.x:F2} lampX={lampScreen.x:F2} " +
            $"mirrorSlots={mirrorPlaced}/{mirrorRemoved} lampSlots={lampPlaced}/{lampRemoved} " +
            $"dropped={droppedLeft}/{droppedRight} push={push} palmError={palmError:F3} wristBend={wristBend:F1} handsOff={handsOff}");
        if (Capture)
            TianFirstPersonPreview.Finish(solo && dual && mirrorPlaced && mirrorRemoved && lampPlaced && lampRemoved &&
                droppedLeft && droppedRight && push && handsOff);
    }

    private IEnumerator AimAndInteract(Vector3 position, Vector3 approach)
    {
        Place(position + .92f * approach, -approach);
        AimAt(position + Vector3.up * .06f);
        yield return Move(Vector2.zero, .27f);
        interactor.PreviewInteract();
    }

    private static Vector3 VisualPivot(CarryablePuzzleItem item) =>
        item.transform.Find("Held Item Visual").position;

    private static bool GripInFrame(Vector3 point) =>
        point.x > .035f && point.x < .965f && point.y > .07f && point.y < .94f && point.z > .30f;

    private IEnumerator WatchColorComparison()
    {
        running = true;
        recorder.StopRecording();
        player.PreviewInput = Vector2.zero;
        SetRecordingView(true);
        if (lamp.IsCarried || lamp.CurrentPlace != null)
            lamp.Drop(lampOrigin, lampRotation);
        chapter = 1;
        Place(lampOrigin + Vector3.right * .70f, Vector3.left);
        AimAt(lamp.transform.position);
        yield return Move(Vector2.zero, .24f);
        interactor.PreviewInteract();
        yield return Move(Vector2.zero, .64f);
        Material hand = characterMotion.PreviewArmMaterial;
        bool coloredHand = interactor.HeldItem == lamp && hand != null && hand.mainTexture != null &&
            characterMotion.PreviewPaintedArm;

        SetRecordingView(false);
        Vector3 focus = actor.position - Vector3.up * .10f;
        observation.transform.position = focus + new Vector3(-2.8f, 1.18f, 2.50f);
        observation.transform.LookAt(focus);
        observation.fieldOfView = 33f;
        fill.intensity = 2.6f;

        chapter = 2;
        yield return Move(Vector2.zero, 1.10f);
        Material human = characterMotion.PreviewBodyMaterial;
        bool coloredBody = human != null && human == hand && human.color.a > .95f &&
            characterMotion.PreviewPaintedBody;
        chapter = 3;
        recorder.StartRecording();
        yield return Move(Vector2.zero, 1.25f);
        Material shadow = characterMotion.PreviewBodyMaterial;
        bool shadowOriginal = shadow != null && shadow != human && shadow.name == "GhostSculpt" && shadow.color.a < .8f && !characterMotion.PreviewPaintedBody;
        recorder.StopRecording();
        chapter = 4;
        yield return Move(Vector2.zero, .62f);
        bool restored = characterMotion.PreviewBodyMaterial == human && interactor.HeldItem == lamp;
        running = false;
        Debug.Log($"TIAN_PALETTE hand={coloredHand} human={coloredBody} shadow={shadowOriginal} restored={restored}");
        if (Capture)
            TianFirstPersonPreview.Finish(coloredHand && coloredBody && shadowOriginal && restored);
    }

    private IEnumerator WatchRecordingForm()
    {
        running = true;
        player.PreviewInput = Vector2.zero;
        SetRecordingView(true);
        if (lamp.IsCarried || lamp.CurrentPlace != null)
            lamp.Drop(lampOrigin, lampRotation);

        chapter = 1;
        Place(lampOrigin + Vector3.right * .70f, Vector3.left);
        AimAt(lamp.transform.position);
        yield return Move(Vector2.zero, .24f);
        interactor.PreviewInteract();
        yield return Move(Vector2.zero, .60f);
        Material human = characterMotion.PreviewArmMaterial;
        int playerLayer = player.gameObject.layer;
        int capsuleLayer = capsule.gameObject.layer;
        bool solid = capsule.enabled && !capsule.isTrigger && !actor.isKinematic;
        bool heldAtStart = interactor.HeldItem == lamp && lamp.IsCarried;

        chapter = 2;
        recorder.StartRecording();
        yield return Move(Vector2.zero, .39f);
        Material shadow = characterMotion.PreviewArmMaterial;
        bool armsSwitch = human != null && shadow != null && human != shadow &&
            shadow.color.a < human.color.a && recorder.State == PlaybackState.Recording;
        yield return Move(Vector2.down * .23f, .62f);
        yield return Move(Vector2.zero, .15f);

        chapter = 3;
        Vector3 focus = actor.position + Vector3.up * .04f;
        SetRecordingView(false);
        FrameRecordingTab(focus - Vector3.right * .36f);
        yield return Move(Vector2.zero, .75f);
        bool tabRecording = !player.IsFirstPersonActive && observation.enabled && !eye.enabled &&
            characterMotion.PreviewBodyMaterial == shadow && characterMotion.PreviewArmMaterial == null &&
            recorder.State == PlaybackState.Recording;

        chapter = 4;
        SetRecordingView(true);
        recorder.StopRecording();
        yield return Move(Vector2.zero, .39f);
        bool manual = recorder.State == PlaybackState.Saved && recorder.HasRecording &&
            characterMotion.PreviewArmMaterial == human;
        yield return Move(Vector2.right * .29f, .48f);
        yield return Move(Vector2.zero, .18f);

        chapter = 5;
        SetRecordingView(false);
        FrameRecordingTab(focus);
        recorder.StartPlayback();
        yield return Move(Vector2.zero, .64f);
        var replay = FindObjectsOfType<GhostPlayback>().FirstOrDefault(g => g.IsPlaybackActive);
        bool together = recorder.State == PlaybackState.Playing && !player.IsFirstPersonActive &&
            replay != null && replay.gameObject.layer != player.gameObject.layer &&
            replay.GetComponent<TianCharacterMotion>().PreviewBodyMaterial == shadow &&
            characterMotion.PreviewBodyMaterial == human && Vector3.Distance(replay.transform.position, actor.position) > .45f &&
            IsInView(observation, replay.transform.position) && IsInView(observation, actor.position);
        yield return Move(Vector2.zero, .32f);

        chapter = 6;
        SetRecordingView(true);
        recorder.StartRecording();
        float began = Time.time;
        float cap = recorder.MaxRecordingDuration;
        yield return Move(Vector2.zero, .60f);
        bool autoStartsShadow = recorder.State == PlaybackState.Recording &&
            characterMotion.PreviewArmMaterial == shadow;
        // Run the project's real 20-second timer, capturing only the beginning and last half-second.
        while (recorder.State == PlaybackState.Recording && recorder.Elapsed < cap - .48f &&
            Time.time - began < cap + .5f)
            yield return null;
        yield return Move(Vector2.zero, .56f);
        float elapsed = Time.time - began;
        bool automatic = recorder.State == PlaybackState.Saved && recorder.HasRecording &&
            characterMotion.PreviewArmMaterial == human && elapsed >= cap - .08f && elapsed <= cap + .35f;

        chapter = 7;
        yield return Move(Vector2.zero, .53f);
        SetRecordingView(false);
        FrameRecordingTab(focus);
        yield return Move(Vector2.zero, .37f);
        bool autoBody = characterMotion.PreviewBodyMaterial == human;
        SetRecordingView(true);
        bool stillHeld = interactor.HeldItem == lamp && lamp.IsCarried;
        bool gameplay = solid && capsule.enabled && !capsule.isTrigger && !actor.isKinematic &&
            player.gameObject.layer == playerLayer && capsule.gameObject.layer == capsuleLayer;

        running = false;
        Debug.Log($"TIAN_FORM held={heldAtStart}/{stillHeld} arms={armsSwitch} tab={tabRecording} manual={manual} " +
            $"replayTogether={together} autoShadow={autoStartsShadow} auto={automatic} autoTab={autoBody} " +
            $"elapsed={elapsed:F2}/{cap:F2} gameplay={gameplay}");
        if (Capture)
            TianFirstPersonPreview.Finish(heldAtStart && stillHeld && armsSwitch && tabRecording && manual &&
                together && autoStartsShadow && automatic && autoBody && gameplay);
    }

    private void SetRecordingView(bool firstPerson)
    {
        player.SetPreviewView(firstPerson);
        eye.GetComponent<MouseLook>().enabled = false;
        fill.transform.SetParent(firstPerson ? eye.transform : observation.transform, false);
        fill.transform.localPosition = firstPerson ? new Vector3(-.26f, .32f, -.06f) : new Vector3(-.25f, .40f, .80f);
        fill.intensity = firstPerson ? 1.05f : 2.3f;
        if (Capture)
        {
            eye.GetComponent<AudioListener>().enabled = false;
            observation.GetComponent<AudioListener>().enabled = false;
        }
    }

    private void FrameRecordingTab(Vector3 focus)
    {
        // Frame the existing observation camera closer only inside this Play Mode preview.
        observation.transform.position = focus + new Vector3(-2.2f, 1.68f, 3.25f);
        observation.transform.LookAt(focus);
        observation.fieldOfView = 44f;
    }

    private static bool IsInView(Camera view, Vector3 point)
    {
        Vector3 screen = view.WorldToViewportPoint(point);
        return screen.z > 0f && screen.x > 0f && screen.x < 1f && screen.y > 0f && screen.y < 1f;
    }

    private void SetSideView(bool enabled)
    {
        sideView = enabled;
        Transform view = sideView ? sideCamera.transform : eye.transform;
        fill.transform.SetParent(view, false);
        fill.transform.localPosition = sideView ? new Vector3(-.45f, .53f, .75f) : new Vector3(-.26f, .32f, -.06f);
        fill.intensity = sideView ? 2.4f : 1.05f;
        player.ShowBodyInPreview = sideView && player.IsFirstPersonActive;
        eye.enabled = player.IsFirstPersonActive && !sideView;
        if (sideCamera != null)
            sideCamera.enabled = player.IsFirstPersonActive && sideView;
    }

    private void SideShot(Vector3 targetPoint, Vector3 offset)
    {
        sideCamera.transform.position = targetPoint + offset;
        sideCamera.transform.LookAt(targetPoint);
    }

    private IEnumerator WatchMirror()
    {
        running = true;
        player.PreviewInput = Vector2.zero;
        if (mirror.IsCarried || mirror.CurrentPlace != null || Vector3.Distance(mirror.transform.position, mirrorStart.position) > .05f)
            mirror.Drop(mirrorStart.position, mirrorStart.rotation);
        SetSideView(false);

        chapter = 1;
        Vector3 start = mirrorStart.position + Vector3.right * .72f;
        Place(start, Vector3.left);
        AimAt(mirror.transform.position);
        SideShot(actor.position + Vector3.up * .12f, new Vector3(-.78f, 1.32f, 3.18f));
        yield return Move(Vector2.zero, .42f);
        interactor.PreviewInteract();
        var surface = mirror.GetComponent<MirrorSurface>();
        bool picked = interactor.HeldItem == mirror && mirror.IsCarried && !surface.IsInstalled;
        yield return Move(Vector2.zero, .58f);
        bool bothHands = characterMotion.PreviewFirstPersonBothHands && characterMotion.PreviewMirrorHands > .95f;

        chapter = 2;
        SetSideView(true);
        Vector3 walkStart = actor.position;
        yield return Move(Vector2.down * .26f, .67f);
        yield return Move(Vector2.zero, .29f);
        float carried = Vector3.ProjectOnPlane(actor.position - walkStart, Vector3.up).magnitude;
        bool outsideHands = characterMotion.PreviewMirrorHands > .95f && interactor.HeldItem == mirror;

        chapter = 3;
        Vector3 mount = mirrorSocket.ItemAnchor.position;
        Place(mount + Vector3.forward * .80f, Vector3.back);
        AimAt(mount + Vector3.up * .07f);
        SideShot((mount + actor.position) * .5f + Vector3.up * .23f, new Vector3(-3.15f, 1.36f, 1.1f));
        yield return Move(Vector2.zero, .37f);
        interactor.PreviewInteract();
        bool mounted = mirror.CurrentPlace == mirrorSocket && mirrorSocket.PlacedItem == mirror && surface.IsInstalled;
        yield return Move(Vector2.zero, .17f);
        bool installingHands = characterMotion.PreviewMirrorHands > .8f;
        yield return Move(Vector2.zero, .47f);
        var visualRoot = mirror.transform.Find("Held Item Visual");
        bool settled = visualRoot != null && visualRoot.localPosition.sqrMagnitude < .0001f &&
            Quaternion.Angle(visualRoot.localRotation, Quaternion.identity) < .1f &&
            characterMotion.PreviewMirrorHands < .02f;
        float anchorError = Vector3.Distance(mirror.transform.position, mirrorSocket.ItemAnchor.position);

        chapter = 4;
        SetSideView(false);
        AimAt(mirrorSocket.ItemAnchor.position + Vector3.up * .06f);
        yield return Move(Vector2.zero, .28f);
        interactor.PreviewInteract();
        bool removed = mirror.IsCarried && interactor.HeldItem == mirror && mirrorSocket.PlacedItem == null &&
            mirror.CurrentPlace == null && !surface.IsInstalled;
        yield return Move(Vector2.zero, .58f);
        bool heldAgain = characterMotion.PreviewFirstPersonBothHands && characterMotion.PreviewMirrorHands > .95f;
        running = false;
        Debug.Log($"TIAN_MIRROR picked={picked} firstPersonHands={bothHands} traveled={carried:F3} " +
            $"thirdPersonHands={outsideHands} mounted={mounted} installingHands={installingHands} " +
            $"settled={settled} anchorError={anchorError:F3} removed={removed} firstPersonAgain={heldAgain}");
        if (Capture)
            TianFirstPersonPreview.Finish(picked && bothHands && outsideHands && carried > .25f && mounted &&
                installingHands && settled && anchorError < .01f && removed && heldAgain);
    }

    private IEnumerator Route()
    {
        running = true;
        player.PreviewInput = Vector2.zero;
        box.position = boxHome;
        box.velocity = Vector3.zero;
        if (lamp.IsCarried || lamp.CurrentPlace != null || Vector3.Distance(lamp.transform.position, lampOrigin) > .05f)
            lamp.Drop(lampOrigin, lampRotation);
        var boxBounds = box.GetComponent<Collider>().bounds;
        Vector3 start = boxHome - boxDirection * (boxBounds.extents.x + capsule.radius + .41f);
        start.y = boxBounds.min.y;
        Place(start, boxDirection);
        chapter = 1;
        eye.transform.localRotation = Quaternion.Euler(38f, 0f, 0f);
        yield return Move(Vector2.zero, .40f);
        yield return Move(Vector2.up * .36f, .78f);
        bool hands = characterMotion.PreviewFirstPersonBothHands;
        float palmError = characterMotion.PreviewFirstPersonPalmError;
        float pushed = Vector3.Dot(box.position - boxHome, boxDirection);

        chapter = 2;
        yield return Move(Vector2.zero, .27f);
        bool withdrawn = !characterMotion.PreviewFirstPersonBothHands && !characterMotion.PreviewFirstPersonRightHand;
        yield return Move(Vector2.left * .36f, .65f);
        yield return Move(Vector2.zero, 2.8f, .95f);
        Vector3 offset = box.position - boxHome;
        float remaining = Vector3.Dot(offset, boxDirection);

        chapter = 3;
        Vector3 pickup = lampOrigin + Vector3.right * .70f;
        Place(pickup, Vector3.left);
        AimAt(lamp.transform.position);
        yield return Move(Vector2.zero, .39f);
        interactor.PreviewInteract();
        bool picked = interactor.HeldItem == lamp && lamp.IsCarried;
        yield return Move(Vector2.zero, .54f);
        bool holding = characterMotion.PreviewFirstPersonRightHand;
        yield return Move(Vector2.down * .23f, .52f);
        bool holdingWhileMoving = characterMotion.PreviewFirstPersonRightHand && lamp.IsCarried;
        yield return Move(Vector2.zero, .26f);

        chapter = 4;
        Vector3 mount = socket.ItemAnchor.position;
        Place(mount + Vector3.forward * .87f, Vector3.back);
        lookTarget = socket.ItemAnchor;
        aimOffset = Vector3.up * .10f;
        AimAt(lookTarget.position + aimOffset);
        yield return Move(Vector2.zero, .24f);
        interactor.PreviewInteract();
        bool installed = socket.PlacedItem == lamp && lamp.CurrentPlace == socket;
        yield return Move(Vector2.zero, .14f);
        bool placingHand = characterMotion.PreviewFirstPersonRightHand;
        yield return Move(Vector2.zero, .48f);
        bool handOff = !characterMotion.PreviewFirstPersonRightHand;

        chapter = 5;
        yield return Move(Vector2.zero, .16f);
        interactor.PreviewInteract();
        bool removed = interactor.HeldItem == lamp && lamp.IsCarried && socket.PlacedItem == null;
        lookTarget = null;
        yield return Move(Vector2.zero, .57f);
        bool holdingAgain = characterMotion.PreviewFirstPersonRightHand;
        running = false;
        Debug.Log($"TIAN_FP push={pushed:F3} bothHands={hands} palmError={palmError:F3} releasedHands={withdrawn} " +
            $"boxOffset={remaining:F3} picked={picked} held={holding}/{holdingWhileMoving} mounted={installed} " +
            $"placeHand={placingHand} handsOff={handOff} removed={removed} holdAgain={holdingAgain}");
        if (Capture)
            TianFirstPersonPreview.Finish(hands && palmError < .08f && pushed > .35f && withdrawn && remaining < .10f &&
                picked && holding && holdingWhileMoving && installed && placingHand && handOff && removed && holdingAgain);
    }

    private void AimAt(Vector3 targetPoint)
    {
        eye.transform.rotation = Quaternion.LookRotation(targetPoint - eye.transform.position, Vector3.up);
    }

    private void Place(Vector3 candidate, Vector3 heading)
    {
        if (Physics.Raycast(candidate + Vector3.up * .95f, Vector3.down, out RaycastHit shot, 3f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            candidate.y = shot.point.y;
        candidate.y += capsule.height * .5f + .023f;
        Quaternion rotation = Quaternion.LookRotation(heading);
        actor.position = candidate;
        actor.rotation = rotation;
        actor.velocity = Vector3.zero;
        player.transform.SetPositionAndRotation(candidate, rotation);
        eye.transform.localRotation = Quaternion.identity;
        Physics.SyncTransforms();
    }

    private IEnumerator Move(Vector2 control, float duration, float captureDuration = float.PositiveInfinity)
    {
        player.PreviewInput = control;
        float start = Time.fixedTime;
        float end = start + duration;
        while (Time.fixedTime + .0005f < end)
        {
            yield return new WaitForFixedUpdate();
            if (!Capture || Time.fixedTime - start > captureDuration ||
                Mathf.RoundToInt(Time.fixedTime / Time.fixedDeltaTime) % 4 != 0)
                continue;

            yield return null;
            Camera activeView = (RecordingRoute || CompareColors || ReplayCarryRoute) && !player.IsFirstPersonActive
                ? observation : sideView ? sideCamera : eye;
            activeView.Render();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(Path.Combine(Frames, $"{index:D4}.png"), pixels.EncodeToPNG());
            File.AppendAllText(Path.Combine(Frames, "captions.txt"), $"{index++:D4} {chapter}\n");
            RenderTexture.active = previous;
        }
    }

    private void OnGUI()
    {
        if (Capture || eye == null || (!RecordingRoute && !CompareColors && !ReplayCarryRoute && !player.IsFirstPersonActive))
            return;
        if (ReplayInstallRoute)
        {
            string[] labels = { "", "录制手电装取", "回放手电装取", "录制镜子装取", "回放镜子装取" };
            GUI.Box(new Rect(12f, Screen.height - 48f, 310f, 34f), running ? labels[chapter] : "F4 重播");
            return;
        }
        if (ReplayCarryRoute)
        {
            string[] labels = { "录制拿放路线", "回放：右手持灯", "回放：左镜右灯", "回放：左手拿镜子",
                "回放：两手放空" };
            GUI.Box(new Rect(12f, Screen.height - 48f, 310f, 34f), running ? labels[chapter] : "F4 重播");
            return;
        }
        if (CompareColors)
        {
            string appearance = recorder.State == PlaybackState.Recording ? "影子形态" : "真人形态";
            GUI.Box(new Rect(12f, Screen.height - 48f, 250f, 34f), running ? appearance : appearance + "   |   R 切换 / F4 重播");
            return;
        }
        if (RecordingRoute)
        {
            string[] formCaptions = { "", "真人持灯", "开始录制，手部切成影子", "Tab 全身：录制中的影子",
                "手动结束，恢复真人", "回放：真人与影子同屏", "等待 20 秒自动结束", "自动结束，恢复真人" };
            string label = running ? formCaptions[chapter] : "F4 重播形态验收";
            if (running && recorder.State == PlaybackState.Recording)
                label += $"   {recorder.Elapsed:F1} / {recorder.MaxRecordingDuration:F0} 秒";
            GUI.Box(new Rect(12f, Screen.height - 48f, 445f, 34f), label);
            return;
        }
        if (HandsRoute)
        {
            string[] labels = { "", "双手拿镜子", "左镜子 / 右手电", "有灯时装取镜子", "有镜子时装取手电",
                "双手推箱", "松手收回" };
            GUI.Box(new Rect(12f, Screen.height - 48f, 300f, 34f), running ? labels[chapter] : "F4 重播");
            return;
        }
        string[] captions = MirrorRoute
            ? new[] { "", "Pick up the mirror", "Carry the mirror", "Fit the mirror into its mount", "Remove the mirror" }
            : new[] { "", "Push the box", "Release and step aside", "Pick up and carry the flashlight",
                "Mount the flashlight", "Remove the flashlight" };
        string instructions = MirrorRoute ? "F4 replay   /   F2 change view" : "F4 replay the route";
        GUI.Box(new Rect(12f, Screen.height - 48f, 420f, 34f), running ? captions[chapter] : instructions);
    }
}
