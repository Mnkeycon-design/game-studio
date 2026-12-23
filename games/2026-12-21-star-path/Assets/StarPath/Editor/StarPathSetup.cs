// Star Path - one-click project setup.
// Runs automatically the first time the project is opened (when Assets/StarPath/Scenes/StarPath.unity doesn't exist),
// and any time from the menu: Star Path > Build Game Scene.
// It imports the art as sprites, fills GameAssets, builds the scene + UI + prefabs, wires every reference,
// and adds the scene to the build list (without removing other games' scenes). Then press Play.
using System.IO;
using StarPath;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StarPath.EditorSetup
{
    [InitializeOnLoad]
    public static class StarPathSetup
    {
        // Everything this game owns lives under Assets/StarPath, so several games can share one Unity project.
        const string Root = "Assets/StarPath";
        const string ScenePath = Root + "/Scenes/StarPath.unity";
        const string AssetsPath = Root + "/Resources/StarPathAssets.asset";
        const string Art = Root + "/Art/";
        const string Aud = Root + "/Audio/";

        static StarPathSetup()
        {
            // Auto-run once on first import, after the editor has finished loading.
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
                if (File.Exists(ScenePath)) return;
                if (AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Art" }).Length == 0)
                {
                    Debug.Log("Star Path: art not imported yet. Use Star Path > Build Game Scene once importing finishes.");
                    return;
                }
                Build();
            };
        }

        [MenuItem("Star Path/Build Game Scene")]
        public static void Build()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Star Path", "Importing art...", 0.1f);
                ImportArt();
                ImportAudio();
                EditorUtility.DisplayProgressBar("Star Path", "Filling GameAssets...", 0.35f);
                var assets = CreateGameAssets();
                EditorUtility.DisplayProgressBar("Star Path", "Building scene...", 0.6f);
                bool firstGame = EditorBuildSettings.scenes.Length == 0;
                BuildScene(assets);
                // Player settings (name, icon, bundle id) are project-wide: only set them for the first game in a
                // project. In a shared project use the menu item "Star Path/Use This Game's Player Settings".
                if (firstGame) ConfigurePlayer();
                Debug.Log("Star Path: scene built at " + ScenePath + ". Press Play!");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        // ------------------------------------------------------------------ importing
        // 9-slice sprites and their border in pixels
        static readonly string[] NineSlice = { "panel", "panel_dark", "button", "card" };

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
                    ti.spriteBorder = name == "card" ? new Vector4(48, 48, 48, 48) : new Vector4(40, 40, 40, 40);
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
            if (sp == null) Debug.LogWarning("Star Path: missing sprite " + name);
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
            a.background = S("bg_sky"); a.logo = S("logo");
            a.panel = S("panel"); a.panelDark = S("panel_dark"); a.button = S("button"); a.card = S("card");
            a.seaStrip = S("sea_strip"); a.canoe = S("canoe"); a.cloud = S("cloud"); a.halo = S("halo"); a.ring = S("ring");
            a.line = S("line"); a.particle = S("particle"); a.sparkle = S("sparkle");
            a.nightIcon = S("icon_night"); a.skyIcon = S("icon_sky");
            a.stars = new Sprite[GameData.Colours];
            for (int i = 0; i < a.stars.Length; i++) a.stars[i] = S("star_" + i);
            a.islands = new Sprite[GameData.Islands.Length];
            for (int i = 0; i < a.islands.Length; i++) a.islands[i] = S("island_" + i);
            a.charms = new Sprite[GameData.Charms.Length];
            for (int i = 0; i < a.charms.Length; i++) a.charms[i] = S("charm_" + i);
            a.link = C("link"); a.unlink = C("unlink"); a.click = C("click"); a.tick = C("tick"); a.invalid = C("invalid");
            a.score = C("score"); a.pure = C("pure"); a.sail = C("sail"); a.sky = C("sky"); a.charm = C("charm");
            a.island = C("island"); a.lost = C("lost"); a.win = C("win"); a.music = C("music_loop");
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
            cam.backgroundColor = new Color32(8, 10, 34, 255);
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
#if STAR_PATH_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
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
            ui.board.controller = gc;

            SavePrefabs(assets);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild(ScenePath);
            AssetDatabase.Refresh();
        }

        /// <summary>Saves a star cell as a prefab for reuse in new screens.</summary>
        static void SavePrefabs(GameAssets assets)
        {
            var tmp = new GameObject("PrefabTemp", typeof(RectTransform));
            var star = UIBuilder.BuildStar((RectTransform)tmp.transform, 0);
            star.Set(new Star { colour = 0, kind = 2, id = 1 }, false, false);
            PrefabUtility.SaveAsPrefabAsset(star.gameObject, Root + "/Prefabs/StarCell.prefab");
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
        [MenuItem("Star Path/Use This Game's Player Settings")]
        public static void ConfigurePlayer()
        {
            PlayerSettings.productName = "Star Path";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.gamestudio.starpath");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.gamestudio.starpath");
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "icon_1024.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        }
    }
}
