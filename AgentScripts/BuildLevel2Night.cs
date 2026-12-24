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

public static class BuildLevel2Night
{
    private const string ScenePath = "Assets/Scenes/Level2_FrankfurtNight.unity";
    private const string MatDir = "Assets/Materials";
    private const string SolidSpritePath = "Assets/Data/SolidUI.png";

    private static Material mFloor, mWall, mTrim, mGlass, mMetal, mNeonGreen, mNeonRed, mNeonGold, mDuty, mJetWhite, mJetBlue;
    private static Material mGuardCoat, mGuardHat, mGuardSkin, mShadow, mBottle, mSnack, mOrange, mRed, mBlue;
    private static Material mSkin, mHair, mBeard, mCap, mCapPatch, mTieDye, mTee, mDenim, mBag, mBagTrim, mLens, mWhite, mKeff, mKeffBand, mFlatCap, mTank, mJorts;
    private static Sprite solidSprite;
    private static TMP_FontAsset tmpFont;

    public static string All()
    {
        tmpFont = TMP_Settings.defaultFontAsset;
        solidSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SolidSpritePath);
        MakeMaterials();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SetupNightAtmosphere();

        var world = new GameObject("FrankfurtNightTerminal");
        BuildNightAirport(world.transform, out GameObject baggageDoor);
        BuildPickups(world.transform);
        BuildGuards(world.transform);
        BuildPeterBraincells(world.transform);

        var playerGo = BuildNightFPPlayer(out FPPlayerController fp, out NightPlayerTools tools, out GameObject bottleVM, out GameObject keycardVM);

        var sys = new GameObject("NightSystems");
        var dir = sys.AddComponent<NightAirportDirector>();
        dir.player = fp;
        dir.weaponViewmodel = bottleVM;
        dir.keycardViewmodel = keycardVM;
        BuildNightUI(dir);

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/Level1_FrankfurtFP.unity", true),
            new EditorBuildSettingsScene(ScenePath, true)
        };
        AssetDatabase.SaveAssets();
        return "Mass-swarmed LEVEL 2 (3AM INTO THE PETER-VERSE) at " + ScenePath;
    }

    private static Material Toon(string name, Color col, bool outline = true, float ow = 0.022f, Color? emission = null, Texture2D tex = null)
    {
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets", "Materials");
        string path = $"{MatDir}/MatL2_{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("LostPassenger/ComicToon") ?? Shader.Find("Universal Render Pipeline/Lit");
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = shader;
        mat.SetColor("_BaseColor", col);
        mat.SetColor("_ShadowTint", Palette.Hex("#1A1F38"));
        mat.SetColor("_RimColor", Palette.Hex("#78B6FF"));
        mat.SetFloat("_RimPower", 2.8f);
        mat.SetFloat("_RimIntensity", outline ? 0.35f : 0f);
        mat.SetColor("_EmissionColor", emission ?? Color.black);
        mat.SetColor("_OutlineColor", Palette.Hex("#0D111A"));
        mat.SetFloat("_OutlineWidth", ow);
        mat.SetFloat("_UseOutline", outline ? 1f : 0f);
        if (mat.HasProperty("_MainTex"))
            mat.SetTexture("_MainTex", tex != null ? tex : Texture2D.whiteTexture);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void MakeMaterials()
    {
        var tTie = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_PeterTieDye.png");
        var tTee = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_PeterTee.png");
        var tDen = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_PeterDenim.png");
        var tPat = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_PeterCapPatch.png");

        mFloor = Toon("Floor", Palette.Hex("#2F384A"), false);
        mWall = Toon("Wall", Palette.Hex("#242C3D"), false);
        mTrim = Toon("Trim", Palette.Hex("#151B28"), true, 0.018f);
        mGlass = Toon("Glass", Palette.Hex("#1A2D48"), false);
        mMetal = Toon("Metal", Palette.Hex("#566378"), true, 0.018f);
        mNeonGreen = Toon("NeonGreen", Palette.Hex("#22E58B"), true, 0.02f, emission: Palette.Hex("#22E58B") * 0.9f);
        mNeonRed = Toon("NeonRed", Palette.Hex("#FF3B47"), true, 0.02f, emission: Palette.Hex("#FF3B47") * 0.85f);
        mNeonGold = Toon("NeonGold", Palette.Hex("#FFD233"), true, 0.022f, emission: Palette.Hex("#FFB81C") * 0.7f);
        mDuty = Toon("Duty", Palette.Hex("#6B2F92"), true, 0.02f, emission: Palette.Hex("#6B2F92") * 0.25f);
        mJetWhite = Toon("JetWhite", Palette.Hex("#B8C4D6"), true, 0.02f);
        mJetBlue = Toon("JetBlue", Palette.Hex("#1E4C8F"), true, 0.02f);

        mGuardCoat = Toon("GuardCoat", Palette.Hex("#1F3559"), true, 0.025f);
        mGuardHat = Toon("GuardHat", Palette.Hex("#101A2C"), true, 0.024f);
        mGuardSkin = Toon("GuardSkin", Palette.Hex("#E3B496"), true, 0.024f);
        mShadow = Toon("Shadow", Palette.Hex("#0D1017"), false);
        mBottle = Toon("Bottle", Palette.Hex("#29E3CE"), true, 0.022f, emission: Palette.Hex("#29E3CE") * 0.55f);
        mSnack = Toon("Snack", Palette.Hex("#5CE06E"), true, 0.02f, emission: Palette.Hex("#5CE06E") * 0.4f);
        mOrange = Toon("Orange", Palette.Hex("#FF7B29"), true, 0.022f);
        mRed = Toon("Red", Palette.Hex("#E3473C"), true, 0.022f);
        mBlue = Toon("Blue", Palette.Hex("#2563EB"), true, 0.022f);

        mSkin = Toon("Skin", Palette.Hex("#F0C5AD"), true, 0.024f);
        mHair = Toon("Hair", Palette.Hex("#3D271C"), true, 0.024f);
        mBeard = Toon("Beard", Palette.Hex("#A55C2D"), true, 0.02f);
        mCap = Toon("Cap", Palette.Hex("#1B1E25"), true, 0.024f);
        mCapPatch = Toon("CapPatch", Color.white, true, 0.008f, tex: tPat);
        mTieDye = Toon("TieDye", Color.white, true, 0.026f, tex: tTie);
        mTee = Toon("Tee", Color.white, true, 0.024f, tex: tTee);
        mDenim = Toon("Denim", Color.white, true, 0.024f, tex: tDen);
        mBag = Toon("Bag", Palette.Hex("#5D636D"), true, 0.022f);
        mBagTrim = Toon("BagTrim", Palette.Hex("#1F2229"), true, 0.014f);
        mLens = Toon("Lens", Palette.Hex("#364559"), false);
        mWhite = Toon("White", Palette.Hex("#F4F6FA"), true, 0.016f);
        mKeff = Toon("Keff", Palette.Hex("#F3F2EC"), true, 0.024f);
        mKeffBand = Toon("KeffBand", Palette.Hex("#C83E2B"), true, 0.014f);
        mFlatCap = Toon("FlatCap", Palette.Hex("#363B44"), true, 0.024f);
        mTank = Toon("Tank", Palette.Hex("#A8B0BC"), true, 0.024f);
        mJorts = Toon("Jorts", Palette.Hex("#28466E"), true, 0.024f);
    }

    private static void SetupNightAtmosphere()
    {
        var sunGo = new GameObject("MoonLight");
        var moon = sunGo.AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.intensity = 0.55f;
        moon.color = Palette.Hex("#6C95D4");
        moon.shadows = LightShadows.Soft;
        sunGo.transform.rotation = Quaternion.Euler(46f, -35f, 0f);
        RenderSettings.sun = moon;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Palette.Hex("#2B3D60");
        RenderSettings.ambientEquatorColor = Palette.Hex("#222B3F");
        RenderSettings.ambientGroundColor = Palette.Hex("#121724");

        var volGo = new GameObject("Global Volume");
        var vol = volGo.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/LostPassengerVolume.asset");
    }

    private static GameObject Prim(PrimitiveType t, string name, Transform p, Vector3 pos, Vector3 scale, Material m, bool col = false)
    {
        var g = GameObject.CreatePrimitive(t);
        g.name = name;
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m;
        if (!col) { var c = g.GetComponent<Collider>(); if (c != null) Object.DestroyImmediate(c); }
        return g;
    }

    private static void AddSign(string name, Transform p, Vector3 pos, string txt, Color col, Material bg, Vector3 size)
    {
        var b = Prim(PrimitiveType.Cube, name, p, pos, size, bg);
        var tg = new GameObject("Txt", typeof(TextMeshPro));
        tg.transform.SetParent(b.transform, false);
        tg.transform.localPosition = new Vector3(0f, 0f, -0.58f);
        tg.transform.localScale = new Vector3(1f / size.x, 1f / size.y, 1f);
        var tm = tg.GetComponent<TextMeshPro>();
        tm.text = txt; tm.font = tmpFont; tm.fontStyle = FontStyles.Bold;
        tm.alignment = TextAlignmentOptions.Center; tm.color = col;
        tm.enableAutoSizing = true; tm.fontSizeMin = 1.6f; tm.fontSizeMax = 4.2f;
        tm.rectTransform.sizeDelta = new Vector2(size.x * 0.92f, size.y * 0.85f);
    }

    private static void AddPointLamp(Transform p, Vector3 pos, Color col, float range, float intensity)
    {
        var lGo = new GameObject("Lamp");
        lGo.transform.SetParent(p, false);
        lGo.transform.localPosition = pos;
        var l = lGo.AddComponent<Light>();
        l.type = LightType.Point; l.color = col; l.range = range; l.intensity = intensity;
    }

    private static void BuildNightAirport(Transform p, out GameObject baggageDoor)
    {
        // Large 34m x 68m 3:00 AM terminal floor!
        Prim(PrimitiveType.Cube, "Floor", p, new Vector3(0f, -0.2f, 24f), new Vector3(36f, 0.4f, 74f), mFloor, true);
        var ceil = Prim(PrimitiveType.Cube, "Ceiling", p, new Vector3(0f, 8.2f, 24f), new Vector3(36f, 0.4f, 74f), mWall);
        ceil.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        Prim(PrimitiveType.Cube, "BackWall", p, new Vector3(0f, 4f, -12.8f), new Vector3(36f, 8.4f, 0.6f), mWall, true);
        Prim(PrimitiveType.Cube, "FrontWall", p, new Vector3(0f, 4f, 60.8f), new Vector3(36f, 8.4f, 0.6f), mWall, true);
        Prim(PrimitiveType.Cube, "LeftWall", p, new Vector3(-17.8f, 4f, 24f), new Vector3(0.6f, 8.4f, 74f), mWall, true);
        Prim(PrimitiveType.Cube, "RightWall", p, new Vector3(17.8f, 4f, 24f), new Vector3(0.6f, 8.4f, 74f), mWall, true);

        // Pillars & hiding benches across the dark terminal!
        for (float z = -2f; z <= 48f; z += 14f)
        {
            Prim(PrimitiveType.Cube, $"PillarL_{z}", p, new Vector3(-8f, 4f, z), new Vector3(1.1f, 8f, 1.1f), mTrim, true);
            Prim(PrimitiveType.Cube, $"PillarR_{z}", p, new Vector3(8f, 4f, z), new Vector3(1.1f, 8f, 1.1f), mTrim, true);
            Prim(PrimitiveType.Cube, $"Bench_{z}", p, new Vector3(0f, 0.55f, z + 5f), new Vector3(3.6f, 0.65f, 1.1f), mMetal, true);
            AddPointLamp(p, new Vector3(0f, 6.8f, z + 2f), Palette.Hex("#95B8EE"), 18f, 3.2f);
        }

        // WEST: Duty Free Booth (contains Weapon Bottle!)
        Prim(PrimitiveType.Cube, "DutyBooth", p, new Vector3(-13.5f, 1.2f, 12f), new Vector3(4.2f, 2.4f, 8f), mDuty, true);
        AddSign("DutySign", p, new Vector3(-11.2f, 4.4f, 12f), "DUTY FREE\n(CLOSED 3AM)", Palette.AccentGold, mDuty, new Vector3(0.3f, 1.6f, 5.2f));
        AddPointLamp(p, new Vector3(-11.5f, 3.6f, 12f), Palette.Hex("#D46BFF"), 13f, 3.8f);

        // EAST: Working Glowing Green Phone Outlet!
        Prim(PrimitiveType.Cube, "OutletWall", p, new Vector3(14.5f, 1.5f, 16f), new Vector3(2.2f, 3f, 3.2f), mTrim, true);
        var outletGlow = Prim(PrimitiveType.Cube, "WorkingOutlet", p, new Vector3(13.2f, 1.3f, 16f), new Vector3(0.4f, 0.9f, 1.1f), mNeonGreen);
        AddSign("OutletSign", p, new Vector3(13.0f, 3.8f, 16f), "WORKING OUTLET\n(CHARGE PHONE)", Color.black, mNeonGreen, new Vector3(0.3f, 1.3f, 4.4f));
        AddPointLamp(p, new Vector3(12f, 2.6f, 16f), Palette.Hex("#22E58B"), 12f, 4.2f);
        outletGlow.AddComponent<NightInteractable>().kind = NightInteractable.ZoneKind.WorkingOutlet;

        // NORTH: Locked BAGGAGE CLAIM Room (RE-style keycard unlock!)
        Prim(PrimitiveType.Cube, "BagWallL", p, new Vector3(-10.5f, 4f, 36f), new Vector3(14f, 8f, 0.8f), mWall, true);
        Prim(PrimitiveType.Cube, "BagWallR", p, new Vector3(10.5f, 4f, 36f), new Vector3(14f, 8f, 0.8f), mWall, true);
        baggageDoor = Prim(PrimitiveType.Cube, "LockedBaggageDoor", p, new Vector3(0f, 2.5f, 36f), new Vector3(7f, 5f, 0.6f), mNeonRed, true);
        var doorZone = new GameObject("BaggageDoorTrigger").transform;
        doorZone.SetParent(p, false);
        doorZone.position = new Vector3(0f, 1f, 34.5f);
        var dz = doorZone.gameObject.AddComponent<NightInteractable>();
        dz.kind = NightInteractable.ZoneKind.LockedBaggageDoor;
        dz.doorToOpen = baggageDoor;
        dz.radius = 4.2f;
        AddSign("BagDoorSign", p, new Vector3(0f, 5.8f, 35.4f), "BAGGAGE CLAIM\n[RED KEYCARD]", Color.white, mNeonRed, new Vector3(7.2f, 1.5f, 0.3f));
        AddPointLamp(p, new Vector3(0f, 5f, 32f), Palette.Hex("#FF4A55"), 14f, 3.6f);

        // Inside Baggage Claim: Carousel table + Cairo Jet Open CARGO HATCH!
        Prim(PrimitiveType.Cube, "Carousel", p, new Vector3(0f, 0.5f, 45f), new Vector3(10f, 1f, 4f), mMetal, true);
        AddPointLamp(p, new Vector3(0f, 5.8f, 48f), Palette.Hex("#FFD233"), 20f, 4.5f);

        // STOWAWAY CARGO HATCH (End Goal — jump inside the luggage compartment to Cairo!)
        var hatch = Prim(PrimitiveType.Cube, "CargoHatchPad", p, new Vector3(0f, 1.8f, 57.5f), new Vector3(6.5f, 3.6f, 3.2f), mNeonGold);
        Prim(PrimitiveType.Cube, "CargoHole", hatch.transform, new Vector3(0f, -0.05f, -0.45f), new Vector3(0.75f, 0.72f, 0.3f), mShadow);
        AddSign("HatchSign", p, new Vector3(0f, 4.8f, 55.8f), "CARGO HATCH -> CAIRO\n(STOW AWAY WITH BAGS!)", Palette.ShadowDark, mNeonGold, new Vector3(8.2f, 1.5f, 0.3f));
        var hz = hatch.AddComponent<NightInteractable>();
        hz.kind = NightInteractable.ZoneKind.CargoHatch;
        hz.radius = 4.5f;
    }

    private static void BuildPickups(Transform p)
    {
        // 1. Duty Free Bottle (Weapon to BONK Security Guards!)
        var b = Prim(PrimitiveType.Cylinder, "Pickup_WeaponBottle", p, new Vector3(-9.5f, 1.1f, 12f), new Vector3(0.45f, 0.65f, 0.45f), mBottle);
        var bp = b.AddComponent<NightPickup>(); bp.kind = NightKeyItem.WeaponBottle; bp.label = "DUTY FREE BOTTLE";

        // 2. Charger Cable (Left back near sleeping benches)
        var c = Prim(PrimitiveType.Cube, "Pickup_Charger", p, new Vector3(-6.2f, 1.1f, 4f), new Vector3(0.65f, 0.25f, 0.65f), mNeonGreen);
        var cp = c.AddComponent<NightPickup>(); cp.kind = NightKeyItem.ChargerCable; cp.label = "CHARGER CABLE";

        // 3. Energy Sandwiches (+35 HP heals)
        var s1 = Prim(PrimitiveType.Cube, "Snack_1", p, new Vector3(6.5f, 1.1f, 8f), new Vector3(0.6f, 0.35f, 0.6f), mSnack);
        s1.AddComponent<NightPickup>().kind = NightKeyItem.EnergySnack;
        var s2 = Prim(PrimitiveType.Cube, "Snack_2", p, new Vector3(-11f, 1.1f, 28f), new Vector3(0.6f, 0.35f, 0.6f), mSnack);
        s2.AddComponent<NightPickup>().kind = NightKeyItem.EnergySnack;

        // 4. 3 Friends' Suitcases INSIDE Locked Baggage Claim!
        (Vector3 pos, string name, Material m)[] bags =
        {
            (new Vector3(-7.5f, 1.1f, 44f), "CASPER'S BAG", mOrange),
            (new Vector3(0f, 1.6f, 45f), "YOUR SUITCASE", mBlue),
            (new Vector3(7.5f, 1.1f, 44f), "MATE'S BAG", mRed),
        };
        foreach (var bg in bags)
        {
            var g = Prim(PrimitiveType.Cube, $"Bag_{bg.name}", p, bg.pos, new Vector3(1.05f, 0.72f, 0.48f), bg.m);
            Prim(PrimitiveType.Cube, "Stripe", g.transform, Vector3.zero, new Vector3(1.04f, 0.22f, 1.04f), mNeonGold);
            var np = g.AddComponent<NightPickup>(); np.kind = NightKeyItem.LostBag; np.label = bg.name;
        }
    }

    private static void BuildGuards(Transform p)
    {
        BuildGuard(p, "Guard_PatrolA", new[] { new Vector3(-6f, 0f, 14f), new Vector3(6f, 0f, 14f), new Vector3(6f, 0f, 26f), new Vector3(-6f, 0f, 26f) }, false);
        BuildGuard(p, "Guard_Chief_Keycard", new[] { new Vector3(-10f, 0f, 30f), new Vector3(10f, 0f, 30f) }, true);
        BuildGuard(p, "Guard_Baggage", new[] { new Vector3(-8f, 0f, 49f), new Vector3(8f, 0f, 49f) }, false);
    }

    private static void BuildGuard(Transform p, string name, Vector3[] pts, bool chief)
    {
        var g = new GameObject(name);
        g.transform.SetParent(p, false);
        g.transform.position = pts[0];
        Prim(PrimitiveType.Capsule, "Body", g.transform, new Vector3(0f, 0.95f, 0f), new Vector3(0.75f, 0.85f, 0.65f), chief ? mRed : mGuardCoat);
        Prim(PrimitiveType.Sphere, "Head", g.transform, new Vector3(0f, 1.75f, 0f), new Vector3(0.54f, 0.54f, 0.54f), mGuardSkin);
        Prim(PrimitiveType.Cylinder, "Hat", g.transform, new Vector3(0f, 2.02f, 0f), new Vector3(0.62f, 0.14f, 0.62f), chief ? mNeonRed : mGuardHat);
        Prim(PrimitiveType.Cube, "Visor", g.transform, new Vector3(0f, 1.96f, 0.25f), new Vector3(0.45f, 0.06f, 0.28f), mShadow);
        if (chief)
            Prim(PrimitiveType.Cube, "KeyGlow", g.transform, new Vector3(0.42f, 1.0f, 0.35f), new Vector3(0.28f, 0.18f, 0.06f), mNeonRed);

        var spotGo = new GameObject("Flashlight");
        spotGo.transform.SetParent(g.transform, false);
        spotGo.transform.localPosition = new Vector3(0.25f, 1.25f, 0.4f);
        var spot = spotGo.AddComponent<Light>();
        spot.type = LightType.Spot; spot.range = 15f; spot.spotAngle = 52f; spot.intensity = 10f; spot.color = Palette.AccentGold;

        var wpObjs = new Transform[pts.Length];
        for (int i = 0; i < pts.Length; i++)
        {
            var wp = new GameObject($"{name}_WP_{i}").transform;
            wp.SetParent(p, false); wp.position = pts[i];
            wpObjs[i] = wp;
        }
        var ai = g.AddComponent<SecurityGuardAI>();
        ai.waypoints = wpObjs;
        ai.flashlight = spot;
        ai.dropsKeycardOnKo = chief;
        ai.maxHp = chief ? 90f : 55f;
    }

    private static void BuildPeterBraincells(Transform p)
    {
        // Peter #2 (Keffiyeh Legend) & Peter #3 (Cairo Tank) hanging out in the 3:00 AM terminal!
        BuildPeterNpc(p, "Peter_Keffiyeh", new Vector3(-2.6f, 0.02f, 2.5f), 140f, keffiyeh: true, tank: false);
        BuildPeterNpc(p, "Peter_CairoTank", new Vector3(2.8f, 0.02f, 3.0f), -135f, keffiyeh: false, tank: true);
    }

    private static void BuildPeterNpc(Transform p, string name, Vector3 pos, float yaw, bool keffiyeh, bool tank)
    {
        var r = new GameObject(name).transform;
        r.SetParent(p, false); r.position = pos; r.rotation = Quaternion.Euler(0f, yaw, 0f);
        Prim(PrimitiveType.Cube, "Torso", r, new Vector3(0f, 1.02f, 0f), new Vector3(0.62f, 0.78f, 0.44f), tank ? mTank : mTee);
        if (!tank)
        {
            Prim(PrimitiveType.Cube, "OSB", r, new Vector3(0f, 1.03f, -0.17f), new Vector3(0.76f, 0.80f, 0.16f), mTieDye);
            Prim(PrimitiveType.Cube, "OSL", r, new Vector3(-0.275f, 1.03f, 0.05f), new Vector3(0.18f, 0.79f, 0.45f), mTieDye);
            Prim(PrimitiveType.Cube, "OSR", r, new Vector3(0.275f, 1.03f, 0.05f), new Vector3(0.18f, 0.79f, 0.45f), mTieDye);
        }
        Prim(PrimitiveType.Cylinder, "LArm", r, new Vector3(-0.46f, 1.0f, 0f), new Vector3(0.16f, 0.28f, 0.16f), mSkin);
        Prim(PrimitiveType.Cylinder, "RArm", r, new Vector3(0.46f, 1.0f, 0f), new Vector3(0.16f, 0.28f, 0.16f), mSkin);
        Prim(PrimitiveType.Cylinder, "LPant", r, new Vector3(-0.18f, 0.36f, 0f), new Vector3(0.20f, 0.28f, 0.20f), tank ? mJorts : mDenim);
        Prim(PrimitiveType.Cylinder, "RPant", r, new Vector3(0.18f, 0.36f, 0f), new Vector3(0.20f, 0.28f, 0.20f), tank ? mJorts : mDenim);
        Prim(PrimitiveType.Sphere, "Head", r, new Vector3(0f, 1.70f, 0f), new Vector3(0.54f, 0.54f, 0.52f), mSkin);
        Prim(PrimitiveType.Sphere, "Goatee", r, new Vector3(0f, 1.48f, 0.21f), new Vector3(0.22f, 0.18f, 0.18f), mBeard);
        Prim(PrimitiveType.Cube, "Glasses", r, new Vector3(0f, 1.72f, 0.25f), new Vector3(0.42f, 0.12f, 0.06f), mBagTrim);
        if (keffiyeh)
        {
            Prim(PrimitiveType.Sphere, "KeffTop", r, new Vector3(0f, 1.83f, -0.02f), new Vector3(0.62f, 0.40f, 0.60f), mKeff);
            Prim(PrimitiveType.Cube, "KeffBand", r, new Vector3(0f, 1.86f, 0.24f), new Vector3(0.38f, 0.075f, 0.14f), mKeffBand);
        }
        else if (tank)
        {
            Prim(PrimitiveType.Sphere, "FlatCap", r, new Vector3(0f, 1.86f, 0.04f), new Vector3(0.60f, 0.25f, 0.66f), mFlatCap);
        }
    }

    private static GameObject BuildNightFPPlayer(out FPPlayerController fp, out NightPlayerTools tools, out GameObject bottleVM, out GameObject keycardVM)
    {
        var go = new GameObject("FPPlayer_Night");
        go.transform.position = new Vector3(0f, 0.05f, -5f);
        var cc = go.AddComponent<CharacterController>();
        cc.height = 1.85f; cc.radius = 0.42f; cc.center = new Vector3(0f, 0.92f, 0f);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(go.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 1.62f, 0f);
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 70f; cam.nearClipPlane = 0.06f; cam.farClipPlane = 160f;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

        // Player's handheld flashlight (toggle F!)
        var flGo = new GameObject("PlayerFlashlight");
        flGo.transform.SetParent(camGo.transform, false);
        flGo.transform.localPosition = new Vector3(0.18f, -0.08f, 0.15f);
        var fl = flGo.AddComponent<Light>();
        fl.type = LightType.Spot; fl.range = 32f; fl.spotAngle = 56f; fl.intensity = 16f; fl.color = Palette.Hex("#FFF6DA");

        var vm = new GameObject("ViewmodelPivot").transform;
        vm.SetParent(camGo.transform, false);
        vm.localPosition = new Vector3(0.32f, -0.26f, 0.56f);

        bottleVM = Prim(PrimitiveType.Cylinder, "VM_BottleWeapon", vm, Vector3.zero, new Vector3(0.12f, 0.24f, 0.12f), mBottle);
        bottleVM.transform.localRotation = Quaternion.Euler(18f, -12f, 14f);
        bottleVM.SetActive(false);

        keycardVM = Prim(PrimitiveType.Cube, "VM_Keycard", vm, new Vector3(-0.62f, -0.02f, 0.04f), new Vector3(0.18f, 0.11f, 0.015f), mNeonRed);
        keycardVM.transform.localRotation = Quaternion.Euler(18f, 22f, -8f);
        keycardVM.SetActive(false);

        fp = go.AddComponent<FPPlayerController>();
        fp.playerCamera = cam;
        fp.viewmodelPivot = vm;

        tools = go.AddComponent<NightPlayerTools>();
        tools.playerCamera = cam;
        tools.playerFlashlight = fl;
        tools.weaponPivot = vm;
        return go;
    }

    private static RectTransform Panel(string name, Transform p, Color c, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
    {
        var g = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = g.GetComponent<RectTransform>(); rt.SetParent(p, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = oMin; rt.offsetMax = oMax;
        var img = g.GetComponent<Image>(); img.sprite = solidSprite; img.color = c;
        return rt;
    }

    private static TextMeshProUGUI Txt(string name, Transform p, string s, float sz, Color c, TextAlignmentOptions al, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
    {
        var g = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = g.GetComponent<RectTransform>(); rt.SetParent(p, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = oMin; rt.offsetMax = oMax;
        var t = g.GetComponent<TextMeshProUGUI>();
        t.text = s; t.font = tmpFont; t.fontSize = sz; t.color = c; t.alignment = al; t.fontStyle = FontStyles.Bold;
        return t;
    }

    private static Button Btn(string name, Transform p, string label, Color bg, Vector2 a, Vector2 pos, Vector2 size, float fsz)
    {
        var rt = Panel(name, p, bg, a, a, pos - size * 0.5f, pos + size * 0.5f);
        var b = rt.gameObject.AddComponent<Button>();
        var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(1.1f, 1.1f, 1.1f); b.colors = cb;
        Txt("L", rt, label, fsz, Palette.LightText, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return b;
    }

    private static void BuildNightUI(NightAirportDirector dir)
    {
        var cGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var sc = cGo.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920f, 1080f);

        // TITLE
        var title = Panel("TitlePanel", cGo.transform, Palette.WithAlpha(Palette.ShadowDark, 0.85f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dir.titlePanel = title.gameObject;
        Txt("T", title, "LEVEL 2: 3:00 AM AT FRANKFURT", 68f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.08f, 0.60f), new Vector2(0.92f, 0.78f), Vector2.zero, Vector2.zero);
        Txt("S", title, "INTO THE PETER-VERSE  •  ALL 3 BRAINCELLS MUST SURVIVE\nCharge Phone -> BONK Guards for Keycard -> Unlock Bags -> Stow Away in Cargo Hatch!", 24f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0.10f, 0.44f), new Vector2(0.90f, 0.60f), Vector2.zero, Vector2.zero);
        dir.playButton = Btn("StartNightBtn", title, "WAKE UP (3:00 AM)", Palette.PeterShirt, new Vector2(0.5f, 0.28f), Vector2.zero, new Vector2(390f, 84f), 30f);

        // HUD
        var hud = new GameObject("HUDPanel", typeof(RectTransform)).GetComponent<RectTransform>();
        hud.SetParent(cGo.transform, false); hud.anchorMin = Vector2.zero; hud.anchorMax = Vector2.one; hud.offsetMin = Vector2.zero; hud.offsetMax = Vector2.zero;
        dir.hudPanel = hud.gameObject;
        Panel("Crosshair", hud, Palette.WithAlpha(Palette.LightText, 0.85f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-4f, -4f), new Vector2(4f, 4f));

        // RE-style Objectives Checklist (top-left)
        var chk = Panel("ChecklistBox", hud, Palette.WithAlpha(Palette.PanelDark, 0.9f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -245f), new Vector2(440f, -24f));
        dir.checklistText = Txt("ChkTxt", chk, "3:00 AM OBJECTIVES", 17f, Palette.AccentGold, TextAlignmentOptions.TopLeft, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), Vector2.zero, Vector2.zero);
        dir.checklistText.textWrappingMode = TextWrappingModes.Normal;

        // HP bar (bottom-left)
        var hpBox = Panel("HpBox", hud, Palette.WithAlpha(Palette.PanelDark, 0.9f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 24f), new Vector2(360f, 98f));
        dir.hpText = Txt("HpTxt", hpBox, "HP 100/100", 19f, Palette.LightText, TextAlignmentOptions.Left, new Vector2(0.05f, 0.54f), new Vector2(0.95f, 0.95f), Vector2.zero, Vector2.zero);
        var hpBg = Panel("HpBg", hpBox, Palette.ShadowDark, new Vector2(0.05f, 0.14f), new Vector2(0.95f, 0.48f), Vector2.zero, Vector2.zero);
        var hpF = Panel("HpFill", hpBg, Palette.PeterShirt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();
        hpF.type = Image.Type.Filled; hpF.fillMethod = Image.FillMethod.Horizontal; hpF.fillAmount = 1f;
        dir.hpFill = hpF;

        // Bottom-center tool hint
        var hintBg = Panel("HintBg", hud, Palette.WithAlpha(Palette.ShadowDark, 0.85f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-380f, 24f), new Vector2(380f, 68f));
        dir.hotbarHintText = Txt("HintTxt", hintBg, "FIND THE DUTY FREE BOTTLE!  •  F: FLASHLIGHT", 17f, Palette.PropTealLight, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // Messenger GC popup (bottom-left above HP)
        var chat = Panel("ChatBubble", hud, Palette.WithAlpha(Palette.PanelDark, 0.94f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 114f), new Vector2(460f, 214f));
        dir.chatAccent = Panel("Accent", chat, Palette.PropTealLight, new Vector2(0f, 0.90f), Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();
        dir.chatSenderText = Txt("Snd", chat, "PETER", 16f, Palette.AccentGold, TextAlignmentOptions.Left, new Vector2(0.05f, 0.56f), new Vector2(0.95f, 0.86f), Vector2.zero, Vector2.zero);
        dir.chatMessageText = Txt("Msg", chat, "", 17f, Palette.LightText, TextAlignmentOptions.Left, new Vector2(0.05f, 0.10f), new Vector2(0.95f, 0.58f), Vector2.zero, Vector2.zero);
        dir.chatMessageText.textWrappingMode = TextWrappingModes.Normal;
        dir.chatBubble = chat.gameObject;
        chat.gameObject.SetActive(false);
        hud.gameObject.SetActive(false);

        // END
        var end = Panel("EndPanel", cGo.transform, Palette.WithAlpha(Palette.ShadowDark, 0.9f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dir.endPanel = end.gameObject;
        dir.endTitleText = Txt("ET", end, "STOWED AWAY!", 72f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.76f), Vector2.zero, Vector2.zero);
        dir.endSubText = Txt("ES", end, "", 24f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0.12f, 0.40f), new Vector2(0.88f, 0.56f), Vector2.zero, Vector2.zero);
        dir.restartButton = Btn("ReBtn", end, "TRY AGAIN", Palette.PeterShirt, new Vector2(0.5f, 0.28f), new Vector2(-170f, 0f), new Vector2(280f, 76f), 26f);
        dir.backToL1Button = Btn("L1Btn", end, "REPLAY LEVEL 1", Palette.WallPanel, new Vector2(0.5f, 0.28f), new Vector2(170f, 0f), new Vector2(290f, 76f), 24f);
        end.gameObject.SetActive(false);
    }
}
