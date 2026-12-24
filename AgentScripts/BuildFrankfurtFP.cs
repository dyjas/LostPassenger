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

public static class BuildFrankfurtFP
{
    private const string ScenePath = "Assets/Scenes/Level1_FrankfurtFP.unity";
    private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
    private const string Level2Path = "Assets/Scenes/Level2_FrankfurtNight.unity";
    private const string MatDir = "Assets/Materials";
    private const string SolidSpritePath = "Assets/Data/SolidUI.png";

    private static Material mFloor, mLane, mWall, mTrim, mGlass, mMetal, mSignBlue, mSignYellow, mToilet, mDutyFree, mJetWhite, mJetBlue;
    private static Material mSkin, mHair, mBeard, mCap, mCapPatch, mTieDye, mTee, mDenim, mBag, mBagTrim, mLens, mFilter, mEmber, mBottleCap, mWhite, mGold, mRed, mTeal, mOrange;
    private static Material mPitWall, mPitDark, mSpillWater, mSpillCoffee, mWalkway, mHazardStripe, mWood;
    private static Sprite solidSprite;
    private static TMP_FontAsset tmpFont;

    public static string All()
    {
        tmpFont = TMP_Settings.defaultFontAsset;
        solidSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SolidSpritePath);
        MakeMaterials();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SetupLightingAndPost();

        var world = new GameObject("FrankfurtTerminal");
        BuildTerminal(world.transform, out Transform toiletSpot, out Transform dutySpot, out Transform gateSpot, out Transform closingGateBar);
        BuildHazardsAndFlow(world.transform);
        BuildSuitcases(world.transform);

        var peterGo = BuildPeter(out PeterFollower peter);
        peterGo.transform.position = new Vector3(2.3f, 0.02f, -1.5f);
        peterGo.transform.rotation = Quaternion.Euler(0f, 16f, 0f);
        peter.toiletTarget = toiletSpot;
        peter.dutyFreeTarget = dutySpot;
        peter.gateTarget = gateSpot;

        var playerGo = BuildFPPlayer(peter, out FPPlayerController fp, out ItemHotbar hotbar);
        peter.player = playerGo.transform;

        var sys = new GameObject("LevelSystems");
        sys.AddComponent<AirportAudio>();
        var dir = sys.AddComponent<FrankfurtDirector>();
        dir.player = fp;
        dir.peter = peter;
        dir.gateTarget = gateSpot;
        dir.closingGateBar = closingGateBar;
        dir.timeLimit = 80f;
        BuildUI(dir, hotbar);

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MainMenuPath, true),
            new EditorBuildSettingsScene(ScenePath, true),
            new EditorBuildSettingsScene(Level2Path, true),
        };
        AssetDatabase.SaveAssets();
        return "Built EXPANDED LOST PASSENGER Level 1 (118m Frankfurt Sprint Gauntlet + 3 Real Pits + Carts + Walkways + Spills) at " + ScenePath;
    }

    private static Material Toon(string name, Color col, bool outline = true, float ow = 0.022f, Color? emission = null, Texture2D tex = null)
    {
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets", "Materials");
        string path = $"{MatDir}/MatFP_{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("LostPassenger/ComicToon") ?? Shader.Find("Universal Render Pipeline/Lit");
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = shader;
        mat.SetColor("_BaseColor", col);
        mat.SetColor("_ShadowTint", Palette.Hex("#3E4361"));
        mat.SetColor("_RimColor", Palette.Hex("#FFF2C2"));
        mat.SetFloat("_RimPower", 2.8f);
        mat.SetFloat("_RimIntensity", outline ? 0.35f : 0f);
        mat.SetColor("_EmissionColor", emission ?? Color.black);
        mat.SetColor("_OutlineColor", Palette.Hex("#1A1F2B"));
        mat.SetFloat("_OutlineWidth", ow);
        mat.SetFloat("_UseOutline", outline ? 1f : 0f);
        if (mat.HasProperty("_MainTex"))
            mat.SetTexture("_MainTex", tex != null ? tex : Texture2D.whiteTexture);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void MakeMaterials()
    {
        AssetDatabase.ImportAsset("Assets/Shaders/LostPassengerToon.shader", ImportAssetOptions.ForceSynchronousImport);
        var tTie = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_PeterTieDye.png");
        var tTee = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_PeterTee.png");
        var tDen = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_PeterDenim.png");
        var tPat = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_PeterCapPatch.png");
        var tTile = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_AirportTile.png");
        var tWall = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_WallPanel.png");
        var tWood = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_WoodGrain.png");

        mFloor = Toon("Floor", Palette.Hex("#E7EEF5"), false, tex: tTile);
        mFloor.SetTextureScale("_MainTex", new Vector2(8f, 12f));
        mLane = Toon("Lane", Palette.Hex("#F2C43D"), false, emission: Palette.Hex("#F2C43D") * 0.16f);
        mWall = Toon("Wall", Palette.Hex("#EEF3F8"), false, tex: tWall);
        mWall.SetTextureScale("_MainTex", new Vector2(20f, 2f));
        mTrim = Toon("Trim", Palette.Hex("#243447"), true, 0.018f);
        mGlass = Toon("Glass", Palette.Hex("#8FC6EA"), false, emission: Palette.Hex("#8FC6EA") * 0.22f);
        var urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit != null)
        {
            mGlass.shader = urpLit;
            mGlass.SetFloat("_Surface", 1f);
            mGlass.SetFloat("_Blend", 0f);
            mGlass.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mGlass.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mGlass.SetInt("_ZWrite", 0);
            mGlass.renderQueue = 3000;
            mGlass.SetColor("_BaseColor", new Color(0.56f, 0.80f, 0.96f, 0.28f));
        }
        mMetal = Toon("Metal", Palette.Hex("#8A98A8"), true, 0.016f);
        mSignBlue = Toon("SignBlue", Palette.Hex("#184E8A"), true, 0.02f);
        mSignYellow = Toon("SignYellow", Palette.Hex("#FFD233"), true, 0.02f, emission: Palette.Hex("#FFB81C") * 0.30f);
        mToilet = Toon("Toilet", Palette.Hex("#1EA896"), true, 0.022f);
        mDutyFree = Toon("DutyFree", Palette.Hex("#7B3FA0"), true, 0.022f);
        mJetWhite = Toon("JetWhite", Palette.Hex("#F4F6FA"), true, 0.02f);
        mJetBlue = Toon("JetBlue", Palette.Hex("#2157A3"), true, 0.02f);

        mPitWall = Toon("PitWall", Palette.Hex("#363D49"), false, tex: tWall);
        mPitDark = Toon("PitDark", Palette.Hex("#12151C"), false);
        mSpillWater = Toon("SpillWater", Palette.Hex("#36B8FF"), false, emission: Palette.Hex("#239BFF") * 0.35f);
        mSpillCoffee = Toon("SpillCoffee", Palette.Hex("#5B331B"), false, emission: Palette.Hex("#4A2610") * 0.2f);
        mWalkway = Toon("Walkway", Palette.Hex("#18D6A4"), false, emission: Palette.Hex("#18D6A4") * 0.45f);
        mHazardStripe = Toon("HazardStripe", Palette.Hex("#FF9E1B"), true, 0.02f, emission: Palette.Hex("#FF9E1B") * 0.32f);
        mWood = Toon("Wood", Palette.Hex("#C99A5B"), true, 0.02f, tex: tWood);

        mSkin = Toon("Skin", Palette.Hex("#F0C5AD"), true, 0.026f);
        mHair = Toon("Hair", Palette.Hex("#3D271C"), true, 0.026f);
        mBeard = Toon("Beard", Palette.Hex("#A55C2D"), true, 0.022f);
        mCap = Toon("Cap", Palette.Hex("#1B1E25"), true, 0.026f);
        mCapPatch = Toon("CapPatch", Color.white, true, 0.008f, tex: tPat);
        mTieDye = Toon("TieDye", Color.white, true, 0.028f, tex: tTie);
        mTee = Toon("Tee", Color.white, true, 0.026f, tex: tTee);
        mDenim = Toon("Denim", Color.white, true, 0.026f, tex: tDen);
        mBag = Toon("Bag", Palette.Hex("#5D636D"), true, 0.024f);
        mBagTrim = Toon("BagTrim", Palette.Hex("#1F2229"), true, 0.016f);
        mLens = Toon("Lens", Palette.Hex("#364559"), false);
        mFilter = Toon("Filter", Palette.Hex("#DF9446"), true, 0.014f);
        mEmber = Toon("Ember", Palette.Hex("#FF4A1A"), false, emission: Palette.Hex("#FF5500") * 1.4f);
        mBottleCap = Toon("BottleCap", Palette.Hex("#1D8FE1"), true, 0.018f);
        mWhite = Toon("White", Palette.Hex("#F6F7FA"), true, 0.016f);
        mGold = Toon("Gold", Palette.Hex("#F0B838"), true, 0.022f, emission: Palette.Hex("#F0B838") * 0.22f);
        mRed = Toon("Red", Palette.Hex("#E3473C"), true, 0.024f, emission: Palette.Hex("#E3473C") * 0.14f);
        mTeal = Toon("Teal", Palette.Hex("#20C7B5"), true, 0.024f, emission: Palette.Hex("#20C7B5") * 0.25f);
        mOrange = Toon("Orange", Palette.Hex("#FF7B29"), true, 0.024f);
    }

    private static void SetupLightingAndPost()
    {
        var sunGo = new GameObject("SunLight");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.42f;
        sun.color = Palette.Hex("#FFF7E4");
        sun.shadows = LightShadows.Soft;
        sunGo.transform.rotation = Quaternion.Euler(42f, -34f, 0f);
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Palette.Hex("#D4E4F5");
        RenderSettings.ambientEquatorColor = Palette.Hex("#F0EBE1");
        RenderSettings.ambientGroundColor = Palette.Hex("#8B98A6");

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

    private static void FloorSlab(Transform p, string name, float xMin, float xMax, float zMin, float zMax)
    {
        float w = xMax - xMin;
        float d = zMax - zMin;
        Prim(PrimitiveType.Cube, name, p, new Vector3((xMin + xMax) * 0.5f, -0.2f, (zMin + zMax) * 0.5f), new Vector3(w, 0.4f, d), mFloor, true);
    }

    private static void BuildOpenPit(Transform p, string name, float xMin, float xMax, float zMin, float zMax, float respawnZ, float respawnX = 0f)
    {
        float w = xMax - xMin;
        float d = zMax - zMin;
        float cx = (xMin + xMax) * 0.5f;
        float cz = (zMin + zMax) * 0.5f;
        float depth = 3.2f;

        var pit = new GameObject(name).transform;
        pit.SetParent(p, false);

        // Recessed dark pit bottom + concrete shaft walls
        Prim(PrimitiveType.Cube, "Bottom", pit, new Vector3(cx, -depth, cz), new Vector3(w + 0.4f, 0.2f, d + 0.4f), mPitDark, true);
        Prim(PrimitiveType.Cube, "WallN", pit, new Vector3(cx, -depth * 0.5f, zMax), new Vector3(w, depth, 0.25f), mPitWall, true);
        Prim(PrimitiveType.Cube, "WallS", pit, new Vector3(cx, -depth * 0.5f, zMin), new Vector3(w, depth, 0.25f), mPitWall, true);
        Prim(PrimitiveType.Cube, "WallW", pit, new Vector3(xMin, -depth * 0.5f, cz), new Vector3(0.25f, depth, d), mPitWall, true);
        Prim(PrimitiveType.Cube, "WallE", pit, new Vector3(xMax, -depth * 0.5f, cz), new Vector3(0.25f, depth, d), mPitWall, true);

        // Bright orange-yellow caution curbs around the rim so holes read INSTANTLY while sprinting!
        Prim(PrimitiveType.Cube, "CurbS", pit, new Vector3(cx, 0.04f, zMin - 0.14f), new Vector3(w + 0.5f, 0.08f, 0.30f), mHazardStripe);
        Prim(PrimitiveType.Cube, "CurbN", pit, new Vector3(cx, 0.04f, zMax + 0.14f), new Vector3(w + 0.5f, 0.08f, 0.30f), mHazardStripe);
        Prim(PrimitiveType.Cube, "CurbW", pit, new Vector3(xMin - 0.14f, 0.04f, cz), new Vector3(0.30f, 0.08f, d + 0.5f), mHazardStripe);
        Prim(PrimitiveType.Cube, "CurbE", pit, new Vector3(xMax + 0.14f, 0.04f, cz), new Vector3(0.30f, 0.08f, d + 0.5f), mHazardStripe);

        // Traffic cones at corners
        BuildCone(pit, new Vector3(xMin + 0.3f, 0f, zMin - 0.45f));
        BuildCone(pit, new Vector3(xMax - 0.3f, 0f, zMin - 0.45f));
        BuildCone(pit, new Vector3(xMin + 0.3f, 0f, zMax + 0.45f));
        BuildCone(pit, new Vector3(xMax - 0.3f, 0f, zMax + 0.45f));

        // Amber construction point light inside the shaft
        var lGo = new GameObject("PitGlow");
        lGo.transform.SetParent(pit, false);
        lGo.transform.localPosition = new Vector3(cx, -0.5f, cz);
        var l = lGo.AddComponent<Light>();
        l.type = LightType.Point; l.color = Palette.Hex("#FF9E1B"); l.range = 10f; l.intensity = 6.5f;

        // Real trigger volume recessed slightly inside the pit so jumping cleanly over it NEVER triggers!
        var trig = new GameObject("PitTrigger");
        trig.transform.SetParent(pit, false);
        trig.transform.localPosition = new Vector3(cx, -0.65f, cz);
        var bc = trig.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.size = new Vector3(w - 0.35f, 1.15f, d - 0.35f);
        var haz = trig.AddComponent<TerminalHazard>();
        haz.hazardType = TerminalHazardType.FloorPit;
        haz.pitTimePenalty = 2.0f;
        haz.useWorldRespawn = true;
        haz.safeRespawnWorldPos = new Vector3(respawnX, 0.25f, respawnZ);
    }

    private static void BuildCone(Transform p, Vector3 pos)
    {
        var c = new GameObject("Cone").transform;
        c.SetParent(p, false);
        c.localPosition = pos;
        Prim(PrimitiveType.Cube, "Base", c, new Vector3(0f, 0.05f, 0f), new Vector3(0.46f, 0.1f, 0.46f), mTrim);
        Prim(PrimitiveType.Cylinder, "Body", c, new Vector3(0f, 0.38f, 0f), new Vector3(0.28f, 0.32f, 0.28f), mOrange);
        Prim(PrimitiveType.Cylinder, "Band", c, new Vector3(0f, 0.46f, 0f), new Vector3(0.30f, 0.07f, 0.30f), mWhite);
    }

    private static void BuildSign(string name, Transform p, Vector3 pos, string text, Color textColor, Material bgMat, Vector3 size, float yawDeg = 0f)
    {
        var board = Prim(PrimitiveType.Cube, name, p, pos, size, bgMat);
        board.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
        var txtGo = new GameObject("Txt", typeof(TextMeshPro));
        txtGo.transform.SetParent(board.transform, false);
        txtGo.transform.localPosition = new Vector3(0f, 0f, -0.55f);
        txtGo.transform.localScale = new Vector3(1f / size.x, 1f / size.y, 1f);
        var tm = txtGo.GetComponent<TextMeshPro>();
        tm.text = text;
        tm.font = tmpFont;
        tm.fontSize = 4.2f;
        tm.enableAutoSizing = true;
        tm.fontSizeMin = 1.5f;
        tm.fontSizeMax = 4.8f;
        tm.rectTransform.sizeDelta = new Vector2(size.x * 0.92f, size.y * 0.85f);
        tm.textWrappingMode = TextWrappingModes.Normal;
        tm.fontStyle = FontStyles.Bold;
        tm.alignment = TextAlignmentOptions.Center;
        tm.color = textColor;
    }

    private static void BuildTerminal(Transform p, out Transform toiletSpot, out Transform dutySpot, out Transform gateSpot, out Transform closingGateBar)
    {
        // Floor slabs carved cleanly around 3 REAL OPEN MAINTENANCE HOLES!
        // Zone 1: Arrival Bus Drop-off (z = -12..26)
        FloorSlab(p, "Floor_Z1", -12f, 12f, -12f, 26f);
        // Pit 1 (z = 26..30, center hole x = -7..7; wet side ledges x = -12..-7 & 7..12)
        FloorSlab(p, "Floor_P1_Left", -12f, -7f, 26f, 30f);
        FloorSlab(p, "Floor_P1_Right", 7f, 12f, 26f, 30f);
        BuildOpenPit(p, "Pit1_MaintenanceHole", -7f, 7f, 26f, 30f, 23.5f, -3.4f);

        // Zone 2: Security & WC (z = 30..59)
        FloorSlab(p, "Floor_Z2", -12f, 12f, 30f, 59f);
        // Pit 2 (z = 59..63.5, full width trench with narrow yellow plank bridge at x = -5.1!)
        BuildOpenPit(p, "Pit2_Trench", -12f, 12f, 59f, 63.5f, 56.2f, -1.6f);
        var plank = Prim(PrimitiveType.Cube, "PlankBridge", p, new Vector3(-5.1f, 0.04f, 61.25f), new Vector3(2.1f, 0.16f, 5.4f), mWood, true);
        Prim(PrimitiveType.Cube, "PlankRailL", plank.transform, new Vector3(-0.46f, 0.7f, 0f), new Vector3(0.08f, 0.8f, 1f), mHazardStripe);
        Prim(PrimitiveType.Cube, "PlankRailR", plank.transform, new Vector3(0.46f, 0.7f, 0f), new Vector3(0.08f, 0.8f, 1f), mHazardStripe);

        // Zone 3: Duty Free Madness (z = 63.5..89)
        FloorSlab(p, "Floor_Z3", -12f, 12f, 63.5f, 89f);
        // Pit 3 (z = 89..92.8, center hole x = -8.5..8.5 right before Gate B42!)
        FloorSlab(p, "Floor_P3_Left", -12f, -8.5f, 89f, 92.8f);
        FloorSlab(p, "Floor_P3_Right", 8.5f, 12f, 89f, 92.8f);
        BuildOpenPit(p, "Pit3_FinalHurdle", -8.5f, 8.5f, 89f, 92.8f, 86.0f, -3.4f);

        // Zone 4: Gate B42 Final Call Pad (z = 92.8..112)
        FloorSlab(p, "Floor_Z4", -12f, 12f, 92.8f, 112f);

        // Ceiling & glowing skylight light bars across full 124m terminal
        var ceil = Prim(PrimitiveType.Cube, "Ceiling", p, new Vector3(0f, 8.4f, 50f), new Vector3(24.4f, 0.4f, 126f), mWall);
        ceil.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        for (float lz = -2f; lz <= 104f; lz += 12f)
            Prim(PrimitiveType.Cube, $"LightBar_{lz}", p, new Vector3(0f, 8.12f, lz), new Vector3(7.2f, 0.12f, 1.3f), mWhite);

        // Walls + Baseboards + Right panoramic glass windows!
        Prim(PrimitiveType.Cube, "BackWall", p, new Vector3(0f, 4.2f, -12.2f), new Vector3(24.6f, 8.8f, 0.6f), mWall, true);
        Prim(PrimitiveType.Cube, "LeftWall", p, new Vector3(-12.2f, 4.2f, 50f), new Vector3(0.6f, 8.8f, 126f), mWall, true);
        Prim(PrimitiveType.Cube, "LeftBaseboard", p, new Vector3(-11.88f, 0.2f, 50f), new Vector3(0.16f, 0.4f, 125f), mTrim);
        Prim(PrimitiveType.Cube, "RightWindow", p, new Vector3(12.2f, 4.4f, 50f), new Vector3(0.3f, 6.2f, 126f), mGlass);
        Prim(PrimitiveType.Cube, "RightSill", p, new Vector3(12.2f, 0.7f, 50f), new Vector3(0.6f, 1.4f, 126f), mTrim, true);

        // Parked Cairo Express Jet visible through the glass windows at Gate B42!
        var jet = new GameObject("CairoJet").transform;
        jet.SetParent(p, false);
        jet.position = new Vector3(26f, 2.4f, 94f);
        Prim(PrimitiveType.Capsule, "Fuselage", jet, Vector3.zero, new Vector3(4.8f, 12f, 4.8f), mJetWhite).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Prim(PrimitiveType.Cube, "Wings", jet, new Vector3(0f, -0.3f, -1f), new Vector3(26f, 0.4f, 4.8f), mJetBlue);
        Prim(PrimitiveType.Cube, "Tail", jet, new Vector3(0f, 3.8f, -9f), new Vector3(0.5f, 5.6f, 4.2f), mJetBlue);

        // Structural pillars, mullions & waiting benches
        for (float z = 0f; z <= 104f; z += 16f)
        {
            Prim(PrimitiveType.Cube, $"PillarL_{z}", p, new Vector3(-10.8f, 4.2f, z), new Vector3(0.8f, 8.4f, 0.8f), mTrim, true);
            Prim(PrimitiveType.Cube, $"PillarR_{z}", p, new Vector3(10.8f, 4.2f, z), new Vector3(0.8f, 8.4f, 0.8f), mTrim, true);
            Prim(PrimitiveType.Cube, $"Mullion_{z}", p, new Vector3(12.0f, 4.4f, z), new Vector3(0.35f, 6.8f, 0.35f), mTrim);
            Prim(PrimitiveType.Cube, $"Beam_{z}", p, new Vector3(0f, 7.5f, z), new Vector3(24.2f, 0.6f, 0.8f), mTrim);
        }

        // Yellow sprint lane guides on solid sections
        Prim(PrimitiveType.Cube, "Lane1", p, new Vector3(0f, 0.02f, 6.5f), new Vector3(2.1f, 0.04f, 32f), mLane);
        Prim(PrimitiveType.Cube, "Lane2", p, new Vector3(0f, 0.02f, 44.5f), new Vector3(2.1f, 0.04f, 27f), mLane);
        Prim(PrimitiveType.Cube, "Lane3", p, new Vector3(0f, 0.02f, 76f), new Vector3(2.1f, 0.04f, 23f), mLane);
        Prim(PrimitiveType.Cube, "Lane4", p, new Vector3(0f, 0.02f, 99f), new Vector3(2.1f, 0.04f, 11f), mLane);

        // WC / TOILETS alcove (z = 38, left)
        Prim(PrimitiveType.Cube, "ToiletBooth", p, new Vector3(-10.1f, 2.2f, 38f), new Vector3(3.6f, 4.4f, 6.5f), mToilet, true);
        BuildSign("ToiletSign", p, new Vector3(-8.0f, 4.8f, 38f), "WC / TOILETS", Color.white, mToilet, new Vector3(4.4f, 1.4f, 0.3f), -90f);
        toiletSpot = new GameObject("ToiletTarget").transform;
        toiletSpot.SetParent(p, false);
        toiletSpot.position = new Vector3(-6.4f, 0f, 38f);

        // DUTY FREE alcove (z = 71, right)
        Prim(PrimitiveType.Cube, "DutyCounter", p, new Vector3(9.4f, 0.8f, 71f), new Vector3(2.8f, 1.6f, 8.0f), mDutyFree, true);
        BuildSign("DutySign", p, new Vector3(8.2f, 4.7f, 71f), "DUTY FREE\n2 BOTTLES MAX", Palette.AccentGold, mDutyFree, new Vector3(5.4f, 1.6f, 0.3f), 90f);
        dutySpot = new GameObject("DutyFreeTarget").transform;
        dutySpot.SetParent(p, false);
        dutySpot.position = new Vector3(6.4f, 0f, 71f);

        // Overhead zone signs
        BuildSign("Sign1", p, new Vector3(0f, 5.9f, 14f), "JUMP MAINTENANCE HOLE ↑  •  GATE B42", Palette.ShadowDark, mSignYellow, new Vector3(9.2f, 1.3f, 0.3f));
        BuildSign("Sign2", p, new Vector3(0f, 5.9f, 42f), "← WC    TRENCH AHEAD    DUTY FREE →", Palette.ShadowDark, mSignYellow, new Vector3(9.4f, 1.3f, 0.3f));
        BuildSign("Sign3", p, new Vector3(0f, 5.9f, 73f), "FINAL CALL  •  GATE B42  ↑", Color.white, mRed, new Vector3(8.8f, 1.3f, 0.3f));

        // GATE B42 Boarding Archway + Closing Security Bar!
        Prim(PrimitiveType.Cube, "GateWall", p, new Vector3(0f, 4.2f, 110.5f), new Vector3(24.6f, 8.8f, 0.8f), mSignBlue, true);
        Prim(PrimitiveType.Cube, "GateArchL", p, new Vector3(-4.2f, 2.7f, 105f), new Vector3(0.9f, 5.4f, 0.9f), mSignYellow, true);
        Prim(PrimitiveType.Cube, "GateArchR", p, new Vector3(4.2f, 2.7f, 105f), new Vector3(0.9f, 5.4f, 0.9f), mSignYellow, true);
        Prim(PrimitiveType.Cube, "GateTop", p, new Vector3(0f, 5.6f, 105f), new Vector3(10.2f, 1.3f, 0.9f), mSignYellow);
        BuildSign("GateSign", p, new Vector3(0f, 5.6f, 104.4f), "GATE B42  ->  CAIRO", Palette.ShadowDark, mSignYellow, new Vector3(9.0f, 1.1f, 0.2f));
        closingGateBar = Prim(PrimitiveType.Cube, "ClosingGateBar", p, new Vector3(0f, 4.35f, 105f), new Vector3(7.6f, 0.65f, 0.45f), mRed).transform;
        Prim(PrimitiveType.Cylinder, "GateFloorPad", p, new Vector3(0f, 0.04f, 103.2f), new Vector3(7.0f, 0.04f, 7.0f), mTeal);
        gateSpot = new GameObject("GateTarget").transform;
        gateSpot.SetParent(p, false);
        gateSpot.position = new Vector3(0f, 0f, 103.2f);
    }

    private static void BuildSpill(Transform p, string name, Vector3 pos, float w, float d, bool coffee, string msg)
    {
        var s = Prim(PrimitiveType.Cube, name, p, new Vector3(pos.x, 0.03f, pos.z), new Vector3(w, 0.05f, d), coffee ? mSpillCoffee : mSpillWater);
        var bc = s.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.size = new Vector3(1f, 24f, 1f);
        var h = s.AddComponent<TerminalHazard>();
        h.hazardType = TerminalHazardType.SlowSpill;
        h.speedMultiplier = 0.42f;
        h.popupMessage = msg;

        // Yellow A-frame warning sign next to spill
        var cone = new GameObject(name + "_Sign").transform;
        cone.SetParent(p, false);
        cone.position = new Vector3(pos.x + w * 0.42f, 0f, pos.z - d * 0.35f);
        Prim(PrimitiveType.Cube, "A", cone, new Vector3(0f, 0.42f, 0f), new Vector3(0.45f, 0.72f, 0.12f), mSignYellow).transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
    }

    private static void BuildWalkway(Transform p, string name, Vector3 pos, float w, float d, float speed)
    {
        var wk = Prim(PrimitiveType.Cube, name, p, new Vector3(pos.x, 0.045f, pos.z), new Vector3(w, 0.08f, d), mWalkway);
        Prim(PrimitiveType.Cube, "RailL", wk.transform, new Vector3(-0.52f, 3.2f, 0f), new Vector3(0.06f, 6.2f, 1f), mMetal);
        Prim(PrimitiveType.Cube, "RailR", wk.transform, new Vector3(0.52f, 3.2f, 0f), new Vector3(0.06f, 6.2f, 1f), mMetal);
        var bc = wk.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.size = new Vector3(0.95f, 18f, 1f);
        var h = wk.AddComponent<TerminalHazard>();
        h.hazardType = TerminalHazardType.SpeedWalkway;
        h.walkwaySpeed = speed;
    }

    private static void BuildCart(Transform p, string name, float z, float xA, float xB, float speed)
    {
        var cart = new GameObject(name);
        cart.transform.SetParent(p, false);
        cart.transform.position = new Vector3(xA, 0.02f, z);
        Prim(PrimitiveType.Cube, "Chassis", cart.transform, new Vector3(0f, 0.46f, 0f), new Vector3(1.75f, 0.65f, 2.5f), mSignYellow, true);
        Prim(PrimitiveType.Cube, "Cab", cart.transform, new Vector3(0f, 1.1f, 0.55f), new Vector3(1.55f, 0.85f, 1.15f), mOrange, true);
        Prim(PrimitiveType.Cube, "Load", cart.transform, new Vector3(0f, 1.02f, -0.65f), new Vector3(1.35f, 0.58f, 1.05f), mSignBlue, true);
        var beacon = Prim(PrimitiveType.Cube, "Beacon", cart.transform, new Vector3(0f, 1.66f, 0.55f), new Vector3(0.35f, 0.25f, 0.35f), mRed).transform;
        var bl = beacon.gameObject.AddComponent<Light>();
        bl.type = LightType.Point; bl.color = Palette.Hex("#FF6B2B"); bl.range = 8f; bl.intensity = 4.5f;

        var mc = cart.AddComponent<MovingAirportCart>();
        mc.pointA = new Vector3(xA, 0.02f, z);
        mc.pointB = new Vector3(xB, 0.02f, z);
        mc.speed = speed;
        mc.beaconLight = beacon;
    }

    private static void BuildEspresso(Transform p, string name, Vector3 pos)
    {
        var cup = Prim(PrimitiveType.Cylinder, name, p, pos + new Vector3(0f, 0.95f, 0f), new Vector3(0.46f, 0.42f, 0.46f), mGold);
        Prim(PrimitiveType.Cylinder, "Lid", cup.transform, new Vector3(0f, 1.05f, 0f), new Vector3(1.12f, 0.22f, 1.12f), mWhite);
        Prim(PrimitiveType.Cylinder, "Halo", cup.transform, new Vector3(0f, -0.2f, 0f), new Vector3(1.6f, 0.06f, 1.6f), mTeal);
        var h = cup.AddComponent<TerminalHazard>();
        h.hazardType = TerminalHazardType.EspressoBoost;
        h.boostDuration = 4.0f;
    }

    private static void BuildHurdle(Transform p, string name, Vector3 pos, float width)
    {
        Prim(PrimitiveType.Cube, name, p, new Vector3(pos.x, 0.36f, pos.z), new Vector3(width, 0.72f, 0.78f), mOrange, true);
        Prim(PrimitiveType.Cube, name + "_Stripe", p, new Vector3(pos.x, 0.52f, pos.z), new Vector3(width + 0.04f, 0.16f, 0.82f), mSignYellow);
    }

    private static void BuildHazardsAndFlow(Transform p)
    {
        // Wet floor / coffee slow spills (including both safe side ledges on Pit 1 & Pit 3!)
        BuildSpill(p, "Spill_IntroL", new Vector3(-2.8f, 0f, 8.5f), 4.6f, 3.8f, false, "WET FLOOR — SLOWED!");
        BuildSpill(p, "Spill_IntroR", new Vector3(3.4f, 0f, 11.2f), 4.0f, 3.5f, true, "COFFEE SPILL — SLOWED!");
        BuildSpill(p, "Spill_P1L", new Vector3(-9.5f, 0f, 28f), 4.6f, 4.0f, false, "SAFE LEDGE — WET FLOOR!");
        BuildSpill(p, "Spill_P1R", new Vector3(9.5f, 0f, 28f), 4.6f, 4.0f, false, "SAFE LEDGE — WET FLOOR!");
        BuildSpill(p, "Spill_WC", new Vector3(0.4f, 0f, 43.5f), 6.2f, 4.2f, false, "MOP ZONE — SLOWED!");
        BuildSpill(p, "Spill_Duty", new Vector3(-2.2f, 0f, 74.5f), 5.8f, 4.4f, true, "SPILLED ESPRESSO!");
        BuildSpill(p, "Spill_P3L", new Vector3(-10.2f, 0f, 90.9f), 3.2f, 3.8f, false, "WET LEDGE — SLOWED!");
        BuildSpill(p, "Spill_P3R", new Vector3(10.2f, 0f, 90.9f), 3.2f, 3.8f, false, "WET LEDGE — SLOWED!");

        // Moving Walkway Boost Strips (line up right into jumpable pits!)
        BuildWalkway(p, "Walkway_Pit1Launch", new Vector3(0f, 0f, 20.4f), 3.0f, 8.8f, 5.8f);
        BuildWalkway(p, "Walkway_Pit2Launch", new Vector3(3.4f, 0f, 53.0f), 2.8f, 9.0f, 6.2f);
        BuildWalkway(p, "Walkway_DutyBypass", new Vector3(-7.0f, 0f, 71.0f), 2.6f, 10.5f, 5.6f);
        BuildWalkway(p, "Walkway_FinalLaunch", new Vector3(0f, 0f, 83.2f), 3.0f, 8.2f, 6.0f);

        // Sweeping Moving Baggage Carts
        BuildCart(p, "Cart_1", 14.5f, -8.2f, 8.2f, 5.6f);
        BuildCart(p, "Cart_2", 47.8f, 8.2f, -8.2f, 6.4f);
        BuildCart(p, "Cart_3", 78.8f, -8.2f, 8.2f, 7.1f);

        // Low jumpable suitcase hurdles
        BuildHurdle(p, "Hurdle_1", new Vector3(0f, 0f, 5.5f), 4.2f);
        BuildHurdle(p, "Hurdle_2", new Vector3(-3.0f, 0f, 34.8f), 4.6f);
        BuildHurdle(p, "Hurdle_3", new Vector3(3.2f, 0f, 36.2f), 4.2f);
        BuildHurdle(p, "Hurdle_4", new Vector3(0.8f, 0f, 68.5f), 5.0f);

        // Optional Espresso Turbo Pickups (off-center rewards!)
        BuildEspresso(p, "Espresso_1", new Vector3(7.6f, 0f, 18.0f));
        BuildEspresso(p, "Espresso_2", new Vector3(-7.8f, 0f, 50.5f));
        BuildEspresso(p, "Espresso_3", new Vector3(7.4f, 0f, 67.5f));
    }

    private static void BuildSuitcases(Transform p)
    {
        (Vector3 pos, string owner, Material mat)[] bags =
        {
            (new Vector3(-6.8f, 0.72f, 11.5f), "CASPER'S BAG", mOrange),
            (new Vector3(6.8f, 0.72f, 41.0f), "YOUR SUITCASE", mSignBlue),
            (new Vector3(-6.2f, 0.72f, 74.0f), "MATE'S BAG", mRed),
        };
        for (int i = 0; i < bags.Length; i++)
        {
            var b = Prim(PrimitiveType.Cube, $"Bag_{i}", p, bags[i].pos, new Vector3(1.05f, 0.75f, 0.48f), bags[i].mat);
            Prim(PrimitiveType.Cube, "Handle", b.transform, new Vector3(0f, 0.68f, 0f), new Vector3(0.4f, 0.35f, 0.16f), mTrim);
            Prim(PrimitiveType.Cube, "Stripe", b.transform, new Vector3(0f, 0f, 0f), new Vector3(1.03f, 0.22f, 1.03f), mSignYellow);
            var lp = b.AddComponent<LuggagePickup>();
            lp.ownerLabel = bags[i].owner;
        }
    }

    private static GameObject BuildPeter(out PeterFollower pf)
    {
        var root = new GameObject("PeterRubclub");
        var torso = new GameObject("TorsoPivot").transform;
        torso.SetParent(root.transform, false);
        torso.localPosition = new Vector3(0f, 0.86f, 0f);

        Prim(PrimitiveType.Cube, "GraphicTee", torso, new Vector3(0f, 0.16f, 0.04f), new Vector3(0.62f, 0.78f, 0.44f), mTee);
        Prim(PrimitiveType.Cube, "OSBack", torso, new Vector3(0f, 0.17f, -0.17f), new Vector3(0.76f, 0.80f, 0.16f), mTieDye);
        Prim(PrimitiveType.Cube, "OSL", torso, new Vector3(-0.275f, 0.17f, 0.05f), new Vector3(0.18f, 0.79f, 0.45f), mTieDye);
        Prim(PrimitiveType.Cube, "OSR", torso, new Vector3(0.275f, 0.17f, 0.05f), new Vector3(0.18f, 0.79f, 0.45f), mTieDye);
        Prim(PrimitiveType.Cube, "StrapF", torso, new Vector3(-0.02f, 0.22f, 0.265f), new Vector3(0.09f, 0.86f, 0.05f), mBagTrim).transform.localRotation = Quaternion.Euler(0f, 0f, -31f);
        Prim(PrimitiveType.Cube, "Bag", torso, new Vector3(-0.22f, -0.24f, 0.28f), new Vector3(0.32f, 0.36f, 0.12f), mBag);
        var bt = Prim(PrimitiveType.Cylinder, "PocketBottle", torso, new Vector3(0.36f, -0.26f, 0.16f), new Vector3(0.11f, 0.16f, 0.11f), mLens);
        Prim(PrimitiveType.Cylinder, "Cap", bt.transform, new Vector3(0f, 1.05f, 0f), new Vector3(0.62f, 0.32f, 0.62f), mBottleCap);

        var head = new GameObject("HeadPivot").transform;
        head.SetParent(torso, false);
        head.localPosition = new Vector3(0f, 0.64f, 0.02f);
        Prim(PrimitiveType.Sphere, "Head", head, new Vector3(0f, 0.20f, 0f), new Vector3(0.54f, 0.54f, 0.52f), mSkin);
        Prim(PrimitiveType.Sphere, "Nose", head, new Vector3(0f, 0.18f, 0.275f), new Vector3(0.12f, 0.11f, 0.14f), mSkin);
        Prim(PrimitiveType.Sphere, "Goatee", head, new Vector3(0f, -0.02f, 0.21f), new Vector3(0.22f, 0.18f, 0.18f), mBeard);
        Prim(PrimitiveType.Sphere, "Mustache", head, new Vector3(0f, 0.088f, 0.255f), new Vector3(0.22f, 0.068f, 0.085f), mBeard);
        Prim(PrimitiveType.Cube, "FrameL", head, new Vector3(-0.125f, 0.22f, 0.255f), new Vector3(0.19f, 0.13f, 0.045f), mBagTrim);
        Prim(PrimitiveType.Cube, "FrameR", head, new Vector3(0.125f, 0.22f, 0.255f), new Vector3(0.19f, 0.13f, 0.045f), mBagTrim);
        Prim(PrimitiveType.Cube, "LensL", head, new Vector3(-0.125f, 0.22f, 0.27f), new Vector3(0.145f, 0.088f, 0.028f), mLens);
        Prim(PrimitiveType.Cube, "LensR", head, new Vector3(0.125f, 0.22f, 0.27f), new Vector3(0.145f, 0.088f, 0.028f), mLens);

        var cig = new GameObject("Cig").transform;
        cig.SetParent(head, false);
        cig.localPosition = new Vector3(0.04f, 0.055f, 0.27f);
        cig.localRotation = Quaternion.Euler(108f, 16f, 0f);
        Prim(PrimitiveType.Cylinder, "F", cig, new Vector3(0f, 0.04f, 0f), new Vector3(0.042f, 0.042f, 0.042f), mFilter);
        Prim(PrimitiveType.Cylinder, "P", cig, new Vector3(0f, 0.15f, 0f), new Vector3(0.040f, 0.085f, 0.040f), mWhite);
        Prim(PrimitiveType.Sphere, "E", cig, new Vector3(0f, 0.24f, 0f), new Vector3(0.042f, 0.042f, 0.042f), mEmber);

        Prim(PrimitiveType.Sphere, "HairB", head, new Vector3(0f, 0.16f, -0.22f), new Vector3(0.56f, 0.42f, 0.30f), mHair);
        Prim(PrimitiveType.Sphere, "HairL", head, new Vector3(-0.31f, 0.20f, -0.06f), new Vector3(0.22f, 0.18f, 0.18f), mHair);
        Prim(PrimitiveType.Sphere, "HairR", head, new Vector3(0.31f, 0.20f, -0.06f), new Vector3(0.22f, 0.18f, 0.18f), mHair);
        Prim(PrimitiveType.Sphere, "Cap", head, new Vector3(0f, 0.34f, -0.02f), new Vector3(0.58f, 0.36f, 0.57f), mCap);
        Prim(PrimitiveType.Sphere, "Brim", head, new Vector3(0f, 0.30f, 0.26f), new Vector3(0.49f, 0.065f, 0.36f), mCap).transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
        Prim(PrimitiveType.Cube, "VansPatch", head, new Vector3(0f, 0.415f, 0.251f), new Vector3(0.20f, 0.10f, 0.006f), mCapPatch).transform.localRotation = Quaternion.Euler(-24f, 0f, 0f);

        var la = new GameObject("LeftArm").transform; la.SetParent(torso, false); la.localPosition = new Vector3(-0.46f, 0.40f, 0f);
        Prim(PrimitiveType.Cylinder, "LS", la, new Vector3(0f, -0.12f, 0f), new Vector3(0.22f, 0.15f, 0.22f), mTieDye);
        Prim(PrimitiveType.Cylinder, "LA", la, new Vector3(0f, -0.34f, 0f), new Vector3(0.15f, 0.19f, 0.15f), mSkin);

        var ra = new GameObject("RightArm").transform; ra.SetParent(torso, false); ra.localPosition = new Vector3(0.46f, 0.40f, 0f);
        Prim(PrimitiveType.Cylinder, "RS", ra, new Vector3(0f, -0.12f, 0f), new Vector3(0.22f, 0.15f, 0.22f), mTieDye);
        Prim(PrimitiveType.Cylinder, "RA", ra, new Vector3(0f, -0.34f, 0f), new Vector3(0.15f, 0.19f, 0.15f), mSkin);

        var ll = new GameObject("LeftLeg").transform; ll.SetParent(root.transform, false); ll.localPosition = new Vector3(-0.18f, 0.65f, 0f);
        Prim(PrimitiveType.Cylinder, "LP", ll, new Vector3(0f, -0.28f, 0f), new Vector3(0.205f, 0.28f, 0.205f), mDenim);
        Prim(PrimitiveType.Cube, "LShoe", ll, new Vector3(0f, -0.58f, 0.08f), new Vector3(0.21f, 0.13f, 0.34f), mCap);

        var rl = new GameObject("RightLeg").transform; rl.SetParent(root.transform, false); rl.localPosition = new Vector3(0.18f, 0.65f, 0f);
        Prim(PrimitiveType.Cylinder, "RP", rl, new Vector3(0f, -0.28f, 0f), new Vector3(0.205f, 0.28f, 0.205f), mDenim);
        Prim(PrimitiveType.Cube, "RShoe", rl, new Vector3(0f, -0.58f, 0.08f), new Vector3(0.21f, 0.13f, 0.34f), mCap);

        // Soft trigger collider on Peter so slow-spill gag fires when he walks across spills
        var cap = root.AddComponent<CapsuleCollider>();
        cap.isTrigger = true;
        cap.height = 1.8f;
        cap.center = new Vector3(0f, 0.9f, 0f);

        pf = root.AddComponent<PeterFollower>();
        pf.torsoPivot = torso;
        pf.leftLeg = ll;
        pf.rightLeg = rl;
        pf.leftArm = la;
        pf.rightArm = ra;
        return root;
    }

    private static GameObject BuildFPPlayer(PeterFollower peter, out FPPlayerController fp, out ItemHotbar hotbar)
    {
        var go = new GameObject("FPPlayer");
        go.transform.position = new Vector3(0f, 0.08f, -5.5f);
        var cc = go.AddComponent<CharacterController>();
        cc.height = 1.85f;
        cc.radius = 0.42f;
        cc.center = new Vector3(0f, 0.92f, 0f);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(go.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 1.62f, 0f);
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 70f;
        cam.nearClipPlane = 0.06f;
        cam.farClipPlane = 200f;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

        var vm = new GameObject("ViewmodelPivot").transform;
        vm.SetParent(camGo.transform, false);
        vm.localPosition = new Vector3(0.32f, -0.26f, 0.56f);

        var phone = Prim(PrimitiveType.Cube, "VM_Phone", vm, Vector3.zero, new Vector3(0.14f, 0.24f, 0.025f), mBagTrim);
        phone.transform.localRotation = Quaternion.Euler(12f, -18f, 4f);
        Prim(PrimitiveType.Cube, "Screen", phone.transform, new Vector3(0f, 0f, -0.55f), new Vector3(0.86f, 0.86f, 0.1f), mTeal);

        var pass = Prim(PrimitiveType.Cube, "VM_BoardingPass", vm, new Vector3(0f, 0.02f, 0.02f), new Vector3(0.28f, 0.14f, 0.015f), mWhite);
        pass.transform.localRotation = Quaternion.Euler(18f, -16f, 6f);
        Prim(PrimitiveType.Cube, "Header", pass.transform, new Vector3(0f, 0.34f, -0.55f), new Vector3(1f, 0.28f, 0.1f), mSignBlue);
        pass.SetActive(false);

        var pita = Prim(PrimitiveType.Cylinder, "VM_FreePita", vm, new Vector3(-0.02f, -0.02f, 0.04f), new Vector3(0.26f, 0.04f, 0.26f), mGold);
        pita.transform.localRotation = Quaternion.Euler(65f, -20f, 0f);
        pita.SetActive(false);

        var cash = Prim(PrimitiveType.Cube, "VM_TwoZilla", vm, Vector3.zero, new Vector3(0.22f, 0.12f, 0.02f), mTeal);
        cash.transform.localRotation = Quaternion.Euler(16f, -22f, 10f);
        Prim(PrimitiveType.Cube, "Band", cash.transform, Vector3.zero, new Vector3(0.22f, 1.05f, 1.08f), mSignYellow);
        cash.SetActive(false);

        fp = go.AddComponent<FPPlayerController>();
        fp.playerCamera = cam;
        fp.viewmodelPivot = vm;
        fp.sprintSpeed = 10.0f;
        fp.jumpVelocity = 8.1f;

        hotbar = go.AddComponent<ItemHotbar>();
        hotbar.playerCamera = cam;
        hotbar.peter = peter;
        hotbar.pitaMaterial = mGold;
        hotbar.viewmodels = new[] { phone, pass, pita, cash };
        return go;
    }

    private static RectTransform Panel(string name, Transform p, Color c, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
    {
        var g = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = g.GetComponent<RectTransform>();
        rt.SetParent(p, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = oMin; rt.offsetMax = oMax;
        var img = g.GetComponent<Image>(); img.sprite = solidSprite; img.color = c;
        return rt;
    }

    private static TextMeshProUGUI Txt(string name, Transform p, string s, float sz, Color c, TextAlignmentOptions al, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
    {
        var g = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = g.GetComponent<RectTransform>();
        rt.SetParent(p, false);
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

    private static void BuildUI(FrankfurtDirector dir, ItemHotbar hotbar)
    {
        var cGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = cGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var sc = cGo.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920f, 1080f);

        // Full-screen red flash vignette (Pit fall / cart hit / Final Call pulse)
        var df = Panel("DamageFlash", canvas.transform, new Color(0.95f, 0.14f, 0.12f, 0f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();
        df.raycastTarget = false;
        dir.damageFlash = df;

        // TITLE
        var title = Panel("TitlePanel", canvas.transform, Palette.WithAlpha(Palette.ShadowDark, 0.72f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dir.titlePanel = title.gameObject;
        Txt("GameTitle", title, "LOST PASSENGER", 96f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.1f, 0.58f), new Vector2(0.9f, 0.80f), Vector2.zero, Vector2.zero);
        Txt("Sub", title, "LEVEL 1  •  FRANKFURT LAST CALL  •  118m TERMINAL SPRINT", 28f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0.1f, 0.48f), new Vector2(0.9f, 0.58f), Vector2.zero, Vector2.zero);
        dir.playButton = Btn("PlayBtn", title, "START SPRINT", Palette.PeterShirt, new Vector2(0.5f, 0.34f), Vector2.zero, new Vector2(360f, 88f), 32f);
        Txt("Hints", title, "SHIFT: SPRINT  •  SPACE: JUMP HOLES  •  C: CROUCH  •  1-4: ITEMS  •  M: MENU", 20f, Palette.PropTealLight, TextAlignmentOptions.Center, new Vector2(0.08f, 0.14f), new Vector2(0.92f, 0.22f), Vector2.zero, Vector2.zero);

        // HUD
        var hud = new GameObject("HUDPanel", typeof(RectTransform)).GetComponent<RectTransform>();
        hud.SetParent(canvas.transform, false); hud.anchorMin = Vector2.zero; hud.anchorMax = Vector2.one; hud.offsetMin = Vector2.zero; hud.offsetMax = Vector2.zero;
        dir.hudPanel = hud.gameObject;

        // Crosshair dot
        Panel("Crosshair", hud, Palette.WithAlpha(Palette.LightText, 0.85f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-4f, -4f), new Vector2(4f, 4f));

        // Top objective bar
        var top = Panel("TopBar", hud, Palette.WithAlpha(Palette.PanelDark, 0.9f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-360f, -120f), new Vector2(360f, -24f));
        dir.timerText = Txt("Timer", top, "GATE CLOSES  01:20", 34f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0f, 0.45f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero);
        dir.objectiveText = Txt("Obj", top, "BAGS 0/3   •   GATE B42: 109m", 18f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0f, 0.08f), new Vector2(1f, 0.46f), Vector2.zero, Vector2.zero);

        // Top-center dynamic alert banner (SLIPPERY! / FELL IN HOLE! / FINAL CALL!)
        var ab = Panel("AlertBanner", hud, Palette.WithAlpha(Palette.ShadowDark, 0.88f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-280f, -182f), new Vector2(280f, -132f));
        dir.alertText = Txt("AlertTxt", ab, "", 24f, Palette.HazardRed, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dir.alertBanner = ab.gameObject;
        ab.gameObject.SetActive(false);

        // Peter live status pill (top-left)
        var pStat = Panel("PeterStatus", hud, Palette.WithAlpha(Palette.PanelDark, 0.88f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -86f), new Vector2(440f, -28f));
        dir.peterStatusText = Txt("PSTxt", pStat, "PETER: FOLLOWING (3m)", 18f, Palette.PropTealLight, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // Live Messenger chat popup (bottom-left)
        var chat = Panel("ChatBubble", hud, Palette.WithAlpha(Palette.PanelDark, 0.94f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 138f), new Vector2(460f, 246f));
        dir.chatAccent = Panel("Accent", chat, Palette.PropTealLight, new Vector2(0f, 0.90f), Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();
        dir.chatSenderText = Txt("Snd", chat, "PETER", 16f, Palette.AccentGold, TextAlignmentOptions.Left, new Vector2(0.05f, 0.56f), new Vector2(0.95f, 0.86f), Vector2.zero, Vector2.zero);
        dir.chatMessageText = Txt("Msg", chat, "which gate to go to?", 18f, Palette.LightText, TextAlignmentOptions.Left, new Vector2(0.05f, 0.10f), new Vector2(0.95f, 0.58f), Vector2.zero, Vector2.zero);
        dir.chatMessageText.textWrappingMode = TextWrappingModes.Normal;
        dir.chatBubble = chat.gameObject;
        chat.gameObject.SetActive(false);

        // Stamina bar (bottom-right)
        var stamBg = Panel("StaminaBg", hud, Palette.WithAlpha(Palette.PanelDark, 0.92f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-310f, 40f), new Vector2(-34f, 74f));
        dir.staminaFill = Panel("Fill", stamBg, Palette.AccentGold, Vector2.zero, Vector2.one, new Vector2(3f, 3f), new Vector2(-3f, -3f)).GetComponent<Image>();
        dir.staminaLabel = Txt("StamLbl", hud, "STAMINA", 16f, Palette.LightText, TextAlignmentOptions.Right, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-310f, 78f), new Vector2(-36f, 102f));

        // Physical Hotbar (bottom-center — 4 slots!)
        string[] names = { "1\nPHONE", "2\nPASS", "3\nPITA", "4\n2 ZILLA" };
        for (int i = 0; i < 4; i++)
        {
            var sb = Panel($"Slot_{i}", hud, Palette.WithAlpha(Palette.PanelDark, 0.88f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-212f + i * 108f, 26f), new Vector2(-114f + i * 108f, 108f));
            hotbar.slotBgs[i] = sb.GetComponent<Image>();
            Txt("Lbl", sb, names[i], 16f, Palette.LightText, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }
        var heldBg = Panel("HeldLblBg", hud, Palette.WithAlpha(Palette.ShadowDark, 0.82f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-280f, 114f), new Vector2(280f, 148f));
        hotbar.heldItemLabel = Txt("HeldLbl", heldBg, "PHONE  [LMB: CALL PETER]", 17f, Palette.AccentGold, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        hud.gameObject.SetActive(false);

        // END
        var end = Panel("EndPanel", canvas.transform, Palette.WithAlpha(Palette.ShadowDark, 0.88f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dir.endPanel = end.gameObject;
        dir.endTitleText = Txt("EndT", end, "BOARDED!", 72f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.1f, 0.56f), new Vector2(0.9f, 0.76f), Vector2.zero, Vector2.zero);
        dir.endSubText = Txt("EndS", end, "", 24f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0.12f, 0.40f), new Vector2(0.88f, 0.56f), Vector2.zero, Vector2.zero);
        dir.restartButton = Btn("RestartBtn", end, "TRY AGAIN", Palette.WallPanel, new Vector2(0.5f, 0.28f), new Vector2(-175f, 0f), new Vector2(280f, 76f), 26f);
        dir.nextLevelButton = Btn("NextLvlBtn", end, "LEVEL 2: 3AM ->", Palette.PeterShirt, new Vector2(0.5f, 0.28f), new Vector2(175f, 0f), new Vector2(320f, 76f), 26f);
        dir.nextLevelButton.gameObject.SetActive(false);
        end.gameObject.SetActive(false);
    }
}
