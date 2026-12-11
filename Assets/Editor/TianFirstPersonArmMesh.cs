using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class TianFirstPersonArmMesh
{
    private const string SourcePath = "Assets/YM/Resources/GhostLocomotion/ModelB_HumanoidMesh.asset";
    private const string PrefabPath = "Assets/YM/Resources/GhostLocomotion/ModelB_HumanoidStudy.prefab";
    private const string Output = "Assets/YM/Resources/GhostLocomotion/ModelB_FirstPersonArms.asset";

    [MenuItem("Tools/Yesterday Me/Rebuild ModelB First Person Arms")]
    public static void Build()
    {
        BuildFrom(AssetDatabase.LoadAssetAtPath<Mesh>(SourcePath), Output);
        const string folder = "Assets/YM/Resources/GhostLocomotion/";
        Mesh painted = AssetDatabase.LoadAssetAtPath<Mesh>(folder + "ModelB_PaintedBody.asset");
        if (painted != null)
            BuildFrom(painted, folder + "ModelB_PaintedArms.asset", lineSleeves: true);
    }

    internal static void BuildFrom(Mesh source, string outputPath, bool lineSleeves = false)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var skin = prefab.GetComponent<SkinnedMeshRenderer>();
        Mesh left = Extract(source, skin.bones, "Left", lineSleeves);
        Mesh right = Extract(source, skin.bones, "Right", lineSleeves);
        Mesh old = AssetDatabase.LoadAssetAtPath<Mesh>(outputPath);
        if (old != null)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(outputPath))
            {
                if (!(asset is Mesh mesh))
                    continue;
                if (mesh == old)
                {
                    left.name = old.name;
                    EditorUtility.CopySerialized(left, mesh);
                }
                if (asset.name == right.name)
                    EditorUtility.CopySerialized(right, mesh);
                EditorUtility.SetDirty(mesh);
            }
            Object.DestroyImmediate(left);
            Object.DestroyImmediate(right);
        }
        else
        {
            AssetDatabase.CreateAsset(left, outputPath);
            AssetDatabase.AddObjectToAsset(right, outputPath);
        }
        AssetDatabase.SaveAssets();
    }

    private static Mesh Extract(Mesh source, Transform[] bones, string side, bool lineSleeves)
    {
        var map = new Dictionary<int, int>();
        var restPoints = new Vector3[3];
        Matrix4x4[] originalBind = source.bindposes;
        foreach (string name in new[] { "UpperArm", "LowerArm", "Hand" })
        {
            int sourceIndex = System.Array.FindIndex(bones, bone => bone.name == side + name);
            if (sourceIndex < 0)
                throw new InvalidDataException("Missing ModelB bone: " + side + name);
            restPoints[map.Count] = originalBind[sourceIndex].inverse.GetColumn(3);
            map.Add(sourceIndex, map.Count);
        }
        var sourceVertices = source.vertices;
        var sourceNormals = source.normals;
        var sourceUv = source.uv;
        var sourceTangents = source.tangents;
        var sourceWeights = source.boneWeights;
        var weights = new BoneWeight[sourceWeights.Length];
        var included = new bool[sourceWeights.Length];
        float sideSign = side == "Left" ? -1f : 1f;
        int recovered = 0;

        for (int i = 0; i < weights.Length; i++)
        {
            BoneWeight original = sourceWeights[i];
            var arm = new Vector3();
            AddWeight(original.boneIndex0, original.weight0, map, ref arm);
            AddWeight(original.boneIndex1, original.weight1, map, ref arm);
            AddWeight(original.boneIndex2, original.weight2, map, ref arm);
            AddWeight(original.boneIndex3, original.weight3, map, ref arm);
            float total = arm.x + arm.y + arm.z;
            if (total < .64f)
            {
                Vector3 position = sourceVertices[i];
                if (total < .17f || !OnInnerSleeve(position, restPoints, sideSign))
                    continue;
                recovered++;
            }
            included[i] = true;
            weights[i] = new BoneWeight {
                boneIndex0 = 0, weight0 = arm.x / total,
                boneIndex1 = 1, weight1 = arm.y / total,
                boneIndex2 = 2, weight2 = arm.z / total
            };
        }

        int[] indices = source.triangles;
        var mappedVertices = new Dictionary<int, int>();
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uv = new List<Vector2>();
        var tangents = new List<Vector4>();
        var armWeights = new List<BoneWeight>();
        var triangles = new List<int>();
        for (int i = 0; i < indices.Length; i += 3)
        {
            if (!included[indices[i]] || !included[indices[i + 1]] || !included[indices[i + 2]])
                continue;
            for (int v = i; v < i + 3; v++)
            {
                int oldIndex = indices[v];
                if (!mappedVertices.TryGetValue(oldIndex, out int newIndex))
                {
                    newIndex = vertices.Count;
                    mappedVertices.Add(oldIndex, newIndex);
                    vertices.Add(sourceVertices[oldIndex]);
                    normals.Add(sourceNormals[oldIndex]);
                    uv.Add(sourceUv[oldIndex]);
                    if (sourceTangents.Length != 0)
                        tangents.Add(sourceTangents[oldIndex]);
                    armWeights.Add(weights[oldIndex]);
                }
                triangles.Add(newIndex);
            }
        }

        if (vertices.Count == 0)
            throw new InvalidDataException("The original ModelB arm weights could not be read.");
        var bind = new Matrix4x4[3];
        foreach (var pair in map)
            bind[pair.Value] = originalBind[pair.Key];

        if (lineSleeves)
        {
            Vector3 cloth = Vector3.Lerp(restPoints[1], restPoints[2], .43f) +
                new Vector3(sideSign * .021f, 0f, .047f);
            Vector2 clothUv = ClosestUv(cloth, sourceVertices, sourceUv, included);
            AppendSleeveLining(restPoints, clothUv, vertices, normals, uv, tangents, armWeights, triangles);
        }

        var mesh = new Mesh { name = "ModelB_" + side + "FirstPersonArm", indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uv);
        if (tangents.Count != 0)
            mesh.SetTangents(tangents);
        mesh.bindposes = bind;
        mesh.boneWeights = armWeights.ToArray();
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        Debug.Log($"TIAN_ARM_ASSET {side}: {vertices.Count} vertices, {triangles.Count / 3} triangles; retained inner sleeve={recovered}; wrist {bind[2].inverse.GetColumn(3)}");
        return mesh;
    }

    private static Vector2 ClosestUv(Vector3 point, Vector3[] positions, Vector2[] coordinates, bool[] selected)
    {
        int best = 0;
        float bestDistance = float.PositiveInfinity;
        for (int i = 0; i < positions.Length; i++)
        {
            if (!selected[i])
                continue;
            float distance = (point - positions[i]).sqrMagnitude;
            if (distance >= bestDistance)
                continue;
            bestDistance = distance;
            best = i;
        }
        return coordinates[best];
    }

    private static void AppendSleeveLining(Vector3[] rest, Vector2 clothUv, List<Vector3> vertices,
        List<Vector3> normals, List<Vector2> uv, List<Vector4> tangents, List<BoneWeight> weights,
        List<int> triangles)
    {
        // The captured arm is an open cut from the torso. A small cloth lining under the original
        // surface closes the inside of the elbow when the sleeve is seen edge-on.
        const int sides = 16;
        int start = vertices.Count;
        bool hasTangents = tangents.Count != 0;
        Vector3 upper = (rest[1] - rest[0]).normalized;
        Vector3 lower = (rest[2] - rest[1]).normalized;
        var rings = new (Vector3 center, Vector3 axis, float radius, float lowerWeight)[]
        {
            (Vector3.Lerp(rest[0], rest[1], .07f), upper, .044f, 0f),
            (Vector3.Lerp(rest[0], rest[1], .37f), upper, .055f, 0f),
            (Vector3.Lerp(rest[0], rest[1], .68f), upper, .052f, .08f),
            (Vector3.Lerp(rest[0], rest[1], .88f), upper, .051f, .23f),
            (rest[1], (upper + lower).normalized, .053f, .50f),
            (Vector3.Lerp(rest[1], rest[2], .21f), lower, .049f, .80f),
            (Vector3.Lerp(rest[1], rest[2], .45f), lower, .041f, 1f),
            (Vector3.Lerp(rest[1], rest[2], .70f), lower, .036f, 1f),
            (Vector3.Lerp(rest[1], rest[2], .94f), lower, .029f, 1f),
        };

        foreach (var ring in rings)
        {
            Vector3 forward = Vector3.ProjectOnPlane(Vector3.forward, ring.axis).normalized;
            Vector3 around = Vector3.Cross(ring.axis, forward).normalized;
            int first = ring.lowerWeight > .5f ? 1 : 0;
            float strongerWeight = Mathf.Max(ring.lowerWeight, 1f - ring.lowerWeight);
            for (int i = 0; i < sides; i++)
            {
                float angle = 2f * Mathf.PI * i / sides;
                Vector3 outward = forward * Mathf.Cos(angle) + around * Mathf.Sin(angle);
                vertices.Add(ring.center + outward * ring.radius);
                normals.Add(outward);
                uv.Add(clothUv + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * .0015f);
                if (hasTangents)
                    tangents.Add(new Vector4(ring.axis.x, ring.axis.y, ring.axis.z, 1f));
                weights.Add(new BoneWeight { boneIndex0 = first, boneIndex1 = 1 - first,
                    weight0 = strongerWeight, weight1 = 1f - strongerWeight });
            }
        }

        for (int row = 0; row < rings.Length - 1; row++)
        {
            for (int i = 0; i < sides; i++)
            {
                int a = start + row * sides + i;
                int b = start + row * sides + (i + 1) % sides;
                int c = a + sides;
                int d = b + sides;
                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(c);
                triangles.Add(b);
                triangles.Add(d);
                triangles.Add(c);
            }
        }
    }

    // The inner cloth near the elbow can still have a torso contribution in the full-body rig.
    // Keep that cloth with the arm, while leaving the shoulder cut outside the viewmodel frame.
    private static bool OnInnerSleeve(Vector3 point, Vector3[] rest, float sideSign)
    {
        if (point.x * sideSign < .188f || point.y > rest[0].y - .015f)
            return false;
        Vector3 from = Vector3.Lerp(rest[0], rest[1], .26f);
        Vector3 to = Vector3.Lerp(rest[1], rest[2], .91f);
        return SegmentDistance(point, from, rest[1]) < .114f ||
            SegmentDistance(point, rest[1], to) < .100f;
    }

    private static float SegmentDistance(Vector3 point, Vector3 from, Vector3 to)
    {
        Vector3 axis = to - from;
        float progress = Mathf.Clamp01(Vector3.Dot(point - from, axis) / axis.sqrMagnitude);
        return Vector3.Distance(point, from + axis * progress);
    }

    private static void AddWeight(int index, float weight, Dictionary<int, int> map, ref Vector3 total)
    {
        if (map.TryGetValue(index, out int armIndex))
            total[armIndex] += weight;
    }
}
