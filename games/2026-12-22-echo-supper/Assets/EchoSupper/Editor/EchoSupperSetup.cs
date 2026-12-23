// Echo Supper - one-click project setup.
// Runs automatically the first time the project is opened (when Assets/EchoSupper/Scenes/EchoSupper.unity doesn't exist),
// and any time from the menu: Echo Supper > Build Game Scene.
// It imports the art as sprites, fills GameAssets, builds the scene + UI + prefabs, wires every reference,
// and adds the scene to the build list (without removing other games' scenes). Then press Play.
using System.IO;
using EchoSupper;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EchoSupper.EditorSetup
{
    [InitializeOnLoad]
    public static class EchoSupperSetup
    {
        // Everything this game owns lives under Assets/EchoSupper, so several games can share one Unity project.
        const string Root = "Assets/EchoSupper";
        const string ScenePath = Root + "/Scenes/EchoSupper.unity";
        const string AssetsPath = Root + "/Resources/EchoSupperAssets.asset";
        const string Art = Root + "/Art/";
        const string Aud = Root + "/Audio/";

        static EchoSupperSetup()
        {
            // Auto-run once on first import, after the editor has finished loading.
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
                if (File.Exists(ScenePath)) return;
                if (AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Art" }).Length == 0)
                {
                    Debug.Log("Echo Supper: art not imported yet. Use Echo Supper > Build Game Scene once importing finishes.");
                    return;
                }
                Build();
            };
        }

        [MenuItem("Echo Supper/Build Game Scene")]
        public static void Build()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Echo Supper", "Importing art...", 0.1f);
                ImportArt();
                ImportAudio();
                EditorUtility.DisplayProgressBar("Echo Supper", "Filling GameAssets...", 0.35f);
                var assets = CreateGameAssets();
                EditorUtility.DisplayProgressBar("Echo Supper", "Building scene...", 0.6f);
                bool firstGame = EditorBuildSettings.scenes.Length == 0;
                BuildScene(assets);
                // Player settings (name, icon, bundle id) are project-wide: only set them for the first game in a
                // project. In a shared project use the menu item "Echo Supper/Use This Game's Player Settings".
                if (firstGame) ConfigurePlayer();
                Debug.Log("Echo Supper: scene built at " + ScenePath + ". Press Play!");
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
            if (sp == null) Debug.LogWarning("Echo Supper: missing sprite " + name);
            return sp;
        }

        static AudioClip C(string name)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Aud + name + ".wav");
            if (clip == null) Debug.LogWarning("Echo Supper: missing sound " + name);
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
            a.fontHeavy = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/Baloo2-ExtraBold.ttf");
            a.fontBold = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/Baloo2-Bold.ttf");
            a.caveShader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Shaders/CaveRipple.shader");
            a.cave = S("bg_cave"); a.logo = S("logo"); a.panel = S("panel"); a.panelDark = S("panel_dark"); a.card = S("card"); a.button = S("button");
            a.meterBg = S("meter_bg"); a.meterFill = S("meter_fill");
            a.badge = S("badge"); a.badgeRing = S("badge_ring"); a.ring = S("ring"); a.glow = S("glow"); a.particle = S("particle"); a.scale = S("scale");
            a.sparkle = S("sparkle"); a.rays = S("rays"); a.callPip = S("call_pip"); a.arrow = S("arrow"); a.soundOn = S("sound_on"); a.soundOff = S("sound_off"); a.padlock = S("lock");
            a.crystal = S("crystal"); a.alert = S("alert"); a.mothFuzz = S("moth_fuzz"); a.mothTail = S("moth_tail"); a.headMoth = S("head_moth");
            a.moths = Many(3, i => S("moth_" + i));
            a.mothsAlert = Many(3, i => S("moth_" + i + "_alert"));
            a.heads = Many(4, i => S("head_bat_" + i));
            a.moons = Many(7, i => S("moon_" + i));
            a.traits = Many(GameData.Traits.Length, i => S("trait_" + i));
            string[] moods = { "idle", "call", "happy", "sad" };
            a.bats = Many(16, i => S("bat_" + i / 4 + "_" + moods[i % 4]));
            a.call = C("call"); a.gold = C("gold"); a.startle = C("startle"); a.climb = C("climb"); a.tail = C("tail"); a.crystalPing = C("crystal"); a.escape = C("escape");
            a.click = C("click"); a.tick = C("tick"); a.cardPick = C("card"); a.mothCard = C("moth_card"); a.full = C("full"); a.win = C("win"); a.lose = C("lose"); a.unlock = C("unlock"); a.music = C("music_loop");
            a.munch = Many(2, i => C("munch_" + (i + 1)));
            a.echo = Many(8, i => C("echo_" + (i + 1)));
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
#if ECHO_SUPPER_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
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
            ui.cave.controller = gc;

            SavePrefabs(assets);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild(ScenePath);
            AssetDatabase.Refresh();
        }

        /// <summary>Saves a moth as a prefab for reuse in new screens.</summary>
        static void SavePrefabs(GameAssets assets)
        {
            var tmp = new GameObject("PrefabTemp", typeof(RectTransform));
            var moth = UIBuilder.BuildMoth((RectTransform)tmp.transform, assets);
            PrefabUtility.SaveAsPrefabAsset(moth.gameObject, Root + "/Prefabs/Moth.prefab");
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
        [MenuItem("Echo Supper/Use This Game's Player Settings")]
        public static void ConfigurePlayer()
        {
            PlayerSettings.productName = "Echo Supper";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.gamestudio.echosupper");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.gamestudio.echosupper");
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "icon_1024.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        }
    }
}
