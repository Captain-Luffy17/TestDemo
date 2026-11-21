// 角色表现层。
// 两个 FBX 都是无骨骼的静态高模（约 1.17 米、28 万顶点），所以这里不做骨骼动画：
// - 2.5D/世界里的“人物/影子”用直立广告牌 + 呼吸/步幅/倾斜等程序化动作；
// - 第一人称用独立的右手与前挂灯 viewmodel，提供走动摆动、抬灯和按键反馈。
using UnityEngine;

namespace YesterdaysMe.Game
{
    /// <summary>让静态人物模型始终以 Y 轴朝向当前相机，并叠加呼吸/步幅摆动。</summary>
    public class AvatarActor : MonoBehaviour
    {
        public Camera TargetCamera;
        public Transform ModelRoot;
        public float YawOffset;
        public float BobAmplitude = 0.026f;
        public float BobSpeed = 7f;

        private float _phase;
        private float _speed;

        public void SetSpeed(float speed)
        {
            _speed = speed;
        }

        private void LateUpdate()
        {
            Camera camera = TargetCamera != null ? TargetCamera : (GameApp.Instance != null ? GameApp.Instance.ActiveCamera : null);
            if (camera == null)
                return;

            Vector3 toCamera = camera.transform.position - transform.position;
            toCamera.y = 0f;
            if (toCamera.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(toCamera.normalized, Vector3.up) * Quaternion.Euler(0f, YawOffset, 0f);

            float moving = Mathf.Clamp01(_speed / 3f);
            _phase += Time.deltaTime * Mathf.Lerp(1.5f, BobSpeed, moving);
            float bob = Mathf.Sin(_phase) * BobAmplitude * (0.22f + 0.78f * moving);
            float lean = Mathf.Sin(_phase * 0.5f) * 1.5f * moving;
            if (ModelRoot != null)
            {
                ModelRoot.localPosition = new Vector3(0f, bob, 0f);
                ModelRoot.localRotation = Quaternion.Euler(lean, 0f, Mathf.Cos(_phase) * 1.2f * moving);
            }
        }
    }

    /// <summary>第一人称手与挂灯：走动摆动、抬灯、按键时亮一下。全部程序化，不依赖骨骼。</summary>
    public class Viewmodel : MonoBehaviour
    {
        public float MoveBob = 0.010f;
        public float ActionLength = 0.55f;

        private Transform _anchor;
        private Light _lamp;
        private Material _glassMaterial;
        private Color _glassBase;
        private float _phase;
        private float _speed;
        private float _action;
        private Vector3 _basePosition;
        private Quaternion _baseRotation;

        public static Viewmodel Create(Palette palette, Camera camera)
        {
            GameObject root = new GameObject("First Person Viewmodel");
            root.transform.SetParent(camera.transform, false);
            Viewmodel viewmodel = root.AddComponent<Viewmodel>();
            viewmodel.Build(palette);
            return viewmodel;
        }

        private void Build(Palette palette)
        {
            _basePosition = new Vector3(0.30f, -0.26f, 0.58f);
            _baseRotation = Quaternion.Euler(4f, -6f, 0f);

            GameObject anchor = new GameObject("Anchor");
            anchor.transform.SetParent(transform, false);
            anchor.transform.localPosition = _basePosition;
            anchor.transform.localRotation = _baseRotation;
            anchor.transform.localScale = Vector3.one * 0.55f;
            _anchor = anchor.transform;

            Material dark = MaterialOf(new Color(0.16f, 0.17f, 0.18f), 0.55f, 0.45f);
            Material skin = MaterialOf(new Color(0.72f, 0.58f, 0.46f), 0.05f, 0.55f);
            Material brass = MaterialOf(new Color(0.45f, 0.34f, 0.18f), 0.75f, 0.55f);
            _glassBase = new Color(1f, 0.68f, 0.32f);
            _glassMaterial = Emissive(_glassBase, _glassBase * 0.9f);

            // 前臂与手
            Part("Forearm", anchor.transform, new Vector3(-0.10f, -0.20f, 0.02f), new Vector3(0.09f, 0.26f, 0.09f),
                Quaternion.Euler(18f, 8f, -28f), skin, PrimitiveType.Capsule);
            Part("Hand", anchor.transform, new Vector3(-0.015f, -0.035f, -0.01f), new Vector3(0.075f, 0.10f, 0.075f),
                Quaternion.Euler(8f, 0f, -12f), dark, PrimitiveType.Capsule);
            Part("Wrist Device", anchor.transform, new Vector3(-0.09f, -0.11f, 0.09f), new Vector3(0.11f, 0.07f, 0.10f),
                Quaternion.Euler(0f, 12f, 0f), dark, PrimitiveType.Cube);
            Part("Wrist LED", anchor.transform, new Vector3(-0.09f, -0.095f, 0.145f), new Vector3(0.035f, 0.018f, 0.012f),
                Quaternion.identity, Emissive(new Color(1f, 0.35f, 0.25f), new Color(1f, 0.2f, 0.12f)), PrimitiveType.Cube);

            // 挂灯
            GameObject lantern = new GameObject("Lantern");
            lantern.transform.SetParent(anchor.transform, false);
            lantern.transform.localPosition = new Vector3(0.02f, 0.02f, -0.12f);
            Part("Lantern Cap", lantern.transform, new Vector3(0f, 0.15f, 0f), new Vector3(0.18f, 0.05f, 0.18f),
                Quaternion.identity, brass, PrimitiveType.Cube);
            Part("Lantern Base", lantern.transform, new Vector3(0f, -0.15f, 0f), new Vector3(0.18f, 0.05f, 0.18f),
                Quaternion.identity, brass, PrimitiveType.Cube);
            for (int i = 0; i < 4; i++)
            {
                float dx = (i % 2 == 0 ? -1f : 1f) * 0.075f;
                float dz = (i < 2 ? -1f : 1f) * 0.075f;
                Part("Lantern Post " + i, lantern.transform, new Vector3(dx, 0f, dz), new Vector3(0.025f, 0.30f, 0.025f),
                    Quaternion.identity, brass, PrimitiveType.Cube);
            }
            Part("Lantern Glass", lantern.transform, Vector3.zero, new Vector3(0.12f, 0.24f, 0.12f),
                Quaternion.identity, _glassMaterial, PrimitiveType.Cube);
            Part("Lantern Handle", lantern.transform, new Vector3(0f, 0.24f, 0f), new Vector3(0.14f, 0.035f, 0.035f),
                Quaternion.identity, brass, PrimitiveType.Cube);

            GameObject lightObject = new GameObject("Lantern Light");
            lightObject.transform.SetParent(lantern.transform, false);
            lightObject.transform.localPosition = Vector3.zero;
            _lamp = lightObject.AddComponent<Light>();
            _lamp.type = LightType.Point;
            _lamp.color = new Color(1f, 0.74f, 0.42f);
            _lamp.intensity = 0.38f;
            _lamp.range = 5.5f;
            _lamp.shadows = LightShadows.None;

            gameObject.SetActive(false);
        }

        private static GameObject Part(string name, Transform parent, Vector3 localPosition, Vector3 scale,
            Quaternion rotation, Material material, PrimitiveType type = PrimitiveType.Cube)
        {
            GameObject obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPosition;
            obj.transform.localRotation = rotation;
            obj.transform.localScale = scale;
            Collider collider = obj.GetComponent<Collider>();
            if (collider != null)
                Object.Destroy(collider);
            MeshRenderer renderer = obj.GetComponent<MeshRenderer>();
            if (material != null)
                renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return obj;
        }

        private static Material MaterialOf(Color color, float metallic, float smoothness)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null)
                return null;
            Material material = new Material(shader);
            material.color = color;
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Glossiness", smoothness);
            return material;
        }

        private static Material Emissive(Color color, Color emission)
        {
            Material material = MaterialOf(color, 0.2f, 0.4f);
            if (material == null)
                return null;
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission);
            return material;
        }

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
        }

        public void SetMoving(float speed)
        {
            _speed = speed;
        }

        public void TriggerAction()
        {
            _action = ActionLength;
        }

        private void Update()
        {
            if (_anchor == null)
                return;

            float moving = Mathf.Clamp01(_speed / 3f);
            _phase += Time.deltaTime * Mathf.Lerp(1.4f, 8.5f, moving);
            float bob = Mathf.Sin(_phase) * MoveBob * (0.3f + 0.7f * moving);
            float sway = Mathf.Sin(_phase * 0.5f) * 0.008f * moving;

            float lift = 0f;
            if (_action > 0f)
            {
                _action -= Time.deltaTime;
                float t = Mathf.Clamp01(1f - _action / ActionLength);
                lift = Mathf.Sin(t * Mathf.PI);
            }

            Vector3 targetPosition = _basePosition + new Vector3(sway - lift * 0.10f, bob + lift * 0.10f, -lift * 0.10f);
            Quaternion targetRotation = _baseRotation * Quaternion.Euler(-lift * 18f, lift * 10f, lift * 12f);
            _anchor.localPosition = Vector3.Lerp(_anchor.localPosition, targetPosition, 1f - Mathf.Exp(-14f * Time.deltaTime));
            _anchor.localRotation = Quaternion.Slerp(_anchor.localRotation, targetRotation, 1f - Mathf.Exp(-14f * Time.deltaTime));

            if (_lamp != null)
                _lamp.intensity = Mathf.Lerp(_lamp.intensity, 0.38f + lift * 0.75f, 1f - Mathf.Exp(-10f * Time.deltaTime));
            if (_glassMaterial != null)
                _glassMaterial.SetColor("_EmissionColor", _glassBase * (0.9f + lift * 1.2f));
        }
    }
}
