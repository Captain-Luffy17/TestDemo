// 临时检查脚本：读取两个 FBX 的网格、骨骼与动画信息，输出到 F 盘临时目录。
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace YesterdaysMe.Game.EditorTools
{
    public static class InspectFbx
    {
        [MenuItem("YesterdaysMe/Inspect FBX Models")]
        public static void Inspect()
        {
            string[] paths =
            {
                "Assets/YM/Characters/ModelA.fbx",
                "Assets/YM/Characters/ModelB.fbx"
            };
            StringBuilder sb = new StringBuilder();
            foreach (string path in paths)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                sb.AppendLine("==== " + path);
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer != null)
                {
                    sb.AppendLine("importer: animations=" + importer.importAnimation +
                                  " scale=" + importer.globalScale +
                                  " rig=" + importer.animationType +
                                  " materials=" + importer.materialImportMode);
                }

                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    sb.AppendLine("prefab=null");
                    continue;
                }

                Transform[] transforms = prefab.GetComponentsInChildren<Transform>(true);
                SkinnedMeshRenderer[] skinned = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                MeshRenderer[] meshes = prefab.GetComponentsInChildren<MeshRenderer>(true);
                sb.AppendLine("transforms=" + transforms.Length + " skinned=" + skinned.Length + " meshes=" + meshes.Length);
                Bounds bounds = new Bounds(prefab.transform.position, Vector3.zero);
                bool hasBounds = false;
                foreach (Renderer renderer in skinned.Cast<Renderer>().Concat(meshes))
                {
                    if (!hasBounds)
                    {
                        bounds = renderer.bounds;
                        hasBounds = true;
                    }
                    else
                    {
                        bounds.Encapsulate(renderer.bounds);
                    }
                    if (renderer is SkinnedMeshRenderer smr && smr.sharedMesh != null)
                        sb.AppendLine("skinned mesh " + smr.name + " verts=" + smr.sharedMesh.vertexCount +
                                      " bones=" + smr.bones.Length + " bounds=" + smr.bounds.size);
                    else if (renderer is MeshRenderer mr)
                    {
                        MeshFilter filter = mr.GetComponent<MeshFilter>();
                        if (filter != null && filter.sharedMesh != null)
                            sb.AppendLine("mesh " + mr.name + " verts=" + filter.sharedMesh.vertexCount);
                    }
                }
                sb.AppendLine("bounds center=" + bounds.center + " size=" + bounds.size);

                sb.AppendLine("-- transforms (first 80)");
                for (int i = 0; i < Mathf.Min(80, transforms.Length); i++)
                    sb.AppendLine(transforms[i].name + "  parent=" + (transforms[i].parent != null ? transforms[i].parent.name : "-"));

                sb.AppendLine("-- animation clips");
                AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().ToArray();
                foreach (AnimationClip clip in clips)
                {
                    sb.AppendLine(clip.name + " length=" + clip.length + " frameRate=" + clip.frameRate +
                                  " legacy=" + clip.legacy + " empty=" + clip.empty);
                }

                sb.AppendLine("-- materials");
                foreach (UnityEngine.Object obj in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (obj is Material material)
                        sb.AppendLine("material " + material.name + " shader=" + material.shader.name);
                    if (obj is Texture2D texture)
                        sb.AppendLine("texture " + texture.name + " " + texture.width + "x" + texture.height);
                }
            }

            File.WriteAllText("F:/Codex/Temp/ym-unity/fbx-inspect.txt", sb.ToString(), new UTF8Encoding(false));
            Debug.Log(sb.ToString());
        }
    }
}
