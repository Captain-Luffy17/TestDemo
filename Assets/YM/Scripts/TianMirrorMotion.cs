using UnityEngine;
using YesterdaysMe.Game;

namespace YesterdaysMe
{
    // The glass and frame follow the pose as a render-only group. Reflection uses the existing installed object.
    internal sealed class TianMirrorMotion
    {
        internal static readonly Vector3 LeftGrip = new Vector3(-.202f, -.060f, -.022f);
        internal static readonly Vector3 RightGrip = new Vector3(.202f, -.060f, -.022f);
        private static readonly Vector3 LeftViewGrip = new Vector3(-.143f, -.015f, -.043f);
        private static readonly Vector3 LeftViewOneHandGrip = new Vector3(-.052f, -.012f, -.054f);
        private static readonly Vector3 RightViewGrip = new Vector3(.153f, -.027f, -.039f);
        private CarryablePuzzleItem held, installed;
        private Pose origin;
        private float started, oneHandWeight;
        public bool IsInstalling => installed != null;
        public float Weight { get; private set; }

        public void Lift(CarryablePuzzleItem item, Pose from)
        {
            EndRelease();
            held = item;
            origin = from;
            started = Time.time;
            item.ItemVisual().SetPositionAndRotation(from.position, from.rotation);
        }

        public void Release(CarryablePuzzleItem item, Pose from, bool placed)
        {
            EndRelease();
            held = null;
            origin = from;
            started = Time.time;
            if (placed)
            {
                installed = item;
                item.ItemVisual().SetPositionAndRotation(from.position, from.rotation);
            }
            else
                ResetVisual(item);
        }

        private void EndRelease()
        {
            ResetVisual(installed);
            installed = null;
        }

        public void Reset()
        {
            ResetVisual(held);
            EndRelease();
            Weight = oneHandWeight = 0f;
        }

        public void Apply(GhostPlaybackMotion body, Transform feet, bool showBody, TianFirstPersonArms arms,
            CarryablePuzzleItem actualHeld, bool useRight, bool otherHandBusy, bool otherMirrorBusy, float speed)
        {
            Weight = 0f;
            bool firstPerson = !showBody && arms?.Active == true;
            if (!showBody && !firstPerson)
            {
                ResetVisual(held);
                EndRelease();
                return;
            }

            oneHandWeight = Mathf.MoveTowards(oneHandWeight, otherHandBusy ? 1f : 0f, Time.deltaTime / .17f);
            Transform basis = firstPerson ? arms.View : feet;
            float age = Time.time - started;
            if (held != null && actualHeld == held && held.IsCarried)
            {
                float progress = Ease(.10f, .39f, age);
                Weight = Ease(0f, .13f, age);
                float bob = Mathf.Sin(Time.time * 8f) * .009f * Mathf.Clamp01(speed / 2f);
                float side = useRight ? 1f : -1f;
                var carry = firstPerson
                    ? new Pose(Vector3.Lerp(new Vector3(-.015f, -.195f + bob, .64f),
                        new Vector3(useRight ? .40f : -.295f, -.218f + bob, .64f), oneHandWeight),
                        Quaternion.Euler(-16f, Mathf.Lerp(6f, -side * 26f, oneHandWeight),
                            Mathf.Lerp(-3f, side * 12f, oneHandWeight)))
                    : BodyCarry(oneHandWeight, bob, useRight);
                Quaternion rotation = Quaternion.Slerp(VisibleFacing(origin.rotation, basis), basis.rotation * carry.rotation, progress);
                Vector3 center = Vector3.Lerp(origin.position, basis.TransformPoint(carry.position), progress);
                Vector3 handsCenter = firstPerson
                    ? Vector3.Lerp(TianInteractionMotion.ReachAlongView(basis, origin.position), center, progress)
                    : Vector3.Lerp(ShortBodyReach(feet, origin.position), center, progress);

                float crouch = firstPerson ? 0f : .16f * (1f - progress) *
                    Mathf.InverseLerp(.88f, .33f, origin.position.y - feet.position.y);
                ApplyHands(body, arms, firstPerson, useRight, otherHandBusy, handsCenter, rotation, held.transform.lossyScale, crouch);
                held.ItemVisual().SetPositionAndRotation(center, rotation);
                return;
            }

            if (installed == null)
                return;
            if (age >= (firstPerson ? .66f : .51f) || installed.CurrentPlace == null)
            {
                EndRelease();
                return;
            }

            float advance = Ease(0f, .29f, age);
            float separate = Ease(.23f, .39f, age);
            float withdrawal = firstPerson ? Ease(.39f, .66f, age) : 0f;
            Weight = firstPerson ? 1f - withdrawal : 1f - Ease(.25f, .51f, age);
            Vector3 destination = installed.transform.position;
            Quaternion mountRotation = installed.transform.rotation;
            Quaternion gripRotation = Quaternion.Slerp(origin.rotation, VisibleFacing(mountRotation, basis), advance);
            Quaternion meshRotation = Quaternion.Slerp(gripRotation, mountRotation, separate);
            Vector3 approach = firstPerson
                ? TianInteractionMotion.ReachAlongView(basis, destination)
                : ShortBodyReach(feet, destination);
            if (otherMirrorBusy)
            {
                Vector3 local = basis.InverseTransformPoint(approach);
                local.x = useRight ? Mathf.Max(.20f, local.x) : Mathf.Min(-.20f, local.x);
                approach = basis.TransformPoint(local);
            }
            Vector3 palmCenter = Vector3.Lerp(origin.position, approach, advance);
            float standCrouch = firstPerson ? 0f : .25f * advance * Weight *
                Mathf.InverseLerp(.91f, .27f, destination.y - feet.position.y);
            ApplyHands(body, arms, firstPerson, useRight, otherHandBusy, palmCenter, gripRotation, installed.transform.lossyScale,
                standCrouch, withdrawal);
            installed.ItemVisual().SetPositionAndRotation(Vector3.Lerp(palmCenter, destination, separate), meshRotation);
            return;
        }

        internal static Pose BodyCarry(float oneHandWeight, float bob, bool useRight = false)
        {
            float side = useRight ? 1f : -1f;
            return new Pose(Vector3.Lerp(new Vector3(.015f, 1f + bob, .36f),
                new Vector3(useRight ? .40f : -.27f, 1f + bob, .34f), oneHandWeight),
                Quaternion.Euler(-11f, Mathf.Lerp(0f, -side * 26f, oneHandWeight),
                    Mathf.Lerp(-3f, side * 12f, oneHandWeight)));
        }

        private void ApplyHands(GhostPlaybackMotion body, TianFirstPersonArms arms, bool firstPerson,
            bool useRight, bool otherHandBusy, Vector3 center, Quaternion rotation, Vector3 scale,
            float crouch, float withdrawal = 0f)
        {
            float supportWeight = otherHandBusy ? 0f : 1f - oneHandWeight;
            float leftWeight = useRight ? supportWeight : 1f;
            float rightWeight = useRight ? 1f : supportWeight;
            Vector3 leftLocal = firstPerson
                ? Vector3.Lerp(LeftViewGrip, LeftViewOneHandGrip, useRight ? 0f : oneHandWeight) : LeftGrip;
            Vector3 rightLocal = firstPerson
                ? Vector3.Lerp(RightViewGrip, new Vector3(.052f, -.012f, -.054f), useRight ? oneHandWeight : 0f)
                : RightGrip;
            Vector3 left = center + rotation * Vector3.Scale(leftLocal, scale);
            Vector3 right = center + rotation * Vector3.Scale(rightLocal, scale);
            if (firstPerson)
                arms.HoldMirror(left, right, rotation, withdrawal > 0f ? 1f : Weight,
                    rightWeight, withdrawal, leftWeight);
            else
                body.ApplyMirrorHands(left, right, Weight, crouch, rightWeight, leftWeight);
        }

        private static Quaternion VisibleFacing(Quaternion rotation, Transform basis)
        {
            // Keep the grip on each side of the frame even when the socket turns the mirror around.
            return Vector3.Dot(rotation * Vector3.right, basis.right) >= 0f
                ? rotation : rotation * Quaternion.Euler(0f, 180f, 0f);
        }

        private static Vector3 ShortBodyReach(Transform feet, Vector3 destination)
        {
            Vector3 local = feet.InverseTransformPoint(destination);
            local.x = Mathf.Clamp(local.x, -.24f, .24f);
            local.y = Mathf.Clamp(local.y, .43f, 1.19f);
            local.z = Mathf.Clamp(local.z, .23f, .53f);
            return feet.TransformPoint(local);
        }

        private static void ResetVisual(CarryablePuzzleItem item)
        {
            if (item != null)
                item.ItemVisual().SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        private static float Ease(float start, float end, float time) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, time));
    }
}
