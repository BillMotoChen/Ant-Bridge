using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static AntBridge.EditorTools.GameSceneBuilder;

namespace AntBridge.EditorTools
{
    /// <summary>One-click build of the Home scene. Running it again replaces the scene.</summary>
    public static class HomeSceneBuilder
    {
        private const string HomePath = Root + "Scenes/Home.unity";
        private const float BarHeight = 74f;

        [MenuItem("Ant Bridge/Build Home Scene")]
        public static void BuildHome()
        {
            if (!Application.isBatchMode)
            {
                if (File.Exists(HomePath) && !EditorUtility.DisplayDialog("Build Home Scene",
                        "This replaces Home.unity. Changes made by hand in that scene will be lost.", "Replace", "Cancel")) return;
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera camera = AddCamera();
            ArtAssetSetup.AddSunAndAmbient();
            BuildIsland(new GameObject("Scenery").transform);
            GetTextTable();
            FontBuilder.UpdateFonts();
            BuildUi(camera);
            AddAudio();

            EditorSceneManager.SaveScene(scene, HomePath);
            SetBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("[Ant Bridge] Home scene saved to " + HomePath);
        }

        // The first scene in this list is the one that opens when the game starts.
        internal static void SetBuildScenes() => EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(HomePath, true), new EditorBuildSettingsScene(ScenePath, true)
        };

        private static void BuildIsland(Transform parent)
        {
            const float grass = BoardLayout.GrassHeight, shore = BoardLayout.ShoreHeight;
            Model("Env_Water", parent, new Vector3(0f, 0f, 8f)).localScale = new Vector3(2f, 1f, 2f);
            Model("Env_Shore", parent, new Vector3(0f, 0f, -1f));
            Model("Env_Island_Home", parent, new Vector3(0f, 0f, 3.3f));
            Model("Env_CupcakeHouse", parent, new Vector3(1.8f, grass, 2.4f), -23f, 0f, 1.4f);
            foreach (Vector3 w in new[] { new Vector3(-2.6f, 0.2f, 0.9f), new Vector3(2.6f, -0.1f, 0.9f), new Vector3(-3f, 7.2f, 1f), new Vector3(2.5f, 7.8f, 1.1f), new Vector3(0.3f, 6.6f, 0.7f) })
                Model("Env_Wave", parent, new Vector3(w.x, 0f, w.y), 0f, 0f, w.z);

            AddAnt("Red", "CarryWalk", parent, new Vector3(-2.55f, grass, 2.7f), 1.3f, "Food_Strawberry");
            AddAnt("Yellow", "CarryWalk", parent, new Vector3(-0.95f, grass, 2.2f), 1.3f, "Food_Cheese");
            AddAnt("White", "Idle", parent, new Vector3(-2.35f, shore, -3.4f), 1.5f);
            AddAnt("Red", "Cheer", parent, new Vector3(0.95f, shore, -3.4f), 1.5f);
            AddAnt("Yellow", "Idle", parent, new Vector3(2.6f, shore, -3.4f), 1.5f);

            // The bridge: six blue ants lying on their backs, two next to each other.
            for (int row = 0; row < 3; row++)
                for (int side = -1; side <= 1; side += 2)
                    AddAnt("Blue", "Bridge", parent, new Vector3(-1.1f + side * 0.5f, row == 0 ? shore : 0.79f, -1.42f + row * 0.94f), 0.98f, null, 90f);

            Model("Prop_Lollipop_Red", parent, new Vector3(-3.1f, shore, -6f), -17f, 0f, 0.9f);
            Model("Prop_Lollipop_Gold", parent, new Vector3(3.15f, shore, -6.1f), -17f, 0f, 0.9f);
        }

        private static void AddAnt(string color, string animation, Transform parent, Vector3 position, float size, string food = null, float lean = 24f)
        {
            Transform ant = Model("Ant_" + color, parent, position, 0f, 0f, size);
            ant.rotation = Quaternion.AngleAxis(lean, Vector3.right) * Quaternion.Euler(0f, 180f, 0f);
            if (!ant.TryGetComponent(out Animator animator)) animator = ant.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = BuildAntController();

            var script = new SerializedObject(ant.gameObject.AddComponent<HomeAnt>());
            script.FindProperty("animator").objectReferenceValue = animator;
            script.FindProperty("animationName").stringValue = animation;
            script.ApplyModifiedPropertiesWithoutUndo();
            if (food == null) return;

            foreach (Transform part in ant.GetComponentsInChildren<Transform>())
            {
                if (part.name != "CarrySocket") continue;
                Transform carried = Model(food, null, Vector3.zero);
                carried.SetPositionAndRotation(part.position, ant.rotation);
                carried.localScale = Vector3.one * size;
                carried.SetParent(part, true);
                break;
            }
        }

        private static void BuildUi(Camera camera)
        {
            Vector2 top = new(0.5f, 1f), topRight = new(1f, 1f), bottom = new(0.5f, 0f), center = new(0.5f, 0.5f);
            Transform canvas = AddCanvas("Home UI").transform;
            RectTransform safe = Rect("Safe Area", canvas);
            Stretch(safe, 0f, 0f);
            safe.gameObject.AddComponent<SafeAreaRoot>();

            // BoardCamera fits the island and the ants into this empty part of the screen.
            RectTransform playArea = Rect("Play Area", safe);
            Stretch(playArea, 190f, BarHeight + 132f);

            // Lives with a plus, then coins. Tapping the lives opens their window.
            var topLeft = new Vector2(0f, 1f);
            // The coins move closer when the lives are full and need no countdown.
            RectTransform pills = Rect("Lives And Coins", safe);
            Place(pills, topLeft, new Vector2(20f, -15f), new Vector2(260f, 34f));
            var pillLayout = pills.gameObject.AddComponent<HorizontalLayoutGroup>();
            pillLayout.spacing = 18f * UiScale;
            pillLayout.childControlWidth = pillLayout.childControlHeight = false;
            pillLayout.childForceExpandWidth = pillLayout.childForceExpandHeight = false;
            Image livesPill = Pill("Lives", "Icon_Heart", pills, topLeft, Vector2.zero, 138f);
            TMP_Text livesLabel = PillLabel("5", livesPill.transform, 18f, 32f);
            TMP_Text timerLabel = PillLabel("6:59", livesPill.transform, 52f, 50f, 15f);
            Image plus = Picture("Plus", "Btn_Green", livesPill.transform, new Vector2(1f, 0.5f), new Vector2(-4f, 0f), new Vector2(26f, 28f));
            plus.pixelsPerUnitMultiplier *= 2f; // rounder corners for a small button
            Picture("Icon", "Icon_Plus_White", plus.transform, center, new Vector2(0f, 1.5f), new Vector2(18f, 18f));
            LivesDisplay lives = AddLivesDisplay(livesPill, livesLabel, timerLabel, livesPill, 92f);
            Image coinPill = Pill("Coins", "Icon_Coin", pills, topLeft, Vector2.zero, 92f);
            CoinDisplay coins = AddCoinDisplay(coinPill, PillLabel("200", coinPill.transform, 18f, 68f));
            Button settings = AddButton(IconButton("Settings Button", "Icon_Gear", safe, topRight, new Vector2(-14f, -10f), new Vector2(44f, 46f)));
            Picture("Logo", "Logo", safe, top, new Vector2(0f, -58f), new Vector2(260f, 130f));

            Image level = Picture("Level Title", "Btn_White", safe, bottom, new Vector2(0f, BarHeight + 92f), new Vector2(120f, 38f));
            TMP_Text levelLabel = Label("Level 1", level.transform, new Vector2(0f, -6f), new Vector2(110f, 24f), 17f);
            Image play = Picture("Play Button", "Btn_Orange", safe, bottom, new Vector2(0f, BarHeight + 14f), new Vector2(186f, 70f));
            Picture("Icon", "Icon_Play_White", play.transform, center, new Vector2(0f, 3f), new Vector2(56f, 56f));

            // Every button in the row gets the same width, so a new one only has to be added as a child. Five fit.
            RectTransform bar = Rect("Feature Bar", safe);
            bar.anchorMin = Vector2.zero;
            bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = bottom;
            bar.sizeDelta = new Vector2(0f, BarHeight * UiScale);
            Image back = Picture("Background", "Panel_Cream", bar, center, Vector2.zero, Vector2.zero);
            back.raycastTarget = true;
            back.rectTransform.anchorMin = Vector2.zero;
            back.rectTransform.anchorMax = Vector2.one;
            back.rectTransform.offsetMin = new Vector2(-20f, -200f) * UiScale; // reaches below the safe area to the screen edge
            back.rectTransform.offsetMax = new Vector2(20f, 0f) * UiScale;
            RectTransform row = Rect("Buttons", bar);
            Stretch(row, 0f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 0, 0);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;

            Button shop = AddFeature("Shop", "Icon_Shop", "shop", row);
            Button pass = AddFeature("Season Pass", "Icon_SeasonPass", "season_pass", row);
            Button ranking = AddFeature("Ranking", "Icon_Ranking", "ranking", row);

            Image toast = Picture("Coming Soon", "Btn_White", canvas, center, new Vector2(0f, -20f), new Vector2(220f, 60f));
            AddText(Label("Coming soon!", toast.transform, new Vector2(0f, -12f), new Vector2(200f, 32f), 22f), "coming_soon");
            toast.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;

            var flow = new GameObject("Home Flow").AddComponent<HomeFlow>();
            Connect(flow, "levels", GetLevels());
            Connect(flow, "levelLabel", AddText(levelLabel, "level_title"));
            Connect(flow, "settingsButton", settings);
            Connect(flow, "settings", BuildSettings(canvas));
            Connect(flow, "playButton", AddButton(play));
            Connect(flow, "economy", GetEconomy());
            Connect(flow, "lives", lives);
            Connect(flow, "coins", coins);
            Connect(flow, "livesButton", AddButton(livesPill));
            Connect(flow, "livesWindow", AddLivesWindow(canvas));
            Connect(flow, "comingSoon", toast.gameObject.AddComponent<Toast>());
            var data = new SerializedObject(flow);
            SerializedProperty list = data.FindProperty("comingSoonButtons");
            Button[] unfinished = { shop, pass, ranking };
            list.arraySize = unfinished.Length;
            for (int i = 0; i < unfinished.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = unfinished[i];
            data.ApplyModifiedPropertiesWithoutUndo();

            var fit = camera.gameObject.AddComponent<BoardCamera>();
            Connect(fit, "playArea", playArea);
            var fitData = new SerializedObject(fit);
            fitData.FindProperty("board").boundsValue = new Bounds(new Vector3(0f, 1.5f, 0.9f), new Vector3(7.6f, 1.6f, 9.8f));
            fitData.ApplyModifiedPropertiesWithoutUndo();
            float below = (BarHeight + 132f) * UiScale;
            fit.Fit(camera, new Rect(0f, below, 1080f, 1920f - below - 190f * UiScale), new Vector2(1080f, 1920f));
        }

        private static SettingsWindow BuildSettings(Transform canvas)
        {
            Vector2 top = new(0.5f, 1f), center = new(0.5f, 0.5f);
            RectTransform screen = Rect("Settings Screen", canvas);
            Stretch(screen, 0f, 0f);
            screen.gameObject.AddComponent<Image>().color = new Color32(0x2A, 0x1C, 0x14, 0x99);
            Image panel = Picture("Settings Panel", "Panel_Cream", screen, center, Vector2.zero, new Vector2(300f, 306f));
            AddText(Label("Settings", panel.transform, new Vector2(0f, -22f), new Vector2(200f, 36f), 26f), "settings");
            AudioToggles toggles = AddAudioToggles(panel.transform, top, -74f, 120f, 62f);

            var window = canvas.gameObject.AddComponent<SettingsWindow>();
            var data = new SerializedObject(window);
            SerializedProperty list = data.FindProperty("languages");
            string[] fonts = { "RoundedTC", "RoundedTC", "RoundedSC", "RoundedJP" };
            list.arraySize = fonts.Length;
            for (int i = 0; i < fonts.Length; i++)
            {
                var position = new Vector2(i % 2 == 0 ? -65f : 65f, -154f - i / 2 * 60f);
                Image back = Picture((Language)i + " Button", "Btn_White", panel.transform, top, position, new Vector2(120f, 52f));
                TMP_Text name = Label(FontBuilder.LanguageNames[i], back.transform, new Vector2(0f, -10f), new Vector2(110f, 26f), 18f);
                name.font = FontBuilder.Load(fonts[i]); // always in its own language, so everybody can find theirs
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("language").enumValueIndex = i;
                item.FindPropertyRelative("button").objectReferenceValue = AddToggle(back);
            }

            data.ApplyModifiedPropertiesWithoutUndo();
            Image close = Picture("Close Button", "Btn_Orange", panel.transform, new Vector2(1f, 1f), new Vector2(12f, 14f), new Vector2(48f, 50f));
            Picture("Icon", "Icon_Close_White", close.transform, center, new Vector2(0f, 3f), new Vector2(34f, 34f));
            Connect(window, "screen", screen.gameObject);
            Connect(window, "panel", panel.rectTransform);
            Connect(window, "closeButton", AddButton(close));
            Connect(window, "audioToggles", toggles);
            screen.gameObject.SetActive(false);
            return window;
        }

        private static Button AddFeature(string name, string icon, string textKey, Transform parent)
        {
            RectTransform rect = Rect(name + " Button", parent);
            var area = rect.gameObject.AddComponent<Image>();
            area.color = Color.clear; // invisible, makes the whole field tappable
            var button = rect.gameObject.AddComponent<Button>();
            Image picture = Picture("Icon", icon, rect, new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(44f, 44f));
            button.targetGraphic = picture;
            rect.gameObject.AddComponent<ButtonSound>();
            AddText(Label(name, rect, new Vector2(0f, -50f), new Vector2(110f, 18f), 12f), textKey);
            return button;
        }
    }
}
