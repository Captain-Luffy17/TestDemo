using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace YesterdaysMe
{
    public static class Level1Builder
    {
        private const int PlayerLayer = 8;
        private const int GhostLayer = 9;
        private const int MechanismLayer = 10;

        [MenuItem("YesterdaysMe/Build Level 1 - Courtyard Memory")]
        public static void Build()
        {
            EnsureLayer("Player", PlayerLayer);
            EnsureLayer("Ghost", GhostLayer);
            EnsureLayer("Mechanism", MechanismLayer);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Material stone = MakeMaterial("Courtyard Stone", new Color(0.25f, 0.31f, 0.34f));
            Material edge = MakeMaterial("Walkway Edge", new Color(0.16f, 0.48f, 0.5f));
            Material playerMat = MakeMaterial("Player", new Color(0.95f, 0.67f, 0.24f));
            Material ghostMat = MakeTransparentMaterial("Yesterday Ghost", new Color(0.13f, 0.9f, 0.9f, 0.48f));
            Material shadowMat = MakeTransparentMaterial("Player Shadow", new Color(0.02f, 0.03f, 0.04f, 0.65f));
            Material ghostShadowMat = MakeTransparentMaterial("Ghost Shadow", new Color(0.05f, 0.9f, 0.9f, 0.5f));
            Material plateMat = MakeMaterial("A Pressure Plate", new Color(0.15f, 0.85f, 0.82f));
            Material bridgeMat = MakeMaterial("Retractable Bridge", new Color(0.82f, 0.58f, 0.2f));

            GameObject level = new GameObject("LEVEL 1 - C Courtyard Memory");
            Cube("Lower Gallery", new Vector3(0f, -0.5f, 0f), new Vector3(14f, 1f, 3.5f), stone, 0, level.transform);
            Cube("Rear Spur", new Vector3(2.4f, -0.5f, -3f), new Vector3(3.2f, 1f, 2.2f), stone, 0, level.transform);
            Cube("Spur Connector", new Vector3(2.4f, -0.5f, -1.9f), new Vector3(1.5f, 1f, 1.4f), stone, 0, level.transform);
            Cube("P Lower Landing", new Vector3(-6.2f, -0.25f, 0f), new Vector3(2.2f, 0.5f, 3.5f), edge, 0, level.transform);
            Ramp("Folded Ramp 1", new Vector3(-6.2f, 0.25f, 0.3f), new Vector3(-3.8f, 3.1f, 4.2f), 2.4f, stone, level.transform);
            Cube("Folded Landing", new Vector3(-3.8f, 2.85f, 4.2f), new Vector3(3f, 0.5f, 2.4f), edge, 0, level.transform);
            Ramp("Folded Ramp 2", new Vector3(-4.7f, 3.1f, 4.2f), new Vector3(-6.2f, 6.1f, 0.4f), 2.4f, stone, level.transform);
            Cube("Upper Gallery", new Vector3(-1.5f, 5.5f, 0f), new Vector3(9f, 1f, 3.5f), stone, 0, level.transform);
            Cube("Upper Exit Platform", new Vector3(7f, 5.5f, 0f), new Vector3(2.2f, 1f, 3.5f), stone, 0, level.transform);
            AddAirWalls(level.transform);

            GameObject plateObject = Cube("A - Memory Pressure Plate", new Vector3(2.4f, 0.12f, -3f), new Vector3(1.6f, 0.24f, 1.5f), plateMat, MechanismLayer, level.transform);
            plateObject.GetComponent<BoxCollider>().isTrigger = true;

            GameObject bridgeObject = Cube("A - Retractable Gap Bridge", new Vector3(1.5f, 5.65f, 0f), new Vector3(3f, 0.3f, 2.6f), bridgeMat, 0, level.transform);
            Rigidbody bridgeBody = bridgeObject.AddComponent<Rigidbody>();
            bridgeBody.isKinematic = true;
            bridgeBody.useGravity = false;
            SlidingDoor bridge = bridgeObject.AddComponent<SlidingDoor>();
            SetVector3(bridge, "openOffset", new Vector3(3f, 0f, 0f));
            SetFloat(bridge, "slideSpeed", 4f);
            PressurePlate plate = plateObject.AddComponent<PressurePlate>();
            SetObject(plate, "door", bridge);

            Text statusText;
            Text completionText;
            CreateUi(out statusText, out completionText);

            GameObject exit = Cube("E - Exit", new Vector3(7f, 6.65f, 0f), new Vector3(1.2f, 2.2f, 2.4f), bridgeMat, MechanismLayer, level.transform);
            exit.GetComponent<MeshRenderer>().enabled = false;
            exit.GetComponent<BoxCollider>().isTrigger = true;
            ExitGoal goal = exit.AddComponent<ExitGoal>();
            SetObject(goal, "messageText", completionText);

            GameObject playerObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            playerObject.name = "S - Player Start";
            playerObject.layer = PlayerLayer;
            playerObject.transform.position = new Vector3(5.2f, 1.1f, 0f);
            playerObject.GetComponent<Renderer>().sharedMaterial = playerMat;
            Rigidbody playerBody = playerObject.AddComponent<Rigidbody>();
            playerBody.constraints = RigidbodyConstraints.FreezeRotation;
            PlayerController player = playerObject.AddComponent<PlayerController>();
            SetInt(player, "groundMask", 1 << 0);
            CreateShadow(playerObject.transform, shadowMat, "Player Blob Shadow");

            GameObject ghostObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            ghostObject.name = "Yesterday - Ghost Slot 0";
            ghostObject.layer = GhostLayer;
            ghostObject.transform.position = playerObject.transform.position;
            ghostObject.GetComponent<Renderer>().sharedMaterial = ghostMat;
            ghostObject.GetComponent<CapsuleCollider>().isTrigger = true;
            Rigidbody ghostBody = ghostObject.AddComponent<Rigidbody>();
            ghostBody.isKinematic = true;
            ghostBody.useGravity = false;
            GhostPlayback ghost = ghostObject.AddComponent<GhostPlayback>();
            SetInt(ghost, "ghostLayer", GhostLayer);
            CreateShadow(ghostObject.transform, ghostShadowMat, "Ghost Blob Shadow");

            GameObject managerObject = new GameObject("Playback Manager");
            PlaybackManager manager = managerObject.AddComponent<PlaybackManager>();
            SetObject(manager, "player", player);
            SetObjectArray(manager, "ghostSlots", ghost);
            SetObject(manager, "statusText", statusText);
            SetInt(manager, "ghostSlotCount", 1);
            SetInt(manager, "playerLayer", PlayerLayer);
            SetInt(manager, "ghostLayer", GhostLayer);
            SetInt(manager, "mechanismLayer", MechanismLayer);

            WorldLabel("P  Lower connection", new Vector3(-6.2f, 0.2f, -1.9f), new Color(0.2f, 0.9f, 0.9f));
            WorldLabel("A  Leave yesterday here", new Vector3(2.4f, 0.35f, -3f), new Color(0.2f, 1f, 0.9f));
            WorldLabel("S  Start", new Vector3(5.2f, 0.2f, -1.8f), Color.white);
            WorldLabel("E  Exit", new Vector3(7f, 6.3f, -1.8f), new Color(1f, 0.78f, 0.22f));
            CreateCamera();
            CreateLighting();

            Physics.IgnoreLayerCollision(GhostLayer, 0, true);
            Physics.IgnoreLayerCollision(GhostLayer, PlayerLayer, true);
            Physics.IgnoreLayerCollision(GhostLayer, GhostLayer, true);
            Physics.IgnoreLayerCollision(GhostLayer, MechanismLayer, false);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), "Assets/TestScence.unity");
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = managerObject;
        }

        private static GameObject Cube(string name, Vector3 position, Vector3 scale, Material material, int layer, Transform parent)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent);
            obj.transform.position = position;
            obj.transform.localScale = scale;
            obj.layer = layer;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            return obj;
        }

        private static void Ramp(string name, Vector3 start, Vector3 end, float width, Material material, Transform parent)
        {
            Vector3 delta = end - start;
            GameObject ramp = Cube(name, (start + end) * 0.5f, new Vector3(width, 0.45f, delta.magnitude), material, 0, parent);
            ramp.transform.rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
        }

        private static void AddAirWalls(Transform parent)
        {
            Material invisible = MakeTransparentMaterial("Air Wall", new Color(0f, 0f, 0f, 0f));
            AirWall("Air Wall - West", new Vector3(-8.5f, 3f, 0f), new Vector3(0.35f, 10f, 14f), invisible, parent);
            AirWall("Air Wall - East", new Vector3(9.5f, 3f, 0f), new Vector3(0.35f, 10f, 14f), invisible, parent);
            AirWall("Air Wall - Front", new Vector3(0.5f, 3f, -5.5f), new Vector3(18f, 10f, 0.35f), invisible, parent);
            AirWall("Air Wall - Back", new Vector3(0.5f, 3f, 5.5f), new Vector3(18f, 10f, 0.35f), invisible, parent);
            AirWall("Safety Floor", new Vector3(0.5f, -3f, 0f), new Vector3(18f, 0.35f, 14f), invisible, parent);
        }

        private static void AirWall(string name, Vector3 position, Vector3 scale, Material material, Transform parent)
        {
            GameObject wall = Cube(name, position, scale, material, 0, parent);
            wall.GetComponent<MeshRenderer>().enabled = false;
        }

        private static void CreateShadow(Transform target, Material material, string name)
        {
            GameObject shadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shadow.name = name;
            shadow.transform.localScale = new Vector3(0.7f, 0.02f, 0.45f);
            shadow.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(shadow.GetComponent<Collider>());
            BlobShadow blob = shadow.AddComponent<BlobShadow>();
            SetObject(blob, "target", target);
            SetInt(blob, "groundMask", 1 << 0);
        }

        private static void CreateUi(out Text status, out Text completion)
        {
            GameObject canvasObject = new GameObject("Level UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            status = UiText(canvasObject.transform, "Status", new Vector2(24f, -24f), new Vector2(650f, 180f), 24, TextAnchor.UpperLeft);
            status.text = "C Courtyard Memory\nR record / stop   F playback\nWASD move   Space jump";
            Text objective = UiText(canvasObject.transform, "Objective", new Vector2(-24f, -24f), new Vector2(600f, 160f), 22, TextAnchor.UpperRight);
            objective.rectTransform.anchorMin = objective.rectTransform.anchorMax = objective.rectTransform.pivot = new Vector2(1f, 1f);
            objective.text = "Leave yesterday on A\nClimb the folded ramps\nCross only when the bridge extends";
            completion = UiText(canvasObject.transform, "Completion", Vector2.zero, new Vector2(900f, 220f), 40, TextAnchor.MiddleCenter);
            completion.rectTransform.anchorMin = completion.rectTransform.anchorMax = completion.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            completion.color = new Color(1f, 0.85f, 0.35f);
            completion.gameObject.SetActive(false);
        }

        private static Text UiText(Transform parent, string name, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Text text = obj.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            return text;
        }

        private static void WorldLabel(string value, Vector3 position, Color color)
        {
            GameObject obj = new GameObject(value);
            obj.transform.position = position;
            obj.transform.rotation = Quaternion.Euler(70f, 0f, 0f);
            TextMesh label = obj.AddComponent<TextMesh>();
            label.text = value;
            label.fontSize = 42;
            label.characterSize = 0.08f;
            label.anchor = TextAnchor.MiddleCenter;
            label.color = color;
        }

        private static void CreateCamera()
        {
            GameObject obj = new GameObject("Main Camera");
            Camera camera = obj.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 10.5f;
            obj.transform.position = new Vector3(13f, 13f, -18f);
            obj.transform.LookAt(new Vector3(0f, 3f, 0.5f));
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.045f, 0.085f, 0.11f);
            obj.tag = "MainCamera";
        }

        private static void CreateLighting()
        {
            GameObject obj = new GameObject("Directional Light");
            Light light = obj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            obj.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
            RenderSettings.ambientLight = new Color(0.25f, 0.3f, 0.34f);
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

        private static void SetObject(Object target, string property, Object value)
        {
            SerializedObject data = new SerializedObject(target);
            data.FindProperty(property).objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetObjectArray(Object target, string property, Object value)
        {
            SerializedObject data = new SerializedObject(target);
            SerializedProperty array = data.FindProperty(property);
            array.arraySize = 1;
            array.GetArrayElementAtIndex(0).objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetInt(Object target, string property, int value)
        {
            SerializedObject data = new SerializedObject(target);
            data.FindProperty(property).intValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(Object target, string property, float value)
        {
            SerializedObject data = new SerializedObject(target);
            data.FindProperty(property).floatValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetVector3(Object target, string property, Vector3 value)
        {
            SerializedObject data = new SerializedObject(target);
            data.FindProperty(property).vector3Value = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureLayer(string name, int index)
        {
            SerializedObject data = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("ProjectSettings/TagManager.asset"));
            data.FindProperty("layers").GetArrayElementAtIndex(index).stringValue = name;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
