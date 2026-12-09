using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace YesterdaysMe.FinalExterior
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class FinalExteriorGeometry : MonoBehaviour
    {
        private const string AdjacentMountain = "Exterior detail - adjacent mountain";
        private static readonly int CliffDetail = Shader.PropertyToID("_CliffDetail");

        [SerializeField] private TextAsset geometry = null;
        [SerializeField] private Material surface = null;
        [SerializeField] private Material serviceAsphalt = null;
        [SerializeField] private Material serviceShoulder = null;
        [SerializeField] private Material outdoorConcrete = null;
        [SerializeField] private Material pipeSteel = null;
        [SerializeField] private Material reservoirTerrain = null;

        private GameObject renderRoot;
        private Mesh[] meshes;

        private void OnEnable()
        {
            if (!geometry || !surface)
                return;

            try
            {
                using (var data = new BinaryReader(new MemoryStream(geometry.bytes, false)))
                    Load(data);
            }
            catch (System.Exception exception) when (exception is IOException || exception is InvalidDataException)
            {
                ReleaseGeometry();
                Debug.LogError("Could not load the final exterior mesh: " + exception.Message, this);
            }
        }

        private void Load(BinaryReader data)
        {
            const uint reservoirSignature = 0x32444D59;
            if (data.ReadUInt32() != reservoirSignature)
                throw new InvalidDataException("Unrecognized mesh data version.");

            int groupCount = data.ReadInt32();
            if (groupCount < 1 || groupCount > 64)
                throw new InvalidDataException("Invalid mesh group count.");

            renderRoot = CreateRenderObject("Reservoir meshes", transform);
            meshes = new Mesh[groupCount];
            for (int i = 0; i < groupCount; i++)
            {
                int labelLength = data.ReadInt32();
                if (labelLength < 1 || labelLength > 160)
                    throw new InvalidDataException("Invalid mesh group name.");
                string label = System.Text.Encoding.UTF8.GetString(data.ReadBytes(labelLength));
                int count = data.ReadInt32();
                if (count < 3 || count > 1200000 || count % 3 != 0 ||
                    data.BaseStream.Length - data.BaseStream.Position < count * 28L)
                    throw new InvalidDataException("Incomplete triangle data for " + label + ".");

                var positions = new Vector3[count];
                var normals = new Vector3[count];
                var colors = new Color32[count];
                var triangles = new int[count];
                for (int vertex = 0; vertex < count; vertex++)
                {
                    positions[vertex] = new Vector3(data.ReadSingle(), data.ReadSingle(), data.ReadSingle());
                    normals[vertex] = new Vector3(data.ReadSingle(), data.ReadSingle(), data.ReadSingle());
                    colors[vertex] = new Color32(data.ReadByte(), data.ReadByte(), data.ReadByte(), data.ReadByte());
                    triangles[vertex] = vertex;
                }

                var mesh = new Mesh
                {
                    name = label,
                    hideFlags = HideFlags.DontSave,
                    indexFormat = count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16,
                    vertices = positions,
                    normals = normals,
                    colors32 = colors,
                    triangles = triangles
                };
                meshes[i] = mesh;
                mesh.UploadMeshData(true);

                var group = CreateRenderObject(label, renderRoot.transform);
                group.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = group.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = SurfaceFor(label);
                if (label == AdjacentMountain && reservoirTerrain)
                {
                    var cliff = new MaterialPropertyBlock();
                    cliff.SetFloat(CliffDetail, 1f);
                    renderer.SetPropertyBlock(cliff);
                }
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }

            if (data.BaseStream.Length != data.BaseStream.Position)
                throw new InvalidDataException("Unexpected data after the last mesh group.");
        }

        private Material SurfaceFor(string label)
        {
            var detail = label switch
            {
                "Exterior detail - asphalt" => serviceAsphalt,
                "Exterior detail - road shoulder" => serviceShoulder,
                "Exterior detail - concrete" => outdoorConcrete,
                "Exterior detail - pipe steel" => pipeSteel,
                "Exterior detail - reservoir terrain" or "Exterior detail - shale fragments" or AdjacentMountain => reservoirTerrain,
                _ => null
            };
            return detail ? detail : surface;
        }

        private GameObject CreateRenderObject(string label, Transform parent)
        {
            var item = new GameObject(label) { hideFlags = HideFlags.DontSave, layer = gameObject.layer };
            item.transform.SetParent(parent, false);
            return item;
        }

        private void OnDisable() => ReleaseGeometry();

        private void ReleaseGeometry()
        {
            Release(renderRoot);
            renderRoot = null;
            if (meshes == null)
                return;
            foreach (var mesh in meshes)
                Release(mesh);
            meshes = null;
        }

        private void Release(Object asset)
        {
            if (!asset)
                return;
            if (Application.IsPlaying(gameObject))
                Destroy(asset);
            else
                DestroyImmediate(asset);
        }
    }
}
