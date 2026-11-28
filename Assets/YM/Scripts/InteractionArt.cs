using System;
using UnityEngine;

namespace YesterdaysMe.Game
{
    internal static class InteractionArt
    {
        private const string Folder = "InteractionArt/";

        public static Transform Place(string id, Transform parent, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            GameObject source = Resources.Load<GameObject>(Folder + id);
            if (source == null)
                throw new InvalidOperationException("Missing interaction model " + id);

            Transform root = new GameObject(id).transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(position, rotation);
            root.localScale = scale;
            Transform model = UnityEngine.Object.Instantiate(source, root, false).transform;
            model.name = source.name;
            return root;
        }

        public static Transform Node(Transform root, string name)
        {
            foreach (Transform node in root.GetComponentsInChildren<Transform>(true))
            {
                if (node.name == name)
                    return node;
            }
            throw new InvalidOperationException($"{root.name} is missing {name}");
        }

        public static Transform Anchor(string name, Transform parent, Vector3 position, Quaternion rotation)
        {
            Transform anchor = new GameObject(name).transform;
            anchor.SetParent(parent, false);
            anchor.SetPositionAndRotation(position, rotation);
            return anchor;
        }

        public static Pose Fit(Transform model, Transform socket, Vector3 position, Quaternion rotation)
        {
            Vector3 offset = Quaternion.Inverse(model.rotation) * (socket.position - model.position);
            return new Pose(position - rotation * offset, rotation);
        }

        public static void SetPose(Transform model, Pose pose)
        {
            model.SetPositionAndRotation(pose.position, pose.rotation);
        }
    }
}
