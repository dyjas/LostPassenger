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

public static class BuildCairo
{
    private const string ScenePath = "Assets/Scenes/Level3_CairoReunion.unity";
    private const string MatDir = "Assets/Materials";
    private const string SolidSpritePath = "Assets/Data/SolidUI.png";

    private static Material mSand, mSandDark, mStone, mPyramid, mPlazaTile, mAwningRed, mAwningTeal, mAwningPurple, mAwningGold;
    private static Material mTrunk, mLeaf, mTrim, mGold, mRed, mTeal, mPurple, mWhite, mBlack, mSkinOlive, mIceBlue, mLime, mTote, mJeans, mCigOrange;
    private static Material mSkin, mHair, mBeard, mCap, mCapPatch, mTieDye, mTee, mDenim, mBag, mBagTrim, mLens, mOrange, mBlue;
    private static Material mHotelWall, mCarpet, mWood, mGlass, mTaxiBlack, mCamelTan;
    private static Sprite solidSprite;
    private static TMP_FontAsset tmpFont;

    public static string All()
    {
        tmpFont = TMP_Settings.defaultFontAsset;
        solidSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SolidSpritePath);
        MakeMaterials();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SetupCairoAtmosphere();

        var world = new GameObject("GizaOpenWorld");
        BuildGroundAndPyramids(world.transform);
        BuildGizaSkyline(world.transform);
        BuildGizaHotel(world.transform);
        BuildRooftopBalcony(world.transform);
        BuildMiniMart(world.transform);
        BuildBazaarDistricts(world.transform);
        BuildStoryStalls(world.transform);
        BuildStreetNPCs(world.transform);
        BuildCollectibles(world.transform);
        BuildHustlers(world.transform);
        BuildFriendsOutside(world.transform);
        BuildKeffiyehSeller(world.transform, new Vector3(0f, 0.02f, 74f));
        BuildSandMotes(world.transform);

        var playerGo = BuildPlayer(out FPPlayerController fp, out Camera cam, out GameObject schVM, out GameObject laysVM);

        var sys = new GameObject("CairoSystems");
        sys.AddComponent<AirportAudio>();
        var dir = sys.AddComponent<CairoDirector>();
        dir.player = fp;
        dir.playerCamera = cam;
        BuildUI(dir, playerGo, schVM, laysVM);

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Level1_FrankfurtFP.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Level2_FrankfurtNight.unity", true),
            new EditorBuildSettingsScene(ScenePath, true),
        };
        AssetDatabase.SaveAssets();
        return "Built POLISHED OPEN-WORLD GIZA HUB (Hotel + Rooftop Pyramid Balcony + Mini-Mart w/ Schweppes & Lay's + Skyline + Minarets + 10 NPCs + 3 Pyramids + Sphinx + Keffiyeh Seller) at " + ScenePath;
    }

    private static Material Toon(string name, Color col, bool outline = true, float ow = 0.022f, Color? emission = null, Texture2D tex = null, Vector2? tiling = null)
    {
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets", "Materials");
        string path = $"{MatDir}/MatCairo_{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var sh = Shader.Find("LostPassenger/ComicToon") ?? Shader.Find("Universal Render Pipeline/Lit");
        if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = sh;
        mat.SetColor("_BaseColor", col);
        mat.SetColor("_ShadowTint", Palette.Hex("#5B4535"));
        mat.SetColor("_RimColor", Palette.Hex("#FFE9A8"));
        mat.SetFloat("_RimPower", 2.8f);
        mat.SetFloat("_RimIntensity", outline ? 0.34f : 0f);
        mat.SetColor("_EmissionColor", emission ?? Color.black);
        mat.SetColor("_OutlineColor", Palette.Hex("#201812"));
        mat.SetFloat("_OutlineWidth", ow);
        mat.SetFloat("_UseOutline", outline ? 1f : 0f);
        if (mat.HasProperty("_MainTex"))
        {
            mat.SetTexture("_MainTex", tex != null ? tex : Texture2D.whiteTexture);
            mat.SetTextureScale("_MainTex", tiling ?? Vector2.one);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void MakeMaterials()
    {
        AssetDatabase.ImportAsset("Assets/Shaders/LostPassengerToon.shader", ImportAssetOptions.ForceSynchronousImport);
        var tTile = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_AirportTile.png");
        var tWall = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_WallPanel.png");
        var tWood = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_WoodGrain.png");
        var tTie = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_PeterTieDye.png");
        var tTee = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_PeterTee.png");
        var tDen = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_PeterDenim.png");
        var tPat = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_PeterCapPatch.png");

        mSand = Toon("Sand", Palette.Hex("#E7C389"), false);
        mSandDark = Toon("SandDark", Palette.Hex("#D1A263"), false);
        mStone = Toon("Stone", Palette.Hex("#DFBA8A"), false, tex: tWall, tiling: new Vector2(10f, 2f));
        mHotelWall = Toon("HotelWall", Palette.Hex("#F3E5CE"), false, tex: tWall, tiling: new Vector2(6f, 2f));
        mCarpet = Toon("Carpet", Palette.Hex("#8E2C3B"), false);
        mWood = Toon("Wood", Color.white, true, 0.02f, tex: tWood, tiling: new Vector2(2f, 2f));
        mPyramid = Toon("Pyramid", Palette.Hex("#D8A661"), true, 0.015f);
        mPlazaTile = Toon("PlazaTile", Palette.Hex("#E6CFA8"), false, tex: tTile, tiling: new Vector2(14f, 18f));
        mAwningRed = Toon("AwningRed", Palette.Hex("#D94238"), true, 0.02f);
        mAwningTeal = Toon("AwningTeal", Palette.Hex("#1FA896"), true, 0.02f);
        mAwningPurple = Toon("AwningPurple", Palette.Hex("#823EA6"), true, 0.02f);
        mAwningGold = Toon("AwningGold", Palette.Hex("#F2B824"), true, 0.02f, emission: Palette.Hex("#F2B824") * 0.22f);
        mTaxiBlack = Toon("TaxiBlack", Palette.Hex("#1C222B"), true, 0.022f);
        mCamelTan = Toon("CamelTan", Palette.Hex("#BA8548"), true, 0.024f);

        mGlass = Toon("Glass", Palette.Hex("#8FC6EA"), false);
        var urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit != null)
        {
            mGlass.shader = urpLit;
            mGlass.SetFloat("_Surface", 1f);
            mGlass.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mGlass.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mGlass.SetInt("_ZWrite", 0);
            mGlass.renderQueue = 3000;
            mGlass.SetColor("_BaseColor", new Color(0.56f, 0.80f, 0.96f, 0.28f));
        }

        mTrunk = Toon("Trunk", Palette.Hex("#7D5635"), true, 0.02f);
        mLeaf = Toon("Leaf", Palette.Hex("#39A159"), true, 0.022f);
        mTrim = Toon("Trim", Palette.Hex("#3B2B1F"), true, 0.018f);
        mGold = Toon("Gold", Palette.Hex("#FFD233"), true, 0.02f, emission: Palette.Hex("#FFB81C") * 0.42f);
        mRed = Toon("Red", Palette.Hex("#E3473C"), true, 0.022f);
        mTeal = Toon("Teal", Palette.Hex("#20C7B5"), true, 0.022f, emission: Palette.Hex("#20C7B5") * 0.28f);
        mPurple = Toon("Purple", Palette.Hex("#8F42B5"), true, 0.022f);
        mWhite = Toon("White", Palette.Hex("#F6F7FA"), true, 0.016f);
        mBlack = Toon("Black", Palette.Hex("#181C24"), true, 0.022f);

        mSkinOlive = Toon("SkinOlive", Palette.Hex("#B8835B"), true, 0.024f);
        mIceBlue = Toon("IceBlue", Palette.Hex("#D9ECFA"), true, 0.024f);
        mLime = Toon("Lime", Palette.Hex("#5DE048"), true, 0.014f, emission: Palette.Hex("#5DE048") * 0.25f);
        mTote = Toon("Tote", Palette.Hex("#D4C2A5"), true, 0.022f);
        mJeans = Toon("Jeans", Palette.Hex("#5A82B5"), true, 0.024f);
        mCigOrange = Toon("CigOrange", Palette.Hex("#FF5E1A"), false, emission: Palette.Hex("#FF4A00") * 1.4f);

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
        mLens = Toon("Lens", Palette.Hex("#273342"), false);
        mOrange = Toon("Orange", Palette.Hex("#FF7B29"), true, 0.022f);
        mBlue = Toon("Blue", Palette.Hex("#2563EB"), true, 0.022f);
    }

    private static void SetupCairoAtmosphere()
    {
        var sunGo = new GameObject("CairoSun");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = 1.65f; sun.color = Palette.Hex("#FFE6B3"); sun.shadows = LightShadows.Soft;
        sunGo.transform.rotation = Quaternion.Euler(34f, -38f, 0f);
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Palette.Hex("#99C9FF");
        RenderSettings.ambientEquatorColor = Palette.Hex("#F7D49A");
        RenderSettings.ambientGroundColor = Palette.Hex("#9C7A52");
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = Palette.Hex("#EDD09E"); RenderSettings.fogDensity = 0.0045f;

        var volGo = new GameObject("Global Volume");
        var vol = volGo.AddComponent<Volume>(); vol.isGlobal = true;
        vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/LostPassengerVolume.asset");
    }

    private static GameObject Prim(PrimitiveType t, string name, Transform p, Vector3 pos, Vector3 scale, Material m, bool col = false)
    {
        var g = GameObject.CreatePrimitive(t);
        g.name = name; g.transform.SetParent(p, false);
        g.transform.localPosition = pos; g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m;
        if (!col) { var c = g.GetComponent<Collider>(); if (c != null) Object.DestroyImmediate(c); }
        return g;
    }

    private static void AddLamp(Transform p, Vector3 pos, Color col, float range, float intensity)
    {
        var lg = new GameObject("Lamp"); lg.transform.SetParent(p, false); lg.transform.localPosition = pos;
        var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = col; l.range = range; l.intensity = intensity;
    }

    private static void BuildSign(string name, Transform p, Vector3 pos, string txt, Color col, Material bg, Vector3 size, float yaw = 0f)
    {
        var b = Prim(PrimitiveType.Cube, name, p, pos, size, bg);
        b.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var tg = new GameObject("Txt", typeof(TextMeshPro));
        tg.transform.SetParent(b.transform, false);
        tg.transform.localPosition = new Vector3(0f, 0f, -0.58f);
        tg.transform.localScale = new Vector3(1f / size.x, 1f / size.y, 1f);
        var tm = tg.GetComponent<TextMeshPro>();
        tm.text = txt; tm.font = tmpFont; tm.fontStyle = FontStyles.Bold;
        tm.alignment = TextAlignmentOptions.Center; tm.color = col;
        tm.enableAutoSizing = true; tm.fontSizeMin = 1.4f; tm.fontSizeMax = 4.6f;
        tm.rectTransform.sizeDelta = new Vector2(size.x * 0.92f, size.y * 0.85f);
    }

    private static void BuildGroundAndPyramids(Transform p)
    {
        // Massive Open-World Giza Desert (280m x 300m!)
        Prim(PrimitiveType.Cube, "DesertGround", p, new Vector3(0f, -0.25f, 44f), new Vector3(280f, 0.5f, 300f), mSand, true);
        Prim(PrimitiveType.Cube, "BazaarBoulevard", p, new Vector3(0f, 0.02f, 26f), new Vector3(16f, 0.06f, 78f), mPlazaTile);
        Prim(PrimitiveType.Cube, "CrossStreet", p, new Vector3(0f, 0.018f, 24f), new Vector3(110f, 0.05f, 12f), mPlazaTile);
        Prim(PrimitiveType.Cube, "PyramidPad", p, new Vector3(0f, 0.03f, 74f), new Vector3(38f, 0.08f, 22f), mPlazaTile);

        // 3 Tiered Giza Pyramids + Mini Sphinx!
        BuildTieredPyramid(p, "GreatPyramid", new Vector3(0f, 0f, 118f), 74f, 14);
        BuildTieredPyramid(p, "MediumPyramid", new Vector3(-56f, 0f, 110f), 46f, 10);
        BuildTieredPyramid(p, "SmallPyramid", new Vector3(54f, 0f, 108f), 32f, 8);
        BuildSphinx(p, new Vector3(-26f, 0f, 82f));
    }

    private static void BuildTieredPyramid(Transform p, string name, Vector3 pos, float baseWidth, int tiers)
    {
        var g = new GameObject(name).transform; g.SetParent(p, false); g.position = pos;
        float tierH = baseWidth * 0.068f;
        for (int i = 0; i < tiers; i++)
        {
            float frac = 1f - (i / (float)tiers);
            float w = baseWidth * frac;
            Prim(PrimitiveType.Cube, $"Tier_{i}", g, new Vector3(0f, tierH * 0.5f + i * tierH, 0f), new Vector3(w, tierH * 1.02f, w), mPyramid, i == 0);
        }
    }

    private static void BuildSphinx(Transform p, Vector3 pos)
    {
        var s = new GameObject("MiniSphinx").transform; s.SetParent(p, false); s.position = pos; s.rotation = Quaternion.Euler(0f, 155f, 0f);
        Prim(PrimitiveType.Cube, "Body", s, new Vector3(0f, 1.5f, 0f), new Vector3(4.2f, 3.0f, 9.0f), mPyramid, true);
        Prim(PrimitiveType.Cube, "PawL", s, new Vector3(-1.3f, 0.7f, 5.2f), new Vector3(1.2f, 1.4f, 3.6f), mPyramid, true);
        Prim(PrimitiveType.Cube, "PawR", s, new Vector3(1.3f, 0.7f, 5.2f), new Vector3(1.2f, 1.4f, 3.6f), mPyramid, true);
        Prim(PrimitiveType.Sphere, "Head", s, new Vector3(0f, 3.8f, 3.0f), new Vector3(2.8f, 3.0f, 2.8f), mSandDark);
        Prim(PrimitiveType.Cube, "Crown", s, new Vector3(0f, 3.7f, 2.6f), new Vector3(4.0f, 2.2f, 1.6f), mGold);
    }

    private static void BuildCairoDoorObj(Transform p, string label, Vector3 pos, float width, bool isGlass)
    {
        var root = new GameObject($"CairoDoor_{label}").transform; root.SetParent(p, false); root.position = pos;
        var leaf = Prim(PrimitiveType.Cube, "Leaf", root, new Vector3(0f, 1.8f, 0f), new Vector3(width, 3.6f, 0.32f), isGlass ? mGlass : mWood, true);
        var handle = Prim(PrimitiveType.Cube, "Handle", leaf.transform, new Vector3(0.32f, 0f, -0.58f), new Vector3(0.08f, 0.25f, 0.25f), mGold);
        var cd = root.gameObject.AddComponent<CairoDoor>();
        cd.doorLabel = label; cd.movingLeaf = leaf.transform; cd.openOffset = new Vector3(width * 0.9f, 0f, 0f);
    }

    private static void BuildGizaHotel(Transform p)
    {
        // Full walkable 2-zone GIZA HOTEL building: Room 304 (z=-38..-26) -> Lobby (z=-26..-12)!
        var h = new GameObject("GizaHotelBuilding").transform; h.SetParent(p, false);

        // Room 304 Interior (z=-38..-26, x=-7..7)
        Prim(PrimitiveType.Cube, "RoomFloor", h, new Vector3(0f, 0.01f, -32f), new Vector3(14f, 0.05f, 12f), mPlazaTile, true);
        Prim(PrimitiveType.Cube, "RoomRug", h, new Vector3(0f, 0.04f, -32.2f), new Vector3(7f, 0.04f, 6.2f), mCarpet);
        Prim(PrimitiveType.Cube, "RoomCeil", h, new Vector3(0f, 4.4f, -32f), new Vector3(14.6f, 0.4f, 12.6f), mHotelWall);
        Prim(PrimitiveType.Cube, "RoomBack", h, new Vector3(0f, 2.2f, -38f), new Vector3(14.6f, 4.4f, 0.5f), mHotelWall, true);
        Prim(PrimitiveType.Cube, "RoomW", h, new Vector3(-7.1f, 2.2f, -32f), new Vector3(0.5f, 4.4f, 12.6f), mHotelWall, true);
        Prim(PrimitiveType.Cube, "RoomE", h, new Vector3(7.1f, 2.2f, -32f), new Vector3(0.5f, 4.4f, 12.6f), mHotelWall, true);
        // Beds, nightstand, desk & rescued suitcases inside Room 304!
        Prim(PrimitiveType.Cube, "BedFrame", h, new Vector3(-4.2f, 0.35f, -34.2f), new Vector3(2.8f, 0.7f, 4.0f), mWood, true);
        Prim(PrimitiveType.Cube, "Mattress", h, new Vector3(-4.2f, 0.78f, -34.2f), new Vector3(2.6f, 0.35f, 3.8f), mWhite);
        Prim(PrimitiveType.Cube, "Desk", h, new Vector3(4.6f, 0.55f, -34.2f), new Vector3(2.6f, 1.1f, 1.6f), mWood, true);
        Prim(PrimitiveType.Cube, "Bag1", h, new Vector3(4.4f, 0.36f, -30.5f), new Vector3(1.0f, 0.72f, 0.45f), mOrange, true);
        Prim(PrimitiveType.Cube, "Bag2", h, new Vector3(5.6f, 0.36f, -30.5f), new Vector3(1.0f, 0.72f, 0.45f), mBlue, true);
        AddLamp(h, new Vector3(0f, 3.6f, -32f), Palette.Hex("#FFE2B0"), 18f, 6.2f);
        BuildSign("RoomSign", h, new Vector3(0f, 3.55f, -26.4f), "ROOM 304  •  EXIT [E]", Palette.ShadowDark, mAwningGold, new Vector3(4.4f, 0.85f, 0.2f));

        // Divider between Room 304 & Lobby (z=-26) with real doorway!
        Prim(PrimitiveType.Cube, "DivR_L", h, new Vector3(-5.0f, 2.2f, -26f), new Vector3(5.0f, 4.4f, 0.5f), mHotelWall, true);
        Prim(PrimitiveType.Cube, "DivR_R", h, new Vector3(5.0f, 2.2f, -26f), new Vector3(5.0f, 4.4f, 0.5f), mHotelWall, true);
        Prim(PrimitiveType.Cube, "DivR_Top", h, new Vector3(0f, 4.0f, -26f), new Vector3(5.0f, 0.8f, 0.5f), mHotelWall);
        BuildCairoDoorObj(h, "ROOM 304", new Vector3(0f, 0f, -26f), 5.0f, isGlass: false);

        // Hotel Lobby (z=-26..-12, x=-14..14)
        Prim(PrimitiveType.Cube, "LobbyFloor", h, new Vector3(0f, 0.01f, -19f), new Vector3(28f, 0.05f, 14f), mPlazaTile, true);
        Prim(PrimitiveType.Cube, "LobbyCeil", h, new Vector3(0f, 5.2f, -19f), new Vector3(28.6f, 0.4f, 14.6f), mHotelWall);
        Prim(PrimitiveType.Cube, "LobbyBackW", h, new Vector3(-10.5f, 2.6f, -26f), new Vector3(7.4f, 5.2f, 0.5f), mHotelWall, true);
        Prim(PrimitiveType.Cube, "LobbyBackE", h, new Vector3(10.5f, 2.6f, -26f), new Vector3(7.4f, 5.2f, 0.5f), mHotelWall, true);
        Prim(PrimitiveType.Cube, "LobbyW", h, new Vector3(-14.1f, 2.6f, -19f), new Vector3(0.5f, 5.2f, 14.6f), mHotelWall, true);
        Prim(PrimitiveType.Cube, "LobbyE", h, new Vector3(14.1f, 2.6f, -19f), new Vector3(0.5f, 5.2f, 14.6f), mHotelWall, true);
        // Glass Front Facade looking out straight at the Great Pyramid!
        Prim(PrimitiveType.Cube, "FrontL", h, new Vector3(-8.4f, 2.6f, -12f), new Vector3(11.6f, 5.2f, 0.4f), mGlass, true);
        Prim(PrimitiveType.Cube, "FrontR", h, new Vector3(8.4f, 2.6f, -12f), new Vector3(11.6f, 5.2f, 0.4f), mGlass, true);
        Prim(PrimitiveType.Cube, "FrontTop", h, new Vector3(0f, 4.4f, -12f), new Vector3(5.6f, 1.6f, 0.5f), mHotelWall);
        BuildCairoDoorObj(h, "HOTEL EXIT", new Vector3(0f, 0f, -12f), 5.2f, isGlass: true);

        // Reception Desk + Lounge Couch + Lobby Lamps + Exterior Hotel Sign!
        Prim(PrimitiveType.Cube, "ReceptionDesk", h, new Vector3(-8.2f, 0.6f, -19f), new Vector3(1.8f, 1.2f, 6.2f), mWood, true);
        Prim(PrimitiveType.Cylinder, "Receptionist", h, new Vector3(-10.2f, 1.2f, -19f), new Vector3(0.7f, 0.7f, 0.7f), mTeal);
        Prim(PrimitiveType.Sphere, "RecHead", h, new Vector3(-10.2f, 2.05f, -19f), new Vector3(0.55f, 0.55f, 0.55f), mSkinOlive);
        Prim(PrimitiveType.Cube, "Sofa", h, new Vector3(8.6f, 0.45f, -19f), new Vector3(2.0f, 0.9f, 5.2f), mCarpet, true);
        AddLamp(h, new Vector3(0f, 4.5f, -19f), Palette.Hex("#FFE9BF"), 26f, 7.0f);
        BuildSign("HotelExtSign", h, new Vector3(0f, 5.8f, -11.5f), "GIZA PYRAMID VIEW HOTEL", Palette.ShadowDark, mAwningGold, new Vector3(12f, 1.6f, 0.35f), 180f);
        BuildSign("LobbyExitSign", h, new Vector3(0f, 4.1f, -12.6f), "EXIT TO GIZA STREETS [E]", Color.white, mAwningTeal, new Vector3(6.2f, 1.0f, 0.25f));
    }

    private static void BuildGizaSkyline(Transform p)
    {
        var sky = new GameObject("GizaSkyline").transform; sky.SetParent(p, false);
        // Layered sandstone Cairo/Giza apartment blocks framing both horizons & behind the hotel!
        (float x, float z, float w, float h, float d)[] blocks =
        {
            (-72f, -35f, 16f, 22f, 16f), (-52f, -48f, 18f, 18f, 14f), (-28f, -58f, 22f, 26f, 16f),
            (0f, -64f, 24f, 20f, 14f), (32f, -56f, 20f, 28f, 16f), (58f, -46f, 18f, 19f, 16f),
            (-76f, 4f, 14f, 24f, 18f), (-78f, 34f, 16f, 19f, 18f), (-82f, 68f, 18f, 22f, 16f),
            (76f, 6f, 16f, 26f, 18f), (78f, 36f, 18f, 21f, 18f), (82f, 66f, 16f, 24f, 16f),
            (-64f, -12f, 14f, 16f, 14f), (64f, -14f, 14f, 17f, 14f),
        };
        for (int i = 0; i < blocks.Length; i++)
        {
            var b = blocks[i];
            var mat = (i % 3 == 0) ? mHotelWall : ((i % 3 == 1) ? mStone : mSandDark);
            var bld = Prim(PrimitiveType.Cube, $"Apt_{i}", sky, new Vector3(b.x, b.h * 0.5f, b.z), new Vector3(b.w, b.h, b.d), mat);
            // Rooftop parapet trim + warm lit windows!
            Prim(PrimitiveType.Cube, "Cap", bld.transform, new Vector3(0f, 0.52f, 0f), new Vector3(1.04f, 0.06f, 1.04f), mTrim);
            Prim(PrimitiveType.Cube, "WinBand1", bld.transform, new Vector3(0f, 0.22f, 0f), new Vector3(1.01f, 0.09f, 0.65f), mBlack);
            Prim(PrimitiveType.Cube, "WinBand2", bld.transform, new Vector3(0f, -0.05f, 0f), new Vector3(1.01f, 0.09f, 0.65f), mBlack);
        }

        // 2 Graceful Mosque Minaret Silhouettes on West & East Giza skyline
        foreach (float mx in new[] { -68f, 68f })
        {
            var min = new GameObject($"Minaret_{mx}").transform; min.SetParent(sky, false); min.position = new Vector3(mx, 0f, 52f);
            Prim(PrimitiveType.Cylinder, "Shaft", min, new Vector3(0f, 18f, 0f), new Vector3(2.8f, 18f, 2.8f), mHotelWall);
            Prim(PrimitiveType.Cylinder, "Ring", min, new Vector3(0f, 32f, 0f), new Vector3(4.2f, 1.2f, 4.2f), mGold);
            Prim(PrimitiveType.Sphere, "Dome", min, new Vector3(0f, 37f, 0f), new Vector3(2.4f, 4.2f, 2.4f), mGold);
        }

        // Soft golden sunset clouds drifting high over Giza
        Vector3[] clouds = { new Vector3(-40f, 46f, 92f), new Vector3(36f, 52f, 102f), new Vector3(0f, 58f, 126f) };
        foreach (var cl in clouds)
            Prim(PrimitiveType.Sphere, "SunsetCloud", sky, cl, new Vector3(26f, 4.5f, 11f), mWhite);
    }

    private static void BuildRooftopBalcony(Transform p)
    {
        var rb = new GameObject("RooftopPyramidBalcony").transform; rb.SetParent(p, false);
        float y = 5.45f;

        // Panoramic balcony deck directly atop the Giza Hotel overlooking ALL 3 Pyramids!
        Prim(PrimitiveType.Cube, "Deck", rb, new Vector3(0f, y - 0.15f, -25f), new Vector3(29f, 0.35f, 26.5f), mPlazaTile, true);
        // Transparent glass safety railings along North (Pyramid view!), West & South
        Prim(PrimitiveType.Cube, "RailN", rb, new Vector3(0f, y + 0.65f, -12.0f), new Vector3(28.8f, 1.15f, 0.2f), mGlass, true);
        Prim(PrimitiveType.Cube, "TopRailN", rb, new Vector3(0f, y + 1.25f, -12.0f), new Vector3(29.0f, 0.12f, 0.28f), mGold);
        Prim(PrimitiveType.Cube, "RailW", rb, new Vector3(-14.3f, y + 0.65f, -25f), new Vector3(0.2f, 1.15f, 26.2f), mGlass, true);
        Prim(PrimitiveType.Cube, "RailS", rb, new Vector3(0f, y + 0.65f, -38.0f), new Vector3(28.8f, 1.15f, 0.2f), mGlass, true);

        // Smooth wide exterior Marble Stair Ramp along the east side of the hotel (y=0 -> y=5.45m!)
        var ramp = Prim(PrimitiveType.Cube, "BalconyStairRamp", rb, new Vector3(16.5f, 2.72f, -15.5f), new Vector3(4.0f, 0.4f, 18.0f), mWood, true);
        ramp.transform.localRotation = Quaternion.Euler(17.6f, 0f, 0f);
        Prim(PrimitiveType.Cube, "RampLanding", rb, new Vector3(16.5f, y - 0.15f, -25.8f), new Vector3(4.4f, 0.35f, 5.2f), mPlazaTile, true);
        BuildSign("BalconyStairSign", rb, new Vector3(16.5f, 3.6f, -7.2f), "↑ ROOFTOP BALCONY\nPYRAMID VIEW", Palette.ShadowDark, mAwningGold, new Vector3(4.6f, 1.2f, 0.25f));

        // Cozy patio table, umbrella, golden Schweppes can, Lay's bowl & warm string lights!
        Prim(PrimitiveType.Cylinder, "PatioTable", rb, new Vector3(-2.5f, y + 0.78f, -16f), new Vector3(2.2f, 0.08f, 2.2f), mWood, true);
        Prim(PrimitiveType.Cylinder, "UmbrellaPole", rb, new Vector3(-2.5f, y + 1.72f, -16f), new Vector3(0.18f, 1.72f, 0.18f), mTrim);
        Prim(PrimitiveType.Cylinder, "UmbrellaTop", rb, new Vector3(-2.5f, y + 3.45f, -16f), new Vector3(4.8f, 0.16f, 4.8f), mAwningRed);
        Prim(PrimitiveType.Cylinder, "TableSchweppes", rb, new Vector3(-2.9f, y + 0.98f, -16f), new Vector3(0.18f, 0.24f, 0.18f), mGold);
        Prim(PrimitiveType.Cube, "TableLays", rb, new Vector3(-2.1f, y + 1.00f, -15.9f), new Vector3(0.28f, 0.34f, 0.12f), mRed);
        AddLamp(rb, new Vector3(-2.5f, y + 3.1f, -16f), Palette.Hex("#FFD88A"), 18f, 5.5f);

        // 2 Best Friends chilling on the balcony staring at the Pyramids!
        BuildNiceNPC(rb, "Friend_Casper", new Vector3(-4.2f, y, -14.8f), 12f, mBlue, mDenim, mSkin, mHair, holdSchweppes: true);
        BuildNiceNPC(rb, "Friend_Mate", new Vector3(0.2f, y, -14.4f), -18f, mTeal, mBlack, mSkin, mBeard, holdSchweppes: false);
    }

    private static void BuildMiniMart(Transform p)
    {
        var mm = new GameObject("GizaMiniMart").transform; mm.SetParent(p, false);
        mm.position = new Vector3(-25f, 0f, -1f);

        Prim(PrimitiveType.Cube, "Floor", mm, new Vector3(0f, 0.02f, 0f), new Vector3(13f, 0.06f, 13f), mPlazaTile, true);
        Prim(PrimitiveType.Cube, "Ceil", mm, new Vector3(0f, 4.2f, 0f), new Vector3(13.4f, 0.35f, 13.4f), mWhite);
        Prim(PrimitiveType.Cube, "BackW", mm, new Vector3(-6.4f, 2.1f, 0f), new Vector3(0.45f, 4.2f, 13.4f), mHotelWall, true);
        Prim(PrimitiveType.Cube, "SideS", mm, new Vector3(0f, 2.1f, -6.4f), new Vector3(13.4f, 4.2f, 0.45f), mHotelWall, true);
        Prim(PrimitiveType.Cube, "SideN", mm, new Vector3(0f, 2.1f, 6.4f), new Vector3(13.4f, 4.2f, 0.45f), mHotelWall, true);
        AddLamp(mm, new Vector3(0f, 3.5f, 0f), Palette.Hex("#E8F8FF"), 20f, 7.0f);
        BuildSign("MartSign", mm, new Vector3(6.6f, 4.8f, 0f), "GIZA MINI-MART 24/7\nSCHWEPPES & LAY'S!", Palette.ShadowDark, mAwningGold, new Vector3(8.4f, 1.55f, 0.3f), -90f);

        // Glowing SCHWEPPES Drink Fridge! ([E] buy cold can!)
        var sch = Prim(PrimitiveType.Cube, "SchweppesFridge", mm, new Vector3(-5.2f, 1.45f, 3.4f), new Vector3(1.5f, 2.9f, 2.8f), mGold, true);
        Prim(PrimitiveType.Cube, "GlassFront", sch.transform, new Vector3(0.51f, 0.04f, 0f), new Vector3(0.05f, 0.78f, 0.82f), mBlack);
        BuildSign("SchSign", mm, new Vector3(-4.4f, 3.3f, 3.4f), "SCHWEPPES [E]\n$2 COLD CAN", Palette.ShadowDark, mGold, new Vector3(2.8f, 0.9f, 0.18f), -90f);
        sch.AddComponent<CairoStoreShelf>().snackKind = CairoSnackKind.Schweppes;

        // Glowing LAY'S Chip Rack! ([E] grab red/gold bag!)
        var lays = Prim(PrimitiveType.Cube, "LaysRack", mm, new Vector3(-5.2f, 1.3f, -3.4f), new Vector3(1.5f, 2.6f, 2.8f), mRed, true);
        Prim(PrimitiveType.Cube, "LogoBand1", lays.transform, new Vector3(0.52f, 0.22f, 0f), new Vector3(0.06f, 0.22f, 0.84f), mGold);
        Prim(PrimitiveType.Cube, "LogoBand2", lays.transform, new Vector3(0.52f, -0.22f, 0f), new Vector3(0.06f, 0.22f, 0.84f), mGold);
        BuildSign("LaysSign", mm, new Vector3(-4.4f, 3.1f, -3.4f), "LAY'S CHIPS [E]\n$2 BAG", Palette.AccentGold, mRed, new Vector3(2.8f, 0.9f, 0.18f), -90f);
        lays.AddComponent<CairoStoreShelf>().snackKind = CairoSnackKind.Lays;

        // Checkout Counter + Smiling Cashier NPC
        Prim(PrimitiveType.Cube, "Counter", mm, new Vector3(1.6f, 0.55f, 4.2f), new Vector3(3.6f, 1.1f, 1.2f), mWood, true);
        BuildNiceNPC(mm, "MartCashier", new Vector3(1.6f, 0.02f, 5.4f), 180f, mAwningTeal, mJeans, mSkinOlive, mBlack, holdSchweppes: false);
    }

    private static void BuildNiceNPC(Transform p, string name, Vector3 pos, float yaw, Material shirt, Material pants, Material skin, Material hair, bool holdSchweppes)
    {
        var r = new GameObject(name).transform; r.SetParent(p, false); r.position = pos; r.rotation = Quaternion.Euler(0f, yaw, 0f);
        Prim(PrimitiveType.Cylinder, "LegL", r, new Vector3(-0.17f, 0.36f, 0f), new Vector3(0.20f, 0.36f, 0.20f), pants);
        Prim(PrimitiveType.Cylinder, "LegR", r, new Vector3(0.17f, 0.36f, 0f), new Vector3(0.20f, 0.36f, 0.20f), pants);
        Prim(PrimitiveType.Cube, "Torso", r, new Vector3(0f, 1.05f, 0f), new Vector3(0.60f, 0.72f, 0.38f), shirt);
        Prim(PrimitiveType.Cylinder, "ArmL", r, new Vector3(-0.42f, 1.02f, 0f), new Vector3(0.15f, 0.28f, 0.15f), skin);
        Prim(PrimitiveType.Cylinder, "ArmR", r, new Vector3(0.42f, 1.02f, holdSchweppes ? 0.18f : 0f), new Vector3(0.15f, 0.28f, 0.15f), skin).transform.localRotation = Quaternion.Euler(holdSchweppes ? -68f : 0f, 0f, 0f);
        if (holdSchweppes)
            Prim(PrimitiveType.Cylinder, "Can", r, new Vector3(0.42f, 1.12f, 0.42f), new Vector3(0.13f, 0.16f, 0.13f), mGold);
        Prim(PrimitiveType.Sphere, "Head", r, new Vector3(0f, 1.68f, 0f), new Vector3(0.48f, 0.48f, 0.48f), skin);
        Prim(PrimitiveType.Sphere, "Hair", r, new Vector3(0f, 1.82f, -0.05f), new Vector3(0.50f, 0.28f, 0.48f), hair);
        Prim(PrimitiveType.Cube, "Shades", r, new Vector3(0f, 1.70f, 0.22f), new Vector3(0.36f, 0.10f, 0.05f), mBlack);
    }

    private static void BuildStreetNPCs(Transform p)
    {
        var npcs = new GameObject("GizaNPCs").transform; npcs.SetParent(p, false);
        // Local tea/café loungers sitting along the boulevard!
        BuildNiceNPC(npcs, "Local_Tea1", new Vector3(-9.2f, 0f, 22f), 90f, mIceBlue, mBlack, mSkinOlive, mHair, holdSchweppes: true);
        BuildNiceNPC(npcs, "Local_Tea2", new Vector3(9.2f, 0f, 28f), -90f, mAwningPurple, mJeans, mSkinOlive, mBlack, holdSchweppes: false);
        // Camel handler in West Stables
        BuildNiceNPC(npcs, "CamelHandler", new Vector3(-37.5f, 0f, 24f), 85f, mCamelTan, mBlack, mSkinOlive, mWhite, holdSchweppes: false);
        // Tourists snapping photos near the Sphinx & Great Pyramid!
        BuildNiceNPC(npcs, "Tourist_A", new Vector3(-16f, 0f, 76f), -42f, mOrange, mDenim, mSkin, mHair, holdSchweppes: true);
        BuildNiceNPC(npcs, "Tourist_B", new Vector3(14f, 0f, 70f), 32f, mTeal, mJeans, mSkin, mBeard, holdSchweppes: false);
    }

    private static void BuildBazaarDistricts(Transform p)
    {
        // Palm trees lining the grand boulevard & side districts!
        Vector3[] palms =
        {
            new Vector3(-11f, 0f, 2f), new Vector3(11f, 0f, 2f),
            new Vector3(-11f, 0f, 24f), new Vector3(11f, 0f, 24f),
            new Vector3(-12f, 0f, 48f), new Vector3(12f, 0f, 48f),
            new Vector3(-22f, 0f, 66f), new Vector3(22f, 0f, 66f),
            new Vector3(-42f, 0f, 16f), new Vector3(42f, 0f, 16f),
        };
        foreach (var pt in palms) BuildPalm(p, pt);

        // WEST DISTRICT: Camel & Horse Stables (x=-48..-28, z=10..42)
        var stables = new GameObject("CamelStables").transform; stables.SetParent(p, false);
        Prim(PrimitiveType.Cube, "FenceN", stables, new Vector3(-38f, 0.7f, 40f), new Vector3(20f, 1.4f, 0.4f), mWood, true);
        Prim(PrimitiveType.Cube, "FenceS", stables, new Vector3(-38f, 0.7f, 10f), new Vector3(20f, 1.4f, 0.4f), mWood, true);
        Prim(PrimitiveType.Cube, "Canopy", stables, new Vector3(-45f, 3.8f, 25f), new Vector3(8f, 0.35f, 16f), mAwningGold);
        BuildSign("StableSign", stables, new Vector3(-28f, 4.4f, 24f), "<- CAMEL STABLES\n(PYRAMIDS ONLY BY CAMEL?)", Color.white, mAwningRed, new Vector3(6.8f, 1.4f, 0.3f), 90f);
        BuildCamel(stables, new Vector3(-40f, 0f, 22f), 65f);
        BuildCamel(stables, new Vector3(-36f, 0f, 32f), 115f);

        // EAST DISTRICT: Exchange Booth & Taxi Alley (x=28..52, z=10..42)
        var east = new GameObject("ExchangeAndTaxiAlley").transform; east.SetParent(p, false);
        Prim(PrimitiveType.Cube, "ExchangeBooth", east, new Vector3(44f, 1.8f, 24f), new Vector3(5.6f, 3.6f, 4.6f), mAwningTeal, true);
        BuildSign("ExchSign", east, new Vector3(41f, 3.9f, 24f), "CURRENCY EXCHANGE\nUSD ONLY • 0 EGP LOL", Palette.ShadowDark, mAwningGold, new Vector3(5.4f, 1.3f, 0.25f), -90f);
        BuildTaxi(east, new Vector3(36f, 0f, 14f), 15f);
        BuildTaxi(east, new Vector3(36f, 0f, 34f), -12f);

        BuildSign("WelcomeSign", p, new Vector3(0f, 5.4f, 3.5f), "GIZA BAZAAR  •  FOLLOW ROAD TO PYRAMIDS ↑", Palette.ShadowDark, mAwningGold, new Vector3(13f, 1.4f, 0.35f));
    }

    private static void BuildCamel(Transform p, Vector3 pos, float yaw)
    {
        var c = new GameObject("Camel").transform; c.SetParent(p, false); c.position = pos; c.rotation = Quaternion.Euler(0f, yaw, 0f);
        Prim(PrimitiveType.Cube, "Body", c, new Vector3(0f, 1.6f, 0f), new Vector3(1.2f, 1.2f, 2.8f), mCamelTan, true);
        Prim(PrimitiveType.Sphere, "Hump", c, new Vector3(0f, 2.4f, 0f), new Vector3(1.0f, 1.1f, 1.3f), mCamelTan);
        Prim(PrimitiveType.Cube, "Neck", c, new Vector3(0f, 2.2f, 1.4f), new Vector3(0.55f, 1.4f, 0.6f), mCamelTan);
        Prim(PrimitiveType.Sphere, "Head", c, new Vector3(0f, 2.95f, 1.75f), new Vector3(0.62f, 0.56f, 0.9f), mCamelTan);
        for (int i = -1; i <= 1; i += 2)
            for (int j = -1; j <= 1; j += 2)
                Prim(PrimitiveType.Cylinder, "Leg", c, new Vector3(i * 0.42f, 0.6f, j * 0.95f), new Vector3(0.24f, 0.6f, 0.24f), mCamelTan);
    }

    private static void BuildTaxi(Transform p, Vector3 pos, float yaw)
    {
        var t = new GameObject("CairoTaxi").transform; t.SetParent(p, false); t.position = pos; t.rotation = Quaternion.Euler(0f, yaw, 0f);
        Prim(PrimitiveType.Cube, "Base", t, new Vector3(0f, 0.65f, 0f), new Vector3(2.2f, 0.9f, 4.4f), mTaxiBlack, true);
        Prim(PrimitiveType.Cube, "Cab", t, new Vector3(0f, 1.35f, -0.2f), new Vector3(2.0f, 0.8f, 2.4f), mWhite, true);
        Prim(PrimitiveType.Cube, "TaxiSign", t, new Vector3(0f, 1.88f, -0.2f), new Vector3(0.7f, 0.22f, 0.35f), mGold);
    }

    private static void BuildPalm(Transform p, Vector3 pos)
    {
        var g = new GameObject("Palm").transform; g.SetParent(p, false); g.position = pos;
        Prim(PrimitiveType.Cylinder, "Trunk", g, new Vector3(0f, 3.2f, 0f), new Vector3(0.55f, 3.2f, 0.55f), mTrunk, true);
        for (int i = 0; i < 6; i++)
        {
            var leaf = Prim(PrimitiveType.Cube, $"Frond_{i}", g, new Vector3(0f, 6.2f, 0f), new Vector3(0.65f, 0.16f, 3.6f), mLeaf);
            leaf.transform.localRotation = Quaternion.Euler(22f, i * 60f, 0f);
            leaf.transform.localPosition += leaf.transform.forward * 1.45f;
        }
    }

    private static void BuildStall(Transform p, string name, Vector3 pos, float yaw, Material awning, string title, CairoStopKind kind)
    {
        var root = new GameObject(name); root.transform.SetParent(p, false);
        root.transform.position = pos; root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Prim(PrimitiveType.Cube, "Counter", root.transform, new Vector3(0f, 0.65f, 0f), new Vector3(5.6f, 1.3f, 2.2f), mSandDark, true);
        Prim(PrimitiveType.Cube, "PostL", root.transform, new Vector3(-2.5f, 1.85f, -0.8f), new Vector3(0.28f, 3.7f, 0.28f), mTrunk);
        Prim(PrimitiveType.Cube, "PostR", root.transform, new Vector3(2.5f, 1.85f, -0.8f), new Vector3(0.28f, 3.7f, 0.28f), mTrunk);
        Prim(PrimitiveType.Cube, "Awning", root.transform, new Vector3(0f, 3.75f, 0f), new Vector3(6.2f, 0.35f, 3.4f), awning);
        BuildSign("Sign", root.transform, new Vector3(0f, 4.92f, -1.78f), title, Color.white, awning, new Vector3(5.8f, 1.35f, 0.24f), 180f);
        Prim(PrimitiveType.Cylinder, "VendorBody", root.transform, new Vector3(0f, 1.35f, 1.6f), new Vector3(0.7f, 0.65f, 0.7f), awning);
        Prim(PrimitiveType.Sphere, "VendorHead", root.transform, new Vector3(0f, 2.15f, 1.6f), new Vector3(0.55f, 0.55f, 0.55f), mSkinOlive);
        var ring = Prim(PrimitiveType.Cylinder, "BeaconRing", root.transform, new Vector3(0f, 0.08f, -2.5f), new Vector3(3.4f, 0.05f, 3.4f), mGold);
        var cs = root.AddComponent<CairoStoryStop>();
        cs.stopKind = kind; cs.promptLabel = $"[E] {title}"; cs.interactRadius = 5.4f; cs.beaconRing = ring;
    }

    private static void BuildStoryStalls(Transform p)
    {
        BuildStall(p, "Stall_CigShop", new Vector3(-15f, 0f, 14f), 90f, mAwningRed, "HOTEL CIG SHOP [E]\n($10 SCAM?)", CairoStopKind.CigShop);
        BuildStall(p, "Stall_Perfume", new Vector3(15f, 0f, 14f), -90f, mAwningPurple, "PERFUMES FOR SIRI [E]", CairoStopKind.PerfumeStall);
        BuildStall(p, "Stall_Restaurant", new Vector3(-15f, 0f, 38f), 90f, mAwningTeal, "FANCY RESTAURANT [E]\n(FREE PITA!)", CairoStopKind.Restaurant);
        BuildStall(p, "Stall_IceCream", new Vector3(15f, 0f, 38f), -90f, mAwningGold, "ICE CREAM & HASH [E]", CairoStopKind.IceCreamParanoia);
    }

    private static void BuildCollectible(Transform p, string name, Vector3 pos, string itemName, string line, int bonus)
    {
        var g = Prim(PrimitiveType.Cylinder, name, p, pos, new Vector3(0.55f, 0.35f, 0.55f), mTeal);
        Prim(PrimitiveType.Cylinder, "Halo", g.transform, new Vector3(0f, -0.35f, 0f), new Vector3(1.55f, 0.1f, 1.55f), mGold);
        var cc = g.AddComponent<CairoCollectible>();
        cc.itemName = itemName; cc.chatLine = line; cc.bonusDollars = bonus;
    }

    private static void BuildCollectibles(Transform p)
    {
        BuildCollectible(p, "Clue_PolandCigar", new Vector3(4.6f, 1.45f, -34.2f), "POLAND CIGAR", "why did Peter buy this BEFORE Frankfurt??", 5);
        BuildCollectible(p, "Clue_TaxiCard", new Vector3(8.6f, 1.3f, -16.8f), "TAXI CARD", "driver swore the shortcut was 5 minutes (it wasn't).", 5);
        BuildCollectible(p, "Clue_CamelReceipt", new Vector3(-42f, 1.1f, 28f), "CAMEL RECEIPT", "overpaid for horses/camels — still worth it!", 6);
        BuildCollectible(p, "Clue_SiriList", new Vector3(40f, 1.1f, 24f), "SIRI'S LIST", "says literally: 'NO PERFUME PLEASE'", 6);
        BuildCollectible(p, "Clue_2ZillaCoin", new Vector3(-26f, 1.2f, 88.5f), "2 ZILLA COIN", "bro do you want 2 zilla??", 8);
    }

    private static void BuildHustlers(Transform p)
    {
        BuildHustlerUnit(p, "Hustler_1", new Vector3(-5.5f, 0f, 19f), new Vector3(5.5f, 0f, 19f), 3.8f, 3, "my friend! quick $2 math trick — oops you owe $3!");
        BuildHustlerUnit(p, "Hustler_2", new Vector3(5.5f, 0f, 31f), new Vector3(-5.5f, 0f, 31f), 4.2f, 4, "you can ONLY ride camel to pyramids! $4 fee!");
        BuildHustlerUnit(p, "Hustler_3", new Vector3(-6.5f, 0f, 52f), new Vector3(6.5f, 0f, 52f), 4.5f, 5, "special Egyptian souvenir! $5 now!");
        BuildHustlerUnit(p, "Hustler_Stables", new Vector3(-34f, 0f, 20f), new Vector3(-34f, 0f, 36f), 3.9f, 4, "VIP horse tour only $4 my friend!");
        BuildHustlerUnit(p, "Hustler_East", new Vector3(32f, 0f, 18f), new Vector3(32f, 0f, 32f), 3.9f, 4, "best exchange rate in Cairo bro! -$4!");
    }

    private static void BuildHustlerUnit(Transform p, string name, Vector3 a, Vector3 b, float spd, int amt, string line)
    {
        var g = new GameObject(name); g.transform.SetParent(p, false); g.transform.position = a;
        Prim(PrimitiveType.Cylinder, "Body", g.transform, new Vector3(0f, 0.85f, 0f), new Vector3(0.65f, 0.85f, 0.65f), mRed);
        Prim(PrimitiveType.Sphere, "Head", g.transform, new Vector3(0f, 1.85f, 0f), new Vector3(0.52f, 0.52f, 0.52f), mSkinOlive);
        Prim(PrimitiveType.Cylinder, "Cap", g.transform, new Vector3(0f, 2.12f, 0f), new Vector3(0.56f, 0.14f, 0.56f), mBlack);
        var ai = g.AddComponent<CairoHustlerAI>();
        ai.pointA = a; ai.pointB = b; ai.speed = spd; ai.scamDollars = amt; ai.scamLine = line;
    }

    private static void BuildFriendsOutside(Transform p)
    {
        var r = new GameObject("PeterReunited").transform; r.SetParent(p, false);
        r.position = new Vector3(3.8f, 0.02f, -6.0f); r.rotation = Quaternion.Euler(0f, -155f, 0f);
        Prim(PrimitiveType.Cube, "Tee", r, new Vector3(0f, 1.02f, 0.04f), new Vector3(0.62f, 0.78f, 0.44f), mTee);
        Prim(PrimitiveType.Cube, "OSB", r, new Vector3(0f, 1.03f, -0.17f), new Vector3(0.76f, 0.80f, 0.16f), mTieDye);
        Prim(PrimitiveType.Cube, "OSL", r, new Vector3(-0.275f, 1.03f, 0.05f), new Vector3(0.18f, 0.79f, 0.45f), mTieDye);
        Prim(PrimitiveType.Cube, "OSR", r, new Vector3(0.275f, 1.03f, 0.05f), new Vector3(0.18f, 0.79f, 0.45f), mTieDye);
        Prim(PrimitiveType.Cube, "Bag", r, new Vector3(-0.22f, 0.62f, 0.28f), new Vector3(0.32f, 0.36f, 0.12f), mBag);
        Prim(PrimitiveType.Sphere, "Head", r, new Vector3(0f, 1.70f, 0.02f), new Vector3(0.54f, 0.54f, 0.52f), mSkin);
        Prim(PrimitiveType.Sphere, "Goatee", r, new Vector3(0f, 1.48f, 0.23f), new Vector3(0.22f, 0.18f, 0.18f), mBeard);
        Prim(PrimitiveType.Cube, "GL", r, new Vector3(-0.125f, 1.72f, 0.28f), new Vector3(0.18f, 0.12f, 0.04f), mBagTrim);
        Prim(PrimitiveType.Cube, "GR", r, new Vector3(0.125f, 1.72f, 0.28f), new Vector3(0.18f, 0.12f, 0.04f), mBagTrim);
        Prim(PrimitiveType.Sphere, "Hair", r, new Vector3(0f, 1.68f, -0.20f), new Vector3(0.56f, 0.42f, 0.30f), mHair);
        Prim(PrimitiveType.Sphere, "Cap", r, new Vector3(0f, 1.84f, 0f), new Vector3(0.58f, 0.36f, 0.57f), mCap);
        Prim(PrimitiveType.Cube, "Patch", r, new Vector3(0f, 1.92f, 0.27f), new Vector3(0.20f, 0.10f, 0.008f), mCapPatch);
        Prim(PrimitiveType.Cylinder, "LegL", r, new Vector3(-0.18f, 0.37f, 0f), new Vector3(0.205f, 0.28f, 0.205f), mDenim);
        Prim(PrimitiveType.Cylinder, "LegR", r, new Vector3(0.18f, 0.37f, 0f), new Vector3(0.205f, 0.28f, 0.205f), mDenim);
    }

    private static void BuildKeffiyehSeller(Transform p, Vector3 pos)
    {
        var root = new GameObject("KeffiyehSellerBoss"); root.transform.SetParent(p, false);
        root.transform.position = pos; root.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        Prim(PrimitiveType.Cylinder, "LegL", root.transform, new Vector3(-0.20f, 0.42f, 0f), new Vector3(0.24f, 0.42f, 0.24f), mJeans);
        Prim(PrimitiveType.Cylinder, "LegR", root.transform, new Vector3(0.20f, 0.42f, 0f), new Vector3(0.24f, 0.42f, 0.24f), mJeans);
        Prim(PrimitiveType.Cube, "Torso", root.transform, new Vector3(0f, 1.18f, 0f), new Vector3(0.76f, 0.86f, 0.46f), mIceBlue);
        Prim(PrimitiveType.Cube, "LanyardL", root.transform, new Vector3(-0.12f, 1.28f, 0.25f), new Vector3(0.06f, 0.56f, 0.04f), mLime).transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
        Prim(PrimitiveType.Cube, "LanyardR", root.transform, new Vector3(0.12f, 1.28f, 0.25f), new Vector3(0.06f, 0.56f, 0.04f), mLime).transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
        Prim(PrimitiveType.Cube, "IDBadge", root.transform, new Vector3(0f, 0.96f, 0.27f), new Vector3(0.22f, 0.16f, 0.04f), mWhite);
        Prim(PrimitiveType.Cylinder, "LeftArm", root.transform, new Vector3(-0.46f, 1.18f, 0f), new Vector3(0.18f, 0.30f, 0.18f), mIceBlue);
        Prim(PrimitiveType.Sphere, "LeftHand", root.transform, new Vector3(-0.46f, 0.86f, 0f), new Vector3(0.16f, 0.16f, 0.16f), mSkinOlive);
        Prim(PrimitiveType.Cube, "ToteBag", root.transform, new Vector3(-0.52f, 0.98f, 0.06f), new Vector3(0.28f, 0.56f, 0.42f), mTote);
        Prim(PrimitiveType.Cube, "ScarfDangle", root.transform, new Vector3(-0.56f, 0.56f, 0.10f), new Vector3(0.18f, 0.46f, 0.18f), mBlack);
        Prim(PrimitiveType.Sphere, "Head", root.transform, new Vector3(0f, 1.88f, 0f), new Vector3(0.56f, 0.56f, 0.54f), mSkinOlive);
        Prim(PrimitiveType.Cube, "Sunglasses", root.transform, new Vector3(0f, 1.91f, 0.25f), new Vector3(0.46f, 0.15f, 0.08f), mBlack);
        Prim(PrimitiveType.Sphere, "Cap", root.transform, new Vector3(0f, 2.04f, 0f), new Vector3(0.60f, 0.34f, 0.58f), mBlack);
        Prim(PrimitiveType.Sphere, "WhiteBrim", root.transform, new Vector3(0f, 1.99f, 0.26f), new Vector3(0.52f, 0.065f, 0.36f), mWhite);
        Prim(PrimitiveType.Cube, "RedPatch", root.transform, new Vector3(0f, 2.11f, 0.26f), new Vector3(0.18f, 0.10f, 0.02f), mRed);
        var rArm = new GameObject("RightArm").transform; rArm.SetParent(root.transform, false); rArm.localPosition = new Vector3(0.48f, 1.48f, 0f);
        rArm.localRotation = Quaternion.Euler(-52f, -12f, -20f);
        Prim(PrimitiveType.Cylinder, "Sleeve", rArm, new Vector3(0f, -0.26f, 0f), new Vector3(0.20f, 0.28f, 0.20f), mIceBlue);
        Prim(PrimitiveType.Sphere, "Hand", rArm, new Vector3(0f, -0.58f, 0f), new Vector3(0.18f, 0.18f, 0.18f), mSkinOlive);
        Prim(PrimitiveType.Cylinder, "Cig", rArm, new Vector3(0f, -0.66f, 0.14f), new Vector3(0.045f, 0.12f, 0.045f), mWhite).transform.localRotation = Quaternion.Euler(78f, 0f, 0f);
        Prim(PrimitiveType.Sphere, "Ember", rArm, new Vector3(0f, -0.68f, 0.25f), new Vector3(0.05f, 0.05f, 0.05f), mCigOrange);

        BuildSign("BossSign", root.transform, new Vector3(0f, 3.05f, 0f), "KEFFIYEH SELLER [E]\nBEST PRICE MY FRIEND!", Palette.ShadowDark, mAwningGold, new Vector3(4.8f, 1.25f, 0.24f), 180f);
        var ring = Prim(PrimitiveType.Cylinder, "BossBeacon", root.transform, new Vector3(0f, 0.08f, 0f), new Vector3(5.2f, 0.05f, 5.2f), mGold);
        var cs = root.AddComponent<CairoStoryStop>();
        cs.stopKind = CairoStopKind.KeffiyehBoss; cs.promptLabel = "[E] NEGOTIATE KEFFIYEH"; cs.interactRadius = 6.5f; cs.beaconRing = ring;
    }

    private static void BuildSandMotes(Transform p)
    {
        var g = new GameObject("SandMotes"); g.transform.SetParent(p, false); g.transform.position = new Vector3(0f, 4f, 36f);
        var ps = g.AddComponent<ParticleSystem>();
        var main = ps.main; main.loop = true; main.maxParticles = 160; main.startLifetime = 8f; main.startSpeed = 0.5f; main.startSize = 0.10f;
        main.startColor = new Color(1f, 0.88f, 0.65f, 0.45f);
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(110f, 6f, 120f);
        g.GetComponent<ParticleSystemRenderer>().sharedMaterial = Toon("SandDust", Palette.Hex("#FFE0A3"), false, emission: Palette.Hex("#A87E3D"));
    }

    private static GameObject BuildPlayer(out FPPlayerController fp, out Camera cam, out GameObject schVM, out GameObject laysVM)
    {
        // Spawn right INSIDE Giza Hotel Room 304!
        var go = new GameObject("FPPlayer_Cairo"); go.transform.position = new Vector3(0f, 0.10f, -33.5f);
        var cc = go.AddComponent<CharacterController>(); cc.height = 1.85f; cc.radius = 0.42f; cc.center = new Vector3(0f, 0.92f, 0f);
        var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera"; camGo.transform.SetParent(go.transform, false); camGo.transform.localPosition = new Vector3(0f, 1.62f, 0f);
        cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 70f; cam.nearClipPlane = 0.06f; cam.farClipPlane = 300f;
        camGo.AddComponent<AudioListener>(); camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

        // Physical first-person Schweppes Can & Lay's Bag viewmodels!
        schVM = Prim(PrimitiveType.Cylinder, "VM_Schweppes", camGo.transform, new Vector3(0.32f, -0.22f, 0.50f), new Vector3(0.11f, 0.14f, 0.11f), mGold);
        schVM.transform.localRotation = Quaternion.Euler(10f, -15f, 8f);
        Prim(PrimitiveType.Cylinder, "Top", schVM.transform, new Vector3(0f, 1.0f, 0f), new Vector3(0.92f, 0.12f, 0.92f), mWhite);
        schVM.SetActive(false);

        laysVM = Prim(PrimitiveType.Cube, "VM_Lays", camGo.transform, new Vector3(0.32f, -0.22f, 0.52f), new Vector3(0.22f, 0.28f, 0.08f), mRed);
        laysVM.transform.localRotation = Quaternion.Euler(12f, -18f, 4f);
        Prim(PrimitiveType.Cube, "LogoBand", laysVM.transform, new Vector3(0f, 0.1f, -0.55f), new Vector3(0.82f, 0.42f, 0.12f), mGold);
        laysVM.SetActive(false);

        fp = go.AddComponent<FPPlayerController>(); fp.playerCamera = cam; fp.sprintSpeed = 10.6f; fp.jumpVelocity = 8.0f;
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

    private static void BuildUI(CairoDirector dir, GameObject playerGo, GameObject schVM, GameObject laysVM)
    {
        var cGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var sc = cGo.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920f, 1080f);

        var pv = Panel("ParanoiaVignette", cGo.transform, new Color(0.55f, 0.16f, 0.85f, 0f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();
        pv.raycastTarget = false; dir.paranoiaVignette = pv;

        var title = Panel("TitlePanel", cGo.transform, Palette.WithAlpha(Palette.ShadowDark, 0.72f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dir.titlePanel = title.gameObject;
        Txt("T", title, "LEVEL 3: GIZA OPEN WORLD", 78f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.06f, 0.58f), new Vector2(0.94f, 0.78f), Vector2.zero, Vector2.zero);
        Txt("S", title, "HOTEL ROOM 304  •  LOBBY  •  GIZA STREETS  •  CAMEL STABLES  •  TAXI ALLEY  •  3 PYRAMIDS & SPHINX", 21f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0.06f, 0.46f), new Vector2(0.94f, 0.56f), Vector2.zero, Vector2.zero);
        dir.playButton = Btn("PlayCairo", title, "WAKE UP IN ROOM 304", Palette.PeterShirt, new Vector2(0.5f, 0.31f), Vector2.zero, new Vector2(400f, 84f), 28f);

        var hud = new GameObject("HUDPanel", typeof(RectTransform)).GetComponent<RectTransform>();
        hud.SetParent(cGo.transform, false); hud.anchorMin = Vector2.zero; hud.anchorMax = Vector2.one; hud.offsetMin = Vector2.zero; hud.offsetMax = Vector2.zero;
        dir.hudPanel = hud.gameObject;

        var wBox = Panel("WalletBox", hud, Palette.WithAlpha(Palette.PanelDark, 0.92f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-330f, -86f), new Vector2(-24f, -24f));
        dir.walletText = Txt("WTxt", wBox, "WALLET: $40 USD", 28f, Palette.AccentGold, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        var zBox = Panel("ZoneBox", hud, Palette.WithAlpha(Palette.PanelDark, 0.90f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-260f, -72f), new Vector2(260f, -22f));
        dir.zoneText = Txt("ZTxt", zBox, "HOTEL ROOM 304  •  PYRAMID: 126m", 18f, Palette.PropTealLight, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        var chk = Panel("ChecklistBox", hud, Palette.WithAlpha(Palette.PanelDark, 0.90f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -268f), new Vector2(455f, -24f));
        dir.checklistText = Txt("CTxt", chk, "GIZA OPEN WORLD (0/4)", 18f, Palette.AccentGold, TextAlignmentOptions.TopLeft, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), Vector2.zero, Vector2.zero);
        dir.checklistText.textWrappingMode = TextWrappingModes.NoWrap;

        var ban = Txt("Banner", hud, "", 34f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.24f, 0.78f), new Vector2(0.76f, 0.88f), Vector2.zero, Vector2.zero);
        ban.gameObject.SetActive(false); dir.bannerText = ban;

        var chat = Panel("ChatBubble", hud, Palette.WithAlpha(Palette.PanelDark, 0.94f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 28f), new Vector2(540f, 134f));
        dir.chatAccent = Panel("Acc", chat, Palette.PropTealLight, new Vector2(0f, 0.9f), Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();
        dir.chatSenderText = Txt("Snd", chat, "CASPER", 16f, Palette.AccentGold, TextAlignmentOptions.Left, new Vector2(0.05f, 0.58f), new Vector2(0.95f, 0.86f), Vector2.zero, Vector2.zero);
        dir.chatMessageText = Txt("Msg", chat, "", 18f, Palette.LightText, TextAlignmentOptions.Left, new Vector2(0.05f, 0.10f), new Vector2(0.95f, 0.58f), Vector2.zero, Vector2.zero);
        dir.chatMessageText.textWrappingMode = TextWrappingModes.Normal; dir.chatBubble = chat.gameObject; chat.gameObject.SetActive(false);

        var snackBg = Panel("SnackBar", hud, Palette.WithAlpha(Palette.PanelDark, 0.88f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-340f, 52f), new Vector2(340f, 94f));
        var snackTxt = Txt("SnackTxt", snackBg, "[1] SCHWEPPES x1   •   [2] LAY'S x1   •   [LMB] CONSUME", 16f, Palette.AccentGold, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var inv = playerGo.AddComponent<CairoSnackInventory>();
        inv.schweppesViewmodel = schVM; inv.laysViewmodel = laysVM; inv.snackHudText = snackTxt;

        Txt("Hints", hud, "WASD: WALK  •  SHIFT: SPRINT  •  E: DOORS / STALLS / STORE  •  1-2: SNACKS  •  M: MENU", 15f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0.24f, 0.01f), new Vector2(0.84f, 0.05f), Vector2.zero, Vector2.zero);
        hud.gameObject.SetActive(false);

        var cm = Panel("ChoiceModal", cGo.transform, Palette.WithAlpha(Palette.ShadowDark, 0.82f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var card = Panel("Card", cm, Palette.PanelDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-380f, -210f), new Vector2(380f, 210f));
        dir.choiceTitleText = Txt("CT", card, "STALL", 30f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.94f), Vector2.zero, Vector2.zero);
        dir.choiceBodyText = Txt("CB", card, "", 22f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0.08f, 0.42f), new Vector2(0.92f, 0.75f), Vector2.zero, Vector2.zero);
        dir.choiceBodyText.textWrappingMode = TextWrappingModes.Normal;
        dir.choiceBtnA = Btn("BtnA", card, "OPTION A", Palette.HazardRed, new Vector2(0.5f, 0.22f), new Vector2(-175f, 0f), new Vector2(315f, 78f), 19f);
        dir.choiceLabelA = dir.choiceBtnA.GetComponentInChildren<TextMeshProUGUI>();
        dir.choiceBtnB = Btn("BtnB", card, "OPTION B", Palette.PropTeal, new Vector2(0.5f, 0.22f), new Vector2(175f, 0f), new Vector2(315f, 78f), 19f);
        dir.choiceLabelB = dir.choiceBtnB.GetComponentInChildren<TextMeshProUGUI>();
        cm.gameObject.SetActive(false); dir.choiceModal = cm.gameObject;

        var end = Panel("EndPanel", cGo.transform, Palette.WithAlpha(Palette.ShadowDark, 0.90f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dir.endPanel = end.gameObject;
        dir.endTitleText = Txt("ET", end, "BEST WORST TRIP OF 2024!!", 62f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.76f), Vector2.zero, Vector2.zero);
        dir.endSubText = Txt("ES", end, "", 24f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0.10f, 0.40f), new Vector2(0.90f, 0.56f), Vector2.zero, Vector2.zero);
        dir.restartButton = Btn("ReBtn", end, "PLAY CAIRO AGAIN", Palette.PeterShirt, new Vector2(0.5f, 0.26f), new Vector2(-175f, 0f), new Vector2(300f, 76f), 24f);
        dir.menuButton = Btn("MenuBtn", end, "MAIN MENU", Palette.WallPanel, new Vector2(0.5f, 0.26f), new Vector2(175f, 0f), new Vector2(280f, 76f), 24f);
        end.gameObject.SetActive(false);
    }
}
