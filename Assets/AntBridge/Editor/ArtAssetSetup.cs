using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace AntBridge.EditorTools
{
    /// <summary>
    /// One-click setup for everything in Assets/AntBridge/Art.
    /// Run it again whenever a model or image is added or replaced.
    /// </summary>
    public static class ArtAssetSetup
    {
        private const string Root = "Assets/AntBridge/";
        private const string Models = Root + "Art/Models/";
        private const string Ui = Root + "Art/UI/";
        private const string Audio = Root + "Art/Audio/";
        private const string PalettePath = Root + "Art/Materials/AntBridge_Palette.png";
        private const string MaterialPath = Root + "Art/Materials/AntBridge_Palette.mat";
        private const string PreviewControllerPath = Root + "Art/Animations/Ant_Preview.controller";
        private const string PreviewScenePath = Root + "Scenes/ArtPreview.unity";
        private const string AnimationFile = "Ant_Animations";

        // The design leans characters back a little so the steep camera can see their faces.
        private const float LeanBack = 24f;

        // Order in which the preview scene plays the ant animations.
        private static readonly string[] ClipOrder = { "Idle", "Walk", "CarryWalk", "Bridge", "Cheer" };

        [MenuItem("Ant Bridge/Art/1. Set Up Art Assets")]
        public static void SetUpArtAssets()
        {
            Material material = SetUpPaletteMaterial();
            foreach (string path in FilesIn(Models, "*.fbx")) SetUpModel(path, material);
            foreach (string path in FilesIn(Ui, "*.png")) SetUpSprite(path);
            foreach (string path in FilesIn(Audio, "*.wav")) SetUpSound(path);
            AssetDatabase.SaveAssets();
            Debug.Log("[Ant Bridge] Art assets are set up.");
        }

        [MenuItem("Ant Bridge/Art/2. Rebuild Art Preview Scene")]
        public static void BuildPreviewScene()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AnimatorController controller = BuildPreviewController();
            Camera camera = AddCameraAndLight();

            Transform world = new GameObject("World").transform;
            Place("Env_Water", world, new Vector3(0f, 0f, 4f));
            Place("Env_Shore", world, new Vector3(0f, 0f, -1f));
            Place("Env_Island_Grass", world, new Vector3(0f, 0f, 3f));
            Place("Env_Wave", world, new Vector3(-2.6f, 0f, 0.1f));
            Place("Env_Wave", world, new Vector3(2.9f, 0f, 6f));
            Place("Env_CupcakeHouse", world, new Vector3(3.2f, 0.86f, -2.6f), LeanBack);
            Place("Env_Tray_Slot", world, new Vector3(-2.9f, 0.86f, -5.2f));
            Place("Env_Tray_Lane", world, new Vector3(2.9f, 0.86f, -6.1f));

            const float grass = 0.9f;
            Place("Food_Blueberry", world, new Vector3(-3.4f, grass + 0.31f, 2.2f));
            Place("Food_Strawberry", world, new Vector3(-2.2f, grass + 0.42f, 2.2f));
            Place("Prop_Lollipop_Red", world, new Vector3(3.6f, grass, 3.8f));
            Place("Prop_Donut_Choco", world, new Vector3(-3.4f, grass + 0.2f, 3.9f));
            Place("Prop_Donut_Gold", world, new Vector3(-1.9f, grass + 0.2f, 3.9f));
            Place("Prop_Donut_Blue", world, new Vector3(-0.4f, grass + 0.2f, 3.9f));
            Place("Prop_Donut_Cream", world, new Vector3(1.1f, grass + 0.2f, 3.9f));

            string[] ants = { "Ant_Red", "Ant_Blue", "Ant_Yellow" };
            for (int i = 0; i < ants.Length; i++)
            {
                GameObject ant = Place(ants[i], world, new Vector3(-3.2f + i * 1.7f, 0.86f, -2.9f), LeanBack);
                ant.transform.localScale = Vector3.one * 1.35f;
                if (!ant.TryGetComponent(out Animator animator)) animator = ant.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
            }

            AddUiSamples(camera);
            Directory.CreateDirectory(Root + "Scenes");
            EditorSceneManager.SaveScene(scene, PreviewScenePath);
            Debug.Log("[Ant Bridge] Preview scene saved to " + PreviewScenePath);
        }

        private static string[] FilesIn(string folder, string pattern)
        {
            string[] files = Directory.GetFiles(folder, pattern);
            for (int i = 0; i < files.Length; i++) files[i] = files[i].Replace('\\', '/');
            return files;
        }

        private static Material SetUpPaletteMaterial()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(PalettePath);
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, MaterialPath);
            }

            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PalettePath));
            material.SetFloat("_Smoothness", 0.35f);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void SetUpModel(string path, Material material)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            bool isAnt = name.StartsWith("Ant_");
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);

            importer.bakeAxisConversion = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.isReadable = false;
            importer.animationType = isAnt ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.importAnimation = name == AnimationFile;

            if (name == AnimationFile)
            {
                ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
                foreach (ModelImporterClipAnimation clip in clips)
                {
                    clip.name = clip.takeName.Substring(clip.takeName.LastIndexOf('|') + 1);
                    clip.loopTime = true;
                }
                importer.clipAnimations = clips;
            }
            else
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "AntBridge_Palette"), material);
            }

            importer.SaveAndReimport();
        }

        private static void SetUpSprite(string path)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();

            importer.textureType = TextureImporterType.Sprite;
            importer.ReadTextureSettings(settings);
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.mipmapEnabled = false;
            settings.alphaIsTransparency = true;
            settings.spriteBorder = BorderFor(name);
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        // Music is long, so it is read from the file while it plays. Short sounds stay ready in memory.
        private static void SetUpSound(string path)
        {
            bool isMusic = Path.GetFileName(path).StartsWith("Bgm_");
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = isMusic ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = isMusic ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            settings.quality = 0.6f;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }

        // Stretchable images keep their round corners: left, bottom, right, top in pixels.
        private static Vector4 BorderFor(string name)
        {
            if (name.StartsWith("Btn_")) return new Vector4(80f, 104f, 80f, 80f);
            if (name.StartsWith("Panel_")) return new Vector4(144f, 176f, 144f, 144f);
            if (name.StartsWith("Bar_")) return new Vector4(39f, 39f, 39f, 39f);
            return Vector4.zero;
        }

        private static AnimatorController BuildPreviewController()
        {
            Directory.CreateDirectory(Root + "Art/Animations");
            AssetDatabase.DeleteAsset(PreviewControllerPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(PreviewControllerPath);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            var states = new AnimatorState[ClipOrder.Length];

            for (int i = 0; i < ClipOrder.Length; i++)
            {
                states[i] = machine.AddState(ClipOrder[i]);
                states[i].motion = LoadClip(ClipOrder[i]);
            }

            for (int i = 0; i < states.Length; i++)
            {
                AnimatorStateTransition next = states[i].AddTransition(states[(i + 1) % states.Length]);
                next.hasExitTime = true;
                next.exitTime = 2f / states[i].motion.averageDuration; // about 2 seconds each
                next.hasFixedDuration = true;
                next.duration = 0.15f;
            }

            return controller;
        }

        public static AnimationClip LoadClip(string clipName)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(Models + AnimationFile + ".fbx"))
                if (asset is AnimationClip clip && clip.name == clipName) return clip;
            throw new FileNotFoundException("Animation clip not found: " + clipName);
        }

        private static Camera AddCameraAndLight()
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(0x7F, 0xD6, 0xF5, 0xFF);
            camera.fieldOfView = 24f;
            camera.transform.rotation = Quaternion.Euler(56f, 0f, 0f);
            camera.transform.position = new Vector3(0f, 0.5f, -2.2f) - camera.transform.forward * 46f;

            AddSunAndAmbient();
            return camera;
        }

        public static void AddSunAndAmbient()
        {
            var light = new GameObject("Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color32(0xFF, 0xF6, 0xE6, 0xFF);
            light.intensity = 0.8f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.55f;
            light.transform.rotation = Quaternion.Euler(52f, -30f, 0f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.68f, 0.7f, 0.76f);
        }

        // Models face +Z after import. Turn them so that they face the camera.
        private static GameObject Place(string model, Transform parent, Vector3 position, float leanBack = 0f)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Models + model + ".fbx");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(-leanBack, 180f, 0f));
            return instance;
        }

        private static void AddUiSamples(Camera camera)
        {
            var canvasObject = new GameObject("UI Samples", typeof(Canvas), typeof(CanvasScaler));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 5f;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);

            AddImage(canvasObject.transform, "Panel_Cream", new Vector2(0f, 330f), new Vector2(1000f, 600f));
            string[] buttons = { "Btn_White", "Btn_Orange", "Btn_Blue", "Bar_Back", "Bar_Fill" };
            for (int i = 0; i < buttons.Length; i++)
                AddImage(canvasObject.transform, buttons[i], new Vector2(-380f + i * 190f, 535f), new Vector2(170f, i < 3 ? 110f : 30f));

            string[] rest =
            {
                "Icon_Pause", "Icon_Restart", "Icon_Undo", "Icon_Hint", "Icon_Home", "Icon_Arrow",
                "Icon_Next_White", "Icon_Play_White", "Marker_BridgeSite", "Marker_BridgeRecall", "Tutorial_Hand"
            };
            for (int i = 0; i < rest.Length; i++)
            {
                var position = new Vector2(-380f + i % 6 * 152f, 355f - i / 6 * 180f);
                if (rest[i].EndsWith("_White")) AddImage(canvasObject.transform, "Btn_Orange", position, new Vector2(130f, 130f));
                if (rest[i].StartsWith("Marker_")) AddImage(canvasObject.transform, "Btn_Blue", position, new Vector2(150f, 160f));
                AddImage(canvasObject.transform, rest[i], position, new Vector2(120f, 120f));
            }
        }

        private static void AddImage(Transform parent, string sprite, Vector2 position, Vector2 size)
        {
            var image = new GameObject(sprite, typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Ui + sprite + ".png");
            image.type = image.sprite.border == Vector4.zero ? Image.Type.Simple : Image.Type.Sliced;
            image.preserveAspect = image.type == Image.Type.Simple;
            image.pixelsPerUnitMultiplier = 1.5f;
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
