// Ocean Churn - one-click project setup.
// Runs automatically the first time the project is opened (when Assets/OceanChurn/Scenes/OceanChurn.unity doesn't exist),
// and any time from the menu: Ocean Churn > Build Game Scene.
// It imports the art as sprites, fills GameAssets, builds the scene + UI + prefabs, wires every
// reference, sets portrait player settings and adds the scene to the build list. Then press Play.
using System.IO;
using OceanChurn;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OceanChurn.EditorSetup
{
    [InitializeOnLoad]
    public static class OceanChurnSetup
    {
        // Everything this game owns lives under Assets/OceanChurn, so several games can share one Unity project.
        const string Root = "Assets/OceanChurn";
        const string ScenePath = Root + "/Scenes/OceanChurn.unity";
        const string AssetsPath = Root + "/Resources/OceanChurnAssets.asset";
        const string Art = Root + "/Art/";
        const string Aud = Root + "/Audio/";

        static OceanChurnSetup()
        {
            // Auto-run once on first import, after the editor has finished loading.
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
                if (File.Exists(ScenePath)) return;
                if (AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Art" }).Length == 0)
                {
                    Debug.Log("Ocean Churn: art not imported yet. Use Ocean Churn > Build Game Scene once importing finishes.");
                    return;
                }
                Build();
            };
        }

        [MenuItem("Ocean Churn/Build Game Scene")]
        public static void Build()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Ocean Churn", "Importing art...", 0.1f);
                ImportArt();
                ImportAudio();
                EditorUtility.DisplayProgressBar("Ocean Churn", "Filling GameAssets...", 0.35f);
                var assets = CreateGameAssets();
                EditorUtility.DisplayProgressBar("Ocean Churn", "Building scene...", 0.6f);
                bool firstGame = EditorBuildSettings.scenes.Length == 0;
                BuildScene(assets);
                // Player settings (name, icon, bundle id) are project-wide: only set them for the first game in a
                // project. In a shared project use the menu item "Ocean Churn/Use This Game's Player Settings".
                if (firstGame) ConfigurePlayer();
                Debug.Log("Ocean Churn: scene built at " + ScenePath + ". Press Play!");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        // ------------------------------------------------------------------ importing
        static readonly string[] NineSlice = { "panel", "panel_dark", "button" };

        static void ImportArt()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Art" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;
                string name = Path.GetFileNameWithoutExtension(path);
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = 100;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.filterMode = FilterMode.Bilinear;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.maxTextureSize = 2048;
                if (System.Array.IndexOf(NineSlice, name) >= 0) ti.spriteBorder = new Vector4(40, 40, 40, 40);
                ti.SaveAndReimport();
            }
        }

        static void ImportAudio()
        {
            var ai = AssetImporter.GetAtPath(Aud + "music_loop.wav") as AudioImporter;
            if (ai == null) return;
            var s = ai.defaultSampleSettings;
            s.loadType = AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.6f;
            ai.defaultSampleSettings = s;
            ai.SaveAndReimport();
        }

        static Sprite S(string name)
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");
            if (sp == null) Debug.LogWarning("Ocean Churn: missing sprite " + name);
            return sp;
        }

        static AudioClip C(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Aud + name + ".wav");

        static GameAssets CreateGameAssets()
        {
            if (!AssetDatabase.IsValidFolder(Root + "/Resources")) AssetDatabase.CreateFolder(Root, "Resources");
            var a = AssetDatabase.LoadAssetAtPath<GameAssets>(AssetsPath);
            if (a == null)
            {
                a = ScriptableObject.CreateInstance<GameAssets>();
                AssetDatabase.CreateAsset(a, AssetsPath);
            }
            a.uiFont = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/DejaVuSans-Bold.ttf");
            a.titleFont = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/DejaVuSerif-Bold.ttf");
            a.background = S("bg_ocean"); a.logo = S("logo");
            a.panel = S("panel"); a.panelDark = S("panel_dark"); a.button = S("button"); a.card = S("card");
            a.reelWindow = S("reel_window"); a.payline = S("payline");
            a.symbols = new Sprite[GameData.Symbols.Length];
            for (int i = 0; i < a.symbols.Length; i++) a.symbols[i] = S("sym_" + i);
            a.mandara = S("mandara"); a.rope = S("rope"); a.nectar = S("nectar");
            a.venomOn = S("venom_on"); a.venomOff = S("venom_off");
            a.particle = S("particle"); a.sparkle = S("sparkle"); a.bubble = S("bubble");
            a.horse = S("icon_horse"); a.tree = S("icon_tree"); a.tortoise = S("icon_tortoise");
            a.boonIcons = new Sprite[GameData.Boons.Length];
            for (int i = 0; i < GameData.Boons.Length; i++) a.boonIcons[i] = S(GameData.Boons[i].icon);
            a.treasureIcons = new Sprite[GameData.Tides.Length];
            for (int i = 0; i < GameData.Tides.Length; i++) a.treasureIcons[i] = S(GameData.Tides[i].icon);
            a.churn = C("churn"); a.reelTick = C("reel_tick"); a.reelStop = C("reel_stop"); a.click = C("click");
            a.coin = C("coin"); a.pair = C("pair"); a.triple = C("triple"); a.bank = C("bank"); a.poison = C("poison");
            a.halahala = C("halahala"); a.shield = C("shield"); a.boon = C("boon"); a.combo = C("combo");
            a.win = C("win"); a.lose = C("lose"); a.levelUp = C("levelup"); a.jackpot = C("jackpot"); a.music = C("music_loop");
            EditorUtility.SetDirty(a);
            AssetDatabase.SaveAssets();
            return a;
        }

        // ------------------------------------------------------------------ scene
        static void BuildScene(GameAssets assets)
        {
            if (!AssetDatabase.IsValidFolder(Root + "/Scenes")) AssetDatabase.CreateFolder(Root, "Scenes");
            if (!AssetDatabase.IsValidFolder(Root + "/Prefabs")) AssetDatabase.CreateFolder(Root, "Prefabs");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            var cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(22, 26, 70, 255);
            camGO.transform.position = new Vector3(0, 0, -10);

            var canvasGO = new GameObject("Canvas", typeof(RectTransform));
            canvasGO.layer = 5;
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // whole 1080x1920 layout always visible
            scaler.referencePixelsPerUnit = 100;
            canvasGO.AddComponent<GraphicRaycaster>();

            var esGO = new GameObject("EventSystem");
            esGO.AddComponent<EventSystem>();
#if OCEAN_CHURN_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            esGO.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            esGO.AddComponent<StandaloneInputModule>();
#endif

            var audioGO = new GameObject("Audio");
            var am = audioGO.AddComponent<AudioManager>();
            am.sfx = audioGO.AddComponent<AudioSource>();
            am.music = audioGO.AddComponent<AudioSource>();
            am.sfx.playOnAwake = false;
            am.music.playOnAwake = false;
            am.music.loop = true;
            am.assets = assets;

            UIRefs ui = UIBuilder.Build(canvas, assets);

            var gcGO = new GameObject("GameController");
            var juice = gcGO.AddComponent<Juice>();
            juice.assets = assets;
            juice.fxLayer = ui.fxLayer;
            juice.shakeTarget = ui.root;
            var gc = gcGO.AddComponent<GameController>();
            gc.assets = assets;
            gc.ui = ui;
            gc.juice = juice;
            gc.audioManager = am;

            SavePrefabs(assets);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild(ScenePath);
            AssetDatabase.Refresh();
        }

        /// <summary>Saves a reel and a boon card as prefabs for reuse in new screens.</summary>
        static void SavePrefabs(GameAssets assets)
        {
            var tmp = new GameObject("PrefabTemp", typeof(RectTransform));
            var reel = UIBuilder.BuildReel((RectTransform)tmp.transform, "Reel", Vector2.zero);
            reel.Init(assets);
            reel.SetSymbol(Sym.Amrita);
            PrefabUtility.SaveAsPrefabAsset(reel.gameObject, Root + "/Prefabs/Reel.prefab");
            var card = UIBuilder.BuildBoon((RectTransform)tmp.transform, "BoonCard", new Vector2(300, 430), true);
            card.icon.sprite = assets.boonIcons[0];
            PrefabUtility.SaveAsPrefabAsset(card.gameObject, Root + "/Prefabs/BoonCard.prefab");
            Object.DestroyImmediate(tmp);
        }

        /// <summary>Adds the scene to the build list without removing other games' scenes.</summary>
        static void AddSceneToBuild(string path)
        {
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var sc in list) if (sc.path == path) return;
            list.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        // ------------------------------------------------------------------ player settings
        [MenuItem("Ocean Churn/Use This Game's Player Settings")]
        public static void ConfigurePlayer()
        {
            PlayerSettings.productName = "Ocean Churn";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.gamestudio.oceanchurn");
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, "com.gamestudio.oceanchurn");
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "icon_1024.png");
            if (icon != null) PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { icon });
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        }
    }
}
