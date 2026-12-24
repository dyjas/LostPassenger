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
        vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/LostPassengerVolume.asset");

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Palette.Hex("#162033");
        cam.fieldOfView = 42f;
        camGo.transform.position = new Vector3(-1.8f, 1.85f, -6.2f);
        camGo.transform.LookAt(new Vector3(-0.3f, 1.15f, 0f));
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

        // 3D Turntable Showcase Stage with ALL 3 real-photo Peter outfits!
        var stage = new GameObject("ShowcasePivot").transform;
        stage.position = new Vector3(1.55f, 0f, 0f);
        stage.rotation = Quaternion.Euler(0f, 180f, 0f);
        // Sleek tiled studio floor + glowing rim backlight!
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.transform.position = new Vector3(0f, -0.1f, 0f);
        floor.transform.localScale = new Vector3(4f, 1f, 4f);
        floor.GetComponent<Renderer>().sharedMaterial = Load("FloorTile");

        var rimGo = new GameObject("StudioRimLight");
        rimGo.transform.position = new Vector3(2.8f, 3.2f, 2.8f);
        var rim = rimGo.AddComponent<Light>();
        rim.type = LightType.Point; rim.range = 16f; rim.intensity = 10f; rim.color = Palette.Hex("#4CC9FF");

        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.transform.SetParent(stage, false);
        disc.transform.localPosition = new Vector3(0f, -0.06f, 0f);
        disc.transform.localScale = new Vector3(4.6f, 0.08f, 4.6f);
        disc.GetComponent<Renderer>().sharedMaterial = Load("Trim");
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.transform.SetParent(stage, false);
        ring.transform.localPosition = new Vector3(0f, -0.01f, 0f);
        ring.transform.localScale = new Vector3(4.25f, 0.02f, 4.25f);
        ring.GetComponent<Renderer>().sharedMaterial = Load("NeonGold");

        BuildShowcasePeter(stage, "Peter_PyramidDrip", new Vector3(0f, 0f, 0f), 180f, mode: 0);
        BuildShowcasePeter(stage, "Peter_Keffiyeh", new Vector3(-1.35f, 0f, 0.65f), 155f, mode: 1);
        BuildShowcasePeter(stage, "Peter_CairoTank", new Vector3(1.35f, 0f, 0.65f), -155f, mode: 2);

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

        var leftCard = Panel("MenuCard", cGo.transform, Palette.WithAlpha(Palette.PanelDark, 0.88f), new Vector2(0.05f, 0.14f), new Vector2(0.47f, 0.86f), Vector2.zero, Vector2.zero);
        Panel("GoldTop", leftCard, Palette.AccentGold, new Vector2(0f, 0.975f), Vector2.one, Vector2.zero, Vector2.zero);
        Txt("Title", leftCard, "LOST\nPASSENGER", 86f, Palette.AccentGold, TextAlignmentOptions.Left, new Vector2(0.08f, 0.64f), new Vector2(0.95f, 0.93f));
        Txt("Sub", leftCard, "FIRST-PERSON STORY PROTOTYPE  •  PRESS M IN-GAME FOR MENU", 18f, Palette.PropTealLight, TextAlignmentOptions.Left, new Vector2(0.08f, 0.56f), new Vector2(0.95f, 0.64f));

        var mc = cGo.AddComponent<MainMenuController>();
        mc.showcasePivot = stage;
        mc.level1Button = Btn("Lvl1Btn", leftCard, "LEVEL 1: FRANKFURT SPRINT (118m + PITS)", Palette.PeterShirt, new Vector2(400f, 22f), new Vector2(670f, 72f), 23f);
        mc.level2Button = Btn("Lvl2Btn", leftCard, "LEVEL 2: 3AM PUZZLES (RE x RV)", Palette.PropTeal, new Vector2(400f, -64f), new Vector2(670f, 72f), 23f);
        mc.level3Button = Btn("Lvl3Btn", leftCard, "LEVEL 3: CAIRO REUNION + PYRAMIDS", Palette.AccentGold, new Vector2(400f, -150f), new Vector2(670f, 72f), 23f);
        mc.level3Button.GetComponentInChildren<TextMeshProUGUI>().color = Palette.ShadowDark;
        mc.quitButton = Btn("QuitBtn", leftCard, "QUIT GAME", Palette.WallPanel, new Vector2(400f, -238f), new Vector2(360f, 58f), 20f);

        Txt("Credits", leftCard, "STARRING PETER RUBCLUB  •  INTO THE PETER-VERSE", 16f, Palette.MutedText, TextAlignmentOptions.Left, new Vector2(0.08f, 0.04f), new Vector2(0.95f, 0.11f));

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
        return "Built MAIN MENU & LEVEL SELECT at " + ScenePath;
    }

    private static GameObject Prim(PrimitiveType t, string n, Transform p, Vector3 pos, Vector3 scale, Material m)
    {
        var g = GameObject.CreatePrimitive(t);
        g.name = n; g.transform.SetParent(p, false);
        g.transform.localPosition = pos; g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m;
        var c = g.GetComponent<Collider>(); if (c != null) Object.DestroyImmediate(c);
        return g;
    }

    private static void BuildShowcasePeter(Transform parent, string name, Vector3 pos, float yaw, int mode)
    {
        bool keff = mode == 1;
        bool tank = mode == 2;
        var mTie = Load("TieDye"); var mTee = Load("Tee"); var mDen = Load("Denim");
        var mTank = Load("Tank"); var mJorts = Load("Jorts"); var mSkin = Load("Skin");
        var mHair = Load("Hair"); var mBeard = Load("Beard"); var mBag = Load("Bag");
        var mBagTrim = Load("BagTrim"); var mLens = Load("Lens"); var mCap = Load("Cap");
        var mPatch = Load("CapPatch"); var mKeff = Load("Keff"); var mKB = Load("KeffBand");
        var mFlat = Load("FlatCap"); var mWhite = Load("White"); var mOrange = Load("Orange"); var mBlue = Load("Blue");

        var r = new GameObject(name).transform; r.SetParent(parent, false); r.localPosition = pos; r.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var torso = new GameObject("Torso").transform; torso.SetParent(r, false); torso.localPosition = new Vector3(0f, 0.86f, 0f);

        Prim(PrimitiveType.Cube, "Core", torso, new Vector3(0f, 0.16f, 0.04f), new Vector3(0.62f, 0.78f, 0.44f), tank ? mTank : mTee);
        if (!tank)
        {
            Prim(PrimitiveType.Cube, "OSB", torso, new Vector3(0f, 0.17f, -0.17f), new Vector3(0.76f, 0.80f, 0.16f), mTie);
            Prim(PrimitiveType.Cube, "OSL", torso, new Vector3(-0.275f, 0.17f, 0.05f), new Vector3(0.18f, 0.79f, 0.45f), mTie);
            Prim(PrimitiveType.Cube, "OSR", torso, new Vector3(0.275f, 0.17f, 0.05f), new Vector3(0.18f, 0.79f, 0.45f), mTie);
            Prim(PrimitiveType.Cube, "CL", torso, new Vector3(-0.20f, 0.56f, 0.16f), new Vector3(0.16f, 0.11f, 0.18f), mTie).transform.localRotation = Quaternion.Euler(22f, -20f, -14f);
            Prim(PrimitiveType.Cube, "CR", torso, new Vector3(0.20f, 0.56f, 0.16f), new Vector3(0.16f, 0.11f, 0.18f), mTie).transform.localRotation = Quaternion.Euler(22f, 20f, 14f);
            var bt = Prim(PrimitiveType.Cylinder, "Bottle", torso, new Vector3(0.36f, -0.26f, 0.16f), new Vector3(0.11f, 0.16f, 0.11f), mLens);
            Prim(PrimitiveType.Cylinder, "BCap", bt.transform, new Vector3(0f, 1.05f, 0f), new Vector3(0.62f, 0.32f, 0.62f), mBlue);
        }
        else
        {
            Prim(PrimitiveType.Sphere, "SL", torso, new Vector3(-0.37f, 0.36f, 0f), new Vector3(0.24f, 0.22f, 0.24f), mSkin);
            Prim(PrimitiveType.Sphere, "SR", torso, new Vector3(0.37f, 0.36f, 0f), new Vector3(0.24f, 0.22f, 0.24f), mSkin);
            Prim(PrimitiveType.Cube, "TL", torso, new Vector3(-0.20f, 0.53f, 0.04f), new Vector3(0.10f, 0.12f, 0.36f), mTank);
            Prim(PrimitiveType.Cube, "TR", torso, new Vector3(0.20f, 0.53f, 0.04f), new Vector3(0.10f, 0.12f, 0.36f), mTank);
        }
        Prim(PrimitiveType.Cube, "SF", torso, new Vector3(-0.02f, 0.22f, 0.265f), new Vector3(0.09f, 0.86f, 0.05f), mBagTrim).transform.localRotation = Quaternion.Euler(0f, 0f, -31f);
        var bag = Prim(PrimitiveType.Cube, "Bag", torso, new Vector3(-0.22f, -0.24f, 0.28f), new Vector3(0.32f, 0.36f, 0.12f), mBag);
        bag.transform.localRotation = Quaternion.Euler(0f, -16f, 4f);
        Prim(PrimitiveType.Cube, "Flap", bag.transform, new Vector3(0f, 0.30f, 0.54f), new Vector3(0.92f, 0.10f, 0.12f), mBagTrim);

        var h = new GameObject("Head").transform; h.SetParent(torso, false); h.localPosition = new Vector3(0f, 0.64f, 0.02f);
        Prim(PrimitiveType.Sphere, "Skull", h, new Vector3(0f, 0.20f, 0f), new Vector3(0.54f, 0.54f, 0.52f), mSkin);
        Prim(PrimitiveType.Sphere, "Nose", h, new Vector3(0f, 0.18f, 0.275f), new Vector3(0.12f, 0.11f, 0.14f), mSkin);
        Prim(PrimitiveType.Sphere, "Goatee", h, new Vector3(0f, -0.02f, 0.21f), new Vector3(0.22f, 0.18f, 0.18f), mBeard);
        Prim(PrimitiveType.Sphere, "Must", h, new Vector3(0f, 0.088f, 0.255f), new Vector3(0.22f, 0.068f, 0.085f), mBeard);
        Prim(PrimitiveType.Cube, "FL", h, new Vector3(-0.125f, 0.22f, 0.255f), new Vector3(0.19f, 0.13f, 0.045f), mBagTrim);
        Prim(PrimitiveType.Cube, "FR", h, new Vector3(0.125f, 0.22f, 0.255f), new Vector3(0.19f, 0.13f, 0.045f), mBagTrim);
        Prim(PrimitiveType.Cube, "LL", h, new Vector3(-0.125f, 0.22f, 0.27f), new Vector3(0.145f, 0.088f, 0.028f), mLens);
        Prim(PrimitiveType.Cube, "LR", h, new Vector3(0.125f, 0.22f, 0.27f), new Vector3(0.145f, 0.088f, 0.028f), mLens);
        Prim(PrimitiveType.Sphere, "HB", h, new Vector3(0f, 0.20f, -0.22f), new Vector3(0.56f, 0.36f, 0.28f), mHair);
        Prim(PrimitiveType.Sphere, "HL", h, new Vector3(-0.31f, 0.24f, -0.06f), new Vector3(0.22f, 0.13f, 0.18f), mHair).transform.localRotation = Quaternion.Euler(0f, -10f, 28f);
        Prim(PrimitiveType.Sphere, "HR", h, new Vector3(0.31f, 0.24f, -0.06f), new Vector3(0.22f, 0.13f, 0.18f), mHair).transform.localRotation = Quaternion.Euler(0f, 10f, -28f);

        if (keff)
        {
            Prim(PrimitiveType.Sphere, "KT", h, new Vector3(0f, 0.33f, -0.02f), new Vector3(0.62f, 0.40f, 0.60f), mKeff);
            Prim(PrimitiveType.Sphere, "KL", h, new Vector3(-0.27f, 0.12f, -0.02f), new Vector3(0.18f, 0.46f, 0.44f), mKeff);
            Prim(PrimitiveType.Sphere, "KR", h, new Vector3(0.27f, 0.12f, -0.02f), new Vector3(0.18f, 0.46f, 0.44f), mKeff);
            Prim(PrimitiveType.Sphere, "KC", h, new Vector3(0f, -0.095f, 0.02f), new Vector3(0.56f, 0.20f, 0.42f), mKeff);
            Prim(PrimitiveType.Cube, "KB", h, new Vector3(0f, 0.355f, 0.24f), new Vector3(0.38f, 0.075f, 0.14f), mKB).transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
        }
        else if (tank)
        {
            Prim(PrimitiveType.Sphere, "FC", h, new Vector3(0f, 0.36f, 0.04f), new Vector3(0.60f, 0.25f, 0.66f), mFlat);
            Prim(PrimitiveType.Sphere, "FB", h, new Vector3(0f, 0.30f, 0.28f), new Vector3(0.50f, 0.055f, 0.28f), mFlat);
            var cig = new GameObject("Cig").transform; cig.SetParent(h, false); cig.localPosition = new Vector3(0.04f, 0.055f, 0.27f); cig.localRotation = Quaternion.Euler(108f, 16f, 0f);
            Prim(PrimitiveType.Cylinder, "P", cig, new Vector3(0f, 0.14f, 0f), new Vector3(0.040f, 0.09f, 0.040f), mWhite);
            Prim(PrimitiveType.Sphere, "E", cig, new Vector3(0f, 0.24f, 0f), new Vector3(0.042f, 0.042f, 0.042f), mOrange);
        }
        else
        {
            Prim(PrimitiveType.Sphere, "Cap", h, new Vector3(0f, 0.34f, -0.02f), new Vector3(0.58f, 0.36f, 0.57f), mCap);
            Prim(PrimitiveType.Sphere, "Brim", h, new Vector3(0f, 0.30f, 0.26f), new Vector3(0.49f, 0.065f, 0.36f), mCap).transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
            Prim(PrimitiveType.Cube, "VP", h, new Vector3(0f, 0.415f, 0.251f), new Vector3(0.20f, 0.10f, 0.006f), mPatch).transform.localRotation = Quaternion.Euler(-24f, 0f, 0f);
            var cig = new GameObject("Cig").transform; cig.SetParent(h, false); cig.localPosition = new Vector3(0.04f, 0.055f, 0.27f); cig.localRotation = Quaternion.Euler(108f, 16f, 0f);
            Prim(PrimitiveType.Cylinder, "P", cig, new Vector3(0f, 0.14f, 0f), new Vector3(0.040f, 0.09f, 0.040f), mWhite);
            Prim(PrimitiveType.Sphere, "E", cig, new Vector3(0f, 0.24f, 0f), new Vector3(0.042f, 0.042f, 0.042f), mOrange);
        }

        if (!tank)
        {
            Prim(PrimitiveType.Cylinder, "LS", torso, new Vector3(-0.46f, 0.28f, 0f), new Vector3(0.22f, 0.15f, 0.22f), mTie);
            Prim(PrimitiveType.Cylinder, "RS", torso, new Vector3(0.46f, 0.28f, 0f), new Vector3(0.22f, 0.15f, 0.22f), mTie);
        }
        Prim(PrimitiveType.Cylinder, "LA", torso, new Vector3(-0.46f, 0.08f, 0f), new Vector3(0.155f, 0.22f, 0.155f), mSkin);
        Prim(PrimitiveType.Cylinder, "RA", torso, new Vector3(0.46f, 0.08f, 0f), new Vector3(0.155f, 0.22f, 0.155f), mSkin);
        Prim(PrimitiveType.Cylinder, "LP", r, new Vector3(-0.18f, tank ? 0.50f : 0.37f, 0f), new Vector3(0.205f, tank ? 0.16f : 0.28f, 0.205f), tank ? mJorts : mDen);
        Prim(PrimitiveType.Cylinder, "RP", r, new Vector3(0.18f, tank ? 0.50f : 0.37f, 0f), new Vector3(0.205f, tank ? 0.16f : 0.28f, 0.205f), tank ? mJorts : mDen);
        if (tank)
        {
            Prim(PrimitiveType.Cylinder, "LC", r, new Vector3(-0.18f, 0.22f, 0f), new Vector3(0.165f, 0.14f, 0.165f), mSkin);
            Prim(PrimitiveType.Cylinder, "RC", r, new Vector3(0.18f, 0.22f, 0f), new Vector3(0.165f, 0.14f, 0.165f), mSkin);
        }
        Prim(PrimitiveType.Cube, "LShoe", r, new Vector3(-0.18f, 0.09f, 0.08f), new Vector3(0.21f, 0.11f, 0.34f), mCap);
        Prim(PrimitiveType.Cube, "RShoe", r, new Vector3(0.18f, 0.09f, 0.08f), new Vector3(0.21f, 0.11f, 0.34f), mCap);
    }
}
