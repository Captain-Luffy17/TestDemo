using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace YesterdaysMe
{
    /// <summary>Audio bindings for the final scene. The puzzle components still own all gameplay state.</summary>
    public sealed class FinalSceneAudio : MonoBehaviour
    {
        private const string ClipFolder = "FinalMap/Audio/";
        private const float StepDistance = 2.75f;
        private const float FirstStepDistance = .62f;
        private const float FootstepVolume = .39f;
        private const float LandingVolume = .51f;
        private const float WaterVolume = .19f;
        private const float VentVolume = .16f;

        private static FinalSceneAudio active;
        private readonly List<Action> sampleWorld = new List<Action>();
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private PlayerController player;
        private Rigidbody playerBody;
        private DoorMover exitDoor;
        private AudioSource controls, items, feet, water, vent;
        private AudioClip[] concreteSteps, metalSteps;
        private Transform lowerFloor, middleFloor, upperFloor, previousSurface;
        private Vector3 previousPlayerPosition, previousSurfacePosition;
        private bool ready, sampledFeet, wasGrounded, upperRoom, completed;
        private float highestAirY, strideDistance;
        private int footstepIndex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        internal static bool IsFinalScene(Scene scene) => scene.path == "Assets/TestFinalScene.unity";

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!IsFinalScene(scene)) return;
            var root = new GameObject("TestFinalScene Audio");
            SceneManager.MoveGameObjectToScene(root, scene);
            active = root.AddComponent<FinalSceneAudio>();
        }

        private void Start()
        {
            GameObject[] roots = gameObject.scene.GetRootGameObjects();
            player = Array.Find(Collect<PlayerController>(roots), component =>
                component.isActiveAndEnabled && component.GetComponentInParent<GhostPlayback>() == null);
            if (!player) return;

            AudioListener listener = player.SceneAudioListener;
            if (listener != null)
            {
                foreach (AudioListener candidate in Collect<AudioListener>(roots))
                    candidate.enabled = candidate == listener;
            }

            playerBody = player.GetComponent<Rigidbody>();
            lowerFloor = FindRoot(roots, "Layer1");
            middleFloor = FindRoot(roots, "Layer2");
            upperFloor = FindRoot(roots, "Layer3");
            controls = Emitter("Recording and finale", transform, .48f);
            items = Emitter("Optical items", transform, .62f, 2f, 9f);
            feet = Emitter("Player steps", player.transform, 1f);
            water = Loop("Water ambience", transform, Load("RoomWater"));
            vent = Loop("Vent ambience", transform, Load("RoomVent"));
            water.gameObject.AddComponent<ClaritySound>();
            vent.gameObject.AddComponent<ClaritySound>();
            concreteSteps = LoadSteps("ConcreteStep");
            metalSteps = LoadSteps("MetalStep");

            var stands = Collect<MovingPuzzlePlace>(roots);
            var pairedDoors = Collect<DoorPairSwitch>(roots);
            foreach (MovingPuzzlePlace stand in stands) BindTimingStand(stand);

            foreach (PressurePlateSwitch plate in Collect<PressurePlateSwitch>(roots))
                if (!plate.ControlsTimingStand)
                    WatchEdges(plate, () => plate.IsAudiblyPressed, "PlatePress", "PlateRelease", .70f, 2f, 16f);

            foreach (BridgeMover bridge in Collect<BridgeMover>(roots))
                WatchEdges(bridge, () => bridge.IsFullyExtended, "BridgeLock", null, .82f, 4f, 30f);

            foreach (DoorMover door in Collect<DoorMover>(roots))
            {
                bool firstOfPair = Array.Exists(pairedDoors, pair => pair.FirstDoor == door);
                bool secondOfPair = Array.Exists(pairedDoors, pair => pair.SecondDoor == door);
                string clip = door == exitDoor ? "ExitPassable" : secondOfPair ? "DoorTwoClear" : "DoorOneClear";
                BindDoor(door, clip, firstOfPair);
            }

            foreach (MovingPlatform lift in Collect<MovingPlatform>(roots)) BindLift(lift);

            foreach (PowerVisibilityTarget target in Collect<PowerVisibilityTarget>(roots))
                if (target.name == "暗道")
                    WatchEdges(target, () => target.IsVisible, "DarkPassageOpen", null, .64f, 3f, 23f);

            foreach (LightReceiver receiver in Collect<LightReceiver>(roots))
            {
                if (Array.Exists(stands, stand => stand.TimingReceiver == receiver)) continue;
                PowerGameObjectTarget gate = receiver.GetComponent<PowerGameObjectTarget>();
                bool revealsStairs = gate && gate.Target && gate.Target.name == "Stairs";
                WatchEdges(receiver, () => receiver.IsPowered, revealsStairs ? "MirrorCircuitOn" : "ReceiverOn",
                    null, .56f, 3f, revealsStairs ? 34f : 22f);
            }

            foreach (BoxBrace box in Collect<BoxBrace>(roots)) BindBox(box);

            ready = true;
            Debug.Log($"FinalScene audio ready: {sampleWorld.Count} world bindings, {clips.Count} clips preloaded.");
        }

        private void BindTimingStand(MovingPuzzlePlace stand)
        {
            if (stand.ExitDoor) exitDoor = stand.ExitDoor;
            WatchEdges(stand, () => stand.IsStopped, "ReceiverBrake", null, .69f, 6f, 24f);
            Component source = stand.TimingReceiver ? (Component)stand.TimingReceiver : stand;
            WatchEdges(source, () => stand.IsLatched, "BeamConfirmed", null, .69f, 6f, 24f);
        }

        private void BindDoor(DoorMover door, string cue, bool firstOfPair)
        {
            AudioSource source = Emitter(cue, door.transform, .68f, 3f, 20f);
            AudioClip clip = Load(cue);
            bool sampled = false;
            bool wasOpen = false;
            bool initialOpening = firstOfPair || door.WantsOpen;
            sampleWorld.Add(() =>
            {
                if (!door || !door.isActiveAndEnabled) return;
                bool open = door.IsFullyOpen;
                if (sampled && open && !wasOpen && !initialOpening)
                    Play(source, clip);
                if (open || !door.WantsOpen) initialOpening = false;
                wasOpen = open;
                sampled = true;
            });
        }

        private void WatchEdges(Component emitter, Func<bool> state, string on, string off,
            float volume, float minDistance, float maxDistance)
        {
            AudioSource source = Emitter(on, emitter.transform, volume, minDistance, maxDistance);
            AudioClip onClip = Load(on);
            AudioClip offClip = off == null ? null : Load(off);
            bool sampled = false;
            bool previous = false;
            sampleWorld.Add(() =>
            {
                if (!emitter || !emitter.gameObject.activeInHierarchy)
                {
                    sampled = false;
                    return;
                }

                bool current = state();
                if (sampled && current != previous) Play(source, current ? onClip : offClip);
                sampled = true;
                previous = current;
            });
        }

        private void BindLift(MovingPlatform lift)
        {
            AudioSource actions = Emitter("Lift start and arrival", lift.transform, .64f, 3f, 18f);
            AudioSource motor = Loop("Lift motor", lift.transform, Load("LiftRun"), 3f, 18f);
            AudioClip start = Load("LiftStart");
            AudioClip arrival = Load("LiftArrive");
            Vector3 previous = lift.AudioPosition;
            Vector3 previousDirection = Vector3.zero;
            bool wasAtEndpoint = lift.IsAtEndpoint;
            int step = 0;
            bool motorRunning = false;
            sampleWorld.Add(() =>
            {
                if (!lift || !lift.isActiveAndEnabled) return;
                if (step != physicsStep)
                {
                    step = physicsStep;
                    Vector3 position = lift.AudioPosition;
                    Vector3 delta = position - previous;
                    bool moved = delta.sqrMagnitude > .00000001f;
                    bool atEnd = lift.IsAtEndpoint;
                    if (moved && (previousDirection == Vector3.zero || Vector3.Dot(delta, previousDirection) < 0f))
                        Play(actions, start);
                    if (moved && atEnd && !wasAtEndpoint)
                        Play(actions, arrival);

                    motorRunning = moved && !atEnd;
                    previousDirection = motorRunning ? delta : Vector3.zero;
                    previous = position;
                    wasAtEndpoint = atEnd;
                }

                FadeLoop(motor, motorRunning ? .32f : 0f, .14f);
            });
        }

        private void BindBox(BoxBrace box)
        {
            Rigidbody body = box.GetComponent<Rigidbody>();
            AudioSource actions = Emitter("Box sliding contacts", box.transform, .48f, 2f, 12f);
            AudioSource friction = Loop("Box sliding loop", box.transform, Load("CrateMoving"), 2f, 12f);
            AudioClip start = Load("CrateStart");
            AudioClip stop = Load("CrateStop");
            bool moved = false;
            sampleWorld.Add(() =>
            {
                if (!body || !box.isActiveAndEnabled) return;
                float speed = Vector3.ProjectOnPlane(body.velocity, Vector3.up).magnitude;
                bool sliding = speed > (moved ? .055f : .13f);
                if (sliding != moved) Play(actions, sliding ? start : stop);
                FadeLoop(friction, sliding ? Mathf.Lerp(.18f, .40f, Mathf.InverseLerp(.13f, 2.4f, speed)) : 0f, .14f);
                moved = sliding;
            });
        }

        private int physicsStep;

        private void FixedUpdate()
        {
            physicsStep++;
            if (!ready || !playerBody || completed) return;

            Vector3 position = playerBody.position;
            bool grounded = player.TryGetGround(out RaycastHit ground) && playerBody.velocity.y <= .65f;
            var groundTransform = grounded && ground.collider ? ground.collider.transform : null;
            MovingPlatform lift = groundTransform ? groundTransform.GetComponentInParent<MovingPlatform>() : null;
            BridgeMover bridge = groundTransform ? groundTransform.GetComponentInParent<BridgeMover>() : null;
            Transform surface = lift ? lift.transform : bridge ? bridge.transform : groundTransform;
            Vector3 surfacePosition = surface ? surface.position : Vector3.zero;
            Vector3 delta = position - previousPlayerPosition;
            if (sampledFeet && delta.sqrMagnitude < 2.25f)
            {
                if (!grounded)
                {
                    highestAirY = wasGrounded ? Mathf.Max(previousPlayerPosition.y, position.y)
                        : Mathf.Max(highestAirY, position.y);
                    strideDistance = 0f;
                    timeForFirstStep = true;
                }
                else if (!wasGrounded)
                {
                    float drop = highestAirY - position.y;
                    if (drop >= .32f)
                        Play(feet, Load(drop > 2.6f ? "LandingHeavy" : "LandingNormal"), LandingVolume);
                }
                else
                {
                    if (surface && surface == previousSurface) delta -= surfacePosition - previousSurfacePosition;
                    float planarDistance = Vector3.ProjectOnPlane(delta, Vector3.up).magnitude;
                    if (planarDistance < .003f)
                    {
                        strideDistance = 0f;
                        timeForFirstStep = true;
                    }
                    else
                        SampleStep(planarDistance, lift || bridge);
                }
            }
            else
            {
                highestAirY = position.y;
                strideDistance = 0f;
                timeForFirstStep = true;
            }

            if (groundTransform)
            {
                if (lowerFloor && groundTransform.IsChildOf(lowerFloor)) upperRoom = false;
                else if ((middleFloor && groundTransform.IsChildOf(middleFloor)) ||
                         (upperFloor && groundTransform.IsChildOf(upperFloor))) upperRoom = true;
            }

            previousPlayerPosition = position;
            previousSurface = surface;
            previousSurfacePosition = surfacePosition;
            wasGrounded = grounded;
            sampledFeet = true;
        }

        private bool timeForFirstStep = true;

        private void SampleStep(float distance, bool metal)
        {
            strideDistance += distance;
            float required = timeForFirstStep ? FirstStepDistance : StepDistance;
            if (strideDistance < required) return;
            strideDistance -= required;
            timeForFirstStep = false;
            AudioClip[] choices = metal ? metalSteps : concreteSteps;
            Play(feet, choices[footstepIndex], FootstepVolume);
            footstepIndex = (footstepIndex + 1) % choices.Length;
        }

        private void LateUpdate()
        {
            if (!ready) return;
            foreach (Action sample in sampleWorld) sample();
            FadeLoop(water, !completed && !upperRoom ? WaterVolume : 0f, .65f);
            FadeLoop(vent, !completed && upperRoom ? VentVolume : 0f, .65f);
        }

        internal static void PlayControl(Component caller, string clip)
        {
            if (IsActiveFor(caller)) Play(active.controls, active.Load(clip));
        }

        internal static void PlayItem(CarryablePuzzleItem caller, string clip, Vector3 position)
        {
            if (!IsActiveFor(caller) || (caller.ItemKind != PuzzleItemKind.Flashlight &&
                caller.ItemKind != PuzzleItemKind.Mirror)) return;
            active.items.transform.position = position;
            Play(active.items, active.Load(clip));
        }

        internal static void PlayEnding(TapeEndingSequence ending)
        {
            if (!IsActiveFor(ending) || active.completed) return;

            active.completed = true;
            Play(active.controls, active.Load("MEEnding"), 1f);
        }

        private static bool IsActiveFor(Component caller) =>
            active && active.ready && caller.gameObject.scene == active.gameObject.scene;

        private void OnDestroy()
        {
            if (active == this) active = null;
        }

        private AudioClip[] LoadSteps(string prefix)
        {
            var set = new AudioClip[4];
            for (int i = 0; i < set.Length; i++) set[i] = Load(prefix + (i + 1));
            return set;
        }

        private AudioClip Load(string name)
        {
            if (clips.TryGetValue(name, out AudioClip clip)) return clip;
            clip = Resources.Load<AudioClip>(ClipFolder + name);
            clips.Add(name, clip);
            if (!clip) Debug.LogWarning("Missing TestFinalScene audio: " + name, this);
            return clip;
        }

        private static T[] Collect<T>(GameObject[] roots) where T : Component
        {
            var components = new List<T>();
            foreach (GameObject root in roots) components.AddRange(root.GetComponentsInChildren<T>(true));
            return components.ToArray();
        }

        private static Transform FindRoot(GameObject[] roots, string name)
        {
            GameObject root = Array.Find(roots, candidate => candidate.name == name);
            return root ? root.transform : null;
        }

        private static AudioSource Emitter(string name, Transform parent, float volume,
            float minDistance = 0f, float maxDistance = 0f)
        {
            var emitter = new GameObject(name);
            emitter.transform.SetParent(parent, false);
            var audioSource = emitter.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.volume = volume;
            if (maxDistance > 0f)
            {
                audioSource.spatialBlend = 1f;
                audioSource.dopplerLevel = 0f;
                audioSource.rolloffMode = AudioRolloffMode.Linear;
                audioSource.minDistance = minDistance;
                audioSource.maxDistance = maxDistance;
            }
            return audioSource;
        }

        private static AudioSource Loop(string name, Transform parent, AudioClip clip,
            float minDistance = 0f, float maxDistance = 0f)
        {
            var source = Emitter(name, parent, 0f, minDistance, maxDistance);
            source.clip = clip;
            source.loop = true;
            return source;
        }

        private static void FadeLoop(AudioSource source, float volume, float fadeSeconds)
        {
            if (!source.clip) return;
            if (volume > 0f && !source.isPlaying) source.Play();
            source.volume = Mathf.MoveTowards(source.volume, volume, Time.deltaTime / fadeSeconds);
            if (volume == 0f && source.volume == 0f && source.isPlaying) source.Stop();
        }

        private static void Play(AudioSource source, AudioClip clip, float volume = 1f)
        {
            if (source && clip) source.PlayOneShot(clip, volume);
        }
    }
}
