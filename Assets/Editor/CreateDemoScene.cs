using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace YesterdaysMe
{
    public static class CreateDemoScene
    {
        private const int PlayerLayer = 8;
        private const int GhostLayer = 9;
        private const int MechanismLayer = 10;

        [MenuItem("YesterdaysMe/Build Demo Scene")]
        public static void BuildDemoScene()
        {
            EnsureLayer("Player", PlayerLayer);
            EnsureLayer("Ghost", GhostLayer);
            EnsureLayer("Mechanism", MechanismLayer);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Physics.IgnoreLayerCollision(GhostLayer, 0, true);
            Physics.IgnoreLayerCollision(GhostLayer, PlayerLayer, true);
            Physics.IgnoreLayerCollision(GhostLayer, GhostLayer, true);
            Physics.IgnoreLayerCollision(GhostLayer, MechanismLayer, false);

            Material groundMaterial = MakeMaterial("Ground", new Color(0.35f, 0.39f, 0.43f));
            Material playerMaterial = MakeMaterial("Player", new Color(0.92f, 0.55f, 0.18f));
            Material ghostMaterial = MakeTransparentMaterial("Ghost", new Color(0.1f, 0.9f, 0.9f, 0.45f));
            Material shadowMaterial = MakeTransparentMaterial("PlayerShadow", new Color(0.03f, 0.03f, 0.04f, 0.65f));
            Material ghostShadowMaterial = MakeTransparentMaterial("GhostShadow", new Color(0.05f, 0.9f, 0.9f, 0.55f));
            Material plateMaterial = MakeMaterial("PressurePlate", new Color(0.95f, 0.55f, 0.1f));
            Material doorMaterial = MakeMaterial("Door", new Color(0.55f, 0.16f, 0.12f));
            Material exitMaterial = MakeMaterial("Exit", new Color(0.2f, 0.8f, 0.3f));

            CreateCube("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(24f, 1f, 16f), groundMaterial, 0);
            GameObject plateObject = CreateCube("Pressure Plate", new Vector3(1f, 0.13f, 0f), new Vector3(1.8f, 0.25f, 2f), plateMaterial, MechanismLayer);
            plateObject.GetComponent<BoxCollider>().isTrigger = true;

            GameObject doorObject = CreateCube("Sliding Door", new Vector3(9f, 1.5f, 0f), new Vector3(0.8f, 3f, 4f), doorMaterial, 0);
            Rigidbody doorBody = doorObject.AddComponent<Rigidbody>();
            doorBody.isKinematic = true;
            SlidingDoor door = doorObject.AddComponent<SlidingDoor>();
            PressurePlate plate = plateObject.AddComponent<PressurePlate>();
            AssignObject(plate, "door", door);
            CreateCube("Exit", new Vector3(11f, 1f, 0f), new Vector3(0.5f, 2f, 4f), exitMaterial, 0);

            GameObject playerObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            playerObject.name = "Player";
            playerObject.layer = PlayerLayer;
            playerObject.transform.position = new Vector3(-7f, 1.2f, 0f);
            playerObject.GetComponent<Renderer>().sharedMaterial = playerMaterial;
            Rigidbody playerBody = playerObject.AddComponent<Rigidbody>();
            playerBody.constraints = RigidbodyConstraints.FreezeRotation;
            PlayerController player = playerObject.AddComponent<PlayerController>();
            AssignLayerMask(player, "groundMask", 1 << 0);
            CreateShadow(playerObject.transform, shadowMaterial, "Player Blob Shadow");

            GameObject ghostObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            ghostObject.name = "Ghost Slot 0";
            ghostObject.layer = GhostLayer;
            ghostObject.transform.position = playerObject.transform.position;
            ghostObject.GetComponent<Renderer>().sharedMaterial = ghostMaterial;
            ghostObject.GetComponent<CapsuleCollider>().isTrigger = true;
            Rigidbody ghostBody = ghostObject.AddComponent<Rigidbody>();
            ghostBody.isKinematic = true;
            ghostBody.useGravity = false;
            GhostPlayback ghost = ghostObject.AddComponent<GhostPlayback>();
            AssignInt(ghost, "ghostLayer", GhostLayer);
            CreateShadow(ghostObject.transform, ghostShadowMaterial, "Ghost Blob Shadow");

            GameObject managerObject = new GameObject("Playback Manager");
            PlaybackManager manager = managerObject.AddComponent<PlaybackManager>();
            AssignObject(manager, "player", player);
            AssignObjectArray(manager, "ghostSlots", ghost);
            AssignInt(manager, "playerLayer", PlayerLayer);
            AssignInt(manager, "ghostLayer", GhostLayer);
            AssignInt(manager, "mechanismLayer", MechanismLayer);
            CreateUi(manager);
            CreateCamera();
            CreateLighting();

            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), "Assets/Scenes/YesterdaysMeDemo.unity");
            Selection.activeGameObject = managerObject;
            Debug.Log("YesterdaysMe demo scene generated at Assets/Scenes/YesterdaysMeDemo.unity.");
        }

        private static GameObject CreateCube(string name, Vector3 position, Vector3 scale, Material material, int layer)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.position = position;
            obj.transform.localScale = scale;
            obj.layer = layer;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            return obj;
        }

        private static void CreateShadow(Transform target, Material material, string name)
        {
            GameObject shadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shadow.name = name;
            shadow.transform.localScale = new Vector3(0.7f, 0.02f, 0.45f);
            shadow.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(shadow.GetComponent<Collider>());
            BlobShadow blob = shadow.AddComponent<BlobShadow>();
            shadow.transform.SetParent(target, true);
            AssignObject(blob, "target", target);
            AssignLayerMask(blob, "groundMask", 1 << 0);
        }

        private static void CreateUi(PlaybackManager manager)
        {
            GameObject canvasObject = new GameObject("Demo UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            GameObject textObject = new GameObject("Status", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(canvasObject.transform, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(24f, -24f);
            rect.sizeDelta = new Vector2(500f, 160f);
            Text text = textObject.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = 24;
            text.color = Color.white;
            AssignObject(manager, "statusText", text);
        }

        private static void CreateCamera()
        {
            GameObject cameraObject = new GameObject("Main Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 8f;
            cameraObject.transform.position = new Vector3(0f, 12f, -10f);
            cameraObject.transform.rotation = Quaternion.Euler(45f, 0f, 0f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.1f, 0.13f);
            camera.tag = "MainCamera";
        }

        private static void CreateLighting()
        {
            GameObject lightObject = new GameObject("Directional Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            lightObject.transform.rotation = Quaternion.Euler(35f, -25f, 0f);
            RenderSettings.ambientLight = new Color(0.25f, 0.28f, 0.34f);
        }

        private static Material MakeMaterial(string name, Color color)
        {
            Material material = new Material(Shader.Find("Standard"));
            material.name = name;
            material.color = color;
            return material;
        }

        private static Material MakeTransparentMaterial(string name, Color color)
        {
            Material material = MakeMaterial(name, color);
            material.SetFloat("_Mode", 3f);
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_ALPHABLEND_ON");
            material.renderQueue = 3000;
            return material;
        }

        private static void AssignObject(Object target, string property, Object value)
        {
            SerializedObject data = new SerializedObject(target);
            data.FindProperty(property).objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignObjectArray(Object target, string property, Object value)
        {
            SerializedObject data = new SerializedObject(target);
            SerializedProperty array = data.FindProperty(property);
            array.arraySize = 1;
            array.GetArrayElementAtIndex(0).objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignInt(Object target, string property, int value)
        {
            SerializedObject data = new SerializedObject(target);
            data.FindProperty(property).intValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignLayerMask(Object target, string property, int value)
        {
            SerializedObject data = new SerializedObject(target);
            data.FindProperty(property).intValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureLayer(string layerName, int index)
        {
            SerializedObject tagManager = new SerializedObject(
                AssetDatabase.LoadMainAssetAtPath("ProjectSettings/TagManager.asset"));
            SerializedProperty layers = tagManager.FindProperty("layers");
            layers.GetArrayElementAtIndex(index).stringValue = layerName;
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
