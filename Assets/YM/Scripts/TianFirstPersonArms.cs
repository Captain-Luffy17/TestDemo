using UnityEngine;
using UnityEngine.Rendering;

namespace YesterdaysMe
{
    // Camera-space sleeves cut from ModelB. Only the visible bones move; the camera and physics are independent.
    internal sealed class TianFirstPersonArms
    {
        private const string ShadowArmAsset = "GhostLocomotion/ModelB_FirstPersonArms";
        private const string PaintedArmAsset = "GhostLocomotion/ModelB_PaintedArms";
        private readonly Camera eye;
        private readonly Arm left, right;
        private readonly Mesh shadowLeft, shadowRight, paintedLeft, paintedRight;
        public bool HasPaintedMeshes => paintedLeft != null && paintedRight != null;

        private TianFirstPersonArms(Camera camera, Mesh leftMesh, Mesh rightMesh, Material material)
        {
            eye = camera;
            shadowLeft = leftMesh;
            shadowRight = rightMesh;
            paintedLeft = Resources.Load<Mesh>(PaintedArmAsset);
            paintedRight = LoadRightArm(PaintedArmAsset);
            var root = new GameObject("ModelB First Person Arms").transform;
            root.SetParent(camera.transform, false);
            root.gameObject.layer = camera.gameObject.layer;
            left = new Arm(root, leftMesh, material, -1);
            right = new Arm(root, rightMesh, material, 1);
        }

        public static TianFirstPersonArms Create(Camera camera, Material material)
        {
            if (camera == null)
                return null;
            Mesh leftMesh = Resources.Load<Mesh>(ShadowArmAsset);
            Mesh rightMesh = LoadRightArm(ShadowArmAsset);
            if (leftMesh != null && rightMesh != null)
                return new TianFirstPersonArms(camera, leftMesh, rightMesh, material);
            Debug.LogError("The ModelB first-person sleeve asset could not be loaded.", camera);
            return null;
        }

        private static Mesh LoadRightArm(string asset)
        {
            foreach (Mesh mesh in Resources.LoadAll<Mesh>(asset))
            {
                if (mesh.name == "ModelB_RightFirstPersonArm")
                    return mesh;
            }
            return null;
        }

        public bool Active { get; private set; }
#if UNITY_EDITOR
        public bool HandsVisible => left.Visible && right.Visible;
        public bool RightVisible => right.Visible;
        public float PalmError { get; private set; }
        public float PushWristBend { get; private set; }
        public Vector3 LeftViewport => eye.WorldToViewportPoint(left.Palm);
        public Vector3 RightViewport => eye.WorldToViewportPoint(right.Palm);
        public Material VisibleRightMaterial => right.Visible ? right.Material : null;
        public bool PaintedArmVisible => right.Visible && paintedRight != null && right.Mesh == paintedRight;
#endif
        public Transform View => eye.transform;

        public void SetAppearance(Material material, bool painted)
        {
            left.Mesh = painted ? paintedLeft : shadowLeft;
            right.Mesh = painted ? paintedRight : shadowRight;
            left.Material = material;
            right.Material = material;
        }

        public void Begin(bool active)
        {
            Active = active && eye.enabled;
            left.Visible = false;
            right.Visible = false;
#if UNITY_EDITOR
            PalmError = PushWristBend = 0f;
#endif
        }

        public void Push(Vector3 leftPalm, Vector3 rightPalm, Vector3 surfaceNormal, float blend)
        {
            if (!Active || blend <= .006f || surfaceNormal.sqrMagnitude < .5f)
                return;
            Transform view = eye.transform;
            if (Vector3.Dot(view.forward, surfaceNormal) < .26f)
                return;

            Vector3 leftPoint = view.InverseTransformPoint(leftPalm);
            Vector3 rightPoint = view.InverseTransformPoint(rightPalm);
            if (Mathf.Min(leftPoint.z, rightPoint.z) < .26f)
                return;
            Vector3 normal = view.InverseTransformDirection(surfaceNormal);
            Vector3 fingers = view.InverseTransformDirection(Vector3.up);
            Vector3 actualLeft = left.Reach(leftPoint, normal, fingers, blend, .065f * blend, 57f);
            Vector3 actualRight = right.Reach(rightPoint, normal, fingers, blend, .065f * blend, 57f);
#if UNITY_EDITOR
            PalmError = Mathf.Max(Vector3.Distance(actualLeft, leftPoint), Vector3.Distance(actualRight, rightPoint));
            PushWristBend = Mathf.Max(left.WristBend, right.WristBend);
#endif
        }

        public Vector3 HoldFlashlight(Vector3 grip, Vector3 flashlightForward, float blend,
            float withdrawal = 0f)
        {
            // A right-handed grip places the palm above ModelB's existing flashlight handle.
            Vector3 forward = View.InverseTransformDirection(flashlightForward);
            Vector3 across = Vector3.Cross(Vector3.up, forward);
            Vector3 fingers = Vector3.Lerp(forward, -across, .55f);
            Vector3 palm = right.Reach(View.InverseTransformPoint(grip), Vector3.down, fingers, blend,
                wristLimit: 68f, withdrawal: withdrawal);
            return View.TransformPoint(palm);
        }

        public void HoldMirror(Vector3 leftGrip, Vector3 rightGrip, Quaternion orientation, float weight,
            float rightHandWeight, float withdrawal = 0f, float leftHandWeight = 1f)
        {
            Vector3 rightDirection = View.InverseTransformDirection(orientation * Vector3.right);
            Vector3 fingers = View.InverseTransformDirection(orientation * (Vector3.up + Vector3.forward * .5f));
            if (leftHandWeight > .01f)
                left.Reach(View.InverseTransformPoint(leftGrip), rightDirection, fingers, weight * leftHandWeight,
                    wristLimit: 72f, withdrawal: withdrawal);
            if (rightHandWeight > .01f)
                right.Reach(View.InverseTransformPoint(rightGrip), -rightDirection, fingers, weight * rightHandWeight,
                    wristLimit: 72f, withdrawal: withdrawal);
        }

        private sealed class Arm
        {
            private readonly SkinnedMeshRenderer renderer;
            private readonly Transform upper, lower, wrist;
            private readonly Vector3 originalUpper, originalLower, shoulderRest, restPalm, palmOffset;
            private readonly Quaternion referenceHand;
            private readonly float elbowSide;
            private bool hasPose, withdrawing;
            private Vector3 retreatUpper, retreatLower, retreatWrist;

            public Arm(Transform root, Mesh mesh, Material material, int side)
            {
                elbowSide = side;
                var rig = new GameObject(side < 0 ? "Left sleeve" : "Right sleeve");
                rig.layer = root.gameObject.layer;
                rig.transform.SetParent(root, false);
                upper = Bone(rig.transform, "Upper arm");
                lower = Bone(rig.transform, "Forearm");
                wrist = Bone(rig.transform, "Hand");
                Matrix4x4[] bind = mesh.bindposes;
                Vector3 sourceUpper = bind[0].inverse.GetColumn(3);
                Vector3 sourceLower = bind[1].inverse.GetColumn(3);
                Vector3 sourceWrist = bind[2].inverse.GetColumn(3);
                originalUpper = sourceLower - sourceUpper;
                originalLower = sourceWrist - sourceLower;
                Vector3 restFingers = new Vector3(.39f * side, -.90f, .12f).normalized;
                referenceHand = HandRotation(new Vector3(-side, 0f, .18f), restFingers);
                palmOffset = restFingers * .047f;
                shoulderRest = new Vector3(.241f * side, -.392f, .247f);
                restPalm = new Vector3(.265f * side, -.60f, .45f);
                renderer = rig.AddComponent<SkinnedMeshRenderer>();
                renderer.sharedMesh = mesh;
                renderer.sharedMaterial = material;
                renderer.bones = new[] { upper, lower, wrist };
                renderer.rootBone = rig.transform;
                renderer.quality = SkinQuality.Bone4;
                renderer.updateWhenOffscreen = true;
                renderer.localBounds = new Bounds(new Vector3(0f, -.26f, .40f), new Vector3(1.65f, 1.55f, 1.55f));
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                Visible = false;
            }

            public Mesh Mesh
            {
                get => renderer.sharedMesh;
                set => renderer.sharedMesh = value;
            }

            public Material Material
            {
                get => renderer.sharedMaterial;
                set => renderer.sharedMaterial = value;
            }

            public bool Visible
            {
                get => renderer.enabled;
                set => renderer.enabled = value;
            }

            public Vector3 Palm => wrist.TransformPoint(palmOffset);
            public float WristBend { get; private set; }

            public Vector3 Reach(Vector3 palm, Vector3 normal, Vector3 fingers, float blend,
                float reachIn = 0f, float wristLimit = 180f, float withdrawal = 0f)
            {
                if (withdrawal > 0f && hasPose)
                    return Withdraw(withdrawal);
                withdrawing = false;
                Quaternion ready = HandRotation(Vector3.forward, new Vector3(0f, -.65f, .75f));
                Quaternion goal = HandRotation(normal, fingers);
                Quaternion desiredHand = Quaternion.Slerp(ready, goal, blend) * Quaternion.Inverse(referenceHand);
                Vector3 desiredPalm = Vector3.Lerp(restPalm, palm, blend);
                Vector3 shoulder = shoulderRest + Vector3.forward * reachIn;
                Solve(shoulder, desiredPalm - desiredHand * palmOffset, out Vector3 elbow, out Vector3 wristPoint);

                Quaternion upperRotation = Quaternion.FromToRotation(originalUpper, elbow - shoulder);
                Quaternion forearm = FollowWristRoll(wristPoint - elbow, upperRotation, desiredHand);
                Quaternion hand = Quaternion.RotateTowards(forearm, desiredHand, wristLimit);
                if (wristLimit < 180f)
                {
                    // Re-solve after wrist correction to keep the grip at its intended position.
                    Solve(shoulder, desiredPalm - hand * palmOffset, out elbow, out wristPoint);
                    upperRotation = Quaternion.FromToRotation(originalUpper, elbow - shoulder);
                    forearm = FollowWristRoll(wristPoint - elbow, upperRotation, desiredHand);
                    hand = Quaternion.RotateTowards(forearm, desiredHand, wristLimit);
                }

                upper.SetLocalPositionAndRotation(shoulder, upperRotation);
                lower.SetLocalPositionAndRotation(elbow, forearm);
                wrist.SetLocalPositionAndRotation(wristPoint, hand);
                WristBend = Quaternion.Angle(forearm, hand);
                Visible = blend > .01f;
                hasPose = true;
                return wristPoint + hand * palmOffset;
            }

            private Vector3 Withdraw(float progress)
            {
                if (!withdrawing)
                {
                    retreatUpper = upper.localPosition;
                    retreatLower = lower.localPosition;
                    retreatWrist = wrist.localPosition;
                    withdrawing = true;
                }

                // Once the item is detached, move the same pose below the frame. Aiming IK at a
                // point next to the shoulder during retraction can fold the elbow into the sleeve.
                Vector3 exit = new Vector3(elbowSide * .045f, -.66f, -.055f) * progress;
                upper.localPosition = retreatUpper + exit;
                lower.localPosition = retreatLower + exit;
                wrist.localPosition = retreatWrist + exit;
                Visible = progress < 1f;
                return wrist.localPosition + wrist.localRotation * palmOffset;
            }

            private void Solve(Vector3 shoulder, Vector3 target, out Vector3 elbow, out Vector3 wristPoint)
            {
                Vector3 delta = target - shoulder;
                Vector3 axis = delta.sqrMagnitude > .0001f ? delta.normalized : Vector3.forward;
                float upperLength = originalUpper.magnitude;
                float lowerLength = originalLower.magnitude;
                float distance = Mathf.Clamp(delta.magnitude, .06f, upperLength + lowerLength - .006f);
                float along = (upperLength * upperLength - lowerLength * lowerLength + distance * distance) / (2f * distance);
                float offset = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
                Vector3 pole = Vector3.ProjectOnPlane(new Vector3(.43f * elbowSide, -1f, -.11f), axis).normalized;
                elbow = shoulder + axis * along + pole * offset;
                wristPoint = shoulder + axis * distance;
            }

            private Quaternion FollowWristRoll(Vector3 direction, Quaternion upperRotation, Quaternion hand)
            {
                Vector3 axis = direction.normalized;
                // Carry the sleeve's roll through the elbow before adding wrist twist.
                // Solving both segments independently can rotate blended sleeve vertices nearly 180 degrees apart.
                Quaternion bend = Quaternion.FromToRotation(upperRotation * originalLower, direction);
                Quaternion forearm = bend * upperRotation;
                Quaternion relative = hand * Quaternion.Inverse(forearm);
                float projected = Vector3.Dot(new Vector3(relative.x, relative.y, relative.z), axis);
                float twist = Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(projected, relative.w) * Mathf.Rad2Deg);
                return Quaternion.AngleAxis(Mathf.Clamp(twist * .68f, -48f, 48f), axis) * forearm;
            }

            private static Transform Bone(Transform parent, string name)
            {
                var bone = new GameObject(name).transform;
                bone.SetParent(parent, false);
                return bone;
            }

            private static Quaternion HandRotation(Vector3 normal, Vector3 fingers)
            {
                Vector3 flatNormal = Vector3.ProjectOnPlane(normal, fingers);
                return flatNormal.sqrMagnitude > .001f ? Quaternion.LookRotation(flatNormal, fingers) : Quaternion.identity;
            }
        }
    }
}
