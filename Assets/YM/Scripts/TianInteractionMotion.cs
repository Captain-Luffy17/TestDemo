using System.Collections.Generic;
using UnityEngine;
using YesterdaysMe.Game;

namespace YesterdaysMe
{
    // Presentation follows completed interactions. The original interactor and mechanisms own gameplay.
    internal sealed class TianInteractionMotion
    {
        internal static readonly Vector3 BodyFlashlightCarry = new Vector3(.30f, 1.17f, .44f);
        internal static readonly Quaternion BodyFlashlightRotation = Quaternion.Euler(-5f, -7f, 9f);
        internal static readonly Vector3 FlashlightGrip = new Vector3(.065f, .060f, -.115f);
        private static readonly Vector3 FirstPersonGrip = new Vector3(.02f, .113f, -.065f);
        private readonly PlayerInteractor interactor;
        private readonly TianMirrorMotion leftMirror = new TianMirrorMotion(), rightMirror = new TianMirrorMotion();
        private readonly HashSet<PressurePlateSwitch> plates = new HashSet<PressurePlateSwitch>();
        private CarryablePuzzleItem lamp, releasedLamp;
        private TianReplayItemFrame flashlightAction, leftMirrorAction, rightMirrorAction;
        private Pose pickupOrigin;
        private Pose releaseOrigin;
        private bool placing;
        private float pickupAt, releaseAt = float.NegativeInfinity;
        private float footWeight, footContactAt, plateRise;

        public TianInteractionMotion(PlayerInteractor interactor)
        {
            this.interactor = interactor;
        }

        public float FootWeight => footWeight;
        public float HandWeight { get; private set; }
        public float MirrorWeight => Mathf.Max(leftMirror.Weight, rightMirror.Weight);

        private static CarryablePuzzleItem AsMirror(CarryablePuzzleItem item) =>
            item != null && item.ItemKind == PuzzleItemKind.Mirror ? item : null;

        public TianMotionFrame CaptureCarry(TianMotionFrame frame)
        {
            frame.flashlight = flashlightAction.Sample(interactor?.GetHeldItem(PuzzleItemKind.Flashlight), Time.time);
            frame.mirror = leftMirrorAction.Sample(AsMirror(interactor?.LeftHandItem), Time.time);
            frame.rightMirror = rightMirrorAction.Sample(AsMirror(interactor?.RightHandItem), Time.time);
            return frame;
        }

        public static bool Animates(CarryablePuzzleItem item) => item.ItemKind == PuzzleItemKind.Flashlight ||
            item.ItemKind == PuzzleItemKind.Mirror;

        public void Lift(CarryablePuzzleItem item, Pose source, bool right)
        {
            RecordAction(item, TianReplayItemAction.Lift, source, right);
            if (item.ItemKind == PuzzleItemKind.Mirror)
            {
                (right ? rightMirror : leftMirror).Lift(item, source);
                return;
            }

            EndRelease();
            lamp = item;
            pickupOrigin = source;
            pickupAt = Time.time;
            releaseAt = float.NegativeInfinity;
        }

        public void Release(Pose origin, CarryablePuzzleItem item, bool placed, bool right)
        {
            RecordAction(item, placed ? TianReplayItemAction.Install : TianReplayItemAction.Drop,
                new Pose(item.transform.position, item.transform.rotation), right);
            if (item.ItemKind == PuzzleItemKind.Mirror)
            {
                (right ? rightMirror : leftMirror).Release(item, origin, placed);
                return;
            }

            EndRelease();
            lamp = null;
            releasedLamp = item;
            releaseOrigin = origin;
            placing = placed;
            releaseAt = Time.time;
            if (placed)
                item.ItemVisual().SetPositionAndRotation(origin.position, origin.rotation);
            else
                ResetProp(item);
        }

        private void RecordAction(CarryablePuzzleItem item, TianReplayItemAction action, Pose anchor, bool right)
        {
            var snapshot = new TianReplayItemFrame(item, action, anchor, Time.time);
            if (item.ItemKind != PuzzleItemKind.Mirror)
                flashlightAction = snapshot;
            else if (right)
                rightMirrorAction = snapshot;
            else
                leftMirrorAction = snapshot;
        }

        public static Pose VisualPose(CarryablePuzzleItem item)
        {
            Transform visual = item.ItemVisual();
            return new Pose(visual.position, visual.rotation);
        }

        private static void ResetProp(CarryablePuzzleItem item)
        {
            if (item != null)
                item.ItemVisual().SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        private static Vector3 Grip(Pose pose, CarryablePuzzleItem item, Vector3? localGrip = null) =>
            pose.position + pose.rotation * Vector3.Scale(localGrip ?? FlashlightGrip, item.transform.lossyScale);

        private void EndRelease()
        {
            ResetProp(releasedLamp);
            releasedLamp = null;
        }

        public void TrackPlate(PressurePlateSwitch plate, bool occupied)
        {
            if (occupied)
            {
                if (plates.Add(plate) && plates.Count == 1)
                    footContactAt = Time.time;
            }
            else
                plates.Remove(plate);
        }

        public void Reset()
        {
            leftMirror.Reset();
            rightMirror.Reset();
            flashlightAction = leftMirrorAction = rightMirrorAction = default;
            plates.Clear();
            footWeight = plateRise = 0f;
            EndRelease();
            ResetProp(lamp);
            releaseAt = float.NegativeInfinity;
            HandWeight = 0f;
        }

        public void Apply(GhostPlaybackMotion visual, Transform feet, bool showBody, TianFirstPersonArms arms,
            float speed, bool airborne)
        {
            plates.RemoveWhere(IsInactive);
            float targetWeight = plates.Count > 0 && !airborne
                ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.45f, 1.7f, speed))
                : 0f;
            footWeight = Mathf.MoveTowards(footWeight, targetWeight, Time.deltaTime / .14f);
            float rise = 0f;
            if (!airborne)
            {
                foreach (PressurePlateSwitch plate in plates)
                    rise = Mathf.Max(rise, plate.VisualRise(feet.position));
            }
            plateRise = Mathf.MoveTowards(plateRise, rise, Time.deltaTime * 1.65f);
            visual.transform.position += Vector3.up * plateRise;
            if (footWeight > 0f)
                visual.ApplyPlateWeight(footWeight, Time.time - footContactAt);

            HandWeight = 0f;
            CarryablePuzzleItem actualLamp = interactor?.GetHeldItem(PuzzleItemKind.Flashlight);
            bool rightHandBusy = actualLamp != null || releasedLamp != null;
            CarryablePuzzleItem left = AsMirror(interactor?.LeftHandItem);
            CarryablePuzzleItem right = AsMirror(interactor?.RightHandItem);
            bool leftBusy = left != null || leftMirror.IsInstalling;
            bool rightBusy = right != null || rightMirror.IsInstalling;
            leftMirror.Apply(visual, feet, showBody, arms, left, false, rightBusy || rightHandBusy, rightBusy, speed);
            // The existing flashlight pose uses the right arm, including when equipped from the bag.
            rightMirror.Apply(visual, feet, showBody, arms, right, !rightHandBusy, leftBusy || rightHandBusy, leftBusy, speed);
            if (!showBody && arms?.Active == true)
            {
                ApplyFirstPerson(arms, speed, Time.time);
                return;
            }
            if (!showBody)
            {
                ResetProp(lamp);
                EndRelease();
                return;
            }

            if (lamp != null && interactor != null && interactor.GetHeldItem(PuzzleItemKind.Flashlight) == lamp && lamp.IsCarried)
            {
                ApplyCarry(visual, feet);
                return;
            }

            if (releasedLamp != null)
                ApplyRelease(visual, feet);
        }

        private void ApplyFirstPerson(TianFirstPersonArms arms, float speed, float motionTime)
        {
            if (lamp != null && interactor != null && interactor.GetHeldItem(PuzzleItemKind.Flashlight) == lamp && lamp.IsCarried)
            {
                Transform view = arms.View;
                float age = motionTime - pickupAt;
                float reach = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .12f, age));
                float lift = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.10f, .37f, age));
                float bob = Mathf.Sin(motionTime * Mathf.Lerp(6f, 12f, Mathf.Clamp01(speed / 4f))) *
                    .008f * Mathf.Clamp01(speed / 2f);
                Quaternion carryRotation = view.rotation * Quaternion.Euler(2f, -9f, 6f);
                Vector3 destination = view.TransformPoint(new Vector3(.245f, -.209f + bob, .514f));
                Vector3 origin = Grip(pickupOrigin, lamp, FirstPersonGrip);
                Vector3 visibleOrigin = ReachAlongView(view, origin);
                Quaternion rotation = Quaternion.Slerp(pickupOrigin.rotation, carryRotation, lift);
                HandWeight = reach;
                Vector3 hand = arms.HoldFlashlight(Vector3.Lerp(visibleOrigin, destination, lift),
                    rotation * Vector3.forward, reach);
                // Keep the original world prop where it is during the approach to its handle.
                Vector3 pickupBlendStart = Vector3.Lerp(origin, visibleOrigin, lift);
                Vector3 grip = Vector3.Lerp(pickupBlendStart, hand, lift);
                SetVisualGrip(lamp, grip, rotation, FirstPersonGrip);
                return;
            }
            if (releasedLamp == null)
                return;

            float releaseAge = motionTime - releaseAt;
            if (releaseAge >= .62f)
            {
                EndRelease();
                return;
            }

            float approach = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .21f, releaseAge));
            float detach = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.16f, .32f, releaseAge));
            float withdrawal = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.32f, .62f, releaseAge));
            HandWeight = 1f - withdrawal;
            var mount = new Pose(releasedLamp.transform.position, releasedLamp.transform.rotation);
            Vector3 start = Grip(releaseOrigin, releasedLamp, FirstPersonGrip);
            Vector3 target = placing ? Grip(mount, releasedLamp, FirstPersonGrip) : start - arms.View.up * .20f;
            Vector3 presentation = placing ? ReachAlongView(arms.View, target) : target;
            Quaternion placedRotation = Quaternion.Slerp(releaseOrigin.rotation, mount.rotation, approach);
            Vector3 palm = arms.HoldFlashlight(Vector3.Lerp(start, presentation, approach),
                placedRotation * Vector3.forward, 1f, withdrawal);
            if (placing)
                SetVisualGrip(releasedLamp, Vector3.Lerp(palm, target, detach), placedRotation, FirstPersonGrip);
        }

        internal static Vector3 ReachAlongView(Transform view, Vector3 worldGrip)
        {
            Vector3 local = view.InverseTransformPoint(worldGrip);
            if (local.z < .1f)
                return view.TransformPoint(new Vector3(.24f, -.20f, .46f));

            float depth = Mathf.Clamp(local.z, .355f, .575f);
            Vector3 point = local * (depth / local.z);
            point.x = Mathf.Clamp(point.x, -.21f, .38f);
            point.y = Mathf.Clamp(point.y, -.36f, .10f);
            return view.TransformPoint(point);
        }

        private void ApplyRelease(GhostPlaybackMotion visual, Transform feet)
        {
            float age = Time.time - releaseAt;
            if (age >= .48f)
            {
                EndRelease();
                return;
            }

            float follow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .24f, age));
            float settle = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.22f, .38f, age));
            HandWeight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.25f, .48f, age));
            Vector3 start = Grip(releaseOrigin, releasedLamp);
            var mount = new Pose(releasedLamp.transform.position, releasedLamp.transform.rotation);
            Vector3 target = placing ? Grip(mount, releasedLamp) : start - Vector3.up * .13f;
            float low = placing ? Mathf.InverseLerp(.85f, .30f, target.y - feet.position.y) : 0f;
            float crouch = low * follow * HandWeight;
            Vector3 wrist = visual.ApplyFlashlightHand(Vector3.Lerp(start, target, follow), feet.right,
                HandWeight, (10f + 16f * low) * follow * HandWeight, crouch * .28f);
            if (placing)
            {
                Quaternion rotation = Quaternion.Slerp(releaseOrigin.rotation, mount.rotation, follow);
                Vector3 grip = Vector3.Lerp(wrist, target, settle);
                SetVisualGrip(releasedLamp, grip, rotation);
            }
        }

        private void ApplyCarry(GhostPlaybackMotion visual, Transform feet)
        {
            const float liftDuration = .32f;
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, liftDuration, Time.time - pickupAt));
            Vector3 grip = feet.TransformPoint(BodyFlashlightCarry);
            Quaternion carriedRotation = feet.rotation * BodyFlashlightRotation;
            Vector3 initialGrip = Grip(pickupOrigin, lamp);
            // The existing E reach is longer than an arm. Shorten the presentation for distant pickups.
            Vector3 initialLocal = feet.InverseTransformPoint(initialGrip);
            initialLocal.x = Mathf.Clamp(initialLocal.x, .14f, .48f);
            initialLocal.y = Mathf.Clamp(initialLocal.y, .70f, 1.24f);
            initialLocal.z = Mathf.Clamp(initialLocal.z, .21f, .51f);
            Vector3 liftedGrip = Vector3.Lerp(feet.TransformPoint(initialLocal), grip, progress);
            Quaternion rotation = Quaternion.Slerp(pickupOrigin.rotation, carriedRotation, progress);
            HandWeight = Mathf.SmoothStep(.82f, 1f, progress);
            Vector3 wrist = visual.ApplyFlashlightHand(liftedGrip, feet.right, HandWeight, 11f * (1f - progress));
            SetVisualGrip(lamp, wrist, rotation);
        }

        private static void SetVisualGrip(CarryablePuzzleItem item, Vector3 grip, Quaternion rotation, Vector3? localGrip = null)
        {
            Vector3 offset = rotation * Vector3.Scale(localGrip ?? FlashlightGrip, item.transform.lossyScale);
            item.ItemVisual().SetPositionAndRotation(grip - offset, rotation);
        }

        private static bool IsInactive(PressurePlateSwitch plate) => plate == null || !plate.isActiveAndEnabled;
    }
}
