using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace YesterdaysMe
{
    // A detached visual can finish its tail even when the socket disables the lamp.
    // The path is supplied by the puzzle. No geometry here can receive a gameplay ray.
    public sealed class BeamOptics : MonoBehaviour
    {
        const int DustPerSpan = 288, PointsPerBatch = 16;
        const float Tail = .6f;
        static readonly int PathId = Shader.PropertyToID("_Path"), StateId = Shader.PropertyToID("_Optics"),
            RingId = Shader.PropertyToID("_Ring"), NormalId = Shader.PropertyToID("_EndNormal");
        static Material material;
        LightBeamEmitter owner;
        readonly List<Batch> batches = new List<Batch>();
        MaterialPropertyBlock properties;
        Vector3 previousProbe = Vector3.positiveInfinity, groundNormal;
        Vector4 groundSpot;
        float nextGroundProbe;
        void Awake() { properties = new MaterialPropertyBlock(); }
        Collider target;
        Vector3 endNormal;
        bool burning;
        float offAt, ringAt, pulseUntil, seed, nextGasp, gaspAt = -100f, breathAt, breathPeriod;
        bool endingPresentation;
        float frozenClock;
        float endingProgress, endingBoost = 1f, endingMotion = 1f, presentationClock;
        System.Random random;

        public static BeamOptics Create(LightBeamEmitter emitter)
        {
            var root = new GameObject(emitter.name + " · 光路");
            SceneManager.MoveGameObjectToScene(root, emitter.gameObject.scene);
            var fx = root.AddComponent<BeamOptics>();
            fx.owner = emitter;
            fx.random = new System.Random(emitter.GetInstanceID());
            fx.seed = fx.Range(0, 100);
            fx.nextGasp = Time.time + fx.Range(2, 6);
            if (!material) material = new Material(Resources.Load<Shader>("YMBeamOptics"))
                {name = "暖光 · 缎带与浮尘", hideFlags = HideFlags.HideAndDontSave};
            return fx;
        }

        float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        public void Show(List<Vector3> path, Vector3 lens, Collider hit, Vector3 normal, bool erased)
        {
            if (endingPresentation) return; // Keep the captured visual path while receivers continue sampling normally.
            if (!burning || hit != target) ringAt = Time.time;
            if (erased) pulseUntil = Time.time + .15f;
            burning = true;
            gameObject.SetActive(true);
            target = hit;
            endNormal = normal;
            int batchCount = 0;
            float length = 0;
            for (int start = 0; start < path.Count - 1; start += PointsPerBatch - 1)
            {
                int count = Mathf.Min(PointsPerBatch, path.Count - start);
                if (batchCount == batches.Count) batches.Add(new Batch(transform, material));
                var batch = batches[batchCount++];
                batch.SetPath(path, lens, start, count, ref length);
            }
            for (int i = batchCount; i < batches.Count; i++) batches[i].renderer.enabled = false;
            // Only project light onto a nearby opaque surface. This probe cannot power any receiver.
            var flat = Vector3.ProjectOnPlane(path[1]-path[0], Vector3.up).normalized;
            var probe = path[0] + flat * .42f + Vector3.up * .04f;
            if ((probe-previousProbe).sqrMagnitude > .0001f || Time.time >= nextGroundProbe)
            {
                previousProbe = probe;
                nextGroundProbe = Time.time + .12f;
                groundNormal = Vector3.zero;
                groundSpot = Vector4.zero;
                if (Physics.Raycast(probe, Vector3.down, out var floor, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    groundNormal = floor.normal;
                    groundSpot = floor.point + floor.normal * .008f;
                    groundSpot.w = Mathf.Lerp(.25f,.58f,floor.distance/2.5f);
                }
            }
        }

        public bool TryGetScreenPathBounds(Camera camera, out Rect bounds)
        {
            bounds = default;
            if (!camera || !burning) return false;
            Vector2 lo = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 hi = new Vector2(float.MinValue, float.MinValue);
            bool found = false;
            foreach (var batch in batches)
            {
                if (!batch.renderer || !batch.renderer.enabled) continue;
                for (int i = 0; i < batch.pointCount; i++)
                {
                    Vector4 point = batch.points[i];
                    Vector3 screen = camera.WorldToScreenPoint(new Vector3(point.x, point.y, point.z));
                    if (screen.z <= 0f) continue;
                    lo = Vector2.Min(lo, screen);
                    hi = Vector2.Max(hi, screen);
                    found = true;
                }
            }
            if (!found) return false;
            // The actual ribbon is wider than its path centerline; this small margin covers its visible edge.
            lo -= Vector2.one * 5f;
            hi += Vector2.one * 5f;
            bounds = Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
            return true;
        }

        public bool TryGetPathBounds(out Bounds bounds)
        {
            bounds = default;
            if (!burning) return false;
            bool hasPoint = false;
            foreach (var batch in batches)
            {
                if (!batch.renderer || !batch.renderer.enabled) continue;
                for (int i = 0; i < batch.pointCount; i++)
                {
                    Vector4 p = batch.points[i];
                    Vector3 point = new Vector3(p.x, p.y, p.z);
                    if (!hasPoint) { bounds = new Bounds(point, Vector3.zero); hasPoint = true; }
                    else bounds.Encapsulate(point);
                }
            }
            return hasPoint;
        }

        public void SetEndingPresentation(float dissolveProgress, float brightnessBoost, float dustSpeed)
        {
            if (!endingPresentation) frozenClock = presentationClock = Time.time;
            endingPresentation = true;
            endingProgress = Mathf.Clamp01(dissolveProgress);
            endingBoost = Mathf.Max(1f, brightnessBoost);
            endingMotion = Mathf.Clamp01(dustSpeed);
        }

        public void Extinguish()
        {
            if (!burning || endingPresentation) return;
            burning = false;
            offAt = Time.time;
        }

        void LateUpdate()
        {
            if (!owner) Extinguish();
            float time = Time.time, fade = burning ? 1 : Mathf.Clamp01(1 - (time - offAt) / Tail);
            if (fade <= 0) { Destroy(gameObject); return; }
            if (time >= nextGasp) { gaspAt = time; nextGasp = time + Range(2, 6); }
            if (time >= breathAt + breathPeriod) { breathAt = time; breathPeriod = Range(.8f, 1.6f); }
            if (endingPresentation) presentationClock += Time.unscaledDeltaTime * endingMotion;
            float t = (endingPresentation ? presentationClock : time) + seed;
            float intensity = .92f + .05f * Mathf.Sin(t * 7.3f) + .03f * Mathf.Sin(t * 17.1f) + .04f * Mathf.PerlinNoise(t * 2.1f, seed);
            float gasp = time - gaspAt;
            float envelope = gasp < .08f ? gasp / .08f : Mathf.Clamp01(1 - (gasp - .08f) / .16f);
            intensity = Mathf.Lerp(intensity, .72f, envelope) * (time < pulseUntil ? 1.3f : 1f);
            float breath = .92f + .08f * Mathf.Cos((time - breathAt) / breathPeriod * 2 * Mathf.PI);
            properties.SetVector(StateId, new Vector4(endingPresentation ? presentationClock : time, fade, endingPresentation && endingBoost > 1 ? endingBoost : intensity * endingBoost, endingPresentation && endingBoost > 1 ? 1 : breath));
            properties.SetFloat("_EndingProgress", endingProgress);
            properties.SetFloat("_TravelClock", endingPresentation && endingBoost > 1 ? frozenClock : time);
            properties.SetFloat("_FloorSpot", endingPresentation && endingBoost > 1 ? 0 : 1);
            properties.SetFloat(RingId, Mathf.Clamp01((time - ringAt) / .4f));
            properties.SetVector(NormalId, endNormal);
            properties.SetVector("_GroundSpot", groundSpot);
            properties.SetVector("_GroundNormal", groundNormal);
            foreach (var batch in batches) if (batch.renderer.enabled)
            {
                properties.SetVectorArray(PathId, batch.points);
                batch.renderer.SetPropertyBlock(properties);
            }
        }

        void OnDestroy() { foreach (var batch in batches) Destroy(batch.mesh); }

        // Static quad topology. Moving sockets update only positions/distances in shader uniforms.
        sealed class Batch
        {
            public readonly Vector4[] points = new Vector4[PointsPerBatch];
            public readonly MeshRenderer renderer;
            public readonly Mesh mesh;
            int previousCount;
            public int pointCount { get; private set; }
            bool previousFirst, previousLast;
            public Batch(Transform parent, Material shared)
            {
                var go = new GameObject("缎带 · 尘 · 光斑");
                go.transform.SetParent(parent, false);
                mesh = new Mesh {name="光路显示网格"};
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = shared;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            public void SetPath(List<Vector3> path, Vector3 lens, int start, int count, ref float length)
            {
                bool first = start == 0, last = start + count == path.Count;
                pointCount = count;
                if (count != previousCount || first != previousFirst || last != previousLast)
                    Build(count, first, last);
                var bounds = new Bounds(first ? lens : path[start], Vector3.zero);
                for (int i = 0; i < count; i++)
                {
                    Vector3 p = first && i == 0 ? lens : path[start + i];
                    if (i > 0) length += Vector3.Distance(p, (Vector3)points[i-1]);
                    points[i] = new Vector4(p.x,p.y,p.z,length);
                    bounds.Encapsulate(p);
                }
                bounds.Expand(2 + (1 + .05f * length) * 1.4f);
                mesh.bounds = bounds;
                renderer.enabled = true;
            }
            void Build(int count, bool first, bool last)
            {
                previousCount = count; previousFirst = first; previousLast = last;
                var vertices = new List<Vector3>(); var data = new List<Vector4>();
                var triangles = new List<int>();
                void Vertex(float x,float y,int index,int kind,float seed)
                { vertices.Add(Vector3.zero); data.Add(new Vector4(x,y,index,kind + seed)); }
                void Quad(int index,int kind,float seed=0)
                {
                    int j=vertices.Count;
                    Vertex(-1,-1,index,kind,seed); Vertex(-1,1,index,kind,seed);
                    Vertex(1,-1,index,kind,seed); Vertex(1,1,index,kind,seed);
                    triangles.AddRange(new[]{j,j+1,j+2,j+2,j+1,j+3});
                }
                // Joined ribbon shares the same pair of vertices at each mirror.
                for (int i=0;i<count;i++)
                {
                    int v=vertices.Count;
                    float hasNext = i == count-1 ? 0 : 1;
                    Vertex(hasNext,-1,i,0,0); Vertex(hasNext,1,i,0,0);
                    if (i>0) triangles.AddRange(new[]{v-2,v-1,v,v,v-1,v+1});
                }
                var rng = new System.Random(3931);
                for(int i=0;i<count-1;i++) for(int j=0;j<DustPerSpan;j++)
                    Quad(i,1,(float)rng.NextDouble()*.995f);
                if(first) { Quad(0,2); Quad(0,6); }
                for(int i=1;i<count-(last?1:0);i++) Quad(i,3);
                if(last) { Quad(count-1,4); Quad(count-1,5); }
                mesh.Clear(); mesh.SetVertices(vertices); mesh.SetUVs(0,data); mesh.SetTriangles(triangles,0,false);
            }
        }
    }
}
