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
    private const string TexDir = "Assets/Textures";
    private const string SolidSpritePath = "Assets/Data/SolidUI.png";

    private static Material mFloorTile, mCafeFloor, mMaintFloor, mWall, mTrim, mMetal, mShutter, mWood, mPlant;
    private static Material mNeonGreen, mNeonRed, mNeonGold, mNeonBlue, mDuty, mJetWhite, mJetBlue;
    private static Material mGuardCoat, mGuardHat, mGuardSkin, mShadow, mBottle, mSnack, mOrange, mRed, mBlue, mCan;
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

        var world = new GameObject("FrankfurtAirport_8Rooms");
        BuildShellAndRooms(world.transform);
        BuildProps(world.transform);
        BuildPuzzlesAndLockers(world.transform);
        BuildDoors(world.transform);
        BuildPickups(world.transform);
        BuildCameras(world.transform);
        BuildGuards(world.transform);
        BuildPeterBraincells(world.transform);
        BuildDustMotes(world.transform);

        var playerGo = BuildNightFPPlayer(out FPPlayerController fp, out NightPlayerTools tools, out GameObject bottleVM, out GameObject keycardVM, out Camera cam);

        var sys = new GameObject("NightSystems");
        sys.AddComponent<AirportAudio>();
        var dir = sys.AddComponent<NightAirportDirector>();
        dir.player = fp;
        dir.tools = tools;
        dir.weaponViewmodel = bottleVM;
        dir.keycardViewmodel = keycardVM;
        BuildNightUI(dir, cam, playerGo);

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Level1_FrankfurtFP.unity", true),
            new EditorBuildSettingsScene(ScenePath, true)
        };
        AssetDatabase.SaveAssets();
        return "Built RE x RV Level 2 (3 scary guards + 4-digit keypad safe + 4 clue notes + Blue/Green/Red keycards + 3 fuses + voltage breaker + 4 hiding lockers) at " + ScenePath;
    }

    private static Texture2D SavePng(string name, Texture2D tex)
    {
        if (!AssetDatabase.IsValidFolder(TexDir)) AssetDatabase.CreateFolder("Assets", "Textures");
        string path = $"{TexDir}/{name}.png";
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null) { imp.wrapMode = TextureWrapMode.Repeat; imp.mipmapEnabled = true; imp.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Texture2D BuildTileTex()
    {
        const int sz = 128;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        Color a = Palette.Hex("#364156");
        Color b = Palette.Hex("#2E384B");
        Color grout = Palette.Hex("#1A202D");
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                bool isGrout = (x % 64 < 3) || (y % 64 < 3);
                bool checker = ((x / 64) + (y / 64)) % 2 == 0;
                float grain = Mathf.PerlinNoise(x * 0.25f, y * 0.25f) * 0.06f - 0.03f;
                Color c = isGrout ? grout : (checker ? a : b) + new Color(grain, grain, grain, 0f);
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return SavePng("Tex_AirportTile", tex);
    }

    private static Texture2D BuildShutterTex()
    {
        const int sz = 64;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        for (int y = 0; y < sz; y++)
        {
            float rib = Mathf.Sin(y * 0.72f) * 0.14f;
            Color c = Palette.Hex("#475469") + new Color(rib, rib, rib, 0f);
            for (int x = 0; x < sz; x++) tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return SavePng("Tex_Shutter", tex);
    }

    private static Material Toon(string name, Color col, bool outline = true, float ow = 0.022f, Color? emission = null, Texture2D tex = null, Vector2? tiling = null)
    {
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets", "Materials");
        string path = $"{MatDir}/MatL2v2_{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("LostPassenger/ComicToon") ?? Shader.Find("Universal Render Pipeline/Lit");
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = shader;
        mat.SetColor("_BaseColor", col);
        mat.SetColor("_ShadowTint", Palette.Hex("#1A1F38"));
        mat.SetColor("_RimColor", Palette.Hex("#7DBAFF"));
        mat.SetFloat("_RimPower", 2.8f);
        mat.SetFloat("_RimIntensity", outline ? 0.34f : 0f);
        mat.SetColor("_EmissionColor", emission ?? Color.black);
        mat.SetColor("_OutlineColor", Palette.Hex("#0D111A"));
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

    private static Texture2D BuildWallPanelTex()
    {
        const int sz = 128;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        Color baseC = Palette.Hex("#334057");
        Color seam = Palette.Hex("#1E2636");
        Color hi = Palette.Hex("#3D4C66");
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                bool isSeam = x < 3 || y < 3 || (x >= 63 && x <= 65);
                float n = Mathf.PerlinNoise(x * 0.14f, y * 0.14f) * 0.04f - 0.02f;
                Color c = isSeam ? seam : (y > 120 ? hi : baseC) + new Color(n, n, n, 0f);
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return SavePng("Tex_WallPanel", tex);
    }

    private static Texture2D BuildWoodTex()
    {
        const int sz = 128;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        Color a = Palette.Hex("#9B6B44");
        Color b = Palette.Hex("#784E2F");
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float g = Mathf.Sin((y + Mathf.PerlinNoise(x * 0.08f, y * 0.2f) * 14f) * 0.35f) * 0.5f + 0.5f;
                tex.SetPixel(x, y, Color.Lerp(b, a, g));
            }
        tex.Apply();
        return SavePng("Tex_WoodGrain", tex);
    }

    private static Mesh BuildConeMesh(float rNear, float rFar, float length, int segs)
    {
        const string meshPath = "Assets/Data/FlashlightCone.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (existing != null) return existing;
        var m = new Mesh { name = "FlashlightCone" };
        var verts = new Vector3[segs * 2];
        var tris = new int[segs * 6];
        for (int i = 0; i < segs; i++)
        {
            float a = (i / (float)segs) * Mathf.PI * 2f;
            float cx = Mathf.Cos(a); float cy = Mathf.Sin(a);
            verts[i] = new Vector3(cx * rNear, cy * rNear, 0f);
            verts[segs + i] = new Vector3(cx * rFar, cy * rFar, length);
            int next = (i + 1) % segs;
            int ti = i * 6;
            tris[ti] = i; tris[ti + 1] = segs + i; tris[ti + 2] = segs + next;
            tris[ti + 3] = i; tris[ti + 4] = segs + next; tris[ti + 5] = next;
        }
        m.vertices = verts; m.triangles = tris; m.RecalculateNormals();
        AssetDatabase.CreateAsset(m, meshPath);
        return m;
    }

    private static Material MakeVolumetricBeamMat(string name, Color col)
    {
        string path = $"{MatDir}/MatBeam_{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = sh;
        mat.SetFloat("_Surface", 1f);
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
        mat.SetInt("_ZWrite", 0);
        mat.renderQueue = 3050;
        mat.SetColor("_BaseColor", col);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void MakeMaterials()
    {
        AssetDatabase.ImportAsset("Assets/Shaders/LostPassengerToon.shader", ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        var tTile = BuildTileTex();
        var tShut = BuildShutterTex();
        var tWall = BuildWallPanelTex();
        var tWood = BuildWoodTex();
        var tTie = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_PeterTieDye.png");
        var tTee = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_PeterTee.png");
        var tDen = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_PeterDenim.png");
        var tPat = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_PeterCapPatch.png");

        mFloorTile = Toon("FloorTile", Color.white, false, tex: tTile, tiling: new Vector2(18f, 22f));
        mCafeFloor = Toon("CafeFloor", Palette.Hex("#E3C2A3"), false, tex: tTile, tiling: new Vector2(6f, 6f));
        mMaintFloor = Toon("MaintFloor", Palette.Hex("#8892A3"), false, tex: tTile, tiling: new Vector2(6f, 6f));
        mWall = Toon("Wall", Color.white, false, tex: tWall, tiling: new Vector2(8f, 2f));
        mTrim = Toon("Trim", Palette.Hex("#151B28"), true, 0.018f);
        mMetal = Toon("Metal", Palette.Hex("#6C7B94"), true, 0.018f);
        mShutter = Toon("Shutter", Color.white, true, 0.02f, tex: tShut, tiling: new Vector2(2f, 2f));
        mWood = Toon("Wood", Color.white, true, 0.02f, tex: tWood, tiling: new Vector2(2f, 2f));
        mPlant = Toon("Plant", Palette.Hex("#2FA86E"), true, 0.022f);

        mNeonGreen = Toon("NeonGreen", Palette.Hex("#22E58B"), true, 0.02f, emission: Palette.Hex("#22E58B") * 0.9f);
        mNeonRed = Toon("NeonRed", Palette.Hex("#FF3B47"), true, 0.02f, emission: Palette.Hex("#FF3B47") * 0.85f);
        mNeonGold = Toon("NeonGold", Palette.Hex("#FFD233"), true, 0.02f, emission: Palette.Hex("#FFB81C") * 0.7f);
        mNeonBlue = Toon("NeonBlue", Palette.Hex("#38BDF8"), true, 0.018f, emission: Palette.Hex("#38BDF8") * 0.65f);
        mDuty = Toon("Duty", Palette.Hex("#6B2F92"), true, 0.02f, emission: Palette.Hex("#6B2F92") * 0.25f);
        mJetWhite = Toon("JetWhite", Palette.Hex("#C6D2E3"), true, 0.02f);
        mJetBlue = Toon("JetBlue", Palette.Hex("#1E4C8F"), true, 0.02f);

        mGuardCoat = Toon("GuardCoat", Palette.Hex("#1F3559"), true, 0.025f);
        mGuardHat = Toon("GuardHat", Palette.Hex("#101A2C"), true, 0.024f);
        mGuardSkin = Toon("GuardSkin", Palette.Hex("#E3B496"), true, 0.024f);
        mShadow = Toon("Shadow", Palette.Hex("#0D1017"), false);
        mBottle = Toon("Bottle", Palette.Hex("#29E3CE"), true, 0.022f, emission: Palette.Hex("#29E3CE") * 0.55f);
        mSnack = Toon("Snack", Palette.Hex("#5CE06E"), true, 0.02f, emission: Palette.Hex("#5CE06E") * 0.45f);
        mCan = Toon("Can", Palette.Hex("#FF9F1C"), true, 0.02f, emission: Palette.Hex("#FF9F1C") * 0.35f);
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
        moon.type = LightType.Directional; moon.intensity = 0.55f; moon.color = Palette.Hex("#739EE0"); moon.shadows = LightShadows.Soft;
        sunGo.transform.rotation = Quaternion.Euler(46f, -35f, 0f);
        RenderSettings.sun = moon;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Palette.Hex("#2E4166");
        RenderSettings.ambientEquatorColor = Palette.Hex("#242E44");
        RenderSettings.ambientGroundColor = Palette.Hex("#141926");
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = Palette.Hex("#131A29"); RenderSettings.fogDensity = 0.016f;

        var volGo = new GameObject("Global Volume");
        var vol = volGo.AddComponent<Volume>(); vol.isGlobal = true;
        var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/LostPassengerVolume.asset");
        if (prof != null)
        {
            if (!prof.TryGet<ColorAdjustments>(out var ca)) ca = prof.Add<ColorAdjustments>(true);
            ca.postExposure.overrideState = true; ca.postExposure.value = 0.25f;
            ca.contrast.overrideState = true; ca.contrast.value = 18f;
            ca.saturation.overrideState = true; ca.saturation.value = 22f;
            EditorUtility.SetDirty(prof);
        }
        vol.sharedProfile = prof;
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

    private static void AddSign(string name, Transform p, Vector3 pos, Vector3 rot, string txt, Color col, Material bg, Vector3 size)
    {
        var b = Prim(PrimitiveType.Cube, name, p, pos, size, bg);
        b.transform.localRotation = Quaternion.Euler(rot);
        var tg = new GameObject("Txt", typeof(TextMeshPro));
        tg.transform.SetParent(b.transform, false);
        tg.transform.localPosition = new Vector3(0f, 0f, -0.58f);
        tg.transform.localScale = new Vector3(1f / size.x, 1f / size.y, 1f);
        var tm = tg.GetComponent<TextMeshPro>();
        tm.text = txt; tm.font = tmpFont; tm.fontStyle = FontStyles.Bold;
        tm.alignment = TextAlignmentOptions.Center; tm.color = col;
        tm.enableAutoSizing = true; tm.fontSizeMin = 1.4f; tm.fontSizeMax = 4.0f;
        tm.rectTransform.sizeDelta = new Vector2(size.x * 0.92f, size.y * 0.85f);
    }

    private static void AddLamp(Transform p, Vector3 pos, Color col, float range, float intensity, bool flicker = false)
    {
        var lGo = new GameObject("Lamp");
        lGo.transform.SetParent(p, false); lGo.transform.localPosition = pos;
        var l = lGo.AddComponent<Light>();
        l.type = LightType.Point; l.color = col; l.range = range; l.intensity = intensity;
        if (flicker) { var fl = lGo.AddComponent<FlickerLight>(); fl.baseIntensity = intensity; }
    }

    private static void BuildWallWithDoorway(Transform p, string name, Vector3 center, float totalLen, float doorWidth, bool alongZ)
    {
        float sideLen = (totalLen - doorWidth) * 0.5f;
        float off = doorWidth * 0.5f + sideLen * 0.5f;
        if (alongZ)
        {
            Prim(PrimitiveType.Cube, $"{name}_A", p, center + new Vector3(0f, 3.8f, -off), new Vector3(0.6f, 7.6f, sideLen), mWall, true);
            Prim(PrimitiveType.Cube, $"{name}_B", p, center + new Vector3(0f, 3.8f, off), new Vector3(0.6f, 7.6f, sideLen), mWall, true);
            Prim(PrimitiveType.Cube, $"{name}_Top", p, center + new Vector3(0f, 6.2f, 0f), new Vector3(0.6f, 2.8f, doorWidth), mWall, true);
        }
        else
        {
            Prim(PrimitiveType.Cube, $"{name}_A", p, center + new Vector3(-off, 3.8f, 0f), new Vector3(sideLen, 7.6f, 0.6f), mWall, true);
            Prim(PrimitiveType.Cube, $"{name}_B", p, center + new Vector3(off, 3.8f, 0f), new Vector3(sideLen, 7.6f, 0.6f), mWall, true);
            Prim(PrimitiveType.Cube, $"{name}_Top", p, center + new Vector3(0f, 6.2f, 0f), new Vector3(doorWidth, 2.8f, 0.6f), mWall, true);
        }
    }

    private static void BuildShellAndRooms(Transform p)
    {
        // Expanded tiled floor (84m wide: x=-42..42, z=-10..78 — 8 interconnected rooms + Cargo Apron!)
        Prim(PrimitiveType.Cube, "MainFloor", p, new Vector3(0f, -0.2f, 34f), new Vector3(84f, 0.4f, 88f), mFloorTile, true);
        Prim(PrimitiveType.Cube, "CafeFloorOverlay", p, new Vector3(-20f, 0.01f, 8f), new Vector3(15.6f, 0.02f, 24f), mCafeFloor);
        Prim(PrimitiveType.Cube, "MaintFloorOverlay", p, new Vector3(-20f, 0.01f, 34f), new Vector3(15.6f, 0.02f, 26f), mMaintFloor);
        Prim(PrimitiveType.Cube, "LockerFloorOverlay", p, new Vector3(-35f, 0.01f, 35.5f), new Vector3(13.8f, 0.02f, 26.8f), mMaintFloor);
        Prim(PrimitiveType.Cube, "ServerFloorOverlay", p, new Vector3(35f, 0.01f, 35.5f), new Vector3(13.8f, 0.02f, 26.8f), mTrim);
        var ceil = Prim(PrimitiveType.Cube, "Ceiling", p, new Vector3(0f, 7.6f, 19.5f), new Vector3(84f, 0.4f, 60f), mWall);
        ceil.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        // Outer perimeter walls (84m x 88m)
        Prim(PrimitiveType.Cube, "WallS", p, new Vector3(0f, 3.8f, -9.8f), new Vector3(84f, 7.6f, 0.6f), mWall, true);
        Prim(PrimitiveType.Cube, "WallW", p, new Vector3(-41.8f, 3.8f, 34f), new Vector3(0.6f, 7.6f, 88f), mWall, true);
        Prim(PrimitiveType.Cube, "WallE", p, new Vector3(41.8f, 3.8f, 34f), new Vector3(0.6f, 7.6f, 88f), mWall, true);
        Prim(PrimitiveType.Cube, "WallN_Tarmac", p, new Vector3(0f, 3.8f, 77.8f), new Vector3(84f, 7.6f, 0.6f), mWall, true);

        // Room dividers WITH real doorways!
        // Inner West wing wall (x=-12)
        BuildWallWithDoorway(p, "Div_Cafe", new Vector3(-12f, 0f, 8f), 26f, 4.4f, alongZ: true);
        BuildWallWithDoorway(p, "Div_Maint", new Vector3(-12f, 0f, 34f), 26f, 4.4f, alongZ: true);
        BuildWallWithDoorway(p, "Div_CafeMaint", new Vector3(-20f, 0f, 21f), 16f, 4.0f, alongZ: false);

        // Outer West partition (x=-27.8): solid south of z=22, doorway into NEW Room 7 STAFF LOCKER ROOM!
        Prim(PrimitiveType.Cube, "Div_CafeOuterW", p, new Vector3(-27.8f, 3.8f, 6f), new Vector3(0.6f, 7.6f, 32f), mWall, true);
        BuildWallWithDoorway(p, "Div_Locker", new Vector3(-27.8f, 0f, 35.5f), 27f, 4.4f, alongZ: true);
        Prim(PrimitiveType.Cube, "Div_LockerS", p, new Vector3(-34.8f, 3.8f, 22f), new Vector3(14f, 7.6f, 0.6f), mWall, true);
        Prim(PrimitiveType.Cube, "Div_LockerN", p, new Vector3(-34.8f, 3.8f, 49f), new Vector3(14f, 7.6f, 0.6f), mWall, true);

        // Inner East wing wall (x=+12)
        BuildWallWithDoorway(p, "Div_Duty", new Vector3(12f, 0f, 8f), 26f, 4.4f, alongZ: true);
        BuildWallWithDoorway(p, "Div_Sec", new Vector3(12f, 0f, 34f), 26f, 4.4f, alongZ: true);
        BuildWallWithDoorway(p, "Div_DutySec", new Vector3(20f, 0f, 21f), 16f, 4.0f, alongZ: false);

        // Outer East partition (x=+27.8): solid south of z=22, doorway into NEW Room 8 CCTV SERVER ROOM!
        Prim(PrimitiveType.Cube, "Div_DutyOuterE", p, new Vector3(27.8f, 3.8f, 6f), new Vector3(0.6f, 7.6f, 32f), mWall, true);
        BuildWallWithDoorway(p, "Div_Server", new Vector3(27.8f, 0f, 35.5f), 27f, 4.4f, alongZ: true);
        Prim(PrimitiveType.Cube, "Div_ServerS", p, new Vector3(34.8f, 3.8f, 22f), new Vector3(14f, 7.6f, 0.6f), mWall, true);
        Prim(PrimitiveType.Cube, "Div_ServerN", p, new Vector3(34.8f, 3.8f, 49f), new Vector3(14f, 7.6f, 0.6f), mWall, true);

        // North dividers: Baggage Claim (z=22..49) & Tarmac/Cargo Bay (z=49..78)
        BuildWallWithDoorway(p, "Div_BaggageS", new Vector3(0f, 0f, 22f), 24f, 5.2f, alongZ: false);
        BuildWallWithDoorway(p, "Div_Tarmac", new Vector3(0f, 0f, 49f), 24f, 5.2f, alongZ: false);
        Prim(PrimitiveType.Cube, "Div_TarmacW", p, new Vector3(-20f, 3.8f, 49f), new Vector3(16f, 7.6f, 0.6f), mWall, true);
        Prim(PrimitiveType.Cube, "Div_TarmacE", p, new Vector3(20f, 3.8f, 49f), new Vector3(16f, 7.6f, 0.6f), mWall, true);

        // Dark architectural baseboards & glowing ceiling fluorescent fixtures!
        Prim(PrimitiveType.Cube, "BaseS", p, new Vector3(0f, 0.35f, -9.45f), new Vector3(84f, 0.7f, 0.25f), mTrim);
        Prim(PrimitiveType.Cube, "BaseW", p, new Vector3(-41.45f, 0.35f, 34f), new Vector3(0.25f, 0.7f, 88f), mTrim);
        Prim(PrimitiveType.Cube, "BaseE", p, new Vector3(41.45f, 0.35f, 34f), new Vector3(0.25f, 0.7f, 88f), mTrim);
        for (float fz = -2f; fz <= 42f; fz += 12f)
            Prim(PrimitiveType.Cube, $"Tube_{fz}", p, new Vector3(0f, 7.35f, fz), new Vector3(4.6f, 0.14f, 0.55f), mWhite);

        // Room atmosphere lamps across ALL 8 rooms + expanded Tarmac!
        AddLamp(p, new Vector3(0f, 6.2f, 4f), Palette.Hex("#9EC0FF"), 28f, 6.0f);
        AddLamp(p, new Vector3(-20f, 5.8f, 8f), Palette.Hex("#FFD4A3"), 22f, 5.6f);
        AddLamp(p, new Vector3(-20f, 5.8f, 34f), Palette.Hex("#7CF0B0"), 22f, 4.8f, flicker: true);
        AddLamp(p, new Vector3(-35f, 5.8f, 35.5f), Palette.Hex("#FFE0A8"), 20f, 5.2f, flicker: true);
        AddLamp(p, new Vector3(20f, 5.8f, 8f), Palette.Hex("#D46BFF"), 22f, 5.8f);
        AddLamp(p, new Vector3(20f, 5.8f, 34f), Palette.Hex("#4CC9FF"), 22f, 5.6f, flicker: true);
        AddLamp(p, new Vector3(35f, 5.8f, 35.5f), Palette.Hex("#2CF2FF"), 20f, 5.4f, flicker: true);
        AddLamp(p, new Vector3(0f, 6.2f, 36f), Palette.Hex("#FFE07D"), 26f, 6.2f, flicker: true);
        AddLamp(p, new Vector3(-12f, 9f, 59f), Palette.Hex("#FFD233"), 32f, 7.0f);
        AddLamp(p, new Vector3(12f, 9f, 59f), Palette.Hex("#7DBAFF"), 32f, 6.8f);

        // Room Signage!
        AddSign("Sign_Baggage", p, new Vector3(0f, 5.5f, 21.5f), Vector3.zero, "BAGGAGE CLAIM\n[RED KEYCARD]", Color.white, mNeonRed, new Vector3(6.2f, 1.4f, 0.25f));
        AddSign("Sign_Cafe", p, new Vector3(-11.4f, 5.3f, 8f), new Vector3(0f, -90f, 0f), "CLOSED CAFÉ\n(CHARGER & SNACKS)", Color.white, mWood, new Vector3(4.8f, 1.2f, 0.25f));
        AddSign("Sign_Duty", p, new Vector3(11.4f, 5.3f, 8f), new Vector3(0f, 90f, 0f), "DUTY FREE\n(WEAPON BOTTLE)", Palette.AccentGold, mDuty, new Vector3(4.8f, 1.2f, 0.25f));
        AddSign("Sign_Maint", p, new Vector3(-11.4f, 5.3f, 34f), new Vector3(0f, -90f, 0f), "MAINTENANCE\nSHORTCUT", Color.black, mNeonGold, new Vector3(4.8f, 1.2f, 0.25f));
        AddSign("Sign_Locker", p, new Vector3(-27.2f, 5.3f, 35.5f), new Vector3(0f, -90f, 0f), "STAFF LOCKERS\n(+LOOT & BATTERY)", Color.black, mNeonGold, new Vector3(4.8f, 1.2f, 0.25f));
        AddSign("Sign_Sec", p, new Vector3(11.4f, 5.3f, 34f), new Vector3(0f, 90f, 0f), "SECURITY HUB\n(CHIEF GUARD)", Color.white, mNeonBlue, new Vector3(4.8f, 1.2f, 0.25f));
        AddSign("Sign_Server", p, new Vector3(27.2f, 5.3f, 35.5f), new Vector3(0f, 90f, 0f), "CCTV SERVER\n(KILL CAMERAS)", Color.white, mNeonRed, new Vector3(4.8f, 1.2f, 0.25f));
        AddSign("Sign_Tarmac", p, new Vector3(0f, 5.5f, 48.5f), Vector3.zero, "CARGO BAY -> CAIRO", Palette.ShadowDark, mNeonGold, new Vector3(6.2f, 1.2f, 0.25f));

        // Working Phone Outlet inside CLOSED CAFÉ!
        var outlet = Prim(PrimitiveType.Cube, "WorkingOutlet", p, new Vector3(-26.8f, 1.2f, 8f), new Vector3(0.5f, 0.9f, 1.2f), mNeonGreen);
        AddSign("OutletSign", p, new Vector3(-26.6f, 3.0f, 8f), new Vector3(0f, -90f, 0f), "WORKING\nOUTLET", Color.black, mNeonGreen, new Vector3(2.8f, 1.1f, 0.2f));
        outlet.AddComponent<NightInteractable>().kind = NightInteractable.ZoneKind.WorkingOutlet;

        // Server Room Main Power Board (replaces instant CCTVBreaker — now requires 3 Fuses + Voltage Breaker Puzzle!)
        var breaker = Prim(PrimitiveType.Cube, "PowerPanelBox", p, new Vector3(40.8f, 1.35f, 35.5f), new Vector3(0.65f, 1.8f, 1.6f), mTrim, true);
        var pLed = Prim(PrimitiveType.Sphere, "StatusLED", breaker.transform, new Vector3(-0.55f, 0.35f, 0f), new Vector3(0.28f, 0.22f, 0.22f), mNeonRed).GetComponent<Renderer>();
        AddSign("BreakerSign", p, new Vector3(40.6f, 3.25f, 35.5f), new Vector3(0f, 90f, 0f), "POWER BOARD\n(3 FUSES)", Color.white, mNeonRed, new Vector3(3.1f, 1.15f, 0.2f));
        var pp = breaker.AddComponent<PowerPanel>();
        pp.panelLabel = "SERVER POWER BOARD";
        pp.statusLight = pLed;
        pp.onlineMat = mNeonGreen;

        // Parked Cairo Express Jet on the EXPANDED Tarmac (z=70)!
        var jet = new GameObject("CairoJet").transform;
        jet.SetParent(p, false); jet.position = new Vector3(0f, 2.3f, 70.5f);
        Prim(PrimitiveType.Capsule, "Fuselage", jet, Vector3.zero, new Vector3(4.8f, 14.5f, 4.8f), mJetWhite, col: true).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        Prim(PrimitiveType.Cube, "WingL", jet, new Vector3(-18f, -0.5f, 0f), new Vector3(16f, 0.4f, 4.5f), mJetBlue);
        Prim(PrimitiveType.Cube, "WingR", jet, new Vector3(18f, -0.5f, 0f), new Vector3(16f, 0.4f, 4.5f), mJetBlue);
        var hatch = Prim(PrimitiveType.Cube, "CargoHatchPad", p, new Vector3(0f, 1.4f, 67.2f), new Vector3(5.8f, 2.8f, 2.6f), mNeonGold);
        Prim(PrimitiveType.Cube, "Hole", hatch.transform, new Vector3(0f, -0.05f, -0.45f), new Vector3(0.75f, 0.72f, 0.3f), mShadow);
        var hz = hatch.AddComponent<NightInteractable>(); hz.kind = NightInteractable.ZoneKind.CargoHatch; hz.radius = 4.8f;
    }

    private static void BuildDoor(Transform p, string label, Vector3 pos, float rotY, float width, bool locked,
        InteractiveDoor.DoorKeyRequirement req = InteractiveDoor.DoorKeyRequirement.None, bool bagUnlock = false)
    {
        var root = new GameObject($"Door_{label}").transform;
        root.SetParent(p, false); root.position = pos; root.rotation = Quaternion.Euler(0f, rotY, 0f);
        var leaf = Prim(PrimitiveType.Cube, "Leaf", root, new Vector3(0f, 2.45f, 0f), new Vector3(width, 4.9f, 0.42f), mShutter, true);
        Material lockCol = req switch
        {
            InteractiveDoor.DoorKeyRequirement.BlueKeycard => mNeonBlue,
            InteractiveDoor.DoorKeyRequirement.GreenKeycard => mNeonGreen,
            InteractiveDoor.DoorKeyRequirement.PowerOnline => mNeonGold,
            _ => mNeonRed
        };
        var indA = Prim(PrimitiveType.Cube, "IndA", root, new Vector3(width * 0.58f, 1.7f, -0.35f), new Vector3(0.32f, 0.48f, 0.14f), locked ? lockCol : mNeonGreen).GetComponent<Renderer>();
        var indB = Prim(PrimitiveType.Cube, "IndB", root, new Vector3(width * 0.58f, 1.7f, 0.35f), new Vector3(0.32f, 0.48f, 0.14f), locked ? lockCol : mNeonGreen).GetComponent<Renderer>();

        var d = root.gameObject.AddComponent<InteractiveDoor>();
        d.doorLabel = label;
        d.movingLeaf = leaf.transform;
        d.openOffset = new Vector3(width * 0.92f, 0f, 0f);
        d.isLocked = locked;
        d.requiresKeycard = req == InteractiveDoor.DoorKeyRequirement.RedKeycard;
        d.keyRequirement = req;
        d.triggersBaggageUnlock = bagUnlock;
        d.lockIndicators = new[] { indA, indB };
        d.lockedMat = lockCol;
        d.unlockedMat = mNeonGreen;
    }

    private static void BuildDoors(Transform p)
    {
        BuildDoor(p, "CLOSED CAFÉ", new Vector3(-12f, 0f, 8f), 90f, 4.3f, locked: false);
        BuildDoor(p, "DUTY FREE", new Vector3(12f, 0f, 8f), 90f, 4.3f, locked: false);
        BuildDoor(p, "MAINTENANCE", new Vector3(-20f, 0f, 21f), 0f, 3.9f, locked: false);
        BuildDoor(p, "SECURITY HUB", new Vector3(20f, 0f, 21f), 0f, 3.9f, locked: false);
        BuildDoor(p, "MAINT SHORTCUT", new Vector3(-12f, 0f, 34f), 90f, 4.3f, locked: true, InteractiveDoor.DoorKeyRequirement.BlueKeycard);
        BuildDoor(p, "STAFF LOCKERS", new Vector3(-27.8f, 0f, 35.5f), 90f, 4.3f, locked: true, InteractiveDoor.DoorKeyRequirement.BlueKeycard);
        BuildDoor(p, "SECURITY DOOR", new Vector3(12f, 0f, 34f), 90f, 4.3f, locked: false);
        BuildDoor(p, "SERVER ROOM", new Vector3(27.8f, 0f, 35.5f), 90f, 4.3f, locked: true, InteractiveDoor.DoorKeyRequirement.GreenKeycard);
        BuildDoor(p, "BAGGAGE CLAIM", new Vector3(0f, 0f, 22f), 0f, 5.1f, locked: true, InteractiveDoor.DoorKeyRequirement.RedKeycard, bagUnlock: true);
        BuildDoor(p, "TARMAC GATE", new Vector3(0f, 0f, 49f), 0f, 5.1f, locked: true, InteractiveDoor.DoorKeyRequirement.PowerOnline);
    }

    private static void BuildProps(Transform p)
    {
        // Concourse benches, vending machines, potted plants, luggage carts & info desk!
        Prim(PrimitiveType.Cube, "InfoDesk", p, new Vector3(0f, 0.55f, 10f), new Vector3(5.2f, 1.1f, 1.6f), mTrim, true);
        Prim(PrimitiveType.Cube, "DepBoard", p, new Vector3(0f, 4.6f, 10f), new Vector3(5.6f, 1.3f, 0.35f), mTrim);
        AddSign("DepTxt", p, new Vector3(0f, 4.6f, 9.8f), Vector3.zero, "03:00  FRANKFURT -> CAIRO\nSTATUS: PETER LEFT BEHIND", Palette.AccentGold, mShadow, new Vector3(5.3f, 1.1f, 0.1f));

        BuildVending(p, new Vector3(-9.5f, 0f, -2f), 0f);
        BuildVending(p, new Vector3(9.5f, 0f, -2f), 0f);
        BuildVending(p, new Vector3(-25.5f, 0f, 16f), 90f);
        BuildPlant(p, new Vector3(-9.5f, 0f, 17f));
        BuildPlant(p, new Vector3(9.5f, 0f, 17f));
        BuildCart(p, new Vector3(-5.5f, 0f, 4f), 18f);
        BuildCart(p, new Vector3(6.2f, 0f, 14f), -22f);

        // Closed Café tables
        for (int i = 0; i < 3; i++)
        {
            float z = 2f + i * 6.5f;
            Prim(PrimitiveType.Cylinder, $"CafeTbl_{i}", p, new Vector3(-19.5f, 0.75f, z), new Vector3(1.8f, 0.08f, 1.8f), mWood, true);
            Prim(PrimitiveType.Cylinder, $"CafeLeg_{i}", p, new Vector3(-19.5f, 0.38f, z), new Vector3(0.2f, 0.38f, 0.2f), mTrim);
        }

        // Duty Free display shelves
        Prim(PrimitiveType.Cube, "DFShelf1", p, new Vector3(18f, 0.9f, 4f), new Vector3(1.4f, 1.8f, 5.5f), mDuty, true);
        Prim(PrimitiveType.Cube, "DFShelf2", p, new Vector3(23f, 0.9f, 10f), new Vector3(1.4f, 1.8f, 5.5f), mDuty, true);

        // Security Hub CCTV desk & glowing blue screens
        Prim(PrimitiveType.Cube, "SecDesk", p, new Vector3(22f, 0.55f, 34f), new Vector3(2.2f, 1.1f, 6.5f), mTrim, true);
        for (int i = 0; i < 3; i++)
            Prim(PrimitiveType.Cube, $"CCTV_{i}", p, new Vector3(22.3f, 1.45f, 32f + i * 2f), new Vector3(0.2f, 0.9f, 1.5f), mNeonBlue);

        // Maintenance crates
        Prim(PrimitiveType.Cube, "Crate1", p, new Vector3(-23f, 0.8f, 30f), new Vector3(2.4f, 1.6f, 2.4f), mWood, true);
        Prim(PrimitiveType.Cube, "Crate2", p, new Vector3(-23f, 0.8f, 38f), new Vector3(2.2f, 1.6f, 2.8f), mWood, true);

        // Baggage Claim Carousel
        Prim(PrimitiveType.Cube, "Carousel", p, new Vector3(0f, 0.55f, 36f), new Vector3(11f, 1.1f, 4.2f), mMetal, true);

        // NEW Room 7: Staff Locker Room banks (cover for sneaking around Guard_Locker!)
        for (int i = 0; i < 3; i++)
        {
            float lz = 26.5f + i * 9f;
            Prim(PrimitiveType.Cube, $"LockerBank_{i}", p, new Vector3(-37.5f, 1.25f, lz), new Vector3(1.6f, 2.5f, 4.5f), mMetal, true);
        }

        // NEW Room 8: CCTV Server Room glowing racks flanking a clear center aisle to the CCTV Breaker!
        float[] rackZs = { 27.2f, 43.8f };
        for (int i = 0; i < rackZs.Length; i++)
        {
            float rz = rackZs[i];
            Prim(PrimitiveType.Cube, $"ServerRack_{i}", p, new Vector3(34.5f, 1.5f, rz), new Vector3(5.6f, 3.0f, 1.6f), mTrim, true);
            Prim(PrimitiveType.Cube, $"ServerLED_{i}", p, new Vector3(34.5f, 1.8f, rz + (i == 0 ? 0.84f : -0.84f)), new Vector3(4.8f, 1.8f, 0.08f), mNeonBlue);
        }

        // Expanded Night Tarmac Cargo Crates (stealth cover against Guard_Tarmac & Cam_Tarmac!)
        Prim(PrimitiveType.Cube, "TarmacCrate1", p, new Vector3(-6.5f, 0.9f, 55.5f), new Vector3(3.2f, 1.8f, 2.6f), mWood, true);
        Prim(PrimitiveType.Cube, "TarmacCrate2", p, new Vector3(7.2f, 1.1f, 58.2f), new Vector3(3.6f, 2.2f, 2.8f), mWood, true);
        Prim(PrimitiveType.Cube, "TarmacCrate3", p, new Vector3(-11.5f, 1.0f, 62.5f), new Vector3(3.0f, 2.0f, 3.0f), mWood, true);
        BuildCart(p, new Vector3(11.5f, 0f, 63.0f), 42f);
    }

    private static void BuildVending(Transform p, Vector3 pos, float rotY)
    {
        var g = new GameObject("VendingMachine").transform; g.SetParent(p, false); g.position = pos; g.rotation = Quaternion.Euler(0f, rotY, 0f);
        Prim(PrimitiveType.Cube, "Body", g, new Vector3(0f, 1.3f, 0f), new Vector3(1.6f, 2.6f, 1.1f), mRed, true);
        Prim(PrimitiveType.Cube, "Glow", g, new Vector3(0f, 1.45f, 0.58f), new Vector3(1.2f, 1.5f, 0.08f), mNeonBlue);
    }

    private static void BuildPlant(Transform p, Vector3 pos)
    {
        var g = new GameObject("TerminalPlant").transform; g.SetParent(p, false); g.position = pos;
        Prim(PrimitiveType.Cylinder, "Pot", g, new Vector3(0f, 0.45f, 0f), new Vector3(0.95f, 0.45f, 0.95f), mWood, true);
        Prim(PrimitiveType.Sphere, "Leaf1", g, new Vector3(0f, 1.35f, 0f), new Vector3(1.3f, 1.1f, 1.3f), mPlant);
    }

    private static void BuildCart(Transform p, Vector3 pos, float rotY)
    {
        var g = new GameObject("LuggageCart").transform; g.SetParent(p, false); g.position = pos; g.rotation = Quaternion.Euler(0f, rotY, 0f);
        Prim(PrimitiveType.Cube, "Base", g, new Vector3(0f, 0.25f, 0f), new Vector3(1.1f, 0.14f, 1.8f), mMetal, true);
        Prim(PrimitiveType.Cube, "Handle", g, new Vector3(0f, 0.85f, -0.82f), new Vector3(1.05f, 1.1f, 0.1f), mMetal);
    }

    private static void AddFloatingTag(Transform target, string txt, Color col)
    {
        var tg = new GameObject("WorldTag", typeof(TextMeshPro));
        tg.transform.SetParent(target, false);
        tg.transform.localPosition = new Vector3(0f, 1.35f, 0f);
        var tm = tg.GetComponent<TextMeshPro>();
        tm.text = txt; tm.font = tmpFont; tm.fontStyle = FontStyles.Bold;
        tm.alignment = TextAlignmentOptions.Center; tm.color = col;
        tm.fontSize = 3.2f;
    }

    private static void BuildClueNote(Transform p, string name, Vector3 pos, string title, int digitIdx, string template)
    {
        var g = Prim(PrimitiveType.Cube, name, p, pos, new Vector3(0.55f, 0.06f, 0.72f), mNeonGold);
        g.AddComponent<BoxCollider>();
        var n = g.AddComponent<ClueNote>();
        n.noteTitle = title;
        n.digitIndex = digitIdx;
        n.noteBodyTemplate = template;
        AddFloatingTag(g.transform, $"NOTE #{digitIdx + 1}", Palette.AccentGold);
    }

    private static void BuildHidingLocker(Transform p, string name, Vector3 pos, float yaw)
    {
        var root = new GameObject(name).transform;
        root.SetParent(p, false); root.position = pos; root.rotation = Quaternion.Euler(0f, yaw, 0f);
        Prim(PrimitiveType.Cube, "Body", root, new Vector3(0f, 1.15f, 0f), new Vector3(1.15f, 2.3f, 0.95f), mMetal, true);
        Prim(PrimitiveType.Cube, "Trim", root, new Vector3(0f, 1.15f, 0.49f), new Vector3(1.02f, 2.12f, 0.05f), mBottle);
        Prim(PrimitiveType.Cube, "Slit", root, new Vector3(0f, 1.6f, 0.52f), new Vector3(0.65f, 0.22f, 0.03f), mShadow);
        var inside = new GameObject("Inside").transform; inside.SetParent(root, false); inside.localPosition = new Vector3(0f, 0.08f, 0.72f);
        var exit = new GameObject("Exit").transform; exit.SetParent(root, false); exit.localPosition = new Vector3(0f, 0.08f, 1.65f);
        var hl = root.gameObject.AddComponent<HidingLocker>();
        hl.lockerLabel = "HIDE LOCKER";
        hl.insidePoint = inside;
        hl.exitPoint = exit;
        AddFloatingTag(root, "HIDE [E]", Palette.PropTealLight);
    }

    private static void BuildPuzzlesAndLockers(Transform p)
    {
        // 4 Readable Clue Notes scattered across OPEN rooms -> randomized 4-digit Café Safe code!
        BuildClueNote(p, "Note_1_Concourse", new Vector3(1.6f, 1.16f, 10f), "BOARDING MEMO", 0,
            "Kraków -> Frankfurt delay sheet.\n\nFlight delayed by __ hours again...\n\nCAFÉ SAFE DIGIT #{0}:   {1}");
        BuildClueNote(p, "Note_2_DutyFree", new Vector3(18.0f, 1.85f, 4.0f), "DUTY FREE RECEIPT", 1,
            "Peter tried to buy 9 bottles.\nCashier yelled 'MAX 2 PER PASSPORT!'\n\nCAFÉ SAFE DIGIT #{0}:   {1}");
        BuildClueNote(p, "Note_3_Cafe", new Vector3(-19.5f, 0.85f, 8.5f), "NAPKIN DOODLE", 2,
            "Written in espresso stains:\n'bro do u want 2 zilla?'\n— Casper\n\nCAFÉ SAFE DIGIT #{0}:   {1}");
        BuildClueNote(p, "Note_4_Maint", new Vector3(-23.0f, 1.66f, 30.0f), "STICKY NOTE", 3,
            "PETER TEXT (03:14 AM):\n'which gate to go to??'\nCheck B42 before dawn!\n\nCAFÉ SAFE DIGIT #{0}:   {1}");

        // Locked Closed Café Manager Safe (4-digit keypad -> rewards BLUE KEYCARD!)
        var safe = Prim(PrimitiveType.Cube, "CafeSafe", p, new Vector3(-26.4f, 0.72f, 2.2f), new Vector3(1.2f, 1.44f, 1.1f), mTrim, true);
        var sLed = Prim(PrimitiveType.Cube, "SafeLED", safe.transform, new Vector3(0.54f, 0.25f, 0f), new Vector3(0.08f, 0.2f, 0.3f), mNeonBlue).GetComponent<Renderer>();
        var ks = safe.AddComponent<KeypadSafe>();
        ks.safeLabel = "CAFÉ SAFE (4 DIGITS)";
        ks.statusLight = sLed;
        ks.unlockedMat = mNeonGreen;
        AddFloatingTag(safe.transform, "SAFE [E]", Palette.PropTealLight);

        // 4 Resident Evil Hiding Lockers in high-stakes wings!
        BuildHidingLocker(p, "HideLocker_Concourse", new Vector3(-10.8f, 0f, -4.5f), 90f);
        BuildHidingLocker(p, "HideLocker_Security", new Vector3(13.2f, 0f, 44.5f), 90f);
        BuildHidingLocker(p, "HideLocker_Lockers", new Vector3(-40.2f, 0f, 35.5f), 90f);
        BuildHidingLocker(p, "HideLocker_Baggage", new Vector3(-10.8f, 0f, 44.5f), 90f);
    }

    private static void BuildPickups(Transform p)
    {
        // Duty Free Bottle (Weapon — inside DUTY FREE!)
        var b = Prim(PrimitiveType.Cylinder, "Pickup_WeaponBottle", p, new Vector3(20f, 1.1f, 7f), new Vector3(0.45f, 0.65f, 0.45f), mBottle);
        var bp = b.AddComponent<NightPickup>(); bp.kind = NightKeyItem.WeaponBottle; bp.label = "DUTY FREE BOTTLE";
        AddFloatingTag(b.transform, "WEAPON BOTTLE", Palette.PropTealLight);

        // Charger Cable (inside MAINTENANCE HALL!)
        var c = Prim(PrimitiveType.Cube, "Pickup_Charger", p, new Vector3(-20f, 1.1f, 34f), new Vector3(0.65f, 0.25f, 0.65f), mNeonGreen);
        var cp = c.AddComponent<NightPickup>(); cp.kind = NightKeyItem.ChargerCable; cp.label = "CHARGER CABLE";
        AddFloatingTag(c.transform, "CHARGER CABLE", Palette.AccentGold);

        // 3 Power Fuses (Duty Free, Maintenance, Staff Lockers -> Server Room Power Board!)
        var f1 = Prim(PrimitiveType.Cylinder, "Fuse_DutyFree", p, new Vector3(23f, 2.0f, 10f), new Vector3(0.28f, 0.52f, 0.28f), mNeonGold);
        var fp1 = f1.AddComponent<NightPickup>(); fp1.kind = NightKeyItem.Fuse; fp1.label = "FUSE #1 (DUTY)";
        AddFloatingTag(f1.transform, "FUSE 1", Palette.AccentGold);
        var f2 = Prim(PrimitiveType.Cylinder, "Fuse_Maint", p, new Vector3(-23f, 1.8f, 38f), new Vector3(0.28f, 0.52f, 0.28f), mNeonGold);
        var fp2 = f2.AddComponent<NightPickup>(); fp2.kind = NightKeyItem.Fuse; fp2.label = "FUSE #2 (MAINT)";
        AddFloatingTag(f2.transform, "FUSE 2", Palette.AccentGold);
        var f3 = Prim(PrimitiveType.Cylinder, "Fuse_Lockers", p, new Vector3(-34.2f, 1.15f, 35.5f), new Vector3(0.28f, 0.52f, 0.28f), mNeonGold);
        var fp3 = f3.AddComponent<NightPickup>(); fp3.kind = NightKeyItem.Fuse; fp3.label = "FUSE #3 (LOCKERS)";
        AddFloatingTag(f3.transform, "FUSE 3", Palette.AccentGold);

        // GREEN KEYCARD inside Staff Lockers (unlocked via Blue Keycard from Café Safe!)
        var gk = Prim(PrimitiveType.Cube, "Key_Green_Server", p, new Vector3(-37.5f, 1.25f, 44.5f), new Vector3(0.55f, 0.34f, 0.12f), mNeonGreen);
        var gkp = gk.AddComponent<NightPickup>(); gkp.kind = NightKeyItem.GreenKeycard; gkp.label = "GREEN KEYCARD";
        AddFloatingTag(gk.transform, "GREEN KEYCARD", Palette.PropTealLight);

        // Battery Pickups (+65% flashlight battery!)
        var bat1 = Prim(PrimitiveType.Cylinder, "Battery_Cafe", p, new Vector3(-23.5f, 1.1f, 14f), new Vector3(0.28f, 0.35f, 0.28f), mNeonBlue);
        bat1.AddComponent<NightPickup>().kind = NightKeyItem.Battery;
        AddFloatingTag(bat1.transform, "+BATTERY", Palette.PropTealLight);
        var bat2 = Prim(PrimitiveType.Cylinder, "Battery_Maint", p, new Vector3(-16.5f, 1.1f, 41f), new Vector3(0.28f, 0.35f, 0.28f), mNeonBlue);
        bat2.AddComponent<NightPickup>().kind = NightKeyItem.Battery;
        AddFloatingTag(bat2.transform, "+BATTERY", Palette.PropTealLight);
        var bat3 = Prim(PrimitiveType.Cylinder, "Battery_Locker", p, new Vector3(-34.2f, 1.1f, 44f), new Vector3(0.28f, 0.35f, 0.28f), mNeonBlue);
        bat3.AddComponent<NightPickup>().kind = NightKeyItem.Battery;
        AddFloatingTag(bat3.transform, "+BATTERY", Palette.PropTealLight);
        var bat4 = Prim(PrimitiveType.Cylinder, "Battery_Server", p, new Vector3(37.5f, 1.1f, 26.5f), new Vector3(0.28f, 0.35f, 0.28f), mNeonBlue);
        bat4.AddComponent<NightPickup>().kind = NightKeyItem.Battery;
        AddFloatingTag(bat4.transform, "+BATTERY", Palette.PropTealLight);

        // Airport Sandwiches (+35 HP heals!)
        var s1 = Prim(PrimitiveType.Cube, "Snack_Cafe", p, new Vector3(-19.5f, 1.2f, 2f), new Vector3(0.6f, 0.35f, 0.6f), mSnack);
        s1.AddComponent<NightPickup>().kind = NightKeyItem.EnergySnack;
        AddFloatingTag(s1.transform, "+35 HP", Palette.LightText);
        var s2 = Prim(PrimitiveType.Cube, "Snack_Sec", p, new Vector3(18f, 1.1f, 27f), new Vector3(0.6f, 0.35f, 0.6f), mSnack);
        s2.AddComponent<NightPickup>().kind = NightKeyItem.EnergySnack;
        AddFloatingTag(s2.transform, "+35 HP", Palette.LightText);
        var s3 = Prim(PrimitiveType.Cube, "Snack_Locker", p, new Vector3(-34.2f, 1.1f, 27f), new Vector3(0.6f, 0.35f, 0.6f), mSnack);
        s3.AddComponent<NightPickup>().kind = NightKeyItem.EnergySnack;
        AddFloatingTag(s3.transform, "+35 HP", Palette.LightText);

        // 3 Friends' Suitcases INSIDE Locked Baggage Claim!
        (Vector3 pos, string name, Material m)[] bags =
        {
            (new Vector3(-7.5f, 1.1f, 36f), "CASPER'S BAG", mOrange),
            (new Vector3(0f, 1.6f, 36f), "YOUR SUITCASE", mBlue),
            (new Vector3(7.5f, 1.1f, 36f), "MATE'S BAG", mRed),
        };
        foreach (var bg in bags)
        {
            var g = Prim(PrimitiveType.Cube, $"Bag_{bg.name}", p, bg.pos, new Vector3(1.05f, 0.72f, 0.48f), bg.m);
            Prim(PrimitiveType.Cube, "Stripe", g.transform, Vector3.zero, new Vector3(1.04f, 0.22f, 1.04f), mNeonGold);
            var np = g.AddComponent<NightPickup>(); np.kind = NightKeyItem.LostBag; np.label = bg.name;
            AddFloatingTag(g.transform, bg.name, Palette.AccentGold);
        }
    }

    private static void BuildCameras(Transform p)
    {
        BuildCameraUnit(p, "Cam_Concourse", new Vector3(0f, 5.2f, 20.6f), 180f, 40f, 13.5f);
        BuildCameraUnit(p, "Cam_Baggage", new Vector3(-10.8f, 5.2f, 36f), 90f, 34f, 12.5f);
        BuildCameraUnit(p, "Cam_Security", new Vector3(13.2f, 5.2f, 26f), 45f, 32f, 11.5f);
        BuildCameraUnit(p, "Cam_Tarmac", new Vector3(-9.5f, 6.2f, 52.0f), 15f, 44f, 15.0f);
    }

    private static void BuildCameraUnit(Transform p, string name, Vector3 pos, float baseYaw, float sweepAngle, float range)
    {
        var mount = new GameObject(name).transform;
        mount.SetParent(p, false); mount.position = pos; mount.rotation = Quaternion.Euler(0f, baseYaw, 0f);
        Prim(PrimitiveType.Cube, "Bracket", mount, new Vector3(0f, 0.15f, -0.15f), new Vector3(0.28f, 0.35f, 0.28f), mTrim);

        var pivot = new GameObject("Pivot").transform;
        pivot.SetParent(mount, false); pivot.localPosition = Vector3.zero;
        Prim(PrimitiveType.Cube, "Body", pivot, new Vector3(0f, 0f, 0.22f), new Vector3(0.32f, 0.24f, 0.52f), mMetal);
        var led = Prim(PrimitiveType.Sphere, "LED", pivot, new Vector3(0f, 0.08f, 0.48f), new Vector3(0.11f, 0.11f, 0.11f), mNeonRed).GetComponent<Renderer>();

        var lightGo = new GameObject("CamSpot");
        lightGo.transform.SetParent(pivot, false); lightGo.transform.localPosition = new Vector3(0f, 0f, 0.52f);
        var spot = lightGo.AddComponent<Light>();
        spot.type = LightType.Spot; spot.range = range + 2f; spot.spotAngle = 46f; spot.intensity = 18f; spot.color = Palette.HazardRed;

        var coneGo = new GameObject("VolumetricCone");
        coneGo.transform.SetParent(lightGo.transform, false);
        coneGo.AddComponent<MeshFilter>().sharedMesh = BuildConeMesh(0.08f, 2.0f, 7.2f, 18);
        var mr = coneGo.AddComponent<MeshRenderer>();
        mr.sharedMaterial = MakeVolumetricBeamMat("GuardRed", new Color(1f, 0.22f, 0.20f, 0.075f));
        mr.shadowCastingMode = ShadowCastingMode.Off;

        var sc = mount.gameObject.AddComponent<SecurityCamera>();
        sc.pivot = pivot; sc.coneLight = spot; sc.volumetricCone = coneGo;
        sc.indicatorRenderer = led; sc.offlineMat = mNeonGreen;
        sc.sweepAngle = sweepAngle; sc.detectRange = range;
    }

    private static void BuildGuards(Transform p)
    {
        // Only 3 SCARIER, deliberate room-specific guards — quiet eerie rooms in between!
        BuildGuard(p, "Guard_Concourse", new[] { new Vector3(-6.5f, 0f, 14f), new Vector3(6.5f, 0f, 14f), new Vector3(6.5f, 0f, 19f), new Vector3(-6.5f, 0f, 19f) }, false);
        BuildGuard(p, "Guard_Chief_Keycard", new[] { new Vector3(16f, 0f, 28f), new Vector3(16f, 0f, 40f), new Vector3(24f, 0f, 40f), new Vector3(24f, 0f, 28f) }, true);
        BuildGuard(p, "Guard_Tarmac", new[] { new Vector3(-13f, 0f, 54f), new Vector3(13f, 0f, 54f), new Vector3(13f, 0f, 62f), new Vector3(-13f, 0f, 62f) }, false);
    }

    private static void BuildGuard(Transform p, string name, Vector3[] pts, bool chief)
    {
        var g = new GameObject(name); g.transform.SetParent(p, false); g.transform.position = pts[0];
        var cc = g.AddComponent<CharacterController>();
        cc.height = 1.95f; cc.radius = 0.44f; cc.center = new Vector3(0f, 0.98f, 0f); cc.slopeLimit = 35f; cc.stepOffset = 0.25f;

        var coat = chief ? mRed : mGuardCoat;
        // Articulated-style detailed Security Guard silhouette!
        Prim(PrimitiveType.Cylinder, "LegL", g.transform, new Vector3(-0.18f, 0.36f, 0f), new Vector3(0.21f, 0.36f, 0.21f), mGuardHat);
        Prim(PrimitiveType.Cylinder, "LegR", g.transform, new Vector3(0.18f, 0.36f, 0f), new Vector3(0.21f, 0.36f, 0.21f), mGuardHat);
        Prim(PrimitiveType.Cube, "ShoeL", g.transform, new Vector3(-0.18f, 0.08f, 0.08f), new Vector3(0.22f, 0.12f, 0.34f), mShadow);
        Prim(PrimitiveType.Cube, "ShoeR", g.transform, new Vector3(0.18f, 0.08f, 0.08f), new Vector3(0.22f, 0.12f, 0.34f), mShadow);
        Prim(PrimitiveType.Cube, "Belt", g.transform, new Vector3(0f, 0.72f, 0f), new Vector3(0.70f, 0.10f, 0.44f), mShadow);
        Prim(PrimitiveType.Cube, "Torso", g.transform, new Vector3(0f, 1.12f, 0f), new Vector3(0.68f, 0.76f, 0.42f), coat);
        Prim(PrimitiveType.Cube, "Badge", g.transform, new Vector3(-0.18f, 1.28f, 0.225f), new Vector3(0.14f, 0.14f, 0.04f), mNeonGold);
        Prim(PrimitiveType.Cylinder, "ArmL", g.transform, new Vector3(-0.46f, 1.08f, 0f), new Vector3(0.16f, 0.30f, 0.16f), coat);
        Prim(PrimitiveType.Cylinder, "ArmR", g.transform, new Vector3(0.46f, 1.14f, 0.18f), new Vector3(0.16f, 0.28f, 0.16f), coat).transform.localRotation = Quaternion.Euler(-75f, 0f, 0f);
        Prim(PrimitiveType.Cylinder, "Torch", g.transform, new Vector3(0.46f, 1.16f, 0.46f), new Vector3(0.08f, 0.18f, 0.08f), mMetal).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Prim(PrimitiveType.Sphere, "Head", g.transform, new Vector3(0f, 1.76f, 0f), new Vector3(0.50f, 0.50f, 0.50f), mGuardSkin);
        Prim(PrimitiveType.Cylinder, "Hat", g.transform, new Vector3(0f, 2.02f, 0f), new Vector3(0.58f, 0.14f, 0.58f), chief ? mNeonRed : mGuardHat);
        Prim(PrimitiveType.Cube, "Visor", g.transform, new Vector3(0f, 1.95f, 0.24f), new Vector3(0.44f, 0.06f, 0.28f), mShadow);
        if (chief) Prim(PrimitiveType.Cube, "KeyGlow", g.transform, new Vector3(0.32f, 0.72f, 0.24f), new Vector3(0.24f, 0.18f, 0.06f), mNeonRed);

        var spotGo = new GameObject("Flashlight"); spotGo.transform.SetParent(g.transform, false); spotGo.transform.localPosition = new Vector3(0.46f, 1.16f, 0.62f);
        var spot = spotGo.AddComponent<Light>(); spot.type = LightType.Spot; spot.range = 18f; spot.spotAngle = 54f; spot.intensity = 20f; spot.color = Palette.AccentGold;
        // Real tapered translucent volumetric flashlight cone mesh (no blocky cylinder!)
        var coneGo = new GameObject("VolumetricCone");
        coneGo.transform.SetParent(spotGo.transform, false);
        var mf = coneGo.AddComponent<MeshFilter>();
        mf.sharedMesh = BuildConeMesh(0.08f, 1.95f, 7.5f, 20);
        var mr = coneGo.AddComponent<MeshRenderer>();
        mr.sharedMaterial = MakeVolumetricBeamMat(chief ? "GuardRed" : "GuardGold",
            chief ? new Color(1f, 0.25f, 0.22f, 0.065f) : new Color(1f, 0.88f, 0.45f, 0.055f));
        mr.shadowCastingMode = ShadowCastingMode.Off;

        var wpObjs = new Transform[pts.Length];
        for (int i = 0; i < pts.Length; i++) { var wp = new GameObject($"{name}_WP_{i}").transform; wp.SetParent(p, false); wp.position = pts[i]; wpObjs[i] = wp; }
        var ai = g.AddComponent<SecurityGuardAI>();
        ai.waypoints = wpObjs; ai.flashlight = spot; ai.dropsKeycardOnKo = chief; ai.isChief = chief;
        ai.maxHp = chief ? 150f : 95f; ai.damage = chief ? 34f : 24f; ai.chaseSpeed = chief ? 6.6f : 6.0f; ai.spotDistance = chief ? 17f : 16f;
    }

    private static void BuildPeterBraincells(Transform p)
    {
        BuildPeterNpc(p, "Peter_Keffiyeh", new Vector3(-2.6f, 0.02f, 1.8f), 140f, keffiyeh: true, tank: false);
        BuildPeterNpc(p, "Peter_CairoTank", new Vector3(2.8f, 0.02f, 2.2f), -135f, keffiyeh: false, tank: true);
    }

    private static void BuildPeterNpc(Transform p, string name, Vector3 pos, float yaw, bool keffiyeh, bool tank)
    {
        // Full-detail photo-accurate Peter Rubclub (matching Cairo Chaos character model!)
        var r = new GameObject(name).transform; r.SetParent(p, false); r.position = pos; r.rotation = Quaternion.Euler(0f, yaw, 0f);
        var torso = new GameObject("Torso").transform; torso.SetParent(r, false); torso.localPosition = new Vector3(0f, 0.86f, 0f);

        Prim(PrimitiveType.Cube, "TorsoCore", torso, new Vector3(0f, 0.16f, 0.04f), new Vector3(0.62f, 0.78f, 0.44f), tank ? mTank : mTee);
        if (!tank)
        {
            Prim(PrimitiveType.Cube, "OSBack", torso, new Vector3(0f, 0.17f, -0.17f), new Vector3(0.76f, 0.80f, 0.16f), mTieDye);
            Prim(PrimitiveType.Cube, "OSL", torso, new Vector3(-0.275f, 0.17f, 0.05f), new Vector3(0.18f, 0.79f, 0.45f), mTieDye);
            Prim(PrimitiveType.Cube, "OSR", torso, new Vector3(0.275f, 0.17f, 0.05f), new Vector3(0.18f, 0.79f, 0.45f), mTieDye);
            Prim(PrimitiveType.Cube, "CollarL", torso, new Vector3(-0.20f, 0.56f, 0.16f), new Vector3(0.16f, 0.11f, 0.18f), mTieDye).transform.localRotation = Quaternion.Euler(22f, -20f, -14f);
            Prim(PrimitiveType.Cube, "CollarR", torso, new Vector3(0.20f, 0.56f, 0.16f), new Vector3(0.16f, 0.11f, 0.18f), mTieDye).transform.localRotation = Quaternion.Euler(22f, 20f, 14f);
            var bt = Prim(PrimitiveType.Cylinder, "PocketBottle", torso, new Vector3(0.36f, -0.26f, 0.16f), new Vector3(0.11f, 0.16f, 0.11f), mLens);
            bt.transform.localRotation = Quaternion.Euler(6f, 0f, -12f);
            Prim(PrimitiveType.Cylinder, "BottleCap", bt.transform, new Vector3(0f, 1.05f, 0f), new Vector3(0.62f, 0.32f, 0.62f), mBlue);
        }
        else
        {
            Prim(PrimitiveType.Sphere, "ShoulderL", torso, new Vector3(-0.37f, 0.36f, 0f), new Vector3(0.24f, 0.22f, 0.24f), mSkin);
            Prim(PrimitiveType.Sphere, "ShoulderR", torso, new Vector3(0.37f, 0.36f, 0f), new Vector3(0.24f, 0.22f, 0.24f), mSkin);
            Prim(PrimitiveType.Cube, "StrapL", torso, new Vector3(-0.20f, 0.53f, 0.04f), new Vector3(0.10f, 0.12f, 0.36f), mTank);
            Prim(PrimitiveType.Cube, "StrapR", torso, new Vector3(0.20f, 0.53f, 0.04f), new Vector3(0.10f, 0.12f, 0.36f), mTank);
        }

        // Crossbody strap + grey pouch bag!
        Prim(PrimitiveType.Cube, "StrapF", torso, new Vector3(-0.02f, 0.22f, 0.265f), new Vector3(0.09f, 0.86f, 0.05f), mBagTrim).transform.localRotation = Quaternion.Euler(0f, 0f, -31f);
        Prim(PrimitiveType.Cube, "StrapB", torso, new Vector3(-0.02f, 0.22f, -0.275f), new Vector3(0.09f, 0.86f, 0.05f), mBagTrim).transform.localRotation = Quaternion.Euler(0f, 0f, 31f);
        var bag = Prim(PrimitiveType.Cube, "CrossbodyBag", torso, new Vector3(-0.22f, -0.24f, 0.28f), new Vector3(0.32f, 0.36f, 0.12f), mBag);
        bag.transform.localRotation = Quaternion.Euler(0f, -16f, 4f);
        Prim(PrimitiveType.Cube, "BagFlap", bag.transform, new Vector3(0f, 0.30f, 0.54f), new Vector3(0.92f, 0.10f, 0.12f), mBagTrim);

        // Head + wild brown hair curls + glasses + ginger goatee + cigarette!
        var head = new GameObject("Head").transform; head.SetParent(torso, false); head.localPosition = new Vector3(0f, 0.64f, 0.02f);
        Prim(PrimitiveType.Sphere, "Skull", head, new Vector3(0f, 0.20f, 0f), new Vector3(0.54f, 0.54f, 0.52f), mSkin);
        Prim(PrimitiveType.Sphere, "EarL", head, new Vector3(-0.27f, 0.19f, 0f), new Vector3(0.10f, 0.14f, 0.09f), mSkin);
        Prim(PrimitiveType.Sphere, "EarR", head, new Vector3(0.27f, 0.19f, 0f), new Vector3(0.10f, 0.14f, 0.09f), mSkin);
        Prim(PrimitiveType.Sphere, "Nose", head, new Vector3(0f, 0.18f, 0.275f), new Vector3(0.12f, 0.11f, 0.14f), mSkin);
        Prim(PrimitiveType.Sphere, "Goatee", head, new Vector3(0f, -0.02f, 0.21f), new Vector3(0.22f, 0.18f, 0.18f), mBeard);
        Prim(PrimitiveType.Sphere, "GoateeTip", head, new Vector3(0f, -0.09f, 0.22f), new Vector3(0.14f, 0.11f, 0.14f), mBeard);
        Prim(PrimitiveType.Sphere, "Mustache", head, new Vector3(0f, 0.088f, 0.255f), new Vector3(0.22f, 0.068f, 0.085f), mBeard);
        Prim(PrimitiveType.Cube, "FrameL", head, new Vector3(-0.125f, 0.22f, 0.255f), new Vector3(0.19f, 0.13f, 0.045f), mBagTrim);
        Prim(PrimitiveType.Cube, "FrameR", head, new Vector3(0.125f, 0.22f, 0.255f), new Vector3(0.19f, 0.13f, 0.045f), mBagTrim);
        Prim(PrimitiveType.Cube, "LensL", head, new Vector3(-0.125f, 0.22f, 0.27f), new Vector3(0.145f, 0.088f, 0.028f), mLens);
        Prim(PrimitiveType.Cube, "LensR", head, new Vector3(0.125f, 0.22f, 0.27f), new Vector3(0.145f, 0.088f, 0.028f), mLens);
        Prim(PrimitiveType.Cube, "Bridge", head, new Vector3(0f, 0.24f, 0.265f), new Vector3(0.08f, 0.032f, 0.04f), mBagTrim);

        // Wild dark-brown hair curls flaring out sides & back!
        Prim(PrimitiveType.Sphere, "HairB", head, new Vector3(0f, 0.20f, -0.22f), new Vector3(0.56f, 0.36f, 0.28f), mHair);
        Prim(PrimitiveType.Sphere, "HairBC", head, new Vector3(0f, 0.02f, -0.26f), new Vector3(0.28f, 0.24f, 0.22f), mHair);
        Prim(PrimitiveType.Sphere, "HairL1", head, new Vector3(-0.31f, 0.24f, -0.06f), new Vector3(0.22f, 0.13f, 0.18f), mHair).transform.localRotation = Quaternion.Euler(0f, -10f, 28f);
        Prim(PrimitiveType.Sphere, "HairR1", head, new Vector3(0.31f, 0.24f, -0.06f), new Vector3(0.22f, 0.13f, 0.18f), mHair).transform.localRotation = Quaternion.Euler(0f, 10f, -28f);
        Prim(PrimitiveType.Sphere, "HairL2", head, new Vector3(-0.30f, 0.13f, -0.12f), new Vector3(0.18f, 0.14f, 0.16f), mHair);
        Prim(PrimitiveType.Sphere, "HairR2", head, new Vector3(0.30f, 0.13f, -0.12f), new Vector3(0.18f, 0.14f, 0.16f), mHair);

        if (keffiyeh)
        {
            Prim(PrimitiveType.Sphere, "KeffTop", head, new Vector3(0f, 0.33f, -0.02f), new Vector3(0.62f, 0.40f, 0.60f), mKeff);
            Prim(PrimitiveType.Sphere, "KeffL", head, new Vector3(-0.27f, 0.12f, -0.02f), new Vector3(0.18f, 0.46f, 0.44f), mKeff).transform.localRotation = Quaternion.Euler(0f, 0f, 8f);
            Prim(PrimitiveType.Sphere, "KeffR", head, new Vector3(0.27f, 0.12f, -0.02f), new Vector3(0.18f, 0.46f, 0.44f), mKeff).transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
            Prim(PrimitiveType.Sphere, "KeffChin", head, new Vector3(0f, -0.095f, 0.02f), new Vector3(0.56f, 0.20f, 0.42f), mKeff);
            Prim(PrimitiveType.Cube, "KeffBand", head, new Vector3(0f, 0.355f, 0.24f), new Vector3(0.38f, 0.075f, 0.14f), mKeffBand).transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
        }
        else if (tank)
        {
            Prim(PrimitiveType.Sphere, "FlatCap", head, new Vector3(0f, 0.36f, 0.04f), new Vector3(0.60f, 0.25f, 0.66f), mFlatCap);
            Prim(PrimitiveType.Sphere, "FlatBrim", head, new Vector3(0f, 0.30f, 0.28f), new Vector3(0.50f, 0.055f, 0.28f), mFlatCap);
            var cig = new GameObject("Cig").transform; cig.SetParent(head, false); cig.localPosition = new Vector3(0.04f, 0.055f, 0.27f); cig.localRotation = Quaternion.Euler(108f, 16f, 0f);
            Prim(PrimitiveType.Cylinder, "P", cig, new Vector3(0f, 0.14f, 0f), new Vector3(0.040f, 0.09f, 0.040f), mWhite);
            Prim(PrimitiveType.Sphere, "E", cig, new Vector3(0f, 0.24f, 0f), new Vector3(0.042f, 0.042f, 0.042f), mOrange);
        }
        else
        {
            Prim(PrimitiveType.Sphere, "Cap", head, new Vector3(0f, 0.34f, -0.02f), new Vector3(0.58f, 0.36f, 0.57f), mCap);
            Prim(PrimitiveType.Sphere, "Brim", head, new Vector3(0f, 0.30f, 0.26f), new Vector3(0.49f, 0.065f, 0.36f), mCap).transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
            Prim(PrimitiveType.Cube, "VansPatch", head, new Vector3(0f, 0.415f, 0.251f), new Vector3(0.20f, 0.10f, 0.006f), mCapPatch).transform.localRotation = Quaternion.Euler(-24f, 0f, 0f);
            var cig = new GameObject("Cig").transform; cig.SetParent(head, false); cig.localPosition = new Vector3(0.04f, 0.055f, 0.27f); cig.localRotation = Quaternion.Euler(108f, 16f, 0f);
            Prim(PrimitiveType.Cylinder, "P", cig, new Vector3(0f, 0.14f, 0f), new Vector3(0.040f, 0.09f, 0.040f), mWhite);
            Prim(PrimitiveType.Sphere, "E", cig, new Vector3(0f, 0.24f, 0f), new Vector3(0.042f, 0.042f, 0.042f), mOrange);
        }

        // Arms & hands
        if (!tank)
        {
            Prim(PrimitiveType.Cylinder, "LSleeve", torso, new Vector3(-0.46f, 0.28f, 0f), new Vector3(0.22f, 0.15f, 0.22f), mTieDye);
            Prim(PrimitiveType.Cylinder, "RSleeve", torso, new Vector3(0.46f, 0.28f, 0f), new Vector3(0.22f, 0.15f, 0.22f), mTieDye);
        }
        Prim(PrimitiveType.Cylinder, "LArm", torso, new Vector3(-0.46f, 0.08f, 0f), new Vector3(0.155f, 0.22f, 0.155f), mSkin);
        Prim(PrimitiveType.Cylinder, "RArm", torso, new Vector3(0.46f, 0.08f, 0f), new Vector3(0.155f, 0.22f, 0.155f), mSkin);
        Prim(PrimitiveType.Sphere, "LHand", torso, new Vector3(-0.46f, -0.14f, 0f), new Vector3(0.15f, 0.15f, 0.15f), mSkin);
        Prim(PrimitiveType.Sphere, "RHand", torso, new Vector3(0.46f, -0.14f, 0f), new Vector3(0.15f, 0.15f, 0.15f), mSkin);

        // Legs: acid-wash jeans OR dark jorts with pale bare calves + white-soled sneakers!
        Prim(PrimitiveType.Cylinder, "LPant", r, new Vector3(-0.18f, tank ? 0.50f : 0.37f, 0f), new Vector3(0.205f, tank ? 0.16f : 0.28f, 0.205f), tank ? mJorts : mDenim);
        Prim(PrimitiveType.Cylinder, "RPant", r, new Vector3(0.18f, tank ? 0.50f : 0.37f, 0f), new Vector3(0.205f, tank ? 0.16f : 0.28f, 0.205f), tank ? mJorts : mDenim);
        if (tank)
        {
            Prim(PrimitiveType.Cylinder, "LCalf", r, new Vector3(-0.18f, 0.22f, 0f), new Vector3(0.165f, 0.14f, 0.165f), mSkin);
            Prim(PrimitiveType.Cylinder, "RCalf", r, new Vector3(0.18f, 0.22f, 0f), new Vector3(0.165f, 0.14f, 0.165f), mSkin);
        }
        Prim(PrimitiveType.Cube, "LShoe", r, new Vector3(-0.18f, 0.09f, 0.08f), new Vector3(0.21f, 0.11f, 0.34f), mCap);
        Prim(PrimitiveType.Cube, "LSole", r, new Vector3(-0.18f, 0.025f, 0.08f), new Vector3(0.22f, 0.04f, 0.35f), mWhite);
        Prim(PrimitiveType.Cube, "RShoe", r, new Vector3(0.18f, 0.09f, 0.08f), new Vector3(0.21f, 0.11f, 0.34f), mCap);
        Prim(PrimitiveType.Cube, "RSole", r, new Vector3(0.18f, 0.025f, 0.08f), new Vector3(0.22f, 0.04f, 0.35f), mWhite);
    }

    private static void BuildDustMotes(Transform p)
    {
        var g = new GameObject("AmbientDust"); g.transform.SetParent(p, false); g.transform.position = new Vector3(0f, 3.5f, 22f);
        var ps = g.AddComponent<ParticleSystem>();
        var main = ps.main; main.loop = true; main.maxParticles = 140; main.startLifetime = 8f; main.startSpeed = 0.25f; main.startSize = 0.08f;
        main.startColor = new Color(0.85f, 0.92f, 1f, 0.45f);
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(78f, 6f, 76f);
        var psr = g.GetComponent<ParticleSystemRenderer>();
        var dustMat = Toon("DustMote", new Color(0.75f, 0.88f, 1f), false, emission: new Color(0.35f, 0.50f, 0.75f));
        psr.sharedMaterial = dustMat;
    }

    private static GameObject BuildNightFPPlayer(out FPPlayerController fp, out NightPlayerTools tools, out GameObject bottleVM, out GameObject keycardVM, out Camera cam)
    {
        var go = new GameObject("FPPlayer_Night"); go.transform.position = new Vector3(0f, 0.05f, -5.5f);
        var cc = go.AddComponent<CharacterController>(); cc.height = 1.85f; cc.radius = 0.42f; cc.center = new Vector3(0f, 0.92f, 0f);

        var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera"; camGo.transform.SetParent(go.transform, false); camGo.transform.localPosition = new Vector3(0f, 1.62f, 0f);
        cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 70f; cam.nearClipPlane = 0.06f; cam.farClipPlane = 160f;
        camGo.AddComponent<AudioListener>(); camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

        var flGo = new GameObject("PlayerFlashlight"); flGo.transform.SetParent(camGo.transform, false); flGo.transform.localPosition = new Vector3(0.18f, -0.08f, 0.15f);
        var fl = flGo.AddComponent<Light>(); fl.type = LightType.Spot; fl.range = 34f; fl.spotAngle = 58f; fl.intensity = 18f; fl.color = Palette.Hex("#FFF6DA");

        var vm = new GameObject("ViewmodelPivot").transform; vm.SetParent(camGo.transform, false); vm.localPosition = new Vector3(0.32f, -0.26f, 0.56f);
        bottleVM = Prim(PrimitiveType.Cylinder, "VM_BottleWeapon", vm, Vector3.zero, new Vector3(0.12f, 0.24f, 0.12f), mBottle);
        bottleVM.transform.localRotation = Quaternion.Euler(18f, -12f, 14f); bottleVM.SetActive(false);
        keycardVM = Prim(PrimitiveType.Cube, "VM_Keycard", vm, new Vector3(-0.62f, -0.02f, 0.04f), new Vector3(0.18f, 0.11f, 0.015f), mNeonRed);
        keycardVM.transform.localRotation = Quaternion.Euler(18f, 22f, -8f); keycardVM.SetActive(false);

        fp = go.AddComponent<FPPlayerController>(); fp.playerCamera = cam; fp.viewmodelPivot = vm;
        tools = go.AddComponent<NightPlayerTools>(); tools.playerCamera = cam; tools.playerFlashlight = fl; tools.weaponPivot = vm; tools.canMaterial = mCan;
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

    private static void BuildNightUI(NightAirportDirector dir, Camera cam, GameObject playerGo)
    {
        var cGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var sc = cGo.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920f, 1080f);

        var title = Panel("TitlePanel", cGo.transform, Palette.WithAlpha(Palette.ShadowDark, 0.85f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dir.titlePanel = title.gameObject;
        Txt("T", title, "LEVEL 2: 3:00 AM AT FRANKFURT", 68f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.08f, 0.60f), new Vector2(0.92f, 0.78f), Vector2.zero, Vector2.zero);
        Txt("S", title, "3 SCARY GUARDS  •  QUIET PUZZLE AIRPORT  •  RE x RV THERE YET\nRead 4 Clue Notes -> Crack Café Safe -> Blue/Green/Red Keys -> 3 Fuses & Voltage Puzzle -> Hide in Lockers!", 21f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0.06f, 0.44f), new Vector2(0.94f, 0.60f), Vector2.zero, Vector2.zero);
        dir.playButton = Btn("StartNightBtn", title, "WAKE UP (3:00 AM)", Palette.PeterShirt, new Vector2(0.5f, 0.28f), Vector2.zero, new Vector2(390f, 84f), 30f);

        var hud = new GameObject("HUDPanel", typeof(RectTransform)).GetComponent<RectTransform>();
        hud.SetParent(cGo.transform, false); hud.anchorMin = Vector2.zero; hud.anchorMax = Vector2.one; hud.offsetMin = Vector2.zero; hud.offsetMax = Vector2.zero;
        dir.hudPanel = hud.gameObject;
        Panel("Crosshair", hud, Palette.WithAlpha(Palette.LightText, 0.85f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-4f, -4f), new Vector2(4f, 4f));

        // Floating [E] Door / Interaction Prompt!
        var wpRoot = Panel("WorldPrompt", hud, Palette.WithAlpha(Palette.ShadowDark, 0.90f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-210f, -92f), new Vector2(210f, -48f));
        var wpTxt = Txt("WPTxt", wpRoot, "[E] OPEN DOOR", 18f, Palette.AccentGold, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        wpRoot.gameObject.SetActive(false);
        var wp = playerGo.AddComponent<WorldPromptUI>(); wp.playerCamera = cam; wp.promptRoot = wpRoot.gameObject; wp.promptText = wpTxt;

        var chk = Panel("ChecklistBox", hud, Palette.WithAlpha(Palette.PanelDark, 0.9f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -310f), new Vector2(465f, -24f));
        dir.checklistText = Txt("ChkTxt", chk, "3:00 AM OBJECTIVES", 17f, Palette.AccentGold, TextAlignmentOptions.TopLeft, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), Vector2.zero, Vector2.zero);
        dir.checklistText.textWrappingMode = TextWrappingModes.Normal;

        var hpBox = Panel("HpBox", hud, Palette.WithAlpha(Palette.PanelDark, 0.92f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 24f), new Vector2(380f, 146f));
        dir.hpText = Txt("HpTxt", hpBox, "HP 100/100", 17f, Palette.LightText, TextAlignmentOptions.Left, new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.96f), Vector2.zero, Vector2.zero);
        var hpBg = Panel("HpBg", hpBox, Palette.ShadowDark, new Vector2(0.05f, 0.50f), new Vector2(0.95f, 0.72f), Vector2.zero, Vector2.zero);
        var hpF = Panel("HpFill", hpBg, Palette.PeterShirt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();
        hpF.type = Image.Type.Filled; hpF.fillMethod = Image.FillMethod.Horizontal; hpF.fillAmount = 1f; dir.hpFill = hpF;

        Txt("StamLbl", hpBox, "STAMINA", 12f, Palette.AccentGold, TextAlignmentOptions.Left, new Vector2(0.05f, 0.31f), new Vector2(0.45f, 0.48f), Vector2.zero, Vector2.zero);
        var stBg = Panel("StamBg", hpBox, Palette.ShadowDark, new Vector2(0.05f, 0.16f), new Vector2(0.48f, 0.31f), Vector2.zero, Vector2.zero);
        var stF = Panel("StamFill", stBg, Palette.AccentGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();
        stF.type = Image.Type.Filled; stF.fillMethod = Image.FillMethod.Horizontal; stF.fillAmount = 1f; dir.staminaFill = stF;

        Txt("BatLbl", hpBox, "FLASHLIGHT", 12f, Palette.PropTealLight, TextAlignmentOptions.Left, new Vector2(0.52f, 0.31f), new Vector2(0.95f, 0.48f), Vector2.zero, Vector2.zero);
        var btBg = Panel("BatBg", hpBox, Palette.ShadowDark, new Vector2(0.52f, 0.16f), new Vector2(0.95f, 0.31f), Vector2.zero, Vector2.zero);
        var btF = Panel("BatFill", btBg, Palette.PropTealLight, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();
        btF.type = Image.Type.Filled; btF.fillMethod = Image.FillMethod.Horizontal; btF.fillAmount = 1f; dir.batteryFill = btF;

        // Top-center action alert banner (SPOTTED! / BACKSTAB CRIT! / BONK!)
        var banTxt = Txt("BannerTxt", hud, "", 38f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.30f, 0.80f), new Vector2(0.70f, 0.90f), Vector2.zero, Vector2.zero);
        banTxt.gameObject.SetActive(false); dir.bannerText = banTxt;

        // Full-screen damage red flash overlay
        var dmgImg = Panel("DamageFlash", hud, new Color(0.9f, 0.15f, 0.15f, 0f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();
        dmgImg.raycastTarget = false; dir.damageFlash = dmgImg;

        var hintBg = Panel("HintBg", hud, Palette.WithAlpha(Palette.ShadowDark, 0.85f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-460f, 24f), new Vector2(460f, 68f));
        dir.hotbarHintText = Txt("HintTxt", hintBg, "E: DOORS  •  RMB: TOSS CAN  •  CTRL/C: CROUCH  •  F: LIGHT  •  M: MENU", 15f, Palette.PropTealLight, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        var chat = Panel("ChatBubble", hud, Palette.WithAlpha(Palette.PanelDark, 0.94f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 162f), new Vector2(460f, 262f));
        dir.chatAccent = Panel("Accent", chat, Palette.PropTealLight, new Vector2(0f, 0.90f), Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();
        dir.chatSenderText = Txt("Snd", chat, "PETER", 16f, Palette.AccentGold, TextAlignmentOptions.Left, new Vector2(0.05f, 0.56f), new Vector2(0.95f, 0.86f), Vector2.zero, Vector2.zero);
        dir.chatMessageText = Txt("Msg", chat, "", 17f, Palette.LightText, TextAlignmentOptions.Left, new Vector2(0.05f, 0.10f), new Vector2(0.95f, 0.58f), Vector2.zero, Vector2.zero);
        dir.chatMessageText.textWrappingMode = TextWrappingModes.Normal; dir.chatBubble = chat.gameObject; chat.gameObject.SetActive(false);
        hud.gameObject.SetActive(false);

        var end = Panel("EndPanel", cGo.transform, Palette.WithAlpha(Palette.ShadowDark, 0.9f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dir.endPanel = end.gameObject;
        dir.endTitleText = Txt("ET", end, "STOWED AWAY!", 72f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.76f), Vector2.zero, Vector2.zero);
        dir.endSubText = Txt("ES", end, "", 24f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0.12f, 0.40f), new Vector2(0.88f, 0.56f), Vector2.zero, Vector2.zero);
        dir.restartButton = Btn("ReBtn", end, "TRY AGAIN", Palette.PeterShirt, new Vector2(0.5f, 0.28f), new Vector2(-170f, 0f), new Vector2(280f, 76f), 26f);
        dir.backToL1Button = Btn("L1Btn", end, "REPLAY LEVEL 1", Palette.WallPanel, new Vector2(0.5f, 0.28f), new Vector2(170f, 0f), new Vector2(290f, 76f), 24f);
        end.gameObject.SetActive(false);

        BuildPuzzleModals(dir, cGo.transform);
    }

    private static void BuildPuzzleModals(NightAirportDirector dir, Transform canvasRoot)
    {
        // Hiding Locker Peek Slit Overlay!
        var hide = new GameObject("HidingOverlay", typeof(RectTransform)).GetComponent<RectTransform>();
        hide.SetParent(canvasRoot, false); hide.anchorMin = Vector2.zero; hide.anchorMax = Vector2.one; hide.offsetMin = Vector2.zero; hide.offsetMax = Vector2.zero;
        Panel("SlitL", hide, new Color(0.04f, 0.06f, 0.1f, 0.94f), new Vector2(0f, 0f), new Vector2(0.32f, 1f), Vector2.zero, Vector2.zero).GetComponent<Image>().raycastTarget = false;
        Panel("SlitR", hide, new Color(0.04f, 0.06f, 0.1f, 0.94f), new Vector2(0.68f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero).GetComponent<Image>().raycastTarget = false;
        Panel("SlitT", hide, new Color(0.04f, 0.06f, 0.1f, 0.94f), new Vector2(0.32f, 0.78f), new Vector2(0.68f, 1f), Vector2.zero, Vector2.zero).GetComponent<Image>().raycastTarget = false;
        Panel("SlitB", hide, new Color(0.04f, 0.06f, 0.1f, 0.94f), new Vector2(0.32f, 0f), new Vector2(0.68f, 0.22f), Vector2.zero, Vector2.zero).GetComponent<Image>().raycastTarget = false;
        hide.gameObject.SetActive(false);
        hide.SetAsFirstSibling();
        dir.hidingOverlay = hide.gameObject;

        // 1. Readable Clue Note Modal (parchment style!)
        var noteBg = Panel("NoteModal", canvasRoot, Palette.WithAlpha(Palette.ShadowDark, 0.72f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var noteCard = Panel("NoteCard", noteBg, Palette.Hex("#F7EDD0"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-340f, -220f), new Vector2(340f, 220f));
        dir.noteTitleText = Txt("NT", noteCard, "SCRIBBLED NOTE", 30f, Palette.ShadowDark, TextAlignmentOptions.Center, new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.94f), Vector2.zero, Vector2.zero);
        dir.noteBodyText = Txt("NB", noteCard, "", 24f, Palette.Hex("#262936"), TextAlignmentOptions.Center, new Vector2(0.08f, 0.24f), new Vector2(0.92f, 0.74f), Vector2.zero, Vector2.zero);
        dir.noteBodyText.textWrappingMode = TextWrappingModes.Normal;
        dir.noteCloseBtn = Btn("NoteClose", noteCard, "CLOSE [ESC]", Palette.Trim, new Vector2(0.5f, 0.12f), Vector2.zero, new Vector2(220f, 56f), 22f);
        noteBg.gameObject.SetActive(false);
        dir.noteModal = noteBg.gameObject;

        // 2. Interactive 4-Digit Keypad Modal (Closed Café Safe!)
        var kpBg = Panel("KeypadModal", canvasRoot, Palette.WithAlpha(Palette.ShadowDark, 0.78f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var kpCard = Panel("KpCard", kpBg, Palette.Hex("#1A2232"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-240f, -310f), new Vector2(240f, 310f));
        Txt("KT", kpCard, "CAFÉ MANAGER SAFE", 24f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.89f), new Vector2(0.95f, 0.97f), Vector2.zero, Vector2.zero);
        var disp = Panel("Disp", kpCard, Palette.ShadowDark, new Vector2(0.10f, 0.76f), new Vector2(0.90f, 0.87f), Vector2.zero, Vector2.zero);
        dir.keypadDisplayText = Txt("DT", disp, "____", 44f, Palette.PropTealLight, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dir.keypadFeedbackText = Txt("KF", kpCard, "ENTER 4-DIGIT CODE", 16f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0.08f, 0.69f), new Vector2(0.92f, 0.75f), Vector2.zero, Vector2.zero);

        dir.keypadDigitBtns = new Button[10];
        for (int i = 1; i <= 9; i++)
        {
            int row = (i - 1) / 3;
            int col = (i - 1) % 3;
            float x = -112f + col * 112f;
            float y = 78f - row * 78f;
            dir.keypadDigitBtns[i] = Btn($"Key_{i}", kpCard, i.ToString(), Palette.WallPanel, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(96f, 64f), 28f);
        }
        dir.keypadClearBtn = Btn("Key_CLR", kpCard, "CLR", Palette.HazardOrange, new Vector2(0.5f, 0.5f), new Vector2(-112f, -156f), new Vector2(96f, 64f), 20f);
        dir.keypadDigitBtns[0] = Btn("Key_0", kpCard, "0", Palette.WallPanel, new Vector2(0.5f, 0.5f), new Vector2(0f, -156f), new Vector2(96f, 64f), 28f);
        dir.keypadEnterBtn = Btn("Key_OK", kpCard, "OK", Palette.PeterShirt, new Vector2(0.5f, 0.5f), new Vector2(112f, -156f), new Vector2(96f, 64f), 22f);
        dir.keypadCloseBtn = Btn("KpClose", kpCard, "CLOSE [ESC]", Palette.Trim, new Vector2(0.5f, 0.5f), new Vector2(0f, -248f), new Vector2(220f, 52f), 20f);
        kpBg.gameObject.SetActive(false);
        dir.keypadModal = kpBg.gameObject;

        // 3. Server Room Fuse & Voltage Breaker Puzzle Modal!
        var pwBg = Panel("PowerModal", canvasRoot, Palette.WithAlpha(Palette.ShadowDark, 0.80f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var pwCard = Panel("PwCard", pwBg, Palette.Hex("#1A2232"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-340f, -270f), new Vector2(340f, 270f));
        Txt("PT", pwCard, "SERVER POWER BOARD", 28f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.96f), Vector2.zero, Vector2.zero);
        dir.powerStatusText = Txt("PS", pwCard, "MISSING FUSES: 0/3", 20f, Palette.HazardOrange, TextAlignmentOptions.Center, new Vector2(0.06f, 0.74f), new Vector2(0.94f, 0.84f), Vector2.zero, Vector2.zero);
        dir.powerVoltageText = Txt("PV", pwCard, "CURRENT: 0V  /  TARGET: 80V", 28f, Palette.PropTealLight, TextAlignmentOptions.Center, new Vector2(0.06f, 0.62f), new Vector2(0.94f, 0.72f), Vector2.zero, Vector2.zero);

        dir.breakerBtns = new Button[4];
        dir.breakerLabels = new TextMeshProUGUI[4];
        string[] defNames = { "A (+30V) [OFF]", "B (+20V) [OFF]", "C (+50V) [OFF]", "D (+10V) [OFF]" };
        for (int i = 0; i < 4; i++)
        {
            float bx = (i % 2 == 0) ? -148f : 148f;
            float by = (i < 2) ? 18f : -76f;
            var btn = Btn($"Breaker_{i}", pwCard, defNames[i], Palette.WallPanel, new Vector2(0.5f, 0.5f), new Vector2(bx, by), new Vector2(268f, 70f), 22f);
            dir.breakerBtns[i] = btn;
            dir.breakerLabels[i] = btn.GetComponentInChildren<TextMeshProUGUI>();
        }
        dir.powerCloseBtn = Btn("PwClose", pwCard, "CLOSE [ESC]", Palette.Trim, new Vector2(0.5f, 0.12f), Vector2.zero, new Vector2(220f, 52f), 20f);
        pwBg.gameObject.SetActive(false);
        dir.powerModal = pwBg.gameObject;
    }
}
