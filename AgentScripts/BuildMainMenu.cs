using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using LostPassenger.Core;
using LostPassenger.FP;

public static class BuildMainMenu
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string SolidSpritePath = "Assets/Data/SolidUI.png";

    private static Material Load(string name) => AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/MatL2v2_{name}.mat");

    public static string All()
    {
        var tmpFont = TMP_Settings.defaultFontAsset;
        var solid = AssetDatabase.LoadAssetAtPath<Sprite>(SolidSpritePath);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Warm Cairo sunset / Frankfurt contrast lighting
        var sunGo = new GameObject("KeyLight");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = 1.45f; sun.color = Palette.Hex("#FFF2D4"); sun.shadows = LightShadows.Soft;
        sunGo.transform.rotation = Quaternion.Euler(36f, -30f, 0f);
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Palette.Hex("#6E9AD4");
        RenderSettings.ambientEquatorColor = Palette.Hex("#36455E");
        RenderSettings.ambientGroundColor = Palette.Hex("#1A2233");

        var volGo = new GameObject("Global Volume");
        var vol = volGo.AddComponent<Volume>(); vol.isGlobal = true;
        vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/GizaRealisticVolume.asset");

        var sky = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/MatCairo_SkyProcedural.mat");
        if (sky != null)
        {
            RenderSettings.skybox = sky;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            DynamicGI.UpdateEnvironment();
        }

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Palette.Hex("#162033");
        cam.fieldOfView = 42f;
        camGo.transform.position = new Vector3(-2.1f, 2.05f, -8.8f);
        camGo.transform.LookAt(new Vector3(-0.15f, 1.12f, 0f));
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

        // 3D Turntable Showcase Stage with selectable 4-skin Peter + Supa, Casper & Mateusz!
        var stage = new GameObject("ShowcasePivot").transform;
        stage.position = new Vector3(1.85f, 0f, 0f);
        stage.rotation = Quaternion.Euler(0f, 180f, 0f);
        // Sleek tiled studio floor + glowing rim backlight!
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.transform.position = new Vector3(0f, -0.1f, 0f);
        floor.transform.localScale = new Vector3(5f, 1f, 5f);
        var flMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/MatCairo_MarbleWhite.mat");
        floor.GetComponent<Renderer>().sharedMaterial = flMat != null ? flMat : Load("FloorTile");

        var rimGo = new GameObject("StudioRimLight");
        rimGo.transform.position = new Vector3(2.8f, 3.2f, 2.8f);
        var rim = rimGo.AddComponent<Light>();
        rim.type = LightType.Point; rim.range = 16f; rim.intensity = 10f; rim.color = Palette.Hex("#4CC9FF");

        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.transform.SetParent(stage, false);
        disc.transform.localPosition = new Vector3(0f, -0.06f, 0f);
        disc.transform.localScale = new Vector3(6.6f, 0.08f, 6.6f);
        disc.GetComponent<Renderer>().sharedMaterial = Load("Trim");
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.transform.SetParent(stage, false);
        ring.transform.localPosition = new Vector3(0f, -0.01f, 0f);
        ring.transform.localScale = new Vector3(6.2f, 0.02f, 6.2f);
        ring.GetComponent<Renderer>().sharedMaterial = Load("NeonGold");

        var peterRoot = new GameObject("Peter_Selected").transform;
        peterRoot.SetParent(stage, false);
        peterRoot.localPosition = new Vector3(0.65f, 0f, 0.65f);
        peterRoot.localRotation = Quaternion.Euler(0f, 0f, 0f);
        peterRoot.localScale = Vector3.one * 1.06f;
        var previewPeter = CharacterRigBuilder.BuildCairoChaosPeter(
            peterRoot, PeterSkinApplierLP.SavedSkin, allowHotkeyCycle: false,
            out _, out _, out _, out _, out _);
        previewPeter.loadFromSavedSkin = true;

        CharacterRigBuilder.BuildCasperNPC(stage, "Casper_Showcase", new Vector3(2.05f, 0f, 0.05f), -16f);
        CharacterRigBuilder.BuildMateuszNPC(stage, "Mateusz_Showcase", new Vector3(-0.75f, 0f, 0.25f), 10f);
        CharacterRigBuilder.BuildSupaNPC(stage, "Supa_Showcase", new Vector3(-2.05f, 0f, -0.20f), 20f);

        // Clean Left-Aligned Level-Select Title UI!
        var cGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var sc = cGo.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920f, 1080f);

        RectTransform Panel(string n, Transform p, Color c, Vector2 amin, Vector2 amax, Vector2 omin, Vector2 omax)
        {
            var g = new GameObject(n, typeof(RectTransform), typeof(Image));
            var rt = g.GetComponent<RectTransform>(); rt.SetParent(p, false);
            rt.anchorMin = amin; rt.anchorMax = amax; rt.offsetMin = omin; rt.offsetMax = omax;
            var img = g.GetComponent<Image>(); img.sprite = solid; img.color = c;
            return rt;
        }
        TextMeshProUGUI Txt(string n, Transform p, string s, float sz, Color c, TextAlignmentOptions al, Vector2 amin, Vector2 amax)
        {
            var g = new GameObject(n, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rt = g.GetComponent<RectTransform>(); rt.SetParent(p, false);
            rt.anchorMin = amin; rt.anchorMax = amax; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var t = g.GetComponent<TextMeshProUGUI>();
            t.text = s; t.font = tmpFont; t.fontSize = sz; t.color = c; t.alignment = al; t.fontStyle = FontStyles.Bold;
            return t;
        }
        Button Btn(string n, Transform p, string label, Color bg, Vector2 pos, Vector2 size, float fsz)
        {
            var rt = Panel(n, p, bg, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), pos - size * 0.5f, pos + size * 0.5f);
            var b = rt.gameObject.AddComponent<Button>();
            var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(1.1f, 1.1f, 1.1f); b.colors = cb;
            Txt("L", rt, label, fsz, Palette.LightText, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            return b;
        }

        var leftCard = Panel("MenuCard", cGo.transform, Palette.WithAlpha(Palette.PanelDark, 0.88f), new Vector2(0.05f, 0.10f), new Vector2(0.47f, 0.88f), Vector2.zero, Vector2.zero);
        Panel("GoldTop", leftCard, Palette.AccentGold, new Vector2(0f, 0.978f), Vector2.one, Vector2.zero, Vector2.zero);
        Txt("Title", leftCard, "LOST\nPASSENGER", 86f, Palette.AccentGold, TextAlignmentOptions.Left, new Vector2(0.08f, 0.68f), new Vector2(0.95f, 0.94f));
        Txt("Sub", leftCard, "FIRST-PERSON STORY PROTOTYPE  •  PRESS M IN-GAME FOR MENU", 18f, Palette.PropTealLight, TextAlignmentOptions.Left, new Vector2(0.08f, 0.60f), new Vector2(0.95f, 0.67f));

        var mc = cGo.AddComponent<MainMenuController>();
        mc.showcasePivot = stage;
        mc.previewPeter = previewPeter;

        // Live 4-Skin Peter Selector row
        mc.prevSkinButton = Btn("PrevSkinBtn", leftCard, "<", Palette.WallPanel, new Vector2(108f, 52f), new Vector2(84f, 56f), 28f);
        var skinBg = Panel("SkinLabelBg", leftCard, Palette.WithAlpha(Palette.ShadowDark, 0.85f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(158f, 24f), new Vector2(642f, 80f));
        mc.skinLabelText = Txt("SkinLabel", skinBg, "PETER SKIN:  PYRAMID DRIP  (1/4)", 20f, Palette.AccentGold, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
        mc.nextSkinButton = Btn("NextSkinBtn", leftCard, ">", Palette.WallPanel, new Vector2(692f, 52f), new Vector2(84f, 56f), 28f);

        mc.level1Button = Btn("Lvl1Btn", leftCard, "LEVEL 1: FRANKFURT SPRINT (118m + PITS)", Palette.PeterShirt, new Vector2(400f, -26f), new Vector2(670f, 68f), 23f);
        mc.level2Button = Btn("Lvl2Btn", leftCard, "LEVEL 2: 3AM PUZZLES (RE x RV)", Palette.PropTeal, new Vector2(400f, -106f), new Vector2(670f, 68f), 23f);
        mc.level3Button = Btn("Lvl3Btn", leftCard, "LEVEL 3: CAIRO REUNION + PYRAMIDS", Palette.AccentGold, new Vector2(400f, -186f), new Vector2(670f, 68f), 23f);
        mc.level3Button.GetComponentInChildren<TextMeshProUGUI>().color = Palette.ShadowDark;
        mc.quitButton = Btn("QuitBtn", leftCard, "QUIT GAME", Palette.WallPanel, new Vector2(400f, -266f), new Vector2(360f, 54f), 20f);

        Txt("Credits", leftCard, "STARRING PETER, SUPA, CASPER & MATEUSZ  •  4 SKINS", 16f, Palette.MutedText, TextAlignmentOptions.Left, new Vector2(0.08f, 0.03f), new Vector2(0.95f, 0.09f));

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true),
            new EditorBuildSettingsScene("Assets/Scenes/Level1_FrankfurtFP.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Level2_FrankfurtNight.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Level3_CairoReunion.unity", true)
        };
        AssetDatabase.SaveAssets();
        return "Built MAIN MENU & LEVEL SELECT (4-skin Peter + Supa/Casper/Mateusz) at " + ScenePath;
    }
}
