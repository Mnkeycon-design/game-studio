// Huddle Up - one-click project setup.
// Runs automatically the first time the project is opened (when Assets/HuddleUp/Scenes/HuddleUp.unity doesn't exist),
// and any time from the menu: Huddle Up > Build Game Scene.
// It imports the art as sprites, fills GameAssets, builds the scene + UI + prefabs, wires every reference,
// and adds the scene to the build list (without removing other games' scenes). Then press Play.
using System.IO;
using HuddleUp;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HuddleUp.EditorSetup
{
    [InitializeOnLoad]
    public static class HuddleUpSetup
    {
        // Everything this game owns lives under Assets/HuddleUp, so several games can share one Unity project.
        const string Root = "Assets/HuddleUp";
        const string ScenePath = Root + "/Scenes/HuddleUp.unity";
        const string AssetsPath = Root + "/Resources/HuddleUpAssets.asset";
        const string Art = Root + "/Art/";
        const string Aud = Root + "/Audio/";

        static HuddleUpSetup()
        {
            // Auto-run once on first import, after the editor has finished loading.
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
                if (File.Exists(ScenePath)) return;
                if (AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Art" }).Length == 0)
                {
                    Debug.Log("Huddle Up: art not imported yet. Use Huddle Up > Build Game Scene once importing finishes.");
                    return;
                }
                Build();
            };
        }

        [MenuItem("Huddle Up/Build Game Scene")]
        public static void Build()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Huddle Up", "Importing art...", 0.1f);
                ImportArt();
                ImportAudio();
                EditorUtility.DisplayProgressBar("Huddle Up", "Filling GameAssets...", 0.35f);
                var assets = CreateGameAssets();
                EditorUtility.DisplayProgressBar("Huddle Up", "Building scene...", 0.6f);
                bool firstGame = EditorBuildSettings.scenes.Length == 0;
                BuildScene(assets);
                // Player settings (name, icon, bundle id) are project-wide: only set them for the first game in a
                // project. In a shared project use the menu item "Huddle Up/Use This Game's Player Settings".
                if (firstGame) ConfigurePlayer();
                Debug.Log("Huddle Up: scene built at " + ScenePath + ". Press Play!");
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
                    ti.spriteBorder = new Vector4(48, 48, 48, 48);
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
            if (sp == null) Debug.LogWarning("Huddle Up: missing sprite " + name);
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
            a.font = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/DejaVuSans-Bold.ttf");
            a.background = S("bg_ice"); a.logo = S("logo");
            a.panel = S("panel"); a.panelDark = S("panel_dark"); a.button = S("button"); a.card = S("card"); a.pip = S("pip");
            a.penguinWarm = S("penguin_warm"); a.penguinOk = S("penguin_ok"); a.penguinCold = S("penguin_cold");
            a.glow = S("glow"); a.mat = S("mat"); a.matWarm = S("mat_warm"); a.select = S("select"); a.badge = S("badge"); a.chill = S("chill");
            a.wind = S("wind"); a.windHowl = S("wind_howl"); a.path = S("path"); a.pathOut = S("path_out");
            a.eggs = new[] { null, S("egg_plain"), S("egg_speckled"), S("egg_golden") };
            a.eggFrozen = S("egg_frozen");
            a.streak = S("streak"); a.particle = S("particle"); a.sparkle = S("sparkle"); a.heart = S("heart"); a.rays = S("rays");
            a.perks = new Sprite[GameData.Perks.Length];
            for (int i = 0; i < a.perks.Length; i++) a.perks[i] = S("perk_" + i);
            a.chicks = new Sprite[GameData.ChickCount];
            for (int i = 0; i < a.chicks.Length; i++) a.chicks[i] = S("chick_" + i);
            a.shuffle = C("shuffle"); a.click = C("click"); a.tick = C("tick"); a.windClip = C("wind"); a.howl = C("howl"); a.chillClip = C("chill");
            a.freeze = C("freeze"); a.warm = C("warm"); a.score = C("score"); a.big = C("big"); a.perk = C("perk"); a.calm = C("calm");
            a.hatch = C("hatch"); a.chick = C("chick"); a.win = C("win"); a.lose = C("lose"); a.music = C("music_loop");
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
            cam.backgroundColor = new Color32(195, 220, 244, 255);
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
#if HUDDLE_UP_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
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

            SavePrefabs();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild(ScenePath);
            AssetDatabase.Refresh();
        }

        /// <summary>Saves a penguin as a prefab for reuse in new screens.</summary>
        static void SavePrefabs()
        {
            var tmp = new GameObject("PrefabTemp", typeof(RectTransform));
            var p = UIBuilder.BuildPenguin((RectTransform)tmp.transform, 0);
            PrefabUtility.SaveAsPrefabAsset(p.gameObject, Root + "/Prefabs/Penguin.prefab");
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
        [MenuItem("Huddle Up/Use This Game's Player Settings")]
        public static void ConfigurePlayer()
        {
            PlayerSettings.productName = "Huddle Up";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.gamestudio.huddleup");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.gamestudio.huddleup");
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "icon_1024.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        }
    }
}
