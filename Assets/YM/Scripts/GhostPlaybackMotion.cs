using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace YesterdaysMe.Game
{
    /// <summary>Samples the tuned CMU pose on a visual child of the replay actor.</summary>
    public sealed class GhostPlaybackMotion : MonoBehaviour
    {
        private const float CmuWalkRate = .78f;
        private const float CmuRunRate = 1.30f;
        private const float RunArmSwingReduction = .27f;
        private const float RunElbowAngleReduction = 12f;
        private const float CmuGroundLift = .031f;
        private const float CmuWalkPelvisHeight = .725f;
        private const float CmuWalkBobReduction = .45f;
        private const float CmuWalkLateralReduction = .40f;
        private const float CmuWalkChestRollReduction = .42f;
        private const float CmuFootOutset = .03f;
        private const float CmuKneeOutset = .016f;
        private const float CmuToeCorrectionLimit = 6f;

        private Animator _actor;
        private SkinnedMeshRenderer _skin;
        private AnimationClip _walkClip, _runClip;
        private JumpPoseClip _jumpClip;
        private AnimationClipPlayable _walkPlayable, _runPlayable;
        private AnimationMixerPlayable _mixer;
        private PlayableGraph _graph;
        private CmuRig _rig;
        private Transform _leftArm, _rightArm, _leftForearm, _rightForearm, _leftHand, _rightHand;
        private Transform[] _standBones;
        private Vector3[] _standPositions;
        private Quaternion[] _standRotations;
        private Vector3 _leftStandShoe, _rightStandShoe;
        private Quaternion _leftStandShoeRotation, _rightStandShoeRotation;
        private Quaternion _leftRunArmCenter, _rightRunArmCenter;

        [System.Serializable]
        private sealed class JumpPoseClip
        {
            public float Start, Rate;
            public string[] Bones;
            public JumpPoseFrame[] Frames;
        }

        [System.Serializable]
        private struct JumpPoseFrame
        {
            public Vector3 Hips;
            public Quaternion[] Rotations;
        }

        public static bool TryCreate(Transform parent, out GhostPlaybackMotion motion)
        {
            const string folder = "GhostLocomotion/";
            return TryCreate(parent, Resources.Load<GameObject>(folder + "ModelB_HumanoidStudy"),
                Resources.Load<AnimationClip>(folder + "CMU_02_01_Walk"),
                Resources.Load<AnimationClip>(folder + "CMU_02_03_Run"), out motion);
        }

        public static bool TryCreate(Transform parent, GameObject prefab, AnimationClip walk, AnimationClip run,
            out GhostPlaybackMotion motion)
        {
            motion = null;
            if (prefab == null || walk == null || run == null)
                return false;

            var model = Instantiate(prefab, parent, false);
            model.name = "Ghost Motion Visual";
            motion = model.AddComponent<GhostPlaybackMotion>();
            motion.Initialize(walk, run);
            return true;
        }

        private void Initialize(AnimationClip walk, AnimationClip run)
        {
            _walkClip = walk;
            _runClip = run;
            _actor = GetComponent<Animator>();
            _skin = GetComponent<SkinnedMeshRenderer>();
            _actor.applyRootMotion = false;
            _actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _rig = new CmuRig(_actor);
            _leftArm = _actor.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            _rightArm = _actor.GetBoneTransform(HumanBodyBones.RightUpperArm);
            _leftForearm = _actor.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            _rightForearm = _actor.GetBoneTransform(HumanBodyBones.RightLowerArm);
            _leftHand = _actor.GetBoneTransform(HumanBodyBones.LeftHand);
            _rightHand = _actor.GetBoneTransform(HumanBodyBones.RightHand);
            CaptureStandPose();
            LoadApprovedJump();
            _leftStandShoe = transform.parent.InverseTransformPoint(_rig.LeftShoe.position) - StandCenter + Vector3.up * .003f;
            _rightStandShoe = transform.parent.InverseTransformPoint(_rig.RightShoe.position) - StandCenter + Vector3.up * .003f;
            Quaternion inverseHeading = Quaternion.Inverse(transform.parent.rotation);
            _leftStandShoeRotation = inverseHeading * _rig.LeftShoe.rotation;
            _rightStandShoeRotation = inverseHeading * _rig.RightShoe.rotation;

            _graph = PlayableGraph.Create("Ghost replay locomotion");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            _mixer = AnimationMixerPlayable.Create(_graph, 2);
            _walkPlayable = Connect(_walkClip, 0);
            _runPlayable = Connect(_runClip, 1);
            AnimationPlayableOutput.Create(_graph, "Ghost visual pose", _actor).SetSourcePlayable(_mixer);
            _graph.Play();
            CaptureRunArmCenters();
        }

        private void CaptureRunArmCenters()
        {
            // Reduce excursion around the clip's own arm posture, keeping its average arm carriage.
            const int samples = 16;
            _mixer.SetInputWeight(0, 0f);
            _mixer.SetInputWeight(1, 1f);
            for (int i = 0; i < samples; i++)
            {
                _runPlayable.SetTime(_runClip.length * i / samples);
                _graph.Evaluate(0f);
                float weight = 1f / (i + 1);
                _leftRunArmCenter = i == 0 ? _leftArm.localRotation :
                    Quaternion.Slerp(_leftRunArmCenter, _leftArm.localRotation, weight);
                _rightRunArmCenter = i == 0 ? _rightArm.localRotation :
                    Quaternion.Slerp(_rightRunArmCenter, _rightArm.localRotation, weight);
            }
        }

        private AnimationClipPlayable Connect(AnimationClip clip, int input)
        {
            var playable = AnimationClipPlayable.Create(_graph, clip);
            playable.SetApplyFootIK(false);
            playable.SetSpeed(0f);
            _graph.Connect(playable, 0, _mixer, input);
            return playable;
        }

        private static float RunWeight(float speed, float walkSpeed, float runSpeed) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(walkSpeed, runSpeed, speed));

        private static float MoveWeight(float speed, float walkSpeed) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.06f, walkSpeed, speed));

        private static float StrafeWeight(Vector2 direction) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.62f, .94f, Mathf.Abs(direction.x)));

        private static float StrafeCadence(float speed, float walkSpeed, float runSpeed) =>
            Mathf.Lerp(1.65f, 2.65f, Mathf.InverseLerp(walkSpeed, runSpeed, speed));

        private static float BackpedalWeight(Vector2 direction) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.48f, .90f, -direction.y));

        private static float BackpedalCadence(float speed, float walkSpeed, float runSpeed) =>
            Mathf.Lerp(1.75f, 3.05f, Mathf.InverseLerp(walkSpeed, runSpeed, speed));

        public float Cadence(float speed, float walkSpeed, float runSpeed, Vector2 localVelocity)
        {
            float run = RunWeight(speed, walkSpeed, runSpeed);
            float cmu = Mathf.Lerp(CmuWalkRate / _walkClip.length, CmuRunRate / _runClip.length, run);
            Vector2 direction = localVelocity.normalized;
            float cadence = Mathf.Lerp(cmu, StrafeCadence(speed, walkSpeed, runSpeed), StrafeWeight(direction));
            cadence = Mathf.Lerp(cadence, BackpedalCadence(speed, walkSpeed, runSpeed), BackpedalWeight(direction));
            return cadence * MoveWeight(speed, walkSpeed);
        }

        public void Sample(float replayTime, float phase, float speed, float walkSpeed, float runSpeed, float runStop,
            Vector2 localVelocity, float turnPhase, float turnRate, float flightAge, float landingAge, float verticalSpeed,
            float jumpPoseTime = 0f, float jumpPoseWeight = 0f)
        {
            bool useApprovedJump = _jumpClip != null && jumpPoseWeight > 0f;
            bool stopping = runStop >= 0f && runStop < 1f;
            float moving = runStop >= 0f ? 1f - Mathf.SmoothStep(0f, 1f, runStop) : MoveWeight(speed, walkSpeed);
            float run = stopping ? 1f : RunWeight(speed, walkSpeed, runSpeed);
            float flight = flightAge >= 0f ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .11f, flightAge))
                : landingAge >= 0f ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .16f, landingAge)) : 0f;
            if (useApprovedJump)
                flight = 0f;
            moving *= 1f - flight;
            Vector2 direction = localVelocity.normalized;
            float backpedal = BackpedalWeight(direction);
            float strafe = StrafeWeight(direction) * (1f - backpedal);
            float cmuWeight = moving * (1f - strafe - backpedal);
            float upperBodyStyle = .54f * (strafe + backpedal) * moving + .24f * flight;
            float walk = 1f - run;
            float walkTime = Mathf.Repeat(phase, 1f) * _walkClip.length;
            float runTime = Mathf.Repeat(phase + .5f, 1f) * _runClip.length;
            _walkPlayable.SetTime(walkTime);
            _runPlayable.SetTime(runTime);
            _mixer.SetInputWeight(0, walk);
            _mixer.SetInputWeight(1, run);

            Vector3 center = StandCenter * (1f - cmuWeight) + (WalkCenter * walk + RunCenter * run) * cmuWeight;
            float lift = Mathf.Lerp(.003f, -WalkSoleHeight(walkTime) * walk + (CmuGroundLift - .036f) * run, cmuWeight);
            transform.localPosition = Vector3.up * lift - center;
            _graph.Evaluate(0f);
            if (cmuWeight > 0f)
                AdjustCmuLegs(_rig, walk, run);
            if (cmuWeight > 0f || upperBodyStyle > 0f)
                AdjustCmuTorso(_rig, walk, run);
            if (run * cmuWeight > 0f)
            {
                float armReduction = RunArmSwingReduction * run * cmuWeight;
                _leftArm.localRotation = Quaternion.Slerp(_leftArm.localRotation, _leftRunArmCenter, armReduction);
                _rightArm.localRotation = Quaternion.Slerp(_rightArm.localRotation, _rightRunArmCenter, armReduction);
                float elbowReduction = RunElbowAngleReduction * run * cmuWeight;
                TightenElbow(_leftArm, _leftForearm, _leftHand, elbowReduction);
                TightenElbow(_rightArm, _rightForearm, _rightHand, elbowReduction);

                float contactSpeed = stopping ? runSpeed : speed;
                float contactWeight = stopping ? 1f : run * cmuWeight;
                FitRunContact(_rig.LeftThigh, _rig.LeftKnee, _rig.LeftShoe, phase, .70f, -.12f, contactSpeed, contactWeight);
                FitRunContact(_rig.RightThigh, _rig.RightKnee, _rig.RightShoe, phase, .20f, -.105f, contactSpeed, contactWeight);
            }

            if (cmuWeight > 0f && localVelocity.sqrMagnitude > .001f)
                RedirectStride(direction, run);

            Vector3 leftBeforeStop = _rig.LeftShoe.position;
            Vector3 rightBeforeStop = _rig.RightShoe.position;
            if (cmuWeight < 1f)
                ApplyStandPose(replayTime, 1f - cmuWeight, upperBodyStyle);
            if (stopping && cmuWeight > 0f)
            {
                bool leftFirst = Vector3.Dot(leftBeforeStop - rightBeforeStop, transform.parent.forward) < 0f;
                PlaceStoppingFoot(_rig.LeftThigh, _rig.LeftKnee, _rig.LeftShoe, leftBeforeStop, runStop, leftFirst);
                PlaceStoppingFoot(_rig.RightThigh, _rig.RightKnee, _rig.RightShoe, rightBeforeStop, runStop, !leftFirst);
            }
            if (walk * cmuWeight > 0f)
                DampenWalkSway(_rig, transform.parent.position, walk * cmuWeight);
            float directionalSpeed = stopping ? runSpeed : speed;
            if (strafe * moving > 0f)
                PoseStrafe(phase, direction.x, directionalSpeed, walkSpeed, runSpeed, strafe * moving);
            if (backpedal * moving > 0f)
                PoseBackpedal(phase, direction, directionalSpeed, walkSpeed, runSpeed, backpedal * moving);

            float turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(15f, 110f, Mathf.Abs(turnRate)));
            turn *= (1f - moving) * (1f - flight);
            if (turn > 0f)
                StepTurn(turnPhase, turnRate, turn);
            if (flight > 0f)
                PoseFlight(flight, verticalSpeed, flightAge, flightAge >= 0f ? 1f :
                    1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .06f, landingAge)));
            if (!useApprovedJump && landingAge >= 0f && landingAge < .24f && flightAge < 0f)
            {
                float compression = Mathf.Sin(Mathf.PI * Mathf.Sqrt(landingAge / .24f));
                ShiftPelvisKeepingFeet(_rig, Vector3.up, .065f * compression);
                Vector3 right = transform.right;
                _rig.Chest.rotation = Quaternion.AngleAxis(8f * compression, right) * _rig.Chest.rotation;
                _leftArm.rotation = Quaternion.AngleAxis(5f * compression, right) * _leftArm.rotation;
                _rightArm.rotation = Quaternion.AngleAxis(5f * compression, right) * _rightArm.rotation;
            }
            if (useApprovedJump)
                ApplyApprovedJump(jumpPoseTime, jumpPoseWeight);
        }

        private void LoadApprovedJump()
        {
            var asset = Resources.Load<TextAsset>("GhostLocomotion/CMU_02_04_Replay");
            if (asset == null)
                return;

            var clip = JsonUtility.FromJson<JumpPoseClip>(asset.text);
            if (clip == null || clip.Frames == null || clip.Frames.Length < 2 || clip.Bones == null ||
                clip.Bones.Length != _standBones.Length)
                return;
            for (int i = 0; i < _standBones.Length; i++)
            {
                if (clip.Bones[i] != _standBones[i].name)
                    return;
            }
            _jumpClip = clip;
        }

        private void ApplyApprovedJump(float sourceTime, float weight)
        {
            float frame = Mathf.Clamp((sourceTime - _jumpClip.Start) * _jumpClip.Rate, 0f, _jumpClip.Frames.Length - 1);
            int index = Mathf.Min(Mathf.FloorToInt(frame), _jumpClip.Frames.Length - 2);
            float fraction = frame - index;
            JumpPoseFrame a = _jumpClip.Frames[index];
            JumpPoseFrame b = _jumpClip.Frames[index + 1];

            for (int i = 0; i < _standBones.Length; i++)
            {
                Transform bone = _standBones[i];
                if (bone != _rig.Hips)
                    bone.localPosition = Vector3.Lerp(bone.localPosition, _standPositions[i], weight);
                Quaternion target = Quaternion.Slerp(a.Rotations[i], b.Rotations[i], fraction);
                bone.localRotation = Quaternion.Slerp(bone.localRotation, target, weight);
            }

            // The baked hips position is relative to the replay root. The collider stays on the recorded track.
            Vector3 targetHip = transform.parent.TransformPoint(Vector3.Lerp(a.Hips, b.Hips, fraction));
            _rig.Hips.position = Vector3.Lerp(_rig.Hips.position, targetHip, weight);
        }

        private void PoseStrafe(float phase, float lateral, float speed, float walkSpeed, float runSpeed, float weight)
        {
            float sign = Mathf.Sign(lateral);
            float travel = Mathf.Min(.92f, speed * Mathf.Abs(lateral) / StrafeCadence(speed, walkSpeed, runSpeed));
            Transform root = transform.parent;
            Vector3 leftBase = _rig.LeftShoe.position;
            Vector3 rightBase = _rig.RightShoe.position;
            float effort = Mathf.InverseLerp(0f, walkSpeed, speed);
            float shift = Mathf.Sin(2f * Mathf.PI * phase);
            _rig.Hips.position += (root.right * (sign * .022f * shift) - Vector3.up * (.056f + .008f * shift * shift)) * weight;
            _rig.Chest.rotation = Quaternion.AngleAxis(-sign * 4f * weight, root.forward) * _rig.Chest.rotation;
            _leftArm.rotation = Quaternion.AngleAxis(7f * shift * weight, root.right) * _leftArm.rotation;
            _rightArm.rotation = Quaternion.AngleAxis(-7f * shift * weight, root.right) * _rightArm.rotation;

            // The lead foot opens the stance. The trailing foot lifts half a cycle later.
            float leftPhase = phase + (sign > 0f ? .5f : 0f);
            float rightPhase = phase + (sign > 0f ? 0f : .5f);
            PlaceStrafeFoot(_rig.LeftThigh, _rig.LeftKnee, _rig.LeftShoe, _leftStandShoe, _leftStandShoeRotation,
                leftBase, leftPhase, sign, travel, effort, weight);
            PlaceStrafeFoot(_rig.RightThigh, _rig.RightKnee, _rig.RightShoe, _rightStandShoe, _rightStandShoeRotation,
                rightBase, rightPhase, sign, travel, effort, weight);
        }

        private void PlaceStrafeFoot(Transform thigh, Transform knee, Transform shoe, Vector3 stance,
            Quaternion stanceRotation, Vector3 basePosition, float phase, float sign, float travel, float effort, float weight)
        {
            const float contactFraction = .57f;
            float cycle = Mathf.Repeat(phase, 1f);
            float swing = Mathf.InverseLerp(contactFraction, 1f, cycle);
            // Move back at the pace of the root during contact, then lift the foot for the next step.
            float offset = travel * (contactFraction * .5f - cycle + Mathf.SmoothStep(0f, 1f, swing));
            float lift = Mathf.Sin(swing * Mathf.PI);
            float side = Mathf.Sign(stance.x);
            stance.x += sign * offset + side * travel * .14f;
            stance.x = side * Mathf.Max(.066f, side * stance.x);
            stance.y += lift * lift * .069f * effort;

            Transform root = transform.parent;
            Vector3 target = Vector3.Lerp(basePosition, root.TransformPoint(stance), weight);
            // The lateral gait has its own knee plane and shoe orientation. It starts from the relaxed leg pose.
            Vector3 pole = root.forward + root.right * (.11f * side + .08f * sign);
            SolveLeg(thigh, knee, shoe, target - thigh.position, pole);
            Quaternion toe = root.rotation * Quaternion.Euler(0f, sign * 8f, 0f) * stanceRotation;
            shoe.rotation = Quaternion.Slerp(shoe.rotation, toe, weight);
        }

        private void PoseBackpedal(float phase, Vector2 direction, float speed, float walkSpeed, float runSpeed, float weight)
        {
            Transform root = transform.parent;
            Vector3 leftBase = _rig.LeftShoe.position;
            Vector3 rightBase = _rig.RightShoe.position;
            float cycleDistance = Mathf.Min(1.04f, speed / BackpedalCadence(speed, walkSpeed, runSpeed));
            float armSwing = Mathf.Cos(2f * Mathf.PI * phase) * 9f * weight;
            _rig.Hips.position -= Vector3.up * ((.032f + .055f * cycleDistance) * weight);
            _rig.Chest.rotation = Quaternion.AngleAxis(6f * weight, root.right) * _rig.Chest.rotation;
            _leftArm.rotation = Quaternion.AngleAxis(-armSwing, root.right) * _leftArm.rotation;
            _rightArm.rotation = Quaternion.AngleAxis(armSwing, root.right) * _rightArm.rotation;

            PlaceBackpedalFoot(_rig.LeftThigh, _rig.LeftKnee, _rig.LeftShoe, _leftStandShoe, _leftStandShoeRotation,
                leftBase, phase, direction * cycleDistance, weight);
            PlaceBackpedalFoot(_rig.RightThigh, _rig.RightKnee, _rig.RightShoe, _rightStandShoe, _rightStandShoeRotation,
                rightBase, phase + .5f, direction * cycleDistance, weight);
        }

        private void PlaceBackpedalFoot(Transform thigh, Transform knee, Transform shoe, Vector3 stance,
            Quaternion stanceRotation, Vector3 basePosition, float phase, Vector2 travel, float weight)
        {
            const float contactFraction = .58f;
            float cycle = Mathf.Repeat(phase, 1f);
            float swing = Mathf.InverseLerp(contactFraction, 1f, cycle);
            float offset = contactFraction * .5f - cycle + Mathf.SmoothStep(0f, 1f, swing);
            float lift = Mathf.Sin(swing * Mathf.PI);
            float side = Mathf.Sign(stance.x);
            stance.x = side * Mathf.Max(.066f, side * (stance.x + travel.x * offset));
            stance.z += travel.y * offset;
            // The toes reach back first, then settle flat early in the support phase.
            float toePitch = 8f * Mathf.Max(Mathf.SmoothStep(0f, 1f, swing),
                1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .14f, cycle)));
            stance.y += lift * lift * (.038f + .034f * travel.magnitude) + .13f * Mathf.Sin(toePitch * Mathf.Deg2Rad);

            Transform root = transform.parent;
            Vector3 target = Vector3.Lerp(basePosition, root.TransformPoint(stance), weight);
            Vector3 pole = root.forward + root.right * (.12f * side);
            SolveLeg(thigh, knee, shoe, target - thigh.position, pole);
            Quaternion toe = root.rotation * Quaternion.Euler(toePitch, 0f, 0f) * stanceRotation;
            shoe.rotation = Quaternion.Slerp(shoe.rotation, toe, weight);
        }

        private void RedirectStride(Vector2 direction, float run)
        {
            float angle = Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
            if (Mathf.Abs(angle) < 1f)
                return;

            Quaternion heading = Quaternion.Euler(0f, angle, 0f);
            RedirectFoot(_rig.LeftThigh, _rig.LeftKnee, _rig.LeftShoe, _leftStandShoe, heading);
            RedirectFoot(_rig.RightThigh, _rig.RightKnee, _rig.RightShoe, _rightStandShoe, heading);

            float forwardCorrection = (1f - direction.y) * Mathf.Lerp(2f, 5f, run);
            Quaternion balance = Quaternion.AngleAxis(-forwardCorrection, transform.right) *
                Quaternion.AngleAxis(-direction.x * 6f, transform.forward);
            _rig.Spine.rotation = balance * _rig.Spine.rotation;
        }

        private void RedirectFoot(Transform thigh, Transform knee, Transform shoe, Vector3 stance,
            Quaternion heading)
        {
            Transform root = transform.parent;
            Vector3 ankle = root.InverseTransformPoint(shoe.position);
            // Rotate the travel of each shoe around its own stance lane while keeping the soles forward.
            Vector3 stride = new Vector3(0f, 0f, ankle.z - stance.z);
            Vector3 rotatedStride = heading * stride;
            const float laneClearance = .055f;
            float side = Mathf.Sign(stance.x);
            float lateral = ankle.x + Mathf.Clamp(rotatedStride.x * .82f, -.19f, .19f);
            rotatedStride.x = side * Mathf.Max(lateral * side, laneClearance) - ankle.x;
            AimShoe(thigh, knee, shoe, root.TransformDirection(rotatedStride - stride));
        }

        private void StepTurn(float phase, float rate, float weight)
        {
            float yaw = Mathf.Sign(rate);
            PlaceTurnFoot(_rig.LeftThigh, _rig.LeftKnee, _rig.LeftShoe, phase, yaw, weight);
            PlaceTurnFoot(_rig.RightThigh, _rig.RightKnee, _rig.RightShoe, phase + .5f, yaw, weight);
            _rig.Chest.rotation = Quaternion.AngleAxis(yaw * 8f * weight, Vector3.up) * _rig.Chest.rotation;
        }

        private void PlaceTurnFoot(Transform thigh, Transform knee, Transform shoe, float phase, float yaw, float weight)
        {
            float cycle = Mathf.Repeat(phase, 1f);
            float swing = Mathf.InverseLerp(.54f, 1f, cycle);
            float rotation = yaw * (27f - 100f * cycle + 100f * Mathf.SmoothStep(0f, 1f, swing)) * weight;
            Quaternion pivot = Quaternion.AngleAxis(rotation, Vector3.up);
            Vector3 center = transform.parent.position;
            Vector3 target = center + pivot * (shoe.position - center);
            target.y += Mathf.Sin(swing * Mathf.PI) * .055f * weight;
            AimShoe(thigh, knee, shoe, target - shoe.position);
            shoe.rotation = pivot * shoe.rotation;
        }

        private void PoseFlight(float weight, float verticalSpeed, float flightAge, float feetWeight)
        {
            float rising = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 5f, verticalSpeed));
            float descending = flightAge < 0f ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.35f, -4.2f, verticalSpeed));
            float airborneTuck = flightAge >= 0f ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.03f, .17f, flightAge)) : 0f;
            float tuck = airborneTuck * (1f - .82f * descending);
            Vector3 right = transform.right;
            Vector3 forward = transform.forward;
            float legs = weight * feetWeight;
            PoseFlightLeg(_rig.LeftThigh, _rig.LeftKnee, _rig.LeftShoe, _leftStandShoe, _leftStandShoeRotation,
                new Vector3(-.025f, Mathf.Lerp(.026f, .16f, tuck), Mathf.Lerp(.025f, .14f, tuck)), tuck, legs);
            PoseFlightLeg(_rig.RightThigh, _rig.RightKnee, _rig.RightShoe, _rightStandShoe, _rightStandShoeRotation,
                new Vector3(.025f, Mathf.Lerp(.033f, .20f, tuck), Mathf.Lerp(-.027f, -.12f, tuck)), tuck, legs);

            float armDrive = (18f * rising + 15f * tuck) * weight;
            float armOpen = (4f + 7f * descending) * weight;
            _leftArm.rotation = Quaternion.AngleAxis(-armOpen, forward) *
                Quaternion.AngleAxis(-9f * weight - .62f * armDrive, right) * _leftArm.rotation;
            _rightArm.rotation = Quaternion.AngleAxis(armOpen, forward) *
                Quaternion.AngleAxis(-7f * weight - armDrive, right) * _rightArm.rotation;
            _leftForearm.rotation = Quaternion.AngleAxis(-(5f + 12f * tuck) * weight, right) * _leftForearm.rotation;
            _rightForearm.rotation = Quaternion.AngleAxis(-(5f + 15f * tuck) * weight, right) * _rightForearm.rotation;
            _rig.Chest.rotation = Quaternion.AngleAxis((5f * rising + 6f * descending) * weight, right) * _rig.Chest.rotation;
        }

        private void PoseFlightLeg(Transform thigh, Transform knee, Transform shoe, Vector3 stance,
            Quaternion stanceRotation, Vector3 offset, float rise, float weight)
        {
            if (weight <= 0f)
                return;

            Transform root = transform.parent;
            Vector3 target = Vector3.Lerp(shoe.position, root.TransformPoint(stance + offset), weight);
            Vector3 hipToAnkle = target - thigh.position;
            Vector3 hipToKnee = knee.position - thigh.position;
            float side = Mathf.Sign(stance.x);
            // The knee bends forward and slightly out throughout the tuck, even if the source leg was straight.
            Vector3 flightPole = root.forward + root.right * (.20f * side);
            Vector3 pole = Vector3.Lerp(hipToKnee.normalized, flightPole, weight);
            SolveLeg(thigh, knee, shoe, hipToAnkle, pole);
            Quaternion targetRotation = root.rotation * Quaternion.Euler(Mathf.Lerp(0f, 12f, rise), 0f, 0f) * stanceRotation;
            shoe.rotation = Quaternion.Slerp(shoe.rotation, targetRotation, weight);
        }

        private static void TightenElbow(Transform upperArm, Transform forearm, Transform hand, float reduction)
        {
            Vector3 towardShoulder = upperArm.position - forearm.position;
            Vector3 towardHand = hand.position - forearm.position;
            Vector3 bend = Vector3.Cross(towardHand, towardShoulder);
            if (bend.sqrMagnitude < .000001f)
                return;

            float angle = Vector3.Angle(towardShoulder, towardHand);
            float adjustment = Mathf.Clamp(angle - 50f, 0f, reduction);
            forearm.rotation = Quaternion.AngleAxis(adjustment, bend) * forearm.rotation;
        }

        private void FitRunContact(Transform thigh, Transform knee, Transform shoe,
            float phase, float midStance, float midAnkle, float speed, float run)
        {
            float offset = Mathf.Repeat(phase - midStance + .5f, 1f) - .5f;
            float contact = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.085f, .135f, Mathf.Abs(offset)));
            if (contact <= 0f)
                return;

            Vector3 localAnkle = transform.parent.InverseTransformPoint(shoe.position);
            float travelPerCycle = speed * _runClip.length / CmuRunRate;
            float ankleZ = midAnkle - offset * travelPerCycle;
            // Align stance to the replay speed, while retaining the original foot pitch and flight.
            Vector3 adjustment = transform.parent.forward * (ankleZ - localAnkle.z);
            AimShoe(thigh, knee, shoe, adjustment * (contact * run));
        }

        private static void PlaceStoppingFoot(Transform thigh, Transform knee, Transform shoe, Vector3 movingFoot, float progress, bool first)
        {
            // Stagger the final foot lifts so the ghost shifts support before standing.
            float step = first ? Mathf.InverseLerp(0f, .82f, progress) : Mathf.InverseLerp(.18f, 1f, progress);
            float lift = Mathf.Sin(step * Mathf.PI) * Mathf.Clamp(Vector3.Distance(shoe.position, movingFoot) * .35f, 0f, .044f);
            AimShoe(thigh, knee, shoe, Vector3.up * lift);
        }

        private static void AimShoe(Transform thigh, Transform knee, Transform shoe, Vector3 displacement)
        {
            float length = displacement.magnitude;
            if (length < .0001f)
                return;
            Vector3 direction = displacement / length;
            PoseFootOffset(thigh, knee, shoe, direction, ReachableFootOffset(thigh, knee, shoe, direction, length), 0f);
        }

        private void OnDestroy()
        {
            if (_graph.IsValid())
                _graph.Destroy();
        }

        // Lowest ModelB shoe vertex on each frame of the baked 02_01 loop, with the root at y = 0.
        private static readonly float[] CmuWalkSoleHeights =
        {
            .0324f, .0362f, .0260f, .0123f, .0051f, .0186f, .0434f, .0528f, .0513f, .0529f, .0508f,
            .0514f, .0499f, .0540f, .0551f, .0519f, .0486f, .0423f, .0235f, .0061f, -.0183f, -.0196f,
            -.0003f, .0187f, .0344f, .0385f, .0415f, .0398f, .0402f, .0450f, .0451f, .0362f, .0369f
        };
        // Horizontal pelvis centers for the three preview poses.
        private static readonly Vector3 StandCenter = new Vector3(0f, 0f, -.015f);
        private static readonly Vector3 WalkCenter = new Vector3(-.5309f, 0f, -.8887f);
        private static readonly Vector3 RunCenter = new Vector3(-.0065f, 0f, -.0495f);

        private readonly struct CmuRig
        {
            public readonly Transform Root, Hips, Spine, Chest, Head, LeftThigh, RightThigh, LeftKnee, RightKnee, LeftShoe, RightShoe;

            public CmuRig(Animator animator)
            {
                Root = animator.transform;
                Hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                Spine = animator.GetBoneTransform(HumanBodyBones.Spine);
                Chest = animator.GetBoneTransform(HumanBodyBones.Chest);
                Head = animator.GetBoneTransform(HumanBodyBones.Head);
                LeftThigh = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                RightThigh = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                LeftKnee = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
                RightKnee = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
                LeftShoe = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                RightShoe = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            }
        }

        private void CaptureStandPose()
        {
            // Save the relaxed ModelB bind pose before the graph samples any animation.
            _standBones = _skin.bones;
            _standPositions = new Vector3[_standBones.Length];
            _standRotations = new Quaternion[_standBones.Length];
            for (int i = 0; i < _standBones.Length; i++)
            {
                Transform bone = _standBones[i];
                _standPositions[i] = bone.localPosition;
                Quaternion adjustment = Quaternion.identity;
                if (bone == _rig.Spine)
                    adjustment = Quaternion.Euler(-4f, 0f, 0f);
                else if (bone == _rig.Chest)
                    adjustment = Quaternion.Euler(-3f, 0f, 0f);
                else if (bone == _rig.Head)
                    adjustment = Quaternion.Euler(14f, 0f, 0f);
                else if (bone == _leftArm || bone == _rightArm)
                    adjustment = Quaternion.Euler(0f, 0f, bone == _leftArm ? 22f : -20f);
                _standRotations[i] = bone.localRotation * adjustment;
            }
        }

        private void ApplyStandPose(float elapsed, float weight, float upperBodyStyle)
        {
            // Only the upper body moves so the character keeps both feet planted while waiting.
            float breath = Mathf.Sin(elapsed * (2f * Mathf.PI / 3.8f));
            float sway = Mathf.Sin(elapsed * (2f * Mathf.PI / 5.2f));
            for (int i = 0; i < _standBones.Length; i++)
            {
                Transform bone = _standBones[i];
                Quaternion target = _standRotations[i];
                float boneWeight = weight;
                if (bone == _rig.Chest)
                    target *= Quaternion.Euler(.65f * breath, 0f, .55f * sway);
                else if (bone == _leftArm || bone == _rightArm)
                {
                    float side = bone == _leftArm ? -1f : 1f;
                    target *= Quaternion.Euler(side * .85f * sway, 0f, -.35f * side * breath);
                    boneWeight = weight * (2f - weight);
                }
                else if (bone == _leftForearm || bone == _rightForearm ||
                    bone == _leftHand || bone == _rightHand)
                    boneWeight = weight * (2f - weight);
                else if (bone == _rig.Head)
                    target *= Quaternion.Euler(-.35f * breath, 0f, -.3f * sway);

                // Keep the CMU rotation on the upper body without bringing in its foot paths or root motion.
                if (bone == _rig.Spine || bone == _rig.Chest)
                    boneWeight *= 1f - .80f * upperBodyStyle;
                else if (bone == _rig.Head)
                    boneWeight *= 1f - .25f * upperBodyStyle;
                else if (bone == _leftArm || bone == _rightArm || bone == _leftForearm || bone == _rightForearm)
                    boneWeight *= 1f - upperBodyStyle;

                bone.localPosition = Vector3.Lerp(bone.localPosition, _standPositions[i], weight);
                bone.localRotation = Quaternion.Slerp(bone.localRotation, target, boneWeight);
            }
        }

        private void AdjustCmuLegs(CmuRig rig, float walk, float run)
        {
            float kneeWeight = run + .68f * walk;
            if (kneeWeight <= 0f)
                return;

            Vector3 right = rig.Root.right;
            Vector3 center = rig.Root.position + rig.Root.TransformDirection(WalkCenter * walk);
            EaseKneeInward(rig.LeftThigh, rig.LeftKnee, rig.LeftShoe, center, -right, kneeWeight);
            EaseKneeInward(rig.RightThigh, rig.RightKnee, rig.RightShoe, center, right, kneeWeight);
            if (run > 0f)
            {
                EaseSwingShinInward(rig.LeftKnee, rig.LeftShoe, -right, run);
                EaseSwingShinInward(rig.RightKnee, rig.RightShoe, right, run);
            }

            float footOutset = CmuFootOutset * run + .015f * walk;
            float kneeOutset = CmuKneeOutset * run + .010f * walk;
            OffsetFootTarget(rig.LeftThigh, rig.LeftKnee, rig.LeftShoe, -right, footOutset, kneeOutset);
            OffsetFootTarget(rig.RightThigh, rig.RightKnee, rig.RightShoe, right, footOutset, kneeOutset);
            float toeLimit = CmuToeCorrectionLimit * run + 7f * walk;
            EaseToeOut(rig.LeftShoe, rig.Root.forward, -1f, toeLimit, walk);
            EaseToeOut(rig.RightShoe, rig.Root.forward, 1f, toeLimit, walk);
        }

        private static void AdjustCmuTorso(CmuRig rig, float walk, float run)
        {
            Vector3 right = rig.Root.right;
            Quaternion headRotation = rig.Head.rotation;
            rig.Spine.rotation = Quaternion.AngleAxis(-3f * walk - 2.5f * run, right) * rig.Spine.rotation;
            rig.Chest.rotation = Quaternion.AngleAxis(-3f * walk - 2.5f * run, right) * rig.Chest.rotation;
            // Keep gaze independent of the torso so straightening the back does not raise the chin.
            rig.Head.rotation = Quaternion.AngleAxis(27f * run + 18f * walk, right) * headRotation;
        }

        private static void EaseKneeInward(Transform thigh, Transform knee, Transform shoe, Vector3 center, Vector3 outward, float weight)
        {
            float lateral = Vector3.Dot(knee.position - center, outward);
            const float kneeClearance = .075f;
            if (lateral >= kneeClearance)
                return;

            Vector3 axis = (shoe.position - thigh.position).normalized;
            Vector3 bend = Vector3.ProjectOnPlane(knee.position - thigh.position, axis);
            if (bend.sqrMagnitude < .000025f)
                return;

            float correction = Mathf.Min(.045f, (kneeClearance - lateral) * .8f) * weight;
            Vector3 correctedBend = bend + Vector3.ProjectOnPlane(outward, axis) * correction;
            float angle = Mathf.Clamp(Vector3.SignedAngle(bend, correctedBend, axis), -22f, 22f);

            // Rotation around the hip-to-ankle line keeps the ankle fixed.
            Quaternion shoeRotation = shoe.rotation;
            thigh.rotation = Quaternion.AngleAxis(angle, axis) * thigh.rotation;
            shoe.rotation = shoeRotation;
        }

        private void EaseSwingShinInward(Transform knee, Transform shoe, Vector3 outward, float weight)
        {
            // Fade in above the contact range so the lower leg is only adjusted in swing.
            float ankleHeight = shoe.position.y - transform.position.y;
            float airborne = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.18f, .29f, ankleHeight));
            float inward = -Vector3.Dot(shoe.position - knee.position, outward);
            float correction = 5f * weight * airborne * Mathf.Clamp01(inward / .08f);
            if (correction <= 0f)
                return;

            Quaternion shoeRotation = shoe.rotation;
            Vector3 outwardAxis = Vector3.Cross(outward, Vector3.up);
            knee.rotation = Quaternion.AngleAxis(correction, outwardAxis) * knee.rotation;
            shoe.rotation = shoeRotation;
        }

        private static void DampenWalkSway(CmuRig rig, Vector3 previewCenter, float weight)
        {
            float pelvisHeight = rig.Hips.position.y - previewCenter.y;
            float verticalCorrection = Mathf.Clamp((pelvisHeight - CmuWalkPelvisHeight) * CmuWalkBobReduction, -.026f, .026f);
            ShiftPelvisKeepingFeet(rig, Vector3.up, verticalCorrection * weight);

            Vector3 right = rig.Root.right;
            float lateral = Vector3.Dot(rig.Hips.position - previewCenter, right);
            float lateralCorrection = Mathf.Clamp(lateral * CmuWalkLateralReduction, -.028f, .028f);
            ShiftPelvisKeepingFeet(rig, right, lateralCorrection * weight);

            Vector3 forward = rig.Root.forward;
            Vector3 chestUp = Vector3.ProjectOnPlane(rig.Chest.up, forward);
            float roll = Vector3.SignedAngle(Vector3.up, chestUp, forward);
            rig.Chest.rotation = Quaternion.AngleAxis(-roll * CmuWalkChestRollReduction * weight, forward) *
                rig.Chest.rotation;
        }

        private static void ShiftPelvisKeepingFeet(CmuRig rig, Vector3 axis, float correction)
        {
            float distance = Mathf.Abs(correction);
            if (distance < .00001f)
                return;

            Vector3 direction = correction > 0f ? axis : -axis;
            // Keep the shoes on their original trajectories. If either leg reaches its limit, move the hips less.
            distance = Mathf.Min(distance,
                ReachableFootOffset(rig.LeftThigh, rig.LeftKnee, rig.LeftShoe, direction, distance),
                ReachableFootOffset(rig.RightThigh, rig.RightKnee, rig.RightShoe, direction, distance));
            rig.Hips.position -= direction * distance;
            PoseFootOffset(rig.LeftThigh, rig.LeftKnee, rig.LeftShoe, direction, distance, 0f);
            PoseFootOffset(rig.RightThigh, rig.RightKnee, rig.RightShoe, direction, distance, 0f);
        }

        private static float ReachableFootOffset(Transform thigh, Transform knee, Transform shoe, Vector3 direction, float requested)
        {
            Vector3 hipToAnkle = shoe.position - thigh.position;
            float along = Vector3.Dot(hipToAnkle, direction);
            float acrossSquared = (hipToAnkle - direction * along).sqrMagnitude;
            float reach = Vector3.Distance(thigh.position, knee.position) + Vector3.Distance(knee.position, shoe.position);
            float limit = Mathf.Sqrt(Mathf.Max(0f, reach * reach - acrossSquared));
            return Mathf.Clamp(limit - along, 0f, requested);
        }

        private static void OffsetFootTarget(Transform thigh, Transform knee, Transform shoe, Vector3 outward, float footOutset, float kneeOutset)
        {
            float offset = ReachableFootOffset(thigh, knee, shoe, outward, footOutset);
            PoseFootOffset(thigh, knee, shoe, outward, offset, kneeOutset);
        }

        private static void PoseFootOffset(Transform thigh, Transform knee, Transform shoe, Vector3 direction, float offset, float kneeOutset)
        {
            if (offset <= 0f)
                return;

            Vector3 hipToKnee = knee.position - thigh.position;
            Vector3 target = shoe.position - thigh.position + direction * offset;
            SolveLeg(thigh, knee, shoe, target, hipToKnee + direction * kneeOutset);
        }

        private static void SolveLeg(Transform thigh, Transform knee, Transform shoe, Vector3 target, Vector3 pole)
        {
            Vector3 hipToKnee = knee.position - thigh.position;
            float upper = hipToKnee.magnitude;
            float lower = (shoe.position - knee.position).magnitude;
            Vector3 axis = target.normalized;
            if (axis == Vector3.zero)
                return;

            float distance = Mathf.Clamp(target.magnitude, Mathf.Abs(upper - lower) + .0001f, upper + lower);
            Vector3 bend = Vector3.ProjectOnPlane(pole, axis).normalized;
            if (bend == Vector3.zero)
                return;

            float along = (upper * upper - lower * lower + distance * distance) / (2f * distance);
            float height = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            Vector3 kneeTarget = axis * along + bend * height;
            Quaternion shoeRotation = shoe.rotation;
            thigh.rotation = Quaternion.FromToRotation(hipToKnee, kneeTarget) * thigh.rotation;
            knee.rotation = Quaternion.FromToRotation(shoe.position - knee.position, axis * distance - kneeTarget) * knee.rotation;
            shoe.rotation = shoeRotation;
        }

        public void ApplyBoxContact(Vector3 leftTarget, Vector3 rightTarget, Vector3 towardBox, float weight)
        {
            Vector3 side = Vector3.Cross(Vector3.up, towardBox);
            Quaternion lean = Quaternion.AngleAxis(12f * weight, side);
            _rig.Spine.rotation = lean * _rig.Spine.rotation;
            _rig.Head.rotation = Quaternion.AngleAxis(-6f * weight, side) * _rig.Head.rotation;

            ReachBox(_leftArm, _leftForearm, _leftHand, leftTarget, -side, weight);
            ReachBox(_rightArm, _rightForearm, _rightHand, rightTarget, side, weight);
        }

        public Vector3 MirrorHandPosition(bool right) => right ? _rightHand.position : _leftHand.position;

        public void ApplyMirrorHands(Vector3 leftGrip, Vector3 rightGrip, float weight, float crouch,
            float rightHandWeight, float leftHandWeight = 1f)
        {
            if (crouch > 0f)
                LowerHips(crouch, _rig.LeftShoe.position, _rig.RightShoe.position);
            Vector3 side = transform.parent.right;
            _rig.Spine.rotation = Quaternion.AngleAxis(crouch * 88f, side) * _rig.Spine.rotation;
            if (leftHandWeight > .001f)
                ReachBox(_leftArm, _leftForearm, _leftHand, leftGrip, -side, weight * leftHandWeight);
            if (rightHandWeight > .001f)
                ReachBox(_rightArm, _rightForearm, _rightHand, rightGrip, side, weight * rightHandWeight);
        }

        public Vector3 ApplyFlashlightHand(Vector3 grip, Vector3 outward, float weight, float leanDegrees,
            float crouch = 0f)
        {
            if (crouch > 0f)
            {
                Vector3 left = _rig.LeftShoe.position;
                Vector3 right = _rig.RightShoe.position;
                LowerHips(crouch, left, right);
            }

            _rig.Spine.rotation = Quaternion.AngleAxis(leanDegrees, outward) * _rig.Spine.rotation;
            _rig.Head.rotation = Quaternion.AngleAxis(-leanDegrees * .35f, outward) * _rig.Head.rotation;
            ReachBox(_rightArm, _rightForearm, _rightHand, grip, outward, weight);
            return _rightHand.position;
        }

        public void ApplyPlateWeight(float weight, float contactAge)
        {
            Vector3 left = _rig.LeftShoe.position;
            Vector3 right = _rig.RightShoe.position;
            float settle = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .23f, contactAge));
            LowerHips((.025f + .034f * settle) * weight, left,
                right + transform.parent.forward * (.063f * weight));
            _rig.Spine.rotation = Quaternion.AngleAxis((3f + 3f * settle) * weight,
                transform.parent.right) * _rig.Spine.rotation;
        }

        private void LowerHips(float drop, Vector3 left, Vector3 right)
        {
            Vector3 forward = transform.parent.forward;
            _rig.Hips.position -= Vector3.up * drop;
            SolveLeg(_rig.LeftThigh, _rig.LeftKnee, _rig.LeftShoe, left - _rig.LeftThigh.position, forward);
            SolveLeg(_rig.RightThigh, _rig.RightKnee, _rig.RightShoe, right - _rig.RightThigh.position, forward);
        }

        private static void ReachBox(Transform arm, Transform elbow, Transform hand, Vector3 target,
            Vector3 outward, float weight)
        {
            Vector3 reach = Vector3.Lerp(hand.position, target, weight);
            Quaternion wristRotation = hand.localRotation;
            SolveLeg(arm, elbow, hand, reach - arm.position, Vector3.down + outward * .55f);
            hand.localRotation = Quaternion.Slerp(hand.localRotation, wristRotation, weight);
        }

        private static void EaseToeOut(Transform shoe, Vector3 actorForward, float side, float limit, float walk)
        {
            Vector3 forward = Vector3.ProjectOnPlane(shoe.forward, Vector3.up);
            float toeOut = Vector3.SignedAngle(actorForward, forward, Vector3.up) * side;
            float weight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.15f, .45f, forward.magnitude));
            float correction = Mathf.Clamp((toeOut - Mathf.Lerp(4f, 2f, walk)) * Mathf.Lerp(.45f, .6f, walk), 0f, limit) * weight;
            // Rotate around the vertical axis through the ankle, preserving pitch and ankle placement.
            shoe.rotation = Quaternion.AngleAxis(-side * correction, Vector3.up) * shoe.rotation;
        }

        private float WalkSoleHeight(float time)
        {
            float sample = time / _walkClip.length * CmuWalkSoleHeights.Length;
            int frame = Mathf.Min(Mathf.FloorToInt(sample), CmuWalkSoleHeights.Length - 1);
            return Mathf.Lerp(CmuWalkSoleHeights[frame],
                CmuWalkSoleHeights[(frame + 1) % CmuWalkSoleHeights.Length], sample - frame);
        }

    }
}
