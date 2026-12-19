// Spice Caravan - one-click project setup.
// Runs automatically the first time the project is opened (when Assets/Scenes/Main.unity doesn't exist),
// and any time from the menu: Spice Caravan > Build Game Scene.
// It imports the art as sprites, fills GameAssets, builds the scene + UI + prefabs, wires every
// reference, sets portrait player settings and adds the scene to the build list. Then press Play.
using System.IO;
using SpiceCaravan;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[InitializeOnLoad]
public static class SetupGame
{
    const string ScenePath = "Assets/Scenes/Main.unity";
    const string AssetsPath = "Assets/Resources/GameAssets.asset";
    const string Art = "Assets/Art/";
    const string Aud = "Assets/Audio/";

    static SetupGame()
    {
        // Auto-run once on first import, after the editor has finished loading.
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            if (File.Exists(ScenePath)) return;
            // Wait until the art has been imported (first project open imports assets in stages).
            if (AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" }).Length == 0)
            {
                Debug.Log("Spice Caravan: art not imported yet. Use Spice Caravan > Build Game Scene once importing finishes.");
                return;
            }
            Build();
        };
    }

    [MenuItem("Spice Caravan/Build Game Scene")]
    public static void Build()
    {
        try
        {
            EditorUtility.DisplayProgressBar("Spice Caravan", "Importing art...", 0.1f);
            ImportArt();
            ImportAudio();
            EditorUtility.DisplayProgressBar("Spice Caravan", "Filling GameAssets...", 0.35f);
            var assets = CreateGameAssets();
            EditorUtility.DisplayProgressBar("Spice Caravan", "Building scene...", 0.6f);
            BuildScene(assets);
            ConfigurePlayer();
            Debug.Log("Spice Caravan: scene built at " + ScenePath + ". Press Play!");
        }
        finally { EditorUtility.ClearProgressBar(); }
    }

    // ------------------------------------------------------------------ importing
    static readonly string[] NineSlice = { "panel", "panel_dark", "button" };

    static void ImportArt()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" }))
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
        if (sp == null) Debug.LogWarning("Spice Caravan: missing sprite " + name);
        return sp;
    }

    static AudioClip C(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Aud + name + ".wav");

    static GameAssets CreateGameAssets()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        var a = AssetDatabase.LoadAssetAtPath<GameAssets>(AssetsPath);
        if (a == null)
        {
            a = ScriptableObject.CreateInstance<GameAssets>();
            AssetDatabase.CreateAsset(a, AssetsPath);
        }
        a.uiFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/DejaVuSans-Bold.ttf");
        a.titleFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/DejaVuSerif-Bold.ttf");
        a.background = S("bg_desert"); a.logo = S("logo");
        a.panel = S("panel"); a.panelDark = S("panel_dark"); a.button = S("button"); a.card = S("card");
        a.dieFaces = new Sprite[6]; a.spiceIcons = new Sprite[6];
        for (int i = 0; i < 6; i++) { a.dieFaces[i] = S("die_" + i); a.spiceIcons[i] = S("spice_" + i); }
        a.dieHeld = S("die_held"); a.dieBlank = S("die_blank");
        a.coin = S("coin"); a.particle = S("particle"); a.sparkle = S("sparkle");
        a.bowl = S("bowl"); a.bowlEmpty = S("bowl_empty");
        a.camel = S("camel"); a.camelGuard = S("camel_guard"); a.bandit = S("bandit");
        a.wheel = S("wheel"); a.wheelPointer = S("wheel_pointer");
        a.cardIcons = new Sprite[GameData.Cards.Length];
        for (int i = 0; i < GameData.Cards.Length; i++) a.cardIcons[i] = S("card_" + GameData.Cards[i].icon);
        a.roll = C("roll"); a.hold = C("hold"); a.click = C("click"); a.coinSfx = C("coin"); a.tick = C("tick");
        a.cook = C("cook"); a.cardSfx = C("card"); a.wheelTick = C("wheel_tick"); a.banditSfx = C("bandit");
        a.guard = C("guard"); a.win = C("win"); a.lose = C("lose"); a.levelUp = C("levelup"); a.music = C("music_loop");
        EditorUtility.SetDirty(a);
        AssetDatabase.SaveAssets();
        return a;
    }

    // ------------------------------------------------------------------ scene
    static void BuildScene(GameAssets assets)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        var cam = camGO.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(45, 53, 97, 255);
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
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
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

        // UI hierarchy (shared code with the runtime fallback).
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
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.Refresh();
    }

    /// <summary>Saves the die and card as prefabs for reuse in new screens.</summary>
    static void SavePrefabs(GameAssets assets)
    {
        var tmpCanvas = new GameObject("PrefabTemp", typeof(RectTransform));
        var die = UIBuilder.BuildDie((RectTransform)tmpCanvas.transform, "SpiceDie");
        ((RectTransform)die.transform).sizeDelta = new Vector2(184, 184);
        die.Init(assets, null);
        die.SetFace(5);
        PrefabUtility.SaveAsPrefabAsset(die.gameObject, "Assets/Prefabs/SpiceDie.prefab");
        var card = UIBuilder.BuildCard((RectTransform)tmpCanvas.transform, "CaravanCard", new Vector2(300, 430), true);
        card.icon.sprite = assets.cardIcons[0];
        PrefabUtility.SaveAsPrefabAsset(card.gameObject, "Assets/Prefabs/CaravanCard.prefab");
        Object.DestroyImmediate(tmpCanvas);
    }

    // ------------------------------------------------------------------ player settings
    static void ConfigurePlayer()
    {
        PlayerSettings.productName = "Spice Caravan";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToLandscapeLeft = false;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.gamestudio.spicecaravan");
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, "com.gamestudio.spicecaravan");
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "icon_1024.png");
        if (icon != null) PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { icon });
        // Game-view friendly default resolution for standalone testing.
        PlayerSettings.defaultScreenWidth = 540;
        PlayerSettings.defaultScreenHeight = 960;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
    }
}
