// Tiffin Rush - one-click project setup.
// Runs automatically the first time the project is opened (when Assets/TiffinRush/Scenes/TiffinRush.unity doesn't exist),
// and any time from the menu: Tiffin Rush > Build Game Scene.
// It imports the art as sprites, fills GameAssets, builds the scene + UI + prefabs, wires every reference,
// and adds the scene to the build list (without removing other games' scenes). Then press Play.
using System.IO;
using TiffinRush;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TiffinRush.EditorSetup
{
    [InitializeOnLoad]
    public static class TiffinRushSetup
    {
        // Everything this game owns lives under Assets/TiffinRush, so several games can share one Unity project.
        const string Root = "Assets/TiffinRush";
        const string ScenePath = Root + "/Scenes/TiffinRush.unity";
        const string AssetsPath = Root + "/Resources/TiffinRushAssets.asset";
        const string Art = Root + "/Art/";
        const string Aud = Root + "/Audio/";

        static TiffinRushSetup()
        {
            // Auto-run once on first import, after the editor has finished loading.
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
                if (File.Exists(ScenePath)) return;
                if (AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Art" }).Length == 0)
                {
                    Debug.Log("Tiffin Rush: art not imported yet. Use Tiffin Rush > Build Game Scene once importing finishes.");
                    return;
                }
                Build();
            };
        }

        [MenuItem("Tiffin Rush/Build Game Scene")]
        public static void Build()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Tiffin Rush", "Importing art...", 0.1f);
                ImportArt();
                ImportAudio();
                EditorUtility.DisplayProgressBar("Tiffin Rush", "Filling GameAssets...", 0.35f);
                var assets = CreateGameAssets();
                EditorUtility.DisplayProgressBar("Tiffin Rush", "Building scene...", 0.6f);
                bool firstGame = EditorBuildSettings.scenes.Length == 0;
                BuildScene(assets);
                // Player settings (name, icon, bundle id) are project-wide: only set them for the first game in a
                // project. In a shared project use the menu item "Tiffin Rush/Use This Game's Player Settings".
                if (firstGame) ConfigurePlayer();
                Debug.Log("Tiffin Rush: scene built at " + ScenePath + ". Press Play!");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        // ------------------------------------------------------------------ importing
        // 9-slice sprites and their border in pixels
        static readonly string[] NineSlice = { "panel", "board", "button", "tag", "pill" };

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
                if (System.Array.IndexOf(NineSlice, name) >= 0)
                    ti.spriteBorder = new Vector4(48, 48, 48, 48);
                ti.SaveAndReimport();
            }
        }

        /// <summary>Music streams from disk; the short sounds stay in memory, compressed as ADPCM so they start at once.</summary>
        static void ImportAudio()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "/Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ai = AssetImporter.GetAtPath(path) as AudioImporter;
                if (ai == null) continue;
                bool music = Path.GetFileNameWithoutExtension(path) == "music_loop";
                var st = ai.defaultSampleSettings;
                st.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                st.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
                if (music) st.quality = 0.6f;
                ai.forceToMono = true;
                ai.defaultSampleSettings = st;
                ai.SaveAndReimport();
            }
        }

        static Sprite S(string name)
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");
            if (sp == null) Debug.LogWarning("Tiffin Rush: missing sprite " + name);
            return sp;
        }

        static AudioClip C(string name)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Aud + name + ".wav");
            if (clip == null) Debug.LogWarning("Tiffin Rush: missing sound " + name);
            return clip;
        }

        static T[] Many<T>(int n, System.Func<int, T> get)
        {
            var all = new T[n];
            for (int i = 0; i < n; i++) all[i] = get(i);
            return all;
        }

        static GameAssets CreateGameAssets()
        {
            if (!AssetDatabase.IsValidFolder(Root + "/Resources")) AssetDatabase.CreateFolder(Root, "Resources");
            var a = AssetDatabase.LoadAssetAtPath<GameAssets>(AssetsPath);
            if (a == null)
            {
                a = ScriptableObject.CreateInstance<GameAssets>();
                AssetDatabase.CreateAsset(a, AssetsPath);
            }
            a.fontSign = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/YatraOne-Regular.ttf");
            a.fontText = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/Mukta-Bold.ttf");
            a.street = S("bg_street"); a.logo = S("logo"); a.train = S("train"); a.cart = S("cart"); a.sign = S("sign"); a.bike = S("bike"); a.chai = S("chai"); a.rays = S("rays");
            a.clock = S("clock"); a.handMinute = S("hand_min"); a.handHour = S("hand_hour"); a.meterBg = S("meter_bg"); a.meterFill = S("meter_fill"); a.coin = S("coin");
            a.panel = S("panel"); a.board = S("board"); a.button = S("button"); a.tag = S("tag"); a.pill = S("pill");
            a.badge = S("badge"); a.ring = S("ring"); a.petal = S("petal"); a.puff = S("puff"); a.chevron = S("chevron"); a.tick = S("tick"); a.raindrop = S("raindrop");
            a.soundOn = S("sound_on"); a.soundOff = S("sound_off"); a.pause = S("pause"); a.postmark = S("postmark"); a.stampEmpty = S("stamp_empty"); a.starSilver = S("star_silver"); a.starGold = S("star_gold");
            string[] poses = { "idle", "worry", "cheer", "ride" };
            a.boxes = Many(12, i => S("box_" + i / 4 + "_" + i % 4));
            a.people = Many(12, i => S("man_" + i / 4 + "_" + poses[i % 4]));
            a.stamps = Many(12, i => S("stamp_" + i));
            a.helps = Many(GameData.Helps.Length, i => S("help_" + i));
            a.flick = C("flick"); a.landHeavy = C("land_heavy"); a.send = C("send"); a.coinUp = C("coin"); a.topple = C("topple"); a.creak = C("creak"); a.order = C("order"); a.stamp = C("stamp");
            a.click = C("click"); a.tickTock = C("tick"); a.horn = C("horn"); a.whistle = C("whistle"); a.win = C("win"); a.fed = C("fed"); a.lose = C("lose"); a.chaiPour = C("chai"); a.unlock = C("unlock"); a.ride = C("ride"); a.music = C("music_loop");
            a.lands = Many(3, i => C("land_" + (i + 1)));
            a.links = Many(8, i => C("link_" + (i + 1)));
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
            cam.backgroundColor = GameData.Ink;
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
#if TIFFIN_RUSH_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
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
            GameController.WireJuice(juice, ui, assets);
            var gc = gcGO.AddComponent<GameController>();
            gc.assets = assets;
            gc.ui = ui;
            gc.juice = juice;
            gc.audioManager = am;
            ui.platform.controller = gc;

            SavePrefabs(assets);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild(ScenePath);
            AssetDatabase.Refresh();
        }

        /// <summary>Saves a lunchbox as a prefab for reuse in new screens.</summary>
        static void SavePrefabs(GameAssets assets)
        {
            var tmp = new GameObject("PrefabTemp", typeof(RectTransform));
            var box = UIBuilder.BuildBox(tmp.transform, assets, "Lunchbox");
            PrefabUtility.SaveAsPrefabAsset(box.gameObject, Root + "/Prefabs/Lunchbox.prefab");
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
        [MenuItem("Tiffin Rush/Use This Game's Player Settings")]
        public static void ConfigurePlayer()
        {
            PlayerSettings.productName = "Tiffin Rush";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.gamestudio.tiffinrush");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.gamestudio.tiffinrush");
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "icon_1024.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        }
    }
}
