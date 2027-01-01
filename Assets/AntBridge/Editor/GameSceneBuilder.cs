using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace AntBridge.EditorTools
{
    /// <summary>
    /// One-click build of the Game scene that every level shares. Running it again replaces the scene and the
    /// prefabs, but keeps the data files (levels, ant types, settings), so numbers changed there are safe.
    /// </summary>
    public static class GameSceneBuilder
    {
        internal const string Root = "Assets/AntBridge/";
        private const string Models = Root + "Art/Models/";
        private const string Ui = Root + "Art/UI/";
        internal const string ScenePath = Root + "Scenes/Game.unity";
        private const string AntControllerPath = Root + "Art/Animations/Ant.controller";

        private const string Prefabs = Root + "Prefabs/";
        private const string Data = Root + "Data/";
        internal const float UiScale = 1080f / 390f; // the design is drawn on a 390 wide phone

        internal static readonly Color32 Ink = new(0x3E, 0x2A, 0x1E, 0xFF);

        [MenuItem("Ant Bridge/Build Game Scene")]
        public static void Build()
        {
            if (!Application.isBatchMode)
            {
                if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Build Game Scene",
                        "This replaces Game.unity. Changes made by hand in that scene will be lost.", "Replace", "Cancel")) return;
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            }

            SetUpShadows();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera camera = AddCamera();
            ArtAssetSetup.AddSunAndAmbient();

            GetTextTable();
            FontBuilder.UpdateFonts();
            BuildScenery(new GameObject("Scenery").transform, out Transform house);
            LevelBoard board = BuildBoard(camera, house);
            BuildHud(camera, board);
            AddAudio();

            Directory.CreateDirectory(Root + "Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            HomeSceneBuilder.SetBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("[Ant Bridge] Game scene saved to " + ScenePath);
        }

        /// <summary>Adds levels and other data files that are still missing, without touching the scenes. Existing files stay as they are.</summary>
        [MenuItem("Ant Bridge/Add Missing Data")]
        public static void AddMissingData()
        {
            Directory.CreateDirectory(Prefabs);
            Directory.CreateDirectory(Data + "Levels");
            GetBoardSettings();
            GetEconomy();
            GetSounds();
            GetTextTable();
            GetLevels();
            AssetDatabase.SaveAssets();
            Debug.Log("[Ant Bridge] Data files are up to date.");
        }

        // The camera is far away with a narrow view, so the default 50 m shadow distance would hide every shadow.
        internal static void SetUpShadows()
        {
            foreach (string path in new[] { "Assets/Settings/Mobile_RPAsset.asset", "Assets/Settings/PC_RPAsset.asset" })
            {
                var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                pipeline.shadowDistance = 75f;
                pipeline.mainLightShadowmapResolution = 2048;
                EditorUtility.SetDirty(pipeline);
            }
        }

        internal static Camera AddCamera()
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

        // Things that look the same in every level.
        private static void BuildScenery(Transform parent, out Transform house)
        {
            Transform water = Model("Env_Water", parent, new Vector3(0f, 0f, 8f));
            water.localScale = new Vector3(2f, 1f, 2f);
            Model("Env_Shore", parent, new Vector3(0f, 0f, -1f));
            house = Model("Env_CupcakeHouse", parent, new Vector3(3.4f, BoardLayout.ShoreHeight, -2.7f), -24f);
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

        // The islands, trays, ants and food are added by LevelBoard when a level starts.
        private static LevelBoard BuildBoard(Camera camera, Transform house)
        {
            Directory.CreateDirectory(Prefabs);
            Directory.CreateDirectory(Data + "Levels");

            var board = new GameObject("Level Board").AddComponent<LevelBoard>();
            Connect(board, "settings", GetBoardSettings());
            Connect(board, "boardCamera", camera);
            Connect(board, "house", house);
            Connect(board, "slotTray", ModelPrefab("Env_Tray_Slot", "Slot Tray"));
            Connect(board, "laneTray", ModelPrefab("Env_Tray_Lane", "Lane Tray"));
            Connect(board, "island", ModelPrefab("Env_Island_Grass", "Island"));
            Connect(board, "bridgeMarker", MarkerPrefab("Marker_BridgeSite", "Bridge Marker", 0.62f));
            Connect(board, "recallMarker", MarkerPrefab("Marker_BridgeRecall", "Recall Marker", 0.62f));
            Connect(board, "lockMarker", MarkerPrefab("Marker_BridgeLock", "Lock Marker", 0.62f));
            Connect(board, "honey", ModelPrefab("Prop_Honey_Goo", "Honey"));
            Connect(board, "queueBadge", QueueBadgePrefab());
            return board;
        }

        private static BoardSettings GetBoardSettings()
        {
            var settings = LoadOrCreate<BoardSettings>("BoardSettings", null);
            if (settings.helpSign == null) Connect(settings, "helpSign", HelpSignPrefab());
            if (settings.mysteryAnt == null) Connect(settings, "mysteryAnt", AntPrefab("Mystery"));
            if (settings.mysteryBox == null) Connect(settings, "mysteryBox", ModelPrefab("Prop_MysteryBox", "Mystery Box", -30f));
            if (settings.queen == null) Connect(settings, "queen", AntPrefab("Queen"));
            if (settings.queenHome == null) Connect(settings, "queenHome", ModelPrefab("Prop_QueenCastle", "Queen Castle", -20f));
            if (settings.queenPlan == null) Connect(settings, "queenPlan", QueenPlanPrefab());
            if (settings.goldenAnt == null) Connect(settings, "goldenAnt", GetAntType("Golden"));
            if (settings.frog == null) Connect(settings, "frog", FrogPrefab());
            if (settings.frogWish == null) Connect(settings, "frogWish", MarkerPrefab("Marker_Wish", "Frog Wish", 0.6f));
            return settings;
        }

        internal static EconomySettings GetEconomy() =>
            LoadOrCreate<EconomySettings>("EconomySettings", data => data.FindProperty("goldenAntPicture").objectReferenceValue = Sprite("Tip_Golden"));

        internal static LevelList GetLevels()
        {
            AntType blue = GetAntType("Blue"), red = GetAntType("Red"), yellow = GetAntType("Yellow"), white = GetAntType("White");
            FoodType blueberry = GetFoodType("Blueberry", blue, 0.31f);
            FoodType strawberry = GetFoodType("Strawberry", red, 0.42f);
            FoodType cheese = GetFoodType("Cheese", yellow, 0.2f);
            FoodType sugar = GetFoodType("Sugar", white, 0.27f);
            FoodType bigStrawberry = GetFoodType("BigStrawberry", red, 1.08f, "needsTwoSquads");
            FoodType honey = GetFoodType("HoneyJar", yellow, 0.3f, "gluesBridges");
            GameObject sweets = SweetsPrefab();

            // One letter for each squad or pile, first one in front. A small letter is a mystery squad.
            AntType Squad(char c) => char.ToUpper(c) switch { 'R' => red, 'B' => blue, 'Y' => yellow, _ => white };
            FoodType Food(char c) => c switch
            {
                'R' => strawberry, 'B' => blueberry, 'Y' => cheese, 'W' => sugar, 'S' => bigStrawberry, _ => honey
            };

            // Lanes "BYR BY -" from left to right, - is an empty one. Islands "RB BY / BR YR" from near to far, with their food lines.
            // Lost squads "-R": one letter for each island, - is none. A frog always blocks the second bridge; the letter is the food it wants.
            LevelData Level(int number, string lanes, string islands, GameObject decoration = null, string lost = "", bool queen = false, char frog = '-') =>
                LoadOrCreate<LevelData>("Levels/Level_" + number.ToString("000"), data =>
                {
                    SetLines(data.FindProperty("lanes"), "squads", lanes, Squad);
                    SetMysterySquads(data.FindProperty("lanes"), lanes.Split(' '));
                    data.FindProperty("queenMoves").boolValue = queen;
                    string[] foodIslands = islands.Split(" / ");
                    SerializedProperty list = data.FindProperty("islands");
                    list.arraySize = foodIslands.Length + (decoration != null ? 1 : 0); // the decoration gets an island of its own
                    for (int i = 0; i < list.arraySize; i++)
                    {
                        bool hasFood = i < foodIslands.Length;
                        SerializedProperty island = list.GetArrayElementAtIndex(i);
                        SetLines(island.FindPropertyRelative("foodLines"), "piles", hasFood ? foodIslands[i] : "", Food);
                        island.FindPropertyRelative("decoration").objectReferenceValue = hasFood ? null : decoration;
                        island.FindPropertyRelative("frogFood").objectReferenceValue = i == 1 && frog != '-' ? Food(frog) : null;
                        island.FindPropertyRelative("lostSquad").objectReferenceValue = i < lost.Length && lost[i] != '-' ? Squad(lost[i]) : null;
                    }

                    if (number == 1) SetTutorial(data.FindProperty("tutorial"), blue, yellow);
                });

            var levels = new Object[]
            {
                Level(1, "BR Y -", "B R", sweets),
                Level(2, "BYR BY -", "RB BY", sweets),                 // first squad that walks in from outside
                Level(3, "BYRB YBY RYB", "YB YB / BR YR"),             // two bridges
                Level(4, "BRY RYBR YRBR", "BRBRB YRYRY", sweets),      // first food that grows back
                Level(5, "BYR YRYR BRBY", "BRB BRY / RY RY"),          // first level where the player can get stuck
                Level(6, "YWB RBWR YWBR", "RYR BY / WR BWB"),          // white ants
                Level(7, "RYBW RBWB YBYRW", "YRY YBW / RWB RBW"),
                Level(8, "BRW RYR BRW", "BYR BRW / S"),                // huge strawberry, two red squads carry it
                Level(9, "YRBW RBRW BRYRW", "YBW RWB / RB S YR"),
                Level(10, "BRBW WYWR YRBW", "RHW WBR / BR BH"),        // honey, bridges stick
                Level(11, "RWBR YBWYW WYRBW", "WRWH WBR / BR YBH"),    // honey on both islands
                Level(12, "BW WYR YWB", "BR BY / YW RW", lost: "-R"),  // lost squad
                Level(13, "BYB RWR BYWB", "RBR BRY / YWY BW", lost: "YR"),
                Level(14, "RWRY RBYW BRYB", "BWRY BRB / S YRW", lost: "-R"), // the lost squad is needed for the huge strawberry
                Level(15, "RYRB YBRB BWYRW", "BWBH RBH / RWR WRY", lost: "-W"),
                Level(16, "RyBW RYbY BrWR", "RWB WY / RB BRY"),        // mystery squads
                Level(17, "BYrWY RbRbW RyBWb", "RBR RYR / WYW YB BWB"),
                Level(18, "BrYW RYrWB BRyRw", "BRW YBWB / S YR YR"),
                Level(19, "RbWB ByRb RYwYW", "BYBY BRH / WRW RWR", lost: "-R"),
                Level(20, "RYWY BRBWY RWBWY", "YWBR RYRB / YWBW", queen: true), // the queen moves
                Level(21, "RWYB BRBY WRYW", "YRW BR / BR BWY", frog: 'B'), // frog
                Level(22, "YBRWR BWRYB WBYWR", "BYB BRB / RYW WR WYR", frog: 'Y'),
                Level(23, "RyWB YRbRB YBrWR", "BYRY BYR / S BW RW", frog: 'Y'),
                Level(24, "BRWB WBYR YRBRW", "BRYR YBH / WBR WRW", lost: "-Y", frog: 'R'),
                Level(25, "WRwYR RByBR YRbWR", "YRWH RBWR / BRBWY", queen: true, frog: 'B')
            };

            SetTip(levels, 4, "tip_refill", "Tip_Refill");
            SetTip(levels, 6, "tip_white", "Tip_White");
            SetTip(levels, 7, "tip_golden", "Tip_Golden");
            SetTip(levels, 8, "tip_huge", "Tip_Huge");
            SetTip(levels, 10, "tip_honey", "Tip_Honey");
            SetTip(levels, 12, "tip_lost", "Tip_Lost");
            SetTip(levels, 16, "tip_mystery", "Tip_Mystery");
            SetTip(levels, 20, "tip_queen", "Tip_Queen");
            SetTip(levels, 21, "tip_frog", "Tip_Frog");

            LevelList levelList = LoadOrCreate<LevelList>("LevelList", null);
            if (levelList.TipWindow == null) Connect(levelList, "tipWindow", TipWindowPrefab());
            var listData = new SerializedObject(levelList);
            SerializedProperty entries = listData.FindProperty("levels");
            if (entries.arraySize < levels.Length) SetReferences(entries, levels);
            listData.ApplyModifiedPropertiesWithoutUndo();
            return levelList;
        }

        // Only fills an empty tip, so changes made in the Inspector are safe.
        private static void SetTip(Object[] levels, int number, string textKey, string picture)
        {
            var data = new SerializedObject(levels[number - 1]);
            if (data.FindProperty("tipPicture").objectReferenceValue != null) return;
            data.FindProperty("tipText").stringValue = textKey;
            data.FindProperty("tipPicture").objectReferenceValue = Sprite(picture);
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetMysterySquads(SerializedProperty lanes, string[] content)
        {
            for (int i = 0; i < content.Length; i++)
            {
                SerializedProperty places = lanes.GetArrayElementAtIndex(i).FindPropertyRelative("mysterySquads");
                places.arraySize = 0;
                for (int j = 0; j < content[i].Length; j++)
                {
                    if (!char.IsLower(content[i][j])) continue;
                    places.arraySize++;
                    places.GetArrayElementAtIndex(places.arraySize - 1).intValue = j;
                }
            }
        }

        // Send blue, make it a bridge, let red carry, then swap the bridge so blue can carry too.
        private static void SetTutorial(SerializedProperty steps, AntType blue, AntType yellow)
        {
            var taps = new (LevelData.TapTarget target, int index, AntType squad)[]
            {
                (LevelData.TapTarget.Lane, 0, null),
                (LevelData.TapTarget.BridgeSite, 0, blue),
                (LevelData.TapTarget.Lane, 0, null),
                (LevelData.TapTarget.Lane, 1, null),
                (LevelData.TapTarget.RecallButton, 0, null),
                (LevelData.TapTarget.BridgeSite, 0, yellow)
            };
            steps.arraySize = taps.Length;
            for (int i = 0; i < taps.Length; i++)
            {
                SerializedProperty step = steps.GetArrayElementAtIndex(i);
                step.FindPropertyRelative("target").enumValueIndex = (int)taps[i].target;
                step.FindPropertyRelative("index").intValue = taps[i].index;
                step.FindPropertyRelative("squad").objectReferenceValue = taps[i].squad;
            }
        }

        private static AntType GetAntType(string color)
        {
            Ant ant = AntPrefab(color);
            return LoadOrCreate<AntType>("Ant_" + color, data => data.FindProperty("antPrefab").objectReferenceValue = ant);
        }

        private static FoodType GetFoodType(string name, AntType carrier, float halfHeight, string special = null)
        {
            string model = "Food_" + name;
            GameObject prefab = ModelPrefab(model, model, special switch
            {
                "needsTwoSquads" => 0f, // already leans back
                "gluesBridges" => -25f, // shows the front of the jar, not only its lid
                _ => -6f
            });
            return LoadOrCreate<FoodType>(model, data =>
            {
                data.FindProperty("carrier").objectReferenceValue = carrier;
                data.FindProperty("prefab").objectReferenceValue = prefab;
                data.FindProperty("halfHeight").floatValue = halfHeight;
                if (special != null) data.FindProperty(special).boolValue = true;
            });
        }

        private static void SetLines(SerializedProperty lines, string listName, string content, System.Func<char, Object> find)
        {
            string[] parts = content.Length == 0 ? new string[0] : content.Split(' ');
            lines.arraySize = parts.Length;
            for (int i = 0; i < parts.Length; i++)
            {
                string line = parts[i] == "-" ? "" : parts[i];
                SetReferences(lines.GetArrayElementAtIndex(i).FindPropertyRelative(listName), System.Array.ConvertAll(line.ToCharArray(), c => find(c)));
            }
        }

        private static void SetReferences(SerializedProperty list, params Object[] content)
        {
            list.arraySize = content.Length;
            for (int i = 0; i < content.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = content[i];
        }

        internal static T LoadOrCreate<T>(string name, System.Action<SerializedObject> fill) where T : ScriptableObject
        {
            string path = Data + name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            if (fill == null) return asset;
            var data = new SerializedObject(asset);
            fill(data);
            data.ApplyModifiedPropertiesWithoutUndo();
            return asset;
        }

        private static GameObject ModelPrefab(string model, string name, float pitch = 0f) =>
            SavePrefab(Model(model, null, Vector3.zero, pitch).gameObject, name);

        private static GameObject MarkerPrefab(string sprite, string name, float scale)
        {
            var marker = new GameObject(name, typeof(SpriteRenderer));
            marker.transform.localScale = Vector3.one * scale;
            marker.GetComponent<SpriteRenderer>().sprite = Sprite(sprite);
            return SavePrefab(marker, name);
        }

        // A flag behind the squad and a speech bubble in front of it, where neither the level title nor a bridge marker is in the way.
        private static GameObject HelpSignPrefab()
        {
            Transform sign = new GameObject("Help Sign").transform;
            Model("Prop_HelpFlag", sign, new Vector3(-1.25f, 0f, 0.9f), -6f, 180f, 0.8f);
            var bubble = new GameObject("Bubble", typeof(SpriteRenderer)).transform;
            bubble.SetParent(sign, false);
            bubble.SetPositionAndRotation(new Vector3(0f, 0.35f, -0.95f), Quaternion.Euler(56f, 0f, 0f));
            bubble.localScale = Vector3.one * 0.36f;
            bubble.GetComponent<SpriteRenderer>().sprite = Sprite("Marker_Help");
            return SavePrefab(sign.gameObject, "Help Sign");
        }

        private static QueenPlan QueenPlanPrefab()
        {
            var plan = new GameObject("Queen Plan", typeof(SpriteRenderer), typeof(QueenPlan));
            plan.transform.localScale = Vector3.one * 0.52f;
            plan.GetComponent<SpriteRenderer>().sprite = Sprite("Marker_QueenPlan");
            var signs = new Object[2];
            for (int i = 0; i < signs.Length; i++)
            {
                var sign = new GameObject("Bridge " + (i + 1), typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                sign.transform.SetParent(plan.transform, false);
                sign.transform.localPosition = new Vector3(-1.52f + i * 0.98f, 0.08f, 0f);
                sign.sprite = Sprite("Marker_BridgeTodo");
                sign.sortingOrder = 1;
                signs[i] = sign;
            }

            var data = new SerializedObject(plan.GetComponent<QueenPlan>());
            SetReferences(data.FindProperty("bridges"), signs);
            data.FindProperty("missing").objectReferenceValue = Sprite("Marker_BridgeTodo");
            data.FindProperty("ready").objectReferenceValue = Sprite("Marker_BridgeDone");
            data.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(plan, "Queen Plan").GetComponent<QueenPlan>();
        }

        private static Frog FrogPrefab()
        {
            var frog = new GameObject("Frog").AddComponent<Frog>();
            Connect(frog, "body", Model("Prop_Frog", frog.transform, Vector3.zero, -22f));
            return SavePrefab(frog.gameObject, "Frog").GetComponent<Frog>();
        }

        // Has a canvas of its own, so the Game scene does not need to know it.
        private static TipWindow TipWindowPrefab()
        {
            var root = new GameObject("Tip Window", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            root.GetComponent<Canvas>().sortingOrder = 10; // above the level, below the debug menu
            SetUpScaler(root.GetComponent<CanvasScaler>());

            var center = new Vector2(0.5f, 0.5f);
            RectTransform shade = Rect("Shade", root.transform);
            Stretch(shade, 0f, 0f);
            shade.gameObject.AddComponent<Image>().color = new Color32(0x2A, 0x1C, 0x14, 0x99);
            Image panel = Picture("Tip Panel", "Panel_Cream", shade, center, Vector2.zero, new Vector2(330f, 366f));
            Image picture = Picture("Picture", "Tip_Refill", panel.transform, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(280f, 168f));
            TMP_Text text = Label("Tip", panel.transform, new Vector2(0f, -200f), new Vector2(290f, 72f), 20f);
            Image close = Picture("Tip Button", "Btn_Orange", panel.transform, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(170f, 60f));
            Picture("Icon", "Icon_Play_White", close.transform, center, new Vector2(0f, 3f), new Vector2(40f, 40f));

            var window = root.AddComponent<TipWindow>();
            Connect(window, "panel", panel.rectTransform);
            Connect(window, "picture", picture);
            Connect(window, "label", AddText(text, "tip_refill"));
            Connect(window, "closeButton", AddButton(close));
            return SavePrefab(root, "Tip Window").GetComponent<TipWindow>();
        }

        private static QueueBadge QueueBadgePrefab()
        {
            var badge = new GameObject("Queue Badge", typeof(SpriteRenderer), typeof(QueueBadge));
            var back = badge.GetComponent<SpriteRenderer>();
            back.sprite = Sprite("Bar_Back");
            back.drawMode = SpriteDrawMode.Sliced;
            back.size = new Vector2(1.25f, 0.8f);
            back.color = Ink;
            badge.transform.localScale = Vector3.one * 0.8f;

            var label = new GameObject("Count", typeof(RectTransform)).AddComponent<TextMeshPro>();
            label.transform.SetParent(badge.transform, false);
            label.rectTransform.sizeDelta = new Vector2(1.25f, 0.8f);
            label.text = "+1";
            label.fontSize = 5.5f;
            label.font = FontBuilder.Load("RoundedTC");
            label.alignment = TextAlignmentOptions.Center;
            label.sortingOrder = 1;
            Connect(badge.GetComponent<QueueBadge>(), "countLabel", label);
            return SavePrefab(badge, "Queue Badge").GetComponent<QueueBadge>();
        }

        private static GameObject SweetsPrefab()
        {
            Transform sweets = new GameObject("Island Sweets").transform;
            Model("Prop_Donut_Choco", sweets, new Vector3(-2.75f, BoardLayout.GrassHeight + 0.2f, 0.05f), 20f, -6f, 1.6f);
            Model("Prop_Donut_Gold", sweets, new Vector3(2.75f, BoardLayout.GrassHeight + 0.2f, 0.05f), 20f, -6f, 1.6f);
            Model("Prop_Lollipop_Red", sweets, new Vector3(0f, BoardLayout.GrassHeight, -0.75f), -9f, 0f, 1.35f);
            return SavePrefab(sweets.gameObject, "Island Sweets");
        }

        private static Ant AntPrefab(string color)
        {
            GameObject ant = Model("Ant_" + color, null, Vector3.zero).gameObject;
            if (!ant.TryGetComponent(out Animator animator)) animator = ant.AddComponent<Animator>();
            animator.runtimeAnimatorController = BuildAntController();
            var script = ant.AddComponent<Ant>();
            Connect(script, "animator", animator);
            foreach (Transform part in ant.GetComponentsInChildren<Transform>())
                if (part.name == "CarrySocket") Connect(script, "carrySocket", part);
            return SavePrefab(ant, "Ant_" + color).GetComponent<Ant>();
        }

        private static GameObject SavePrefab(GameObject source, string name)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(source, Prefabs + name + ".prefab");
            Object.DestroyImmediate(source);
            return prefab;
        }

        // States without transitions: the gameplay code will choose which one to play.
        internal static AnimatorController BuildAntController()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(AntControllerPath);
            if (controller != null) return controller;

            controller = AnimatorController.CreateAnimatorControllerAtPath(AntControllerPath);
            foreach (string clip in new[] { "Idle", "Walk", "CarryWalk", "Bridge", "Cheer" })
                controller.layers[0].stateMachine.AddState(clip).motion = ArtAssetSetup.LoadClip(clip);
            return controller;
        }

        private static void BuildHud(Camera camera, LevelBoard levelBoard)
        {
            GameObject canvasObject = AddCanvas("HUD");
            var hud = canvasObject.AddComponent<LevelHud>();

            RectTransform tapArea = Rect("Tap Area", canvasObject.transform);
            Stretch(tapArea, 0f, 0f);
            Connect(levelBoard, "tapArea", tapArea.gameObject.AddComponent<TapArea>());

            RectTransform safe = Rect("Safe Area", canvasObject.transform);
            Stretch(safe, 0f, 0f);
            safe.gameObject.AddComponent<SafeAreaRoot>();

            RectTransform playArea = Rect("Play Area", safe);
            Stretch(playArea, 68f, 66f);

            var topLeft = new Vector2(0f, 1f);
            var top = new Vector2(0.5f, 1f);
            var topRight = new Vector2(1f, 1f);
            var bottom = new Vector2(0.5f, 0f);
            Image pause = IconButton("Pause Button", "Icon_Pause", safe, topLeft, new Vector2(14f, -10f), new Vector2(44f, 46f));
            Button restart = AddButton(IconButton("Restart Button", "Icon_Restart", safe, topRight, new Vector2(-14f, -10f), new Vector2(44f, 46f)));
            // Undo and the items share the bottom row, which stays centered. There is room for one more button of this size.
            RectTransform items = Rect("Items", safe);
            Place(items, bottom, new Vector2(0f, 10f), new Vector2(366f, 46f));
            var itemLayout = items.gameObject.AddComponent<HorizontalLayoutGroup>();
            itemLayout.spacing = 10f * UiScale;
            itemLayout.childAlignment = TextAnchor.MiddleCenter;
            itemLayout.childControlWidth = itemLayout.childControlHeight = false;
            itemLayout.childForceExpandWidth = itemLayout.childForceExpandHeight = false;
            Image undoBack = PriceButton("Undo Button", "Btn_White", "Icon_Undo", items, bottom, Vector2.zero, new Vector2(114f, 46f), 34f, Ink, out PriceTag undoPrice);
            Button undo = AddButton(undoBack);
            Image goldenBack = PriceButton("Golden Ant Button", "Btn_Blue", "Icon_GoldenAnt", items, bottom, Vector2.zero, new Vector2(114f, 46f), 42f, Color.white, out PriceTag goldenPrice);
            Button golden = AddButton(goldenBack);

            Image title = Picture("Level Title", "Btn_White", safe, top, new Vector2(0f, -10f), new Vector2(166f, 46f));
            TMP_Text label = Label("Level 1", title.transform, new Vector2(0f, -4f), new Vector2(150f, 20f), 16f);
            Image bar = Picture("Progress Back", "Bar_Back", title.transform, top, new Vector2(0f, -25f), new Vector2(130f, 9f));
            bar.pixelsPerUnitMultiplier = 80f / (9f * UiScale); // the image is 80 pixels tall, this keeps its ends round

            Image fill = Picture("Progress Fill", "Bar_Fill", bar.transform, topLeft, Vector2.zero, Vector2.zero);
            fill.pixelsPerUnitMultiplier = bar.pixelsPerUnitMultiplier;
            fill.rectTransform.anchorMin = Vector2.zero;

            // The pivot is just above the finger tip, so the finger does not cover what it points at.
            RectTransform hand = Picture("Tutorial Hand", "Tutorial_Hand", canvasObject.transform, Vector2.zero, Vector2.zero, new Vector2(60f, 72f)).rectTransform;
            hand.pivot = new Vector2(0.28f, 1.1f);
            var tutorial = canvasObject.AddComponent<TutorialHand>();
            Connect(tutorial, "board", levelBoard);
            Connect(tutorial, "boardCamera", camera);
            Connect(tutorial, "hand", hand);

            var center = new Vector2(0.5f, 0.5f);
            RectTransform pauseScreen = Rect("Pause Screen", canvasObject.transform);
            Stretch(pauseScreen, 0f, 0f);
            pauseScreen.gameObject.AddComponent<Image>().color = new Color32(0x2A, 0x1C, 0x14, 0x99);
            Image pausePanel = Picture("Pause Panel", "Panel_Cream", pauseScreen, center, Vector2.zero, new Vector2(272f, 268f));
            Picture("Ant", "Ant_Pause_White", pausePanel.transform, top, new Vector2(0f, 142f), new Vector2(150f, 180f));
            Image resume = Picture("Resume Button", "Btn_Orange", pausePanel.transform, bottom, new Vector2(0f, 168f), new Vector2(222f, 68f));
            Picture("Icon", "Icon_Play_White", resume.transform, center, new Vector2(0f, 3f), new Vector2(46f, 46f));
            Image home = IconButton("Home Button", "Icon_Home", pausePanel.transform, bottom, new Vector2(-58f, 104f), new Vector2(106f, 52f));
            Image pauseRestart = IconButton("Pause Restart Button", "Icon_Restart", pausePanel.transform, bottom, new Vector2(58f, 104f), new Vector2(106f, 52f));
            AudioToggles toggles = AddAudioToggles(pausePanel.transform, bottom, 30f, 106f, 58f);
            pauseScreen.gameObject.SetActive(false);

            RectTransform winScreen = Rect("Win Screen", canvasObject.transform);
            Stretch(winScreen, 0f, 0f);
            winScreen.gameObject.AddComponent<Image>().color = new Color32(0x2A, 0x1C, 0x14, 0x99);
            Image panel = Picture("Win Panel", "Panel_Cream", winScreen, center, Vector2.zero, new Vector2(300f, 242f));
            TMP_Text winLabel = Label("Level Clear!", panel.transform, new Vector2(0f, -32f), new Vector2(270f, 44f), 34f);
            Picture("Coin", "Icon_Coin", panel.transform, top, new Vector2(-32f, -86f), new Vector2(40f, 40f));
            TMP_Text reward = Label("+20", panel.transform, new Vector2(30f, -88f), new Vector2(80f, 36f), 28f);
            Image next = Picture("Next Button", "Btn_Orange", panel.transform, bottom, new Vector2(0f, 34f), new Vector2(180f, 64f));
            Picture("Icon", "Icon_Next_White", next.transform, center, new Vector2(0f, 3f), new Vector2(40f, 40f));
            winScreen.gameObject.SetActive(false);

            // Taller than the win window: sad ants on the top edge, progress, a big undo button and a small restart button.
            RectTransform stuckScreen = Rect("Stuck Screen", canvasObject.transform);
            Stretch(stuckScreen, 0f, 0f);
            stuckScreen.gameObject.AddComponent<Image>().color = new Color32(0x2A, 0x1C, 0x14, 0x99);
            Image stuckPanel = Picture("Stuck Panel", "Panel_Cream", stuckScreen, center, Vector2.zero, new Vector2(326f, 310f));
            Picture("Ant Left", "Ant_Sad_Yellow", stuckPanel.transform, top, new Vector2(-84f, 50f), new Vector2(100f, 120f));
            Picture("Ant Right", "Ant_Sad_Red", stuckPanel.transform, top, new Vector2(84f, 50f), new Vector2(100f, 120f));
            Picture("Ant Middle", "Ant_Sad_Blue", stuckPanel.transform, top, new Vector2(0f, 82f), new Vector2(130f, 156f));
            TMP_Text stuckLabel = Label("55%", stuckPanel.transform, new Vector2(0f, -72f), new Vector2(200f, 34f), 28f);
            Image stuckBar = Picture("Progress Back", "Bar_Back", stuckPanel.transform, top, new Vector2(0f, -112f), new Vector2(246f, 18f));
            stuckBar.pixelsPerUnitMultiplier = 80f / (18f * UiScale);
            Image stuckFill = Picture("Progress Fill", "Bar_Fill", stuckBar.transform, topLeft, Vector2.zero, Vector2.zero);
            stuckFill.pixelsPerUnitMultiplier = stuckBar.pixelsPerUnitMultiplier;
            stuckFill.rectTransform.anchorMin = Vector2.zero;
            // The row stays centered when the golden ants cannot help and their button is hidden.
            RectTransform stuckRow = Rect("Buttons", stuckPanel.transform);
            Place(stuckRow, bottom, new Vector2(0f, 94f), new Vector2(290f, 68f));
            var stuckLayout = stuckRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            stuckLayout.spacing = 10f * UiScale;
            stuckLayout.childAlignment = TextAnchor.MiddleCenter;
            stuckLayout.childControlWidth = stuckLayout.childControlHeight = false;
            stuckLayout.childForceExpandWidth = stuckLayout.childForceExpandHeight = false;
            Image stuckUndo = PriceButton("Stuck Undo Button", "Btn_Orange", "Icon_Undo_White", stuckRow, center, Vector2.zero, new Vector2(140f, 68f), 42f, Color.white, out PriceTag stuckUndoPrice);
            Image stuckGolden = PriceButton("Stuck Golden Ant Button", "Btn_Blue", "Icon_GoldenAnt", stuckRow, center, Vector2.zero, new Vector2(140f, 68f), 56f, Color.white, out PriceTag stuckGoldenPrice);
            Image stuckRestart = LifeButton("Stuck Restart Button", "Icon_Restart", stuckPanel.transform, new Vector2(0f, 30f), new Vector2(140f, 52f));
            stuckScreen.gameObject.SetActive(false);

            // Below the level title and above all windows, only for a moment.
            RectTransform noticeArea = Rect("Coin Notice Area", canvasObject.transform);
            Stretch(noticeArea, 0f, 0f);
            noticeArea.gameObject.AddComponent<SafeAreaRoot>();
            Image coinPill = Pill("Coins", "Icon_Coin", noticeArea, top, new Vector2(4f, -64f), 92f);
            CoinDisplay coins = AddCoinDisplay(coinPill, PillLabel("200", coinPill.transform, 18f, 68f));
            coinPill.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;

            Connect(hud, "coinNotice", coinPill.gameObject.AddComponent<Toast>());
            Connect(hud, "pauseScreen", pauseScreen.gameObject);
            Connect(hud, "pausePanel", pausePanel.rectTransform);
            Connect(hud, "stuckScreen", stuckScreen.gameObject);
            Connect(hud, "stuckPanel", stuckPanel.rectTransform);
            Connect(hud, "stuckLabel", stuckLabel);
            Connect(hud, "stuckFill", stuckFill.rectTransform);
            Connect(hud, "levelLabel", AddText(label, "level_title"));
            Connect(hud, "progressFill", fill.rectTransform);
            Connect(hud, "undoButton", undo.gameObject.AddComponent<CanvasGroup>());
            Connect(hud, "winScreen", winScreen.gameObject);
            Connect(hud, "winPanel", panel.rectTransform);
            Connect(hud, "winReward", reward);
            Connect(hud, "undoPrice", undoPrice);
            Connect(hud, "goldenAntButton", golden.gameObject.AddComponent<CanvasGroup>());
            Connect(hud, "goldenAntPrice", goldenPrice);
            Connect(hud, "coins", coins);
            Connect(hud, "stuckButtons", stuckRow.gameObject);
            Connect(hud, "stuckUndoPrice", stuckUndoPrice);
            Connect(hud, "stuckGoldenAntButton", stuckGolden.gameObject);
            Connect(hud, "stuckGoldenAntPrice", stuckGoldenPrice);
            AddText(winLabel, "level_clear");

            var flow = new GameObject("Game Flow").AddComponent<GameFlow>();
            Connect(flow, "levels", GetLevels());
            Connect(flow, "board", levelBoard);
            Connect(flow, "hud", hud);
            Connect(flow, "restartButton", restart);
            Connect(flow, "undoButton", undo);
            Connect(flow, "goldenAntButton", golden);
            Connect(flow, "economy", GetEconomy());
            Connect(flow, "giveUpWindow", AddGiveUpWindow(canvasObject.transform));
            Connect(flow, "buyWindow", AddBuyWindow(canvasObject.transform));
            Connect(flow, "tutorialHand", tutorial);
            Connect(flow, "livesWindow", AddLivesWindow(canvasObject.transform));
            Connect(flow, "nextButton", AddButton(next));
            Connect(flow, "stuckUndoButton", AddButton(stuckUndo));
            Connect(flow, "stuckGoldenAntButton", AddButton(stuckGolden));
            Connect(flow, "stuckRestartButton", AddButton(stuckRestart));
            Connect(flow, "pauseButton", AddButton(pause));
            Connect(flow, "resumeButton", AddButton(resume));
            Connect(flow, "pauseRestartButton", AddButton(pauseRestart));
            Connect(flow, "homeButton", AddButton(home));
            Connect(flow, "audioToggles", toggles);

            var board = camera.gameObject.AddComponent<BoardCamera>();
            Connect(board, "playArea", playArea);

            // Starting position for a 1080x1920 screen. BoardCamera adjusts it to the real screen in Play mode.
            board.Fit(camera, new Rect(0f, 66f * UiScale, 1080f, 1920f - 134f * UiScale), new Vector2(1080f, 1920f));
        }

        internal static GameObject AddCanvas(string name)
        {
            var canvasObject = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            SetUpScaler(canvasObject.GetComponent<CanvasScaler>());

            var events = new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            AssignInput(events.GetComponent<InputSystemUIInputModule>());
            return canvasObject;
        }

        private static void SetUpScaler(CanvasScaler scaler)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        // The project's own input file. The built-in default actions stop working when a second scene is built.
        private static void AssignInput(InputSystemUIInputModule module)
        {
            const string path = "Assets/InputSystem_Actions.inputactions";
            var actions = new Dictionary<string, InputActionReference>();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is InputActionReference reference) actions[reference.name] = reference;

            module.actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
            module.point = actions["UI/Point"];
            module.leftClick = actions["UI/Click"];
            module.rightClick = actions["UI/RightClick"];
            module.middleClick = actions["UI/MiddleClick"];
            module.scrollWheel = actions["UI/ScrollWheel"];
            module.move = actions["UI/Navigate"];
            module.submit = actions["UI/Submit"];
            module.cancel = actions["UI/Cancel"];
        }

        internal static TextTable GetTextTable()
        {
            TextTable table = LoadOrCreate<TextTable>("TextTable", null);
            var data = new SerializedObject(table);
            SerializedProperty entries = data.FindProperty("entries");
            AddEntry(entries, "level_title", "Level {0}", "關卡 {0}", "关卡 {0}", "レベル {0}");
            AddEntry(entries, "level_clear", "Level Clear!", "過關！", "过关！", "クリア！");
            AddEntry(entries, "coming_soon", "Coming soon!", "敬請期待！", "敬请期待！", "近日公開！");
            AddEntry(entries, "shop", "Shop", "商店", "商店", "ショップ");
            AddEntry(entries, "season_pass", "Season Pass", "賽季通行證", "赛季通行证", "シーズンパス");
            AddEntry(entries, "ranking", "Ranking", "排行榜", "排行榜", "ランキング");
            AddEntry(entries, "settings", "Settings", "設定", "设置", "設定");
            AddEntry(entries, "tip_refill", "Carry one pile away and a new one grows!", "搬走一堆，後面就會長出新的！", "搬走一堆，后面就会长出新的！", "1山運ぶと、新しい山が出てくるよ！");
            AddEntry(entries, "tip_white", "A new color! White ants carry sugar.", "新顏色！白螞蟻搬方糖。", "新颜色！白蚂蚁搬方糖。", "新しい色！白いアリは角砂糖を運ぶよ。");
            AddEntry(entries, "tip_huge", "A giant strawberry needs 2 red squads at once.", "巨大草莓要 2 隊紅螞蟻一起搬。", "最大的食物要 2 队红蚂蚁一起搬。", "巨大イチゴは赤いアリ2組で運ぼう。");
            AddEntry(entries, "tip_honey", "Honey is sticky! Bridges it crosses can't be taken back.", "蜂蜜很黏！搬過的橋收不回來。", "蜂蜜很粘！搬过的桥收不回来。", "ハチミツはベタベタ！通った橋は戻せないよ。");
            AddEntry(entries, "tip_lost", "Lost ants! Reach them with a bridge and keep a spot free.", "迷路的螞蟻！橋搭到了，留個空位，牠們就會加入。", "迷路的蚂蚁！桥搭到了，留个空位，它们就会加入。", "迷子のアリ！橋をかけて場所を空けると、仲間になるよ。");
            AddEntry(entries, "tip_mystery", "What color is it? The box comes off at the front of the line.", "什麼顏色？走到最前面，紙箱才會打開。", "什么颜色？走到最前面，纸箱才会打开。", "何色かな？先頭に来ると箱がはずれるよ。");
            AddEntry(entries, "tip_queen", "Bring all the food home and keep every bridge up. Then the queen can move!", "食物搬完，而且每座橋都搭著，女王才能搬家！", "食物搬完，而且每座桥都搭着，女王才能搬家！", "食べ物を全部運んで、橋を全部かけると、女王が引っ越せるよ！");
            AddEntry(entries, "tip_frog", "A frog blocks the bridge! Carry the food it wants and it hops away.", "青蛙擋住橋了！把牠想吃的食物搬給牠，牠就會讓開。", "青蛙挡住桥了！把它想吃的食物搬给它，它就会让开。", "カエルがじゃま！食べたい物を運ぶと、どいてくれるよ。");
            AddEntry(entries, "tip_golden", "Golden ants only build bridges and bring one extra spot. First time free!", "強力螞蟻來幫忙！只會搭橋，還會多一個空位。第一次免費！", "强力蚂蚁来帮忙！只会搭桥，还会多一个空位。第一次免费！", "助っ人アリは橋専門！場所も1つ増えるよ。初回無料！");
            AddEntry(entries, "give_up", "Give up? You lose 1 life.", "放棄這一關？會少 1 個生命", "放弃这一关？会少 1 个生命", "あきらめる？ライフが1つ減るよ");
            data.ApplyModifiedPropertiesWithoutUndo();
            return table;
        }

        // Only fills what is still empty, so texts changed in the Inspector are safe.
        private static void AddEntry(SerializedProperty entries, string key, string english, string traditional, string simplified, string japanese)
        {
            SerializedProperty entry = null;
            for (int i = 0; i < entries.arraySize && entry == null; i++)
                if (entries.GetArrayElementAtIndex(i).FindPropertyRelative("key").stringValue == key) entry = entries.GetArrayElementAtIndex(i);

            if (entry == null)
            {
                entries.arraySize++;
                entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
                foreach (string field in new[] { "english", "traditionalChinese", "simplifiedChinese", "japanese" }) entry.FindPropertyRelative(field).stringValue = "";
                entry.FindPropertyRelative("key").stringValue = key;
            }

            Fill("english", english);
            Fill("traditionalChinese", traditional);
            Fill("simplifiedChinese", simplified);
            Fill("japanese", japanese);

            void Fill(string field, string text)
            {
                SerializedProperty value = entry.FindPropertyRelative(field);
                if (value.stringValue.Length == 0) value.stringValue = text;
            }
        }

        internal static TextLabel AddText(TMP_Text label, string key)
        {
            var text = label.gameObject.AddComponent<TextLabel>();
            var data = new SerializedObject(text);
            data.FindProperty("textTable").objectReferenceValue = GetTextTable();
            data.FindProperty("key").stringValue = key;
            data.ApplyModifiedPropertiesWithoutUndo();
            return text;
        }

        // ---------- Sound ----------

        internal static void AddAudio() => Connect(new GameObject("Game Audio").AddComponent<GameAudio>(), "sounds", GetSounds());

        private static SoundList GetSounds()
        {
            SoundList sounds = LoadOrCreate<SoundList>("SoundList", data => data.FindProperty("music").objectReferenceValue = Clip("Bgm_Placeholder"));
            var soundData = new SerializedObject(sounds);
            SerializedProperty list = soundData.FindProperty("sounds");
            string[] names = System.Enum.GetNames(typeof(SoundId));
            for (int i = list.arraySize; i < names.Length; i++) // only the sounds that are not in the list yet
            {
                list.arraySize++;
                SerializedProperty sound = list.GetArrayElementAtIndex(i);
                sound.FindPropertyRelative("id").enumValueIndex = i;
                sound.FindPropertyRelative("clip").objectReferenceValue = Clip("Sfx_" + names[i]);
                sound.FindPropertyRelative("volume").floatValue = 0.8f;
                sound.FindPropertyRelative("pitchChange").floatValue = i is (int)SoundId.Win or (int)SoundId.Stuck or (int)SoundId.Rescue ? 0f : 0.05f;
                sound.FindPropertyRelative("minInterval").floatValue = 0.05f;
            }

            soundData.ApplyModifiedPropertiesWithoutUndo();
            return sounds;
        }

        private static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Art/Audio/" + name + ".wav");

        /// <summary>The music and sound buttons, next to each other.</summary>
        internal static AudioToggles AddAudioToggles(Transform parent, Vector2 anchor, float y, float width, float height)
        {
            RectTransform row = Rect("Audio Toggles", parent);
            Place(row, anchor, new Vector2(0f, y), new Vector2(width * 2f + 10f, height));
            Vector2 left = new(0f, 0.5f), right = new(1f, 0.5f);
            ToggleButton music = AddToggle(Picture("Music Button", "Btn_Green", row, left, Vector2.zero, new Vector2(width, height)), "Icon_Music_White", "Icon_Music_Off");
            ToggleButton sound = AddToggle(Picture("Sound Button", "Btn_Green", row, right, Vector2.zero, new Vector2(width, height)), "Icon_Sound_White", "Icon_Sound_Off");
            var toggles = row.gameObject.AddComponent<AudioToggles>();
            Connect(toggles, "musicButton", music);
            Connect(toggles, "soundButton", sound);
            return toggles;
        }

        // ---------- Lives and coins ----------

        /// <summary>Dark bar with a picture that hangs over its left end.</summary>
        internal static Image Pill(string name, string icon, Transform parent, Vector2 anchor, Vector2 position, float width)
        {
            Image back = Picture(name, "Bar_Back", parent, anchor, position, new Vector2(width, 34f));
            back.pixelsPerUnitMultiplier = 80f / (34f * UiScale);
            back.color = new Color32(0x50, 0x3A, 0x2C, 0xE6);
            Picture("Icon", icon, back.transform, new Vector2(0f, 0.5f), new Vector2(-8f, 0f), new Vector2(38f, 38f));
            return back;
        }

        /// <summary>White text in a pill, starting this far behind the picture.</summary>
        internal static TMP_Text PillLabel(string text, Transform pill, float x, float width, float fontSize = 19f)
        {
            TMP_Text label = Label(text, pill, Vector2.zero, Vector2.zero, fontSize);
            Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(x + 8f, 0f), new Vector2(width, 28f));
            label.color = Color.white;
            return label;
        }

        internal static LivesDisplay AddLivesDisplay(Component target, TMP_Text count, TMP_Text timer, Image back, float widthWithoutTimer, float heightWithoutTimer = 34f)
        {
            var display = target.gameObject.AddComponent<LivesDisplay>();
            Connect(display, "countLabel", count);
            Connect(display, "timerLabel", timer);
            Connect(display, "back", back.rectTransform);
            var data = new SerializedObject(display);
            data.FindProperty("sizeWithTimer").vector2Value = back.rectTransform.sizeDelta;
            data.FindProperty("sizeWithoutTimer").vector2Value = new Vector2(widthWithoutTimer, heightWithoutTimer) * UiScale;
            data.ApplyModifiedPropertiesWithoutUndo();
            return display;
        }

        internal static CoinDisplay AddCoinDisplay(Component target, TMP_Text label)
        {
            var display = target.gameObject.AddComponent<CoinDisplay>();
            Connect(display, "label", label);
            return display;
        }

        // A picture on the left, the price on the right.
        private static Image PriceButton(string name, string back, string icon, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, float iconSize, Color textColor, out PriceTag price)
        {
            var center = new Vector2(0.5f, 0.5f);
            Image button = Picture(name, back, parent, anchor, position, size);
            Picture("Icon", icon, button.transform, center, new Vector2(size.x * -0.25f, 3f), new Vector2(iconSize, iconSize));

            // The coin and the number sit next to each other; without the coin the number moves to the middle.
            RectTransform tag = Rect("Price", button.transform);
            Place(tag, center, new Vector2(size.x * 0.2f, 3f), new Vector2(size.x * 0.56f, 28f));
            var layout = tag.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 3f * UiScale;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            Image coin = Picture("Coin", "Icon_Coin", tag, center, Vector2.zero, new Vector2(22f, 22f));
            var coinSize = coin.gameObject.AddComponent<LayoutElement>();
            coinSize.minWidth = coinSize.preferredWidth = 22f * UiScale;
            TMP_Text label = Label("10", tag, Vector2.zero, new Vector2(30f, 24f), 18f);
            label.color = textColor;
            label.textWrappingMode = TextWrappingModes.NoWrap;

            price = button.gameObject.AddComponent<PriceTag>();
            Connect(price, "coin", coin.gameObject);
            Connect(price, "label", label);
            var data = new SerializedObject(price);
            data.FindProperty("normalColor").colorValue = textColor;
            data.FindProperty("tooExpensiveColor").colorValue = textColor == Color.white ? new Color32(0xFF, 0xC4, 0xB8, 0xFF) : new Color32(0xE0, 0x35, 0x28, 0xFF);
            data.ApplyModifiedPropertiesWithoutUndo();
            return button;
        }

        // A white button that says it costs one life.
        private static Image LifeButton(string name, string icon, Transform parent, Vector2 position, Vector2 size)
        {
            var center = new Vector2(0.5f, 0.5f);
            Image button = Picture(name, "Btn_White", parent, new Vector2(0.5f, 0f), position, size);
            Picture("Icon", icon, button.transform, center, new Vector2(-36f, 3f), new Vector2(36f, 36f));
            Picture("Heart", "Icon_HeartBroken", button.transform, center, new Vector2(10f, 3f), new Vector2(30f, 30f));
            TMP_Text label = Label("-1", button.transform, Vector2.zero, Vector2.zero, 19f);
            Place(label.rectTransform, center, new Vector2(42f, 3f), new Vector2(34f, 28f));
            return button;
        }

        private static GiveUpWindow AddGiveUpWindow(Transform canvas)
        {
            Vector2 top = new(0.5f, 1f), bottom = new(0.5f, 0f), center = new(0.5f, 0.5f);
            Image panel = AddWindow("Give Up", canvas, new Vector2(310f, 292f), out RectTransform screen);
            Picture("Heart", "Icon_HeartBroken", panel.transform, top, new Vector2(0f, 30f), new Vector2(96f, 96f));
            AddText(Label("Give up?", panel.transform, new Vector2(0f, -72f), new Vector2(286f, 62f), 20f), "give_up");
            Image keep = Picture("Keep Playing Button", "Btn_Orange", panel.transform, bottom, new Vector2(0f, 88f), new Vector2(206f, 60f));
            Picture("Icon", "Icon_Play_White", keep.transform, center, new Vector2(0f, 3f), new Vector2(42f, 42f));
            Image giveUp = Picture("Give Up Button", "Btn_White", panel.transform, bottom, new Vector2(0f, 26f), new Vector2(140f, 50f));
            Picture("Heart", "Icon_HeartBroken", giveUp.transform, center, new Vector2(-18f, 3f), new Vector2(32f, 32f));
            TMP_Text minus = Label("-1", giveUp.transform, Vector2.zero, Vector2.zero, 20f);
            Place(minus.rectTransform, center, new Vector2(20f, 3f), new Vector2(36f, 28f));

            var window = canvas.gameObject.AddComponent<GiveUpWindow>();
            Connect(window, "screen", screen.gameObject);
            Connect(window, "panel", panel.rectTransform);
            Connect(window, "keepPlayingButton", AddButton(keep));
            Connect(window, "giveUpButton", AddButton(giveUp));
            screen.gameObject.SetActive(false);
            return window;
        }

        /// <summary>Used on Home and in the game.</summary>
        internal static LivesWindow AddLivesWindow(Transform canvas)
        {
            Vector2 top = new(0.5f, 1f), bottom = new(0.5f, 0f), center = new(0.5f, 0.5f);
            Image panel = AddWindow("Lives", canvas, new Vector2(300f, 272f), out RectTransform screen);
            Image heart = Picture("Heart", "Icon_Heart", panel.transform, top, new Vector2(0f, 44f), new Vector2(128f, 128f));
            TMP_Text count = Label("5", heart.transform, new Vector2(0f, -32f), new Vector2(90f, 56f), 44f);
            count.color = Color.white;
            TMP_Text timer = Label("6:59", panel.transform, new Vector2(0f, -90f), new Vector2(180f, 42f), 32f);
            Image coinPill = Pill("Coins", "Icon_Coin", panel.transform, bottom, new Vector2(8f, 100f), 92f);
            CoinDisplay coins = AddCoinDisplay(coinPill, PillLabel("200", coinPill.transform, 18f, 68f));
            Image buy = PriceButton("Buy Life Button", "Btn_Orange", "Icon_Heart", panel.transform, bottom, new Vector2(0f, 24f), new Vector2(190f, 66f), 44f, Color.white, out PriceTag price);
            TMP_Text one = Label("+1", buy.transform, Vector2.zero, Vector2.zero, 18f);
            Place(one.rectTransform, center, new Vector2(-47f, 4f), new Vector2(40f, 28f));
            one.color = Color.white;
            Image close = Picture("Close Button", "Btn_Orange", panel.transform, new Vector2(1f, 1f), new Vector2(12f, 14f), new Vector2(48f, 50f));
            Picture("Icon", "Icon_Close_White", close.transform, center, new Vector2(0f, 3f), new Vector2(34f, 34f));

            var window = canvas.gameObject.AddComponent<LivesWindow>();
            Connect(window, "screen", screen.gameObject);
            Connect(window, "panel", panel.rectTransform);
            Connect(window, "lives", AddLivesDisplay(panel, count, timer, panel, 300f, 226f));
            Connect(window, "coins", coins);
            Connect(window, "buyButton", AddButton(buy));
            Connect(window, "price", price);
            Connect(window, "closeButton", AddButton(close));
            Connect(window, "economy", GetEconomy());
            screen.gameObject.SetActive(false);
            return window;
        }

        private static BuyWindow AddBuyWindow(Transform canvas)
        {
            Vector2 top = new(0.5f, 1f), bottom = new(0.5f, 0f), center = new(0.5f, 0.5f);
            Image panel = AddWindow("Buy", canvas, new Vector2(310f, 338f), out RectTransform screen);
            Image picture = Picture("Picture", "Tip_Golden", panel.transform, top, new Vector2(0f, -28f), new Vector2(260f, 156f));
            Image coinPill = Pill("Coins", "Icon_Coin", panel.transform, bottom, new Vector2(8f, 104f), 92f);
            CoinDisplay coins = AddCoinDisplay(coinPill, PillLabel("200", coinPill.transform, 18f, 68f));
            Image buy = PriceButton("Buy Button", "Btn_Orange", "Icon_Plus_White", panel.transform, bottom, new Vector2(0f, 24f), new Vector2(190f, 66f), 34f, Color.white, out PriceTag price);
            Image close = Picture("Close Button", "Btn_Orange", panel.transform, new Vector2(1f, 1f), new Vector2(12f, 14f), new Vector2(48f, 50f));
            Picture("Icon", "Icon_Close_White", close.transform, center, new Vector2(0f, 3f), new Vector2(34f, 34f));

            var window = canvas.gameObject.AddComponent<BuyWindow>();
            Connect(window, "screen", screen.gameObject);
            Connect(window, "panel", panel.rectTransform);
            Connect(window, "picture", picture);
            Connect(window, "coins", coins);
            Connect(window, "buyButton", AddButton(buy));
            Connect(window, "priceTag", price);
            Connect(window, "closeButton", AddButton(close));
            screen.gameObject.SetActive(false);
            return window;
        }

        // A dark screen that blocks taps, with a cream panel in the middle.
        private static Image AddWindow(string name, Transform canvas, Vector2 size, out RectTransform screen)
        {
            screen = Rect(name + " Screen", canvas);
            Stretch(screen, 0f, 0f);
            screen.gameObject.AddComponent<Image>().color = new Color32(0x2A, 0x1C, 0x14, 0x99);
            return Picture(name + " Panel", "Panel_Cream", screen, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        }

        internal static ToggleButton AddToggle(Image back, string iconOn = null, string iconOff = null)
        {
            AddButton(back);
            var toggle = back.gameObject.AddComponent<ToggleButton>();
            Connect(toggle, "back", back);
            Connect(toggle, "backOn", Sprite("Btn_Green"));
            Connect(toggle, "backOff", Sprite("Btn_White"));
            if (iconOn == null) return toggle;
            Connect(toggle, "icon", Picture("Icon", iconOn, back.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), new Vector2(42f, 42f)));
            Connect(toggle, "iconOn", Sprite(iconOn));
            Connect(toggle, "iconOff", Sprite(iconOff));
            return toggle;
        }

        internal static void Connect(Object target, string field, Object value)
        {
            var data = new SerializedObject(target);
            data.FindProperty(field).objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        // Models face +Z, so a half turn makes them face the camera.
        internal static Transform Model(string model, Transform parent, Vector3 position, float pitch = 0f, float yaw = 0f, float scale = 1f)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Models + model + ".fbx");
            Transform instance = ((GameObject)PrefabUtility.InstantiatePrefab(asset, parent)).transform;
            instance.SetPositionAndRotation(position, Quaternion.Euler(pitch, 180f + yaw, 0f));
            instance.localScale = Vector3.one * scale;
            return instance;
        }

        internal static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Ui + name + ".png");

        internal static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        internal static void Stretch(RectTransform rect, float topSpace, float bottomSpace)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(0f, bottomSpace * UiScale);
            rect.offsetMax = new Vector2(0f, -topSpace * UiScale);
        }

        // Position and size use the design's units.
        internal static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position * UiScale;
            rect.sizeDelta = size * UiScale;
        }

        internal static Image Picture(string name, string sprite, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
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

        internal static Image IconButton(string name, string icon, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            Image back = Picture(name, "Btn_White", parent, anchor, position, size);
            Picture("Icon", icon, back.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), new Vector2(36f, 36f));
            return back;
        }

        internal static Button AddButton(Image image)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.disabledColor = Color.white; // LevelHud fades the whole button instead
            button.colors = colors;
            button.gameObject.AddComponent<ButtonSound>();
            return button;
        }

        // The text here is only a preview. AddText connects it to the text table.
        internal static TMP_Text Label(string text, Transform parent, Vector2 position, Vector2 size, float fontSize)
        {
            RectTransform rect = Rect("Label", parent);
            Place(rect, new Vector2(0.5f, 1f), position, size);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = fontSize * UiScale;
            label.font = FontBuilder.Load("RoundedTC");
            label.alignment = TextAlignmentOptions.Center;
            label.color = Ink;
            label.raycastTarget = false;
            return label;
        }
    }
}
