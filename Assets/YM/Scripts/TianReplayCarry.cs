using UnityEngine;
using YesterdaysMe.Game;

namespace YesterdaysMe
{
    internal enum TianReplayItemAction { None, Lift, Install, Drop }

    internal struct TianReplayItemFrame
    {
        public CarryablePuzzleItem Item { get; private set; }
        public TianReplayItemAction Action { get; private set; }
        public Pose Anchor { get; }
        public float Age { get; private set; }
        private readonly float startedAt;

        public TianReplayItemFrame(CarryablePuzzleItem item, TianReplayItemAction action, Pose anchor, float started)
        {
            Item = item;
            Action = action;
            Anchor = anchor;
            Age = 0f;
            startedAt = started;
        }

        public TianReplayItemFrame Sample(CarryablePuzzleItem held, float now)
        {
            float age = now - startedAt;
            if (Item != null && age < .55f && (Action == TianReplayItemAction.Lift ? held == Item : held == null))
            {
                var frame = this;
                frame.Age = age;
                return frame;
            }

            return new TianReplayItemFrame(held, TianReplayItemAction.None, default, 0f);
        }

        public static TianReplayItemFrame Interpolate(TianReplayItemFrame a, TianReplayItemFrame b, float t)
        {
            if (t >= 1f)
                return b;
            if (a.Action == b.Action && a.Item == b.Item && a.startedAt == b.startedAt)
                a.Age = Mathf.Lerp(a.Age, b.Age, t);
            return a;
        }
    }

    // Each ghost presents its own recorded grips and copies of the meshes.
    internal sealed class TianReplayCarry
    {
        private readonly Transform feet;
        private readonly Prop flashlight, mirror, rightMirror;
        private float lampReach, mirrorReach;

        public TianReplayCarry(Transform feet, Material material)
        {
            this.feet = feet;
            flashlight = new Prop(feet, material, "Flashlight");
            mirror = new Prop(feet, material, "Mirror");
            rightMirror = new Prop(feet, material, "Right Mirror");
        }

#if UNITY_EDITOR
        public Transform VisibleFlashlight => flashlight.Visible;
        public Transform VisibleMirror => mirror.Visible != null ? mirror.Visible : rightMirror.Visible;
        public float FlashlightReach => lampReach;
        public float MirrorReach => mirrorReach;
#endif

        public void Reset()
        {
            lampReach = mirrorReach = 0f;
            flashlight.Reset();
            mirror.Reset();
            rightMirror.Reset();
        }

        public void Apply(TianMotionFrame state, GhostPlaybackMotion body, float time, float speed)
        {
            lampReach = ReachWeight(state.flashlight);
            // A rapid transfer may leave a release event in the hand that no longer owns this mirror.
            if (state.mirror.Item != null && state.mirror.Item == state.rightMirror.Item)
            {
                if (state.mirror.Action == TianReplayItemAction.Install || state.mirror.Action == TianReplayItemAction.Drop)
                    state.mirror = default;
                else
                    state.rightMirror = default;
            }
            bool bothMirrors = state.mirror.Item != null && state.rightMirror.Item != null;
            float leftReach = ReachWeight(state.mirror);
            float rightReach = ReachWeight(state.rightMirror);
            mirrorReach = Mathf.Max(leftReach, rightReach);
            float bob = Mathf.Sin(time * 8f) * .009f * Mathf.Clamp01(speed / 2f);
            if (state.mirror.Item != null)
            {
                float otherHand = Mathf.Max(lampReach, rightReach);
                Pose carry = TianMirrorMotion.BodyCarry(otherHand, bob);
                Present(state.mirror, mirror, body, carry, leftReach, true, false, bothMirrors ? 0f : 1f - otherHand, bothMirrors);
            }

            if (state.rightMirror.Item != null)
            {
                bool useRight = lampReach <= 0f;
                float otherHand = Mathf.Max(lampReach, leftReach);
                Pose carry = TianMirrorMotion.BodyCarry(otherHand, bob, useRight);
                Present(state.rightMirror, rightMirror, body, carry, rightReach, true, useRight, bothMirrors ? 0f : 1f - otherHand, bothMirrors);
            }

            if (state.flashlight.Item != null)
            {
                Quaternion rotation = TianInteractionMotion.BodyFlashlightRotation;
                Vector3 grip = TianInteractionMotion.BodyFlashlightCarry;
                flashlight.Prepare(state.flashlight.Item);
                var carry = new Pose(grip - rotation * Vector3.Scale(TianInteractionMotion.FlashlightGrip,
                    flashlight.Scale), rotation);
                Present(state.flashlight, flashlight, body, carry, lampReach, false);
            }

            if (state.mirror.Item == null)
                mirror.Reset();
            if (state.rightMirror.Item == null)
                rightMirror.Reset();
            if (state.flashlight.Item == null)
                flashlight.Reset();
        }

        private void Present(TianReplayItemFrame frame, Prop prop, GhostPlaybackMotion body, Pose carry,
            float weight, bool isMirror, bool useRight = false, float support = 0f, bool bothMirrors = false)
        {
            prop.Prepare(frame.Item);
            float age = frame.Age;
            bool lifting = frame.Action == TianReplayItemAction.Lift;
            bool installing = frame.Action == TianReplayItemAction.Install;
            bool dropping = frame.Action == TianReplayItemAction.Drop;
            float approach = lifting ? 1f - Ease(.12f, .41f, age) :
                installing || dropping ? Ease(0f, .21f, age) : 0f;
            float detach = installing ? Ease(.22f, .36f, age) : dropping ? Ease(.10f, .22f, age) : 0f;

            Vector3 carryCenter = feet.TransformPoint(carry.position);
            Quaternion carryRotation = feet.rotation * carry.rotation;
            Quaternion targetRotation = frame.Anchor.rotation;
            if (isMirror && approach > 0f && Vector3.Dot(targetRotation * Vector3.right, feet.right) < 0f)
                targetRotation *= Quaternion.Euler(0f, 180f, 0f);
            Quaternion rotation = approach > 0f ? Quaternion.Slerp(carryRotation, targetRotation, approach) : carryRotation;
            Vector3 localGrip = isMirror
                ? (useRight ? TianMirrorMotion.RightGrip : TianMirrorMotion.LeftGrip)
                : TianInteractionMotion.FlashlightGrip;
            Vector3 offset = rotation * Vector3.Scale(localGrip, prop.Scale);

            Vector3 nominalGrip = carryCenter + offset;
            Vector3 requestedGrip = nominalGrip;
            float crouch = 0f;
            if (approach > 0f)
            {
                Vector3 target = frame.Anchor.position + targetRotation * Vector3.Scale(localGrip, prop.Scale);
                Vector3 local = feet.InverseTransformPoint(target);
                crouch = Mathf.InverseLerp(.90f, .35f, local.y) * approach * weight * .17f;
                local.x = useRight ? Mathf.Clamp(local.x, -.12f, .49f) :
                    Mathf.Clamp(local.x, isMirror ? -.49f : .05f, isMirror ? .12f : .49f);
                if (bothMirrors)
                    local.x = useRight ? Mathf.Max(.18f, local.x) : Mathf.Min(-.18f, local.x);
                local.y = Mathf.Clamp(local.y, .53f, 1.39f);
                local.z = Mathf.Clamp(local.z, .22f, .59f);
                requestedGrip = Vector3.Lerp(nominalGrip, feet.TransformPoint(local), approach);
            }

            Vector3 wrist;
            if (isMirror)
            {
                Vector3 propCenter = requestedGrip - offset;
                Vector3 left = propCenter + rotation * Vector3.Scale(TianMirrorMotion.LeftGrip, prop.Scale);
                Vector3 right = propCenter + rotation * Vector3.Scale(TianMirrorMotion.RightGrip, prop.Scale);
                body.ApplyMirrorHands(left, right, weight, crouch, useRight ? 1f : support, useRight ? support : 1f);
                wrist = body.MirrorHandPosition(useRight);
            }
            else
            {
                wrist = body.ApplyFlashlightHand(requestedGrip, feet.right, weight, crouch * 82f, crouch);
            }
            Vector3 center = wrist - offset;
            if (lifting)
                center = Vector3.Lerp(frame.Anchor.position, center, Ease(.11f, .28f, age));
            if (installing || dropping)
            {
                center = Vector3.Lerp(center, frame.Anchor.position, detach);
                rotation = Quaternion.Slerp(rotation, frame.Anchor.rotation, detach);
            }
            prop.Move(center, rotation, detach < .999f);
        }

        private static float ReachWeight(TianReplayItemFrame frame)
        {
            if (frame.Item == null)
                return 0f;
            switch (frame.Action)
            {
                case TianReplayItemAction.Lift: return Ease(0f, .12f, frame.Age);
                case TianReplayItemAction.Install: return 1f - Ease(.29f, .55f, frame.Age);
                case TianReplayItemAction.Drop: return 1f - Ease(.12f, .32f, frame.Age);
                default: return 1f;
            }
        }

        private static float Ease(float start, float end, float age) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, age));

        private sealed class Prop
        {
            private readonly Transform feet;
            private readonly Material material;
            private readonly string name;
            private GameObject root;
            private CarryablePuzzleItem source;

            public Prop(Transform feet, Material material, string name)
            {
                this.feet = feet;
                this.material = material;
                this.name = name;
            }

            public Vector3 Scale => root.transform.lossyScale;
            public Transform Visible => root != null && root.activeInHierarchy ? root.transform : null;

            public void Reset()
            {
                if (root != null)
                    root.SetActive(false);
            }

            public void Prepare(CarryablePuzzleItem item)
            {
                if (item != source)
                    Build(item);
            }

            public void Move(Vector3 position, Quaternion rotation, bool visible)
            {
                root.transform.SetPositionAndRotation(position, rotation);
                root.SetActive(visible);
            }

            private void Build(CarryablePuzzleItem item)
            {
                if (root != null)
                {
                    root.SetActive(false);
                    Object.Destroy(root);
                }
                source = item;
                root = new GameObject("Replay " + name) { layer = feet.gameObject.layer };
                root.transform.SetParent(feet, false);
                // ItemVisual contains the decorative meshes separated from lights, colliders and sockets.
                Transform visual = item.ItemVisual();
                root.transform.localScale = item.transform.lossyScale;
                foreach (MeshRenderer renderer in visual.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
                        continue;
                    var copy = new GameObject(renderer.name, typeof(MeshFilter), typeof(MeshRenderer))
                        { layer = root.layer };
                    copy.transform.SetParent(root.transform, false);
                    copy.transform.SetLocalPositionAndRotation(renderer.transform.localPosition,
                        renderer.transform.localRotation);
                    // ItemVisual groups direct, leaf meshes using their original local transforms.
                    copy.transform.localScale = renderer.transform.localScale;
                    copy.GetComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                    var materials = new Material[filter.sharedMesh.subMeshCount];
                    for (int i = 0; i < materials.Length; i++)
                        materials[i] = material;
                    var copyRenderer = copy.GetComponent<MeshRenderer>();
                    copyRenderer.sharedMaterials = materials;
                    copyRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    copyRenderer.receiveShadows = false;
                }
            }
        }
    }
}
