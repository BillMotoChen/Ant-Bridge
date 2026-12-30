using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace AntBridge.EditorTools
{
    /// <summary>One-click build of the level 1 map. Running it again replaces the scene.</summary>
    public static class LevelOneMapBuilder
    {
        private const string Root = "Assets/AntBridge/";
        private const string Models = Root + "Art/Models/";
        private const string Ui = Root + "Art/UI/";
        private const string ScenePath = Root + "Scenes/Level01.unity";
        private const string TextTablePath = Root + "Data/TextTable.asset";
        private const string AntControllerPath = Root + "Art/Animations/Ant.controller";

        private const float ShoreHeight = 0.86f;
        private const float TrayFloor = ShoreHeight + 0.3f;
        private const float GrassHeight = 0.9f;
        private const float AntLean = -30f;
        private const float UiScale = 1080f / 390f; // the design is drawn on a 390 wide phone

        private static readonly Color32 Ink = new(0x3E, 0x2A, 0x1E, 0xFF);

        [MenuItem("Ant Bridge/Level/Build Level 1 Map")]
        public static void Build()
        {
            if (!Application.isBatchMode)
            {
                if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Build Level 1 Map",
                        "This replaces Level01.unity. Changes made by hand in that scene will be lost.", "Replace", "Cancel")) return;
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            }

            SetUpShadows();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera camera = AddCamera();
            ArtAssetSetup.AddSunAndAmbient();

            Transform map = new GameObject("Map").transform;
            BuildScenery(Group("Scenery", map));
            BuildFoods(Group("Foods", map));
            BuildBridgeSites(Group("Bridge Sites", map), camera);
            BuildTrays(Group("Waiting Slots", map), Group("Lanes", map));
            BuildSquads(Group("Squads", map));
            BuildHud(camera);

            Directory.CreateDirectory(Root + "Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[Ant Bridge] Level 1 map saved to " + ScenePath);
        }

        // The camera is far away with a narrow view, so the default 50 m shadow distance would hide every shadow.
        private static void SetUpShadows()
        {
            foreach (string path in new[] { "Assets/Settings/Mobile_RPAsset.asset", "Assets/Settings/PC_RPAsset.asset" })
            {
                var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                pipeline.shadowDistance = 75f;
                pipeline.mainLightShadowmapResolution = 2048;
                EditorUtility.SetDirty(pipeline);
            }
        }

        private static Camera AddCamera()
        {
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(0x7F, 0xD6, 0xF5, 0xFF);
            camera.fieldOfView = 27f;
            camera.farClipPlane = 150f;
            camera.transform.rotation = Quaternion.Euler(56f, 0f, 0f);
            return camera;
        }

        private static void BuildScenery(Transform parent)
        {
            Transform water = Model("Env_Water", parent, new Vector3(0f, 0f, 8f));
            water.localScale = new Vector3(2f, 1f, 2f);
            Model("Env_Shore", parent, new Vector3(0f, 0f, -1f));
            Model("Env_CupcakeHouse", parent, new Vector3(3.4f, ShoreHeight, -2.7f), -24f);

            Model("Env_Island_Grass", parent, new Vector3(0f, 0f, 2.83f)).name = "Island 1";
            Model("Env_Island_Grass", parent, new Vector3(0f, 0f, 8.45f)).name = "Island 2";
            Model("Prop_Donut_Choco", parent, new Vector3(-2.75f, GrassHeight + 0.2f, 8.5f), 20f, -6f, 1.6f);
            Model("Prop_Donut_Gold", parent, new Vector3(2.75f, GrassHeight + 0.2f, 8.5f), 20f, -6f, 1.6f);
            Model("Prop_Lollipop_Red", parent, new Vector3(0f, GrassHeight, 7.7f), -9f, 0f, 1.35f);

            Model("Prop_Donut_Choco", parent, new Vector3(-4.4f, 0f, 5.6f), -6f, -9f, 0.8f);
            Model("Prop_Donut_Blue", parent, new Vector3(4.5f, 0f, 5.75f), -6f, -17f, 0.8f);
            Model("Prop_Donut_Cream", parent, new Vector3(-4.4f, 0f, 0.15f), -6f, -29f, 0.75f);

            var waves = new[]
            {
                new Vector3(-3.1f, 5.75f, 1.1f), new Vector3(3f, 5.4f, 1f), new Vector3(1.6f, 5.9f, 0.7f),
                new Vector3(-2.6f, 0.25f, 1f), new Vector3(3.3f, -0.1f, 1f), new Vector3(-4.3f, 11.3f, 0.9f),
                new Vector3(3.6f, 11.5f, 1.1f), new Vector3(-1.2f, 11.8f, 0.9f), new Vector3(1f, 12.3f, 0.7f)
            };
            foreach (Vector3 w in waves) Model("Env_Wave", parent, new Vector3(w.x, 0f, w.y), 0f, 0f, w.z);
        }

        private static void BuildFoods(Transform parent)
        {
            FoodPile("Food_Blueberry", 0.31f, new Vector3(-2.75f, GrassHeight, 3.2f), parent);
            FoodPile("Food_Strawberry", 0.42f, new Vector3(2.75f, GrassHeight, 3.2f), parent);
        }

        private static void FoodPile(string model, float halfHeight, Vector3 center, Transform parent)
        {
            Transform pile = Group(model + " x6", parent);
            pile.position = center;
            for (int i = 0; i < 6; i++)
                Model(model, pile, center + new Vector3((i % 3 - 1) * 0.8f, halfHeight, i < 3 ? 0.38f : -0.38f), -6f);
        }

        private static void BuildBridgeSites(Transform parent, Camera camera)
        {
            var marker = new GameObject("Site: Shore to Island 1", typeof(SpriteRenderer));
            marker.transform.SetParent(parent, false);
            marker.transform.SetPositionAndRotation(new Vector3(0f, 0.1f, 0.03f) - camera.transform.forward * 1.5f, camera.transform.rotation);
            marker.transform.localScale = Vector3.one * 0.62f;
            marker.GetComponent<SpriteRenderer>().sprite = Sprite("Marker_BridgeSite");
        }

        private static float ColumnX(int column) => (column - 1) * 2.98f;

        private static void BuildTrays(Transform slots, Transform lanes)
        {
            for (int i = 0; i < 3; i++)
            {
                Model("Env_Tray_Slot", slots, new Vector3(ColumnX(i), ShoreHeight, -4.85f)).name = "Slot " + (i + 1);
                Model("Env_Tray_Lane", lanes, new Vector3(ColumnX(i), ShoreHeight, -8.05f)).name = "Lane " + (i + 1);
            }
        }

        private static void BuildSquads(Transform parent)
        {
            AnimatorController controller = BuildAntController();
            Squad("Ant_Blue", 0, 0, controller, parent);
            Squad("Ant_Red", 0, 1, controller, parent);
            Squad("Ant_Yellow", 1, 0, controller, parent);
        }

        private static void Squad(string model, int lane, int place, AnimatorController controller, Transform parent)
        {
            Transform squad = Group($"Lane {lane + 1} #{place + 1} {model}", parent);
            var center = new Vector3(ColumnX(lane), TrayFloor, -7.37f - place * 1.86f);
            squad.position = center;
            for (int i = 0; i < 6; i++)
            {
                Transform ant = Model(model, squad, center + new Vector3((i % 3 - 1) * 0.86f, 0f, i < 3 ? 0.45f : -0.45f), AntLean, 0f, 0.78f);
                if (!ant.TryGetComponent(out Animator animator)) animator = ant.gameObject.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
            }
        }

        // States without transitions: the gameplay code will choose which one to play.
        private static AnimatorController BuildAntController()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(AntControllerPath);
            if (controller != null) return controller;

            controller = AnimatorController.CreateAnimatorControllerAtPath(AntControllerPath);
            foreach (string clip in new[] { "Idle", "Walk", "CarryWalk", "Bridge", "Cheer" })
                controller.layers[0].stateMachine.AddState(clip).motion = ArtAssetSetup.LoadClip(clip);
            return controller;
        }

        private static void BuildHud(Camera camera)
        {
            var canvasObject = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(LevelHud));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            RectTransform safe = Rect("Safe Area", canvasObject.transform);
            Stretch(safe, 0f, 0f);
            safe.gameObject.AddComponent<SafeAreaRoot>();

            RectTransform playArea = Rect("Play Area", safe);
            Stretch(playArea, 68f, 66f);

            var topLeft = new Vector2(0f, 1f);
            var top = new Vector2(0.5f, 1f);
            var topRight = new Vector2(1f, 1f);
            var bottom = new Vector2(0.5f, 0f);
            IconButton("Pause Button", "Icon_Pause", safe, topLeft, new Vector2(14f, -10f), new Vector2(44f, 46f));
            IconButton("Restart Button", "Icon_Restart", safe, topRight, new Vector2(-14f, -10f), new Vector2(44f, 46f));
            IconButton("Undo Button", "Icon_Undo", safe, bottom, new Vector2(-63f, 10f), new Vector2(110f, 46f));
            IconButton("Hint Button", "Icon_Hint", safe, bottom, new Vector2(63f, 10f), new Vector2(110f, 46f));

            Image title = Picture("Level Title", "Btn_White", safe, top, new Vector2(0f, -10f), new Vector2(166f, 46f));
            RectTransform labelRect = Rect("Label", title.transform);
            Place(labelRect, top, new Vector2(0f, -4f), new Vector2(150f, 20f));
            var label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = "Level 1"; // preview only, LevelHud fills it from the text table
            label.fontSize = 16f * UiScale;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Ink;
            label.raycastTarget = false;
            Image bar = Picture("Progress Back", "Bar_Back", title.transform, top, new Vector2(0f, -25f), new Vector2(130f, 9f));
            bar.pixelsPerUnitMultiplier = 80f / (9f * UiScale); // the image is 80 pixels tall, this keeps its ends round

            Connect(canvasObject.GetComponent<LevelHud>(), "textTable", GetTextTable());
            Connect(canvasObject.GetComponent<LevelHud>(), "levelLabel", label);
            var board = camera.gameObject.AddComponent<BoardCamera>();
            Connect(board, "playArea", playArea);

            // Starting position for a 1080x1920 screen. BoardCamera adjusts it to the real screen in Play mode.
            board.Fit(camera, new Rect(0f, 66f * UiScale, 1080f, 1920f - 134f * UiScale), new Vector2(1080f, 1920f));
        }

        private static TextTable GetTextTable()
        {
            var table = AssetDatabase.LoadAssetAtPath<TextTable>(TextTablePath);
            if (table != null) return table;

            Directory.CreateDirectory(Root + "Data");
            table = ScriptableObject.CreateInstance<TextTable>();
            AssetDatabase.CreateAsset(table, TextTablePath);
            var data = new SerializedObject(table);
            SerializedProperty entries = data.FindProperty("entries");
            entries.arraySize = 1;
            entries.GetArrayElementAtIndex(0).FindPropertyRelative("key").stringValue = "level_title";
            entries.GetArrayElementAtIndex(0).FindPropertyRelative("english").stringValue = "Level {0}";
            data.ApplyModifiedPropertiesWithoutUndo();
            return table;
        }

        private static void Connect(Object target, string field, Object value)
        {
            var data = new SerializedObject(target);
            data.FindProperty(field).objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform Group(string name, Transform parent)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        // Models face +Z, so a half turn makes them face the camera.
        private static Transform Model(string model, Transform parent, Vector3 position, float pitch = 0f, float yaw = 0f, float scale = 1f)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Models + model + ".fbx");
            Transform instance = ((GameObject)PrefabUtility.InstantiatePrefab(asset, parent)).transform;
            instance.SetPositionAndRotation(position, Quaternion.Euler(pitch, 180f + yaw, 0f));
            instance.localScale = Vector3.one * scale;
            return instance;
        }

        private static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Ui + name + ".png");

        private static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform rect, float topSpace, float bottomSpace)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(0f, bottomSpace * UiScale);
            rect.offsetMax = new Vector2(0f, -topSpace * UiScale);
        }

        // Position and size use the design's units.
        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position * UiScale;
            rect.sizeDelta = size * UiScale;
        }

        private static Image Picture(string name, string sprite, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            RectTransform rect = Rect(name, parent);
            Place(rect, anchor, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = Sprite(sprite);
            image.type = image.sprite.border == Vector4.zero ? Image.Type.Simple : Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 4f / UiScale; // images are drawn at 4x the design size
            image.raycastTarget = false;
            return image;
        }

        private static void IconButton(string name, string icon, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            Image back = Picture(name, "Btn_White", parent, anchor, position, size);
            Picture("Icon", icon, back.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), new Vector2(36f, 36f));
        }
    }
}
