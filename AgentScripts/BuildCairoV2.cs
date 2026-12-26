using System.Collections.Generic;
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

/// <summary>
/// Clean, ZERO-OVERLAP 520m x 520m Multi-Street Giza Open World builder!
/// Features:
///  - 6 named dusty streets (3 N-S x 3 E-W) + real corner GPS Minimap ([Tab] expands!)
///  - 11 walk-in stores spread across ALL 4 city blocks (each with its own Egyptian Clerk!)
///  - Star View Inn palace marble interior + Rooftop Balcony + exact 3-skin CairoChaos Peter ([P])
///  - Camel Stables & Bedouin Camp (West) + Giza Garage & Taxi Depot (East) + Pyramids & Sphinx (North)
///  - Real Asset Store prefabs (Camel_1, taxi sedan, Desert_Building_V1/V5, Desert_Village_House_1..4,
///    big_tent, Desert_Village_Tent_1, Market_stall_1_2, date_tree0, shop shelf prefab)
///  - R.E.P.O./Lethal Company physics GrabbableLoot ([G] grab / [LMB] yeet) + Cairo Pawn Drop-Off!
///  - Live RV There Yet Friends' Patience Meter (Casper & Mate)!
///  - 12 Hustlers on clean unobstructed road lanes w/ real jointed bone ragdolls!
/// </summary>
public static class BuildCairoV2
{
    private const string ScenePath = "Assets/Scenes/Level3_CairoReunion.unity";
    private const string MatDir = "Assets/Materials";
    private const string SolidSpritePath = "Assets/Data/SolidUI.png";

    private static Material mSand, mSandDark, mRoadMain, mRoadSide, mStone, mPyramid, mPlazaTile;
    private static Material mAwningRed, mAwningTeal, mAwningPurple, mAwningGold, mAwningOrange, mAwningGreen;
    private static Material mTrunk, mLeaf, mTrim, mGold, mRed, mTeal, mPurple, mWhite, mBlack, mSkinOlive, mIceBlue, mLime, mTote, mJeans, mCigOrange;
    private static Material mSkin, mHair, mBeard, mCap, mCapPatch, mTieDye, mTee, mDenim, mBag, mBagTrim, mLens, mOrange, mBlue;
    private static Material mHotelWall, mCarpet, mWood, mGlass, mCamelTan, mBrick, mConcrete, mMarbleWhite, mPalaceGold, mRustDrum;
    private static Material mSchGlass, mSchLabel, mSchCap, mSchNeck, mLaysYellow, mLaysRed, mSmokeSoft;
    private static Material mSparkCanBlue, mSparkCanSilver, mWoodSlat, mMahogany, mCreamTable, mClayBowl;
    private static Material mAptConcrete, mAptConcreteAlt, mAptWindow, mBusGreen, mMetalPole, mBrassLamp;
    private static Material mFoodSalad, mFoodTomato, mFoodHummus, mFoodEggplant, mFoodMolokhia, mPitaBread, mWicker, mSuitcaseBlue, mGlassClear;
    private static Mesh laysBagMesh;
    private static Sprite solidSprite;
    private static TMP_FontAsset tmpFont;

    public static string All()
    {
        tmpFont = TMP_Settings.defaultFontAsset;
        solidSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SolidSpritePath);
        MakeMaterials();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SetupAtmosphere();

        var world = new GameObject("GizaOpenWorld").transform;
        BuildGroundAndRoads(world);
        BuildStarViewInn(world);
        BuildNileGoldCasino(world);
        BuildBlockSW_MiniMartAndShisha(world);
        BuildBlockSE_PerfumeCigBakery(world);
        BuildBlockNW_DinnerSpiceIceCream(world);
        BuildBlockNE_ExchangePawnKeffiyeh(world);
        BuildWest_CamelStables(world);
        BuildEast_TaxiDepot(world);
        BuildNorth_GizaPlateau(world);
        BuildStreetPropsAndSignage(world);
        BuildGizaPuzzles(world);
        BuildGizaMinigames(world);
        BuildGizaChests(world);
        BuildGrabbableLootItems(world);
        BuildCollectibles(world);
        BuildHustlers(world);
        BuildPeterAndBoss(world);

        var playerGo = BuildPlayer(out FPPlayerController fp, out Camera cam, out GameObject schVM, out GameObject laysVM);

        var sys = new GameObject("CairoSystems");
        sys.AddComponent<AirportAudio>();
        sys.AddComponent<CairoAmbienceAudio>();
        var dir = sys.AddComponent<CairoDirector>();
        dir.player = fp;
        dir.playerCamera = cam;

        var dn = sys.AddComponent<GizaDayNightCycle>();
        dn.sunLight = RenderSettings.sun;
        var pts = new List<Light>();
        foreach (var l in Object.FindObjectsByType<Light>())
            if (l.type == LightType.Point) pts.Add(l);
        dn.eveningLights = pts.ToArray();

        BuildUI(dir, playerGo, schVM, laysVM, cam);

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
        return "Built HUGE 520m x 520m MULTI-STREET GIZA OPEN WORLD (6 streets, 11 walk-in stores w/ clerks, Minimap, Pawn Drop-Off, GrabbableLoot, Patience HUD, Asset Store buildings/camel/taxi, 3-skin CairoChaos Peter) at " + ScenePath;
    }

    private static Material PBR(string name, Color col, string pbrBase = null, Vector2? tiling = null, float smooth = 0.22f, float metal = 0f, float bumpScale = 1.0f, Color? emission = null)
    {
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets", "Materials");
        string path = $"{MatDir}/MatCairo_{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = sh;
        mat.SetColor("_BaseColor", col);
        mat.SetFloat("_Smoothness", smooth);
        mat.SetFloat("_Metallic", metal);
        if (!string.IsNullOrEmpty(pbrBase))
        {
            var alb = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/PBR/{pbrBase}.png");
            var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/PBR/{pbrBase}_nrm.png");
            mat.SetTexture("_BaseMap", alb != null ? alb : Texture2D.whiteTexture);
            if (tiling.HasValue) mat.SetTextureScale("_BaseMap", tiling.Value);
            if (nrm != null)
            {
                mat.SetTexture("_BumpMap", nrm);
                mat.SetFloat("_BumpScale", bumpScale);
                if (tiling.HasValue) mat.SetTextureScale("_BumpMap", tiling.Value);
                mat.EnableKeyword("_NORMALMAP");
            }
        }
        else
        {
            mat.SetTexture("_BaseMap", Texture2D.whiteTexture);
            mat.DisableKeyword("_NORMALMAP");
        }
        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
        }
        else mat.DisableKeyword("_EMISSION");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material Toon(string name, Color col, bool outline = true, float ow = 0.02f, Color? emission = null, Texture2D tex = null, Vector2? tiling = null)
    {
        // Route all Cairo materials through true URP/Lit PBR for photorealistic lighting & shadows!
        string path = $"{MatDir}/MatCairo_{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = sh;
        mat.SetColor("_BaseColor", col);
        mat.SetTexture("_BaseMap", tex != null ? tex : Texture2D.whiteTexture);
        if (tiling.HasValue) mat.SetTextureScale("_BaseMap", tiling.Value);
        mat.SetFloat("_Smoothness", 0.28f);
        mat.SetFloat("_Metallic", 0f);
        if (emission.HasValue) { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", emission.Value); }
        else mat.DisableKeyword("_EMISSION");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material MakeGlass(string name, Color col, float smooth = 0.94f)
    {
        string path = $"{MatDir}/MatCairo_{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = sh;
        mat.SetColor("_BaseColor", col);
        mat.SetFloat("_Smoothness", smooth);
        mat.SetFloat("_Metallic", 0.05f);
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = 3000;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material Lit(string name, Color col, Texture2D tex = null, float smooth = 0.25f)
    {
        string path = $"{MatDir}/MatCairo_{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = sh;
        mat.SetColor("_BaseColor", col);
        if (tex != null) mat.SetTexture("_BaseMap", tex);
        mat.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void MakeMaterials()
    {
        var tWood = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_WoodGrain.png");
        var tSch = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_SchweppesLabel.png");
        var tLaysY = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_LaysBag.png");
        var tLaysR = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_LaysBagRed.png");
        laysBagMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Data/LaysBagMesh.asset");

        mSand = PBR("Sand", new Color(1f, 0.96f, 0.90f), "pbr_sand", new Vector2(46f, 46f), smooth: 0.08f, bumpScale: 1.15f);
        mSandDark = PBR("SandDark", new Color(0.86f, 0.80f, 0.72f), "pbr_sand", new Vector2(22f, 22f), smooth: 0.06f, bumpScale: 1.1f);
        mRoadMain = PBR("RoadMain", new Color(0.95f, 0.93f, 0.90f), "pbr_asphalt", new Vector2(2f, 16f), smooth: 0.16f, bumpScale: 1.25f);
        mRoadSide = PBR("RoadSide", new Color(0.92f, 0.88f, 0.82f), "pbr_asphalt", new Vector2(12f, 2f), smooth: 0.14f, bumpScale: 1.15f);
        mStone = PBR("Stone", new Color(0.96f, 0.90f, 0.82f), "pbr_plaster", new Vector2(6f, 2f), smooth: 0.12f, bumpScale: 1.1f);
        mPyramid = PBR("Pyramid", Color.white, "pbr_pyramid", new Vector2(6f, 2f), smooth: 0.09f, bumpScale: 1.35f);
        mPlazaTile = PBR("PlazaTile", Color.white, "pbr_tile", new Vector2(4f, 4f), smooth: 0.34f, bumpScale: 0.9f);
        mAwningRed = Toon("AwningRed", Palette.Hex("#C63D2F"), true, 0.02f);
        mAwningTeal = Toon("AwningTeal", Palette.Hex("#1E8E8E"), true, 0.02f);
        mAwningPurple = Toon("AwningPurple", Palette.Hex("#7D44A8"), true, 0.02f);
        mAwningGold = Toon("AwningGold", Palette.Hex("#E3AF2D"), true, 0.02f);
        mAwningOrange = Toon("AwningOrange", Palette.Hex("#D97324"), true, 0.02f);
        mAwningGreen = Toon("AwningGreen", Palette.Hex("#2E9958"), true, 0.02f);
        mTrunk = Toon("Trunk", Palette.Hex("#7D5632"), true, 0.02f);
        mLeaf = Toon("Leaf", Palette.Hex("#3D8B40"), true, 0.02f);
        mTrim = Toon("Trim", Palette.Hex("#8A6E4E"), false);
        mGold = Toon("Gold", Palette.Hex("#F5C438"), false, emission: Palette.Hex("#D99E16") * 0.4f);
        mRed = Toon("Red", Palette.Hex("#D63C33"), true, 0.02f);
        mTeal = Toon("Teal", Palette.Hex("#25B5A0"), false, emission: Palette.Hex("#18917D") * 0.45f);
        mPurple = Toon("Purple", Palette.Hex("#9B5DE5"), false, emission: Palette.Hex("#6C2DC7") * 0.4f);
        mWhite = Toon("White", Color.white, false);
        mBlack = Toon("Black", Palette.Hex("#1F232B"), false);
        mSkinOlive = Toon("SkinOlive", Palette.Hex("#B87E52"));
        mIceBlue = Toon("IceBlue", Palette.Hex("#CBE3F2"));
        mLime = Toon("Lime", Palette.Hex("#58D64F"), false);
        mTote = Toon("Tote", Palette.Hex("#D8C6A3"));
        mJeans = Toon("Jeans", Palette.Hex("#365C8C"));
        mCigOrange = Toon("CigOrange", Palette.Hex("#FF661A"), false, emission: new Color(2f, 0.7f, 0.1f));
        mSkin = Toon("Skin", Palette.Hex("#F0C8A8"));
        mHair = Toon("Hair", Palette.Hex("#3B281E"));
        mBeard = Toon("Beard", Palette.Hex("#9B562D"));
        mCap = Toon("Cap", Palette.Hex("#1C1F26"));
        mCapPatch = Toon("CapPatch", Color.white, false);
        mTieDye = Toon("TieDye", Palette.Hex("#5C4673"));
        mTee = Toon("Tee", Palette.Hex("#282C34"));
        mDenim = Toon("Denim", Palette.Hex("#6486A8"));
        mBag = Toon("Bag", Palette.Hex("#5C616B"));
        mBagTrim = Toon("BagTrim", Palette.Hex("#1F2229"));
        mLens = Toon("Lens", Palette.Hex("#AED9F5"), false);
        mOrange = Toon("Orange", Palette.Hex("#EB8A30"));
        mBlue = Toon("Blue", Palette.Hex("#2F7AD6"));
        mHotelWall = PBR("HotelWall", new Color(0.98f, 0.93f, 0.86f), "pbr_plaster", new Vector2(3f, 1.5f), smooth: 0.16f, bumpScale: 1.0f);
        mCarpet = PBR("Carpet", Color.white, "pbr_carpet", new Vector2(2f, 8f), smooth: 0.08f, bumpScale: 0.75f);
        mWood = PBR("Wood", Color.white, "pbr_wood", new Vector2(2f, 2f), smooth: 0.42f, bumpScale: 0.9f);
        mGlass = Lit("Glass", new Color(0.76f, 0.90f, 0.98f, 0.45f), smooth: 0.94f);
        mCamelTan = PBR("CamelTan", Palette.Hex("#B88952"), null, null, smooth: 0.14f);
        mBrick = PBR("Brick", Palette.Hex("#A85B3E"), "pbr_plaster", new Vector2(4f, 2f), smooth: 0.12f, bumpScale: 1.2f);
        mConcrete = PBR("Concrete", Palette.Hex("#8E8A82"), "pbr_asphalt", new Vector2(3f, 3f), smooth: 0.15f, bumpScale: 0.8f);
        mMarbleWhite = PBR("MarbleWhite", Color.white, "pbr_marble", new Vector2(4f, 4f), smooth: 0.88f, metal: 0.04f, bumpScale: 0.25f);
        mPalaceGold = PBR("PalaceGold", Palette.Hex("#E6B84C"), null, null, smooth: 0.86f, metal: 0.92f);
        mRustDrum = Toon("RustDrum", Palette.Hex("#7D422A"), true, 0.02f);
        mSchGlass = PBR("SchGlass", Palette.Hex("#C8142C"), null, null, 0.94f, 0.08f);
        mSchNeck = PBR("SchNeck", Palette.Hex("#E8BDC9"), null, null, 0.90f, 0.05f);
        mSchLabel = Lit("SchLabel", Color.white, tSch, 0.35f);
        mSchCap = Lit("SchCap", Palette.Hex("#F5C41C"), smooth: 0.45f);
        mGlassClear = MakeGlass("GlassClear", new Color(0.76f, 0.88f, 0.96f, 0.30f), 0.96f);
        mSparkCanBlue = PBR("SparkCanBlue", Palette.Hex("#1E5FB8"), null, null, 0.86f, 0.82f);
        mSparkCanSilver = PBR("SparkCanSilver", Palette.Hex("#DDE3EB"), null, null, 0.90f, 0.94f);
        mWoodSlat = PBR("WoodSlat", Palette.Hex("#8B5A2B"), "pbr_wood", new Vector2(4f, 2f), 0.36f, 0f, 1.0f);
        mMahogany = PBR("Mahogany", Palette.Hex("#4A2616"), "pbr_wood", new Vector2(2f, 2f), 0.62f, 0f, 0.7f);
        mCreamTable = PBR("CreamTable", Palette.Hex("#E8DFCF"), "pbr_marble", new Vector2(2f, 2f), 0.42f, 0f, 0.35f);
        mClayBowl = PBR("ClayBowl", Palette.Hex("#8C4A2F"), null, null, 0.25f);
        mAptConcrete = PBR("AptConcrete", Palette.Hex("#BAA382"), "pbr_plaster", new Vector2(4f, 6f), 0.14f, 0f, 1.15f);
        mAptConcreteAlt = PBR("AptConcreteAlt", Palette.Hex("#A89275"), "pbr_plaster", new Vector2(4f, 5f), 0.12f, 0f, 1.15f);
        mAptWindow = PBR("AptWindow", Palette.Hex("#20242A"), null, null, 0.78f, 0.18f);
        mBusGreen = PBR("BusGreen", Palette.Hex("#2F9E3C"), null, null, 0.55f, 0.1f);
        mMetalPole = PBR("MetalPole", Palette.Hex("#6F747C"), null, null, 0.52f, 0.65f);
        mBrassLamp = PBR("BrassLamp", Palette.Hex("#E8AE3C"), null, null, 0.85f, 0.9f, 0f, Palette.Hex("#FFBE4F") * 1.1f);
        mFoodSalad = PBR("FoodSalad", Palette.Hex("#6CA63A"), null, null, 0.25f);
        mFoodTomato = PBR("FoodTomato", Palette.Hex("#C93A2B"), null, null, 0.35f);
        mFoodHummus = PBR("FoodHummus", Palette.Hex("#D4BE94"), null, null, 0.22f);
        mFoodEggplant = PBR("FoodEggplant", Palette.Hex("#2E1D24"), null, null, 0.48f);
        mFoodMolokhia = PBR("FoodMolokhia", Palette.Hex("#355E2E"), null, null, 0.65f);
        mPitaBread = PBR("PitaBread", Palette.Hex("#DFC496"), null, null, 0.15f);
        mWicker = PBR("Wicker", Palette.Hex("#C69B56"), "pbr_wood", new Vector2(3f, 3f), 0.20f, 0f, 1.0f);
        mSuitcaseBlue = PBR("SuitcaseBlue", Palette.Hex("#1A4DA8"), null, null, 0.65f, 0.1f);
        mLaysYellow = Lit("LaysYellow", Color.white, tLaysY, 0.55f);
        mLaysRed = Lit("LaysRed", Color.white, tLaysR, 0.55f);

        // Soft translucent smoke material so shisha looks wispy, never blocky!
        string sp = $"{MatDir}/MatCairo_SmokeSoft.mat";
        mSmokeSoft = AssetDatabase.LoadAssetAtPath<Material>(sp);
        var partSh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        if (mSmokeSoft == null) { mSmokeSoft = new Material(partSh); AssetDatabase.CreateAsset(mSmokeSoft, sp); }
        mSmokeSoft.shader = partSh;
        mSmokeSoft.SetColor("_BaseColor", new Color(0.95f, 0.95f, 1f, 0.28f));
        if (mSmokeSoft.HasProperty("_Surface")) mSmokeSoft.SetFloat("_Surface", 1f);
        mSmokeSoft.renderQueue = 3000;
        EditorUtility.SetDirty(mSmokeSoft);
    }

    private static void SetupAtmosphere()
    {
        var sun = new GameObject("EgyptianSun");
        var l = sun.AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = Palette.Hex("#FFE9BF");
        l.intensity = 2.35f;
        l.shadows = LightShadows.Soft;
        l.shadowStrength = 0.88f;
        l.shadowBias = 0.04f;
        l.shadowNormalBias = 0.35f;
        sun.transform.rotation = Quaternion.Euler(34f, -38f, 0f);
        RenderSettings.sun = l;

        var sky = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/MatCairo_SkyProcedural.mat");
        if (sky != null)
        {
            sky.SetFloat("_AtmosphereThickness", 0.82f);
            sky.SetColor("_SkyTint", new Color(0.40f, 0.62f, 0.95f));
            sky.SetFloat("_Exposure", 1.08f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 1.0f;
            DynamicGI.UpdateEnvironment();
        }

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Palette.Hex("#8EBBE6");
        RenderSettings.ambientEquatorColor = Palette.Hex("#E6CFA8");
        RenderSettings.ambientGroundColor = Palette.Hex("#7D6344");
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.0036f;
        RenderSettings.fogColor = Palette.Hex("#E2C69C");

        var volGo = new GameObject("GizaGlobalVolume");
        var vol = volGo.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/GizaRealisticVolume.asset");
    }

    private static GameObject Prim(PrimitiveType t, string name, Transform p, Vector3 pos, Vector3 scale, Material mat, bool collider = false)
    {
        var g = GameObject.CreatePrimitive(t);
        g.name = name;
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) { var c = g.GetComponent<Collider>(); if (c != null) Object.DestroyImmediate(c); }
        return g;
    }

    private static Light AddLamp(Transform p, Vector3 localPos, Color col, float range, float intensity)
    {
        var g = new GameObject("Lamp"); g.transform.SetParent(p, false); g.transform.localPosition = localPos;
        var l = g.AddComponent<Light>(); l.type = LightType.Point; l.color = col; l.range = range; l.intensity = intensity;
        return l;
    }

    private static void BuildSign(string name, Transform p, Vector3 localPos, string text, Color textCol, Material bgMat, Vector3 size, float yaw = 0f)
    {
        var s = Prim(PrimitiveType.Cube, name, p, localPos, size, bgMat);
        s.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var tg = new GameObject("Text"); tg.transform.SetParent(s.transform, false);
        tg.transform.localPosition = new Vector3(0f, 0f, -0.56f);
        tg.transform.localScale = new Vector3(1f / size.x, 1f / size.y, 1f);
        var tmp = tg.AddComponent<TextMeshPro>();
        if (tmpFont != null) tmp.font = tmpFont;
        tmp.text = text;
        tmp.fontSize = 3.2f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = textCol;
        tmp.rectTransform.sizeDelta = new Vector2(size.x * 0.94f, size.y * 0.90f);
    }

    private static GameObject SpawnAsset(string path, Transform p, Vector3 pos, float yaw, float scale = 1f, bool addBoxCollider = false)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, p);
        if (go == null) go = Object.Instantiate(prefab, p);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = Vector3.one * scale;
        if (addBoxCollider && go.GetComponent<Collider>() == null)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length > 0)
            {
                var b = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                var bc = go.AddComponent<BoxCollider>();
                bc.center = go.transform.InverseTransformPoint(b.center);
                bc.size = new Vector3(b.size.x / scale, b.size.y / scale, b.size.z / scale);
            }
        }
        return go;
    }

    private static void BuildGroundAndRoads(Transform w)
    {
        var g = new GameObject("GroundAndRoads").transform; g.SetParent(w, false);
        // Massive 520m x 520m sandy Giza floor
        Prim(PrimitiveType.Cube, "SandFloor", g, new Vector3(0f, -0.5f, 80f), new Vector3(520f, 1f, 520f), mSand, true);

        // 3 N-S Roads (slightly raised y=0.015 so zero z-fighting!)
        Prim(PrimitiveType.Cube, "Road_AlMansoureya", g, new Vector3(0f, 0.01f, 59f), new Vector3(24f, 0.02f, 198f), mRoadMain);
        Prim(PrimitiveType.Cube, "Road_BazaarSouq", g, new Vector3(-76f, 0.01f, 59f), new Vector3(20f, 0.02f, 198f), mRoadSide);
        Prim(PrimitiveType.Cube, "Road_TaxiExchange", g, new Vector3(76f, 0.01f, 59f), new Vector3(20f, 0.02f, 198f), mRoadSide);

        // 3 E-W Cross Roads
        Prim(PrimitiveType.Cube, "Road_HotelBlvd", g, new Vector3(0f, 0.015f, -6f), new Vector3(260f, 0.02f, 20f), mRoadSide);
        Prim(PrimitiveType.Cube, "Road_MarketCross", g, new Vector3(0f, 0.015f, 72f), new Vector3(260f, 0.02f, 20f), mRoadSide);
        Prim(PrimitiveType.Cube, "Road_PlateauGate", g, new Vector3(0f, 0.015f, 146f), new Vector3(260f, 0.02f, 20f), mRoadSide);

        // Subtle dashed centerline on Al Mansoureya Rd
        for (float z = -10f; z <= 140f; z += 12f)
            Prim(PrimitiveType.Cube, $"Dash_{z}", g, new Vector3(0f, 0.028f, z), new Vector3(0.45f, 0.02f, 4.5f), mAwningGold);

        // Street Name Signposts at intersections!
        BuildSign("St_AlMansoureya", g, new Vector3(-13.2f, 4.0f, 6f), "AL MANSOUREYA RD ↑\n(PYRAMIDS)", Palette.ShadowDark, mAwningGold, new Vector3(4.8f, 1.0f, 0.2f), 0f);
        BuildSign("St_BazaarSouq", g, new Vector3(-64f, 4.0f, 6f), "← BAZAAR SOUQ LN\nCAMEL STABLES", Color.white, mAwningTeal, new Vector3(4.6f, 1.0f, 0.2f), 0f);
        BuildSign("St_TaxiEast", g, new Vector3(64f, 4.0f, 6f), "TAXI & EXCHANGE ST →\nDEPOT & PAWN", Color.white, mAwningOrange, new Vector3(4.8f, 1.0f, 0.2f), 0f);
        BuildSign("St_MarketCross", g, new Vector3(-13.2f, 4.0f, 83f), "← DINNER / ICE CREAM\nEXCHANGE / PAWN →", Color.white, mAwningPurple, new Vector3(5.0f, 1.0f, 0.2f), 0f);

        // Outer desert boundary walls so players stay cleanly inside the map
        Prim(PrimitiveType.Cube, "WallW", g, new Vector3(-148f, 2.5f, 80f), new Vector3(2f, 5f, 380f), mStone, true);
        Prim(PrimitiveType.Cube, "WallE", g, new Vector3(148f, 2.5f, 80f), new Vector3(2f, 5f, 380f), mStone, true);
        Prim(PrimitiveType.Cube, "WallS", g, new Vector3(0f, 2.5f, -86f), new Vector3(300f, 5f, 2f), mStone, true);
        Prim(PrimitiveType.Cube, "WallN", g, new Vector3(0f, 2.5f, 294f), new Vector3(300f, 5f, 2f), mStone, true);
    }

    private static void BuildStarViewInn(Transform w)
    {
        // Grand multi-room Star View Inn palace (48m x 44m):
        // Grand Lobby (front) + Suite 304 Living Room (w/ HotelBagDrop!) + Master Bedroom + Full Bathroom + Full Kitchen!
        var h = new GameObject("StarViewInn").transform; h.SetParent(w, false);
        h.position = new Vector3(0f, 0f, -48f);

        float hw = 48f, hd = 44f, hh = 7.2f;
        Prim(PrimitiveType.Cube, "Floor", h, new Vector3(0f, 0.05f, 0f), new Vector3(hw, 0.1f, hd), mMarbleWhite, true);
        Prim(PrimitiveType.Cube, "Roof", h, new Vector3(0f, hh, 0f), new Vector3(hw + 1f, 0.4f, hd + 1f), mMarbleWhite, true);
        Prim(PrimitiveType.Cube, "BackWall", h, new Vector3(0f, hh * 0.5f, -hd * 0.5f), new Vector3(hw, hh, 0.6f), mMarbleWhite, true);
        Prim(PrimitiveType.Cube, "WestWall", h, new Vector3(-hw * 0.5f, hh * 0.5f, 0f), new Vector3(0.6f, hh, hd), mMarbleWhite, true);
        Prim(PrimitiveType.Cube, "EastWall", h, new Vector3(hw * 0.5f, hh * 0.5f, 0f), new Vector3(0.6f, hh, hd), mMarbleWhite, true);
        // Front wall w/ grand 10m open entrance facing North onto Hotel Blvd (+Z local = world z=-26!)
        Prim(PrimitiveType.Cube, "FrontWallL", h, new Vector3(-14.5f, hh * 0.5f, hd * 0.5f), new Vector3(19f, hh, 0.6f), mMarbleWhite, true);
        Prim(PrimitiveType.Cube, "FrontWallR", h, new Vector3(14.5f, hh * 0.5f, hd * 0.5f), new Vector3(19f, hh, 0.6f), mMarbleWhite, true);
        Prim(PrimitiveType.Cube, "Header", h, new Vector3(0f, 5.8f, hd * 0.5f), new Vector3(10.2f, 2.8f, 0.6f), mMarbleWhite, true);

        // Palace columns & grand sign (kept BELOW rooftop height so terrace Pyramid view is 100% clear!)
        foreach (float cx in new[] { -6.5f, 6.5f })
        {
            Prim(PrimitiveType.Cylinder, "Col", h, new Vector3(cx, 3.5f, hd * 0.5f + 0.6f), new Vector3(0.95f, 3.5f, 0.95f), mMarbleWhite, true);
            Prim(PrimitiveType.Cylinder, "ColCap", h, new Vector3(cx, 6.85f, hd * 0.5f + 0.6f), new Vector3(1.25f, 0.25f, 1.25f), mPalaceGold);
        }
        BuildSign("StarViewSign", h, new Vector3(0f, 5.9f, hd * 0.5f + 0.5f), "★ STAR VIEW INN ★\nAL MANSOUREYA RD • GIZA", Palette.ShadowDark, mPalaceGold, new Vector3(14.5f, 1.9f, 0.35f), 0f);

        // ---- GRAND LOBBY (local z = +4 .. +22) ----
        Prim(PrimitiveType.Cube, "CarpetRun", h, new Vector3(0f, 0.11f, 12f), new Vector3(6.2f, 0.02f, 18f), mCarpet);
        Prim(PrimitiveType.Cube, "Desk", h, new Vector3(14f, 0.6f, 12f), new Vector3(6.2f, 1.2f, 1.8f), mWood, true);
        Prim(PrimitiveType.Cube, "DeskTop", h, new Vector3(14f, 1.24f, 12f), new Vector3(6.4f, 0.10f, 1.9f), mPalaceGold);
        SpawnEgyptianNPC(h, "HotelClerk", new Vector3(14f, 0.1f, 14.2f), 180f, "Suit", Palette.Hex("#1E3A5F"), keffiyeh: false, wave: true);
        // Lobby seating lounge (west side)
        Prim(PrimitiveType.Cube, "LobbyRug", h, new Vector3(-12f, 0.11f, 13f), new Vector3(9f, 0.02f, 7f), mCarpet);
        Prim(PrimitiveType.Cube, "LobbySofa1", h, new Vector3(-12f, 0.45f, 15.8f), new Vector3(4.8f, 0.72f, 1.3f), mTeal, true);
        Prim(PrimitiveType.Cube, "LobbyTable", h, new Vector3(-12f, 0.38f, 13.0f), new Vector3(2.8f, 0.62f, 1.4f), mCreamTable, true);
        BuildSchweppesBottle(h, "LobbySchweppes", new Vector3(-11.4f, 0.70f, 13.0f), 1.0f);
        AddLamp(h, new Vector3(0f, 6.2f, 13f), Palette.Hex("#FFF2CF"), 28f, 26f);

        // ---- SUITE 304 DIVIDER WALL (local z = +4, wide 7m doorway to Living Room) ----
        Prim(PrimitiveType.Cube, "DivL", h, new Vector3(-13.75f, hh * 0.5f, 4f), new Vector3(20.5f, hh, 0.5f), mMarbleWhite, true);
        Prim(PrimitiveType.Cube, "DivR", h, new Vector3(13.75f, hh * 0.5f, 4f), new Vector3(20.5f, hh, 0.5f), mMarbleWhite, true);
        Prim(PrimitiveType.Cube, "DivTop", h, new Vector3(0f, 5.7f, 4f), new Vector3(7.2f, 3.0f, 0.5f), mMarbleWhite, true);
        BuildSign("SuiteSign", h, new Vector3(0f, 4.9f, 4.35f), "SUITE 304\nLIVING • BEDROOM • BATH • KITCHEN", Palette.ShadowDark, mPalaceGold, new Vector3(6.8f, 1.15f, 0.14f), 0f);

        // ---- CENTRAL LIVING ROOM (local x = -8..+8, z = -10..+4) + HOTEL LUGGAGE DROP! ----
        Prim(PrimitiveType.Cube, "LivingRug", h, new Vector3(0f, 0.11f, -3f), new Vector3(12f, 0.02f, 10f), mCarpet);
        Prim(PrimitiveType.Cube, "LivingSofa", h, new Vector3(-4.8f, 0.45f, -3f), new Vector3(1.6f, 0.75f, 5.2f), mTeal, true);
        Prim(PrimitiveType.Cube, "LivingSofaBack", h, new Vector3(-5.45f, 0.88f, -3f), new Vector3(0.35f, 0.9f, 5.2f), mTeal);
        Prim(PrimitiveType.Cube, "CoffeeTable", h, new Vector3(-1.5f, 0.36f, -3f), new Vector3(1.6f, 0.55f, 2.8f), mWood, true);
        BuildSchweppesBottle(h, "SuiteSchweppes", new Vector3(-1.5f, 0.65f, -2.5f), 1.0f);
        BuildLaysBag(h, "SuiteLays", new Vector3(-1.5f, 0.78f, -3.5f), false, 0.95f);
        Prim(PrimitiveType.Cube, "TVConsole", h, new Vector3(5.8f, 0.45f, -3f), new Vector3(0.9f, 0.85f, 3.6f), mMahogany, true);
        Prim(PrimitiveType.Cube, "TVScreen", h, new Vector3(5.8f, 1.55f, -3f), new Vector3(0.14f, 1.35f, 2.6f), mBlack);
        AddLamp(h, new Vector3(0f, 6.2f, -3f), Palette.Hex("#FFF2CF"), 24f, 22f);

        // Glowing Gold HOTEL LUGGAGE DROP ZONE (bring Peter's Suitcase & Casper's Bag here -> [E] Open!)
        var bagPad = Prim(PrimitiveType.Cylinder, "HotelBagDropPad", h, new Vector3(0f, 0.12f, 0.6f), new Vector3(4.8f, 0.04f, 4.8f), mPalaceGold);
        bagPad.AddComponent<HotelBagDrop>().acceptRadius = 4.2f;
        BuildSign("BagDropSign", h, new Vector3(0f, 3.85f, 0.6f), "SUITE 304 LUGGAGE PAD", Palette.ShadowDark, mGold, new Vector3(3.4f, 0.62f, 0.14f), 0f);

        // ---- INTERIOR WALLS w/ wide doors to Bedroom (West), Bathroom (South), Kitchen (East) ----
        // West Bedroom divider (local x = -8, doorway z = -5..0)
        Prim(PrimitiveType.Cube, "BedWallN", h, new Vector3(-8f, hh * 0.5f, 2.0f), new Vector3(0.45f, hh, 4.0f), mMarbleWhite, true);
        Prim(PrimitiveType.Cube, "BedWallS", h, new Vector3(-8f, hh * 0.5f, -13.5f), new Vector3(0.45f, hh, 17.0f), mMarbleWhite, true);
        // East Kitchen divider (local x = +8, doorway z = -5..0)
        Prim(PrimitiveType.Cube, "KitWallN", h, new Vector3(8f, hh * 0.5f, 2.0f), new Vector3(0.45f, hh, 4.0f), mMarbleWhite, true);
        Prim(PrimitiveType.Cube, "KitWallS", h, new Vector3(8f, hh * 0.5f, -13.5f), new Vector3(0.45f, hh, 17.0f), mMarbleWhite, true);
        // South Bathroom divider (local z = -10, doorway x = -2.2..+2.2)
        Prim(PrimitiveType.Cube, "BathWallL", h, new Vector3(-5.1f, hh * 0.5f, -10f), new Vector3(5.8f, hh, 0.45f), mMarbleWhite, true);
        Prim(PrimitiveType.Cube, "BathWallR", h, new Vector3(5.1f, hh * 0.5f, -10f), new Vector3(5.8f, hh, 0.45f), mMarbleWhite, true);

        // ---- MASTER BEDROOM (local x = -24..-8, z = -22..+4) ----
        Prim(PrimitiveType.Cube, "BedFloorRug", h, new Vector3(-16f, 0.11f, -9f), new Vector3(13f, 0.02f, 20f), mCarpet);
        // 2 Royal Beds w/ gold headboards
        foreach (float bz in new[] { -14f, -4f })
        {
            Prim(PrimitiveType.Cube, $"Bed_{bz}", h, new Vector3(-17.8f, 0.45f, bz), new Vector3(4.2f, 0.85f, 3.0f), mWhite, true);
            Prim(PrimitiveType.Cube, $"Headboard_{bz}", h, new Vector3(-19.9f, 1.45f, bz), new Vector3(0.35f, 2.0f, 3.4f), mPalaceGold, true);
            Prim(PrimitiveType.Cube, $"Blanket_{bz}", h, new Vector3(-17.2f, 0.92f, bz), new Vector3(3.1f, 0.14f, 2.85f), mRed);
            Prim(PrimitiveType.Cube, $"Pillow_{bz}", h, new Vector3(-19.0f, 0.96f, bz), new Vector3(0.9f, 0.22f, 2.2f), mWhite);
        }
        Prim(PrimitiveType.Cube, "Nightstand", h, new Vector3(-16.0f, 0.45f, -16.8f), new Vector3(1.6f, 0.85f, 1.4f), mWood, true);
        Prim(PrimitiveType.Cylinder, "BedLampBase", h, new Vector3(-15.5f, 0.96f, -16.8f), new Vector3(0.24f, 0.14f, 0.24f), mPalaceGold);
        Prim(PrimitiveType.Cylinder, "BedLampShade", h, new Vector3(-15.5f, 1.24f, -16.8f), new Vector3(0.42f, 0.22f, 0.42f), mBrassLamp);
        Prim(PrimitiveType.Cube, "Wardrobe", h, new Vector3(-13.5f, 1.55f, -20.8f), new Vector3(4.6f, 3.0f, 1.3f), mMahogany, true);
        Prim(PrimitiveType.Cube, "WardTrim", h, new Vector3(-13.5f, 1.55f, -20.12f), new Vector3(0.08f, 2.7f, 0.06f), mPalaceGold);
        AddLamp(h, new Vector3(-16f, 6.2f, -9f), Palette.Hex("#FFEAC2"), 22f, 18f);
        BuildSign("BedLbl", h, new Vector3(-8.4f, 3.8f, -2.5f), "MASTER BEDROOM", Palette.ShadowDark, mPalaceGold, new Vector3(3.8f, 0.68f, 0.12f), 90f);

        // ---- FULL BATHROOM (local x = -8..+8, z = -22..-10) ----
        Prim(PrimitiveType.Cube, "BathTile", h, new Vector3(0f, 0.11f, -16f), new Vector3(15.2f, 0.02f, 11.4f), mCreamTable);
        // Porcelain Bathtub + Chrome Faucet
        Prim(PrimitiveType.Cube, "TubBody", h, new Vector3(-4.2f, 0.46f, -18.5f), new Vector3(4.8f, 0.82f, 2.4f), mWhite, true);
        Prim(PrimitiveType.Cube, "TubWater", h, new Vector3(-4.2f, 0.88f, -18.5f), new Vector3(4.2f, 0.06f, 1.8f), mIceBlue);
        Prim(PrimitiveType.Cylinder, "Faucet", h, new Vector3(-6.2f, 1.05f, -18.5f), new Vector3(0.14f, 0.25f, 0.14f), mSparkCanSilver);
        // Double Sink Vanity + Gold-Framed Mirror + Shower Glass Partition
        Prim(PrimitiveType.Cube, "ShowerGlass", h, new Vector3(-1.75f, 1.5f, -18.5f), new Vector3(0.08f, 2.2f, 2.6f), mGlassClear);
        Prim(PrimitiveType.Cube, "Vanity", h, new Vector3(3.5f, 0.48f, -20.2f), new Vector3(5.2f, 0.90f, 1.4f), mWood, true);
        Prim(PrimitiveType.Cube, "VanityTop", h, new Vector3(3.5f, 0.96f, -20.2f), new Vector3(5.4f, 0.10f, 1.5f), mMarbleWhite);
        Prim(PrimitiveType.Cube, "MirrorFrame", h, new Vector3(3.5f, 2.1f, -21.48f), new Vector3(4.65f, 1.82f, 0.06f), mPalaceGold);
        Prim(PrimitiveType.Cube, "Mirror", h, new Vector3(3.5f, 2.1f, -21.43f), new Vector3(4.4f, 1.6f, 0.08f), mSparkCanSilver);
        // Toilet + Towel Rack
        Prim(PrimitiveType.Cube, "ToiletBase", h, new Vector3(5.4f, 0.26f, -14.5f), new Vector3(0.85f, 0.50f, 1.15f), mWhite, true);
        Prim(PrimitiveType.Cube, "ToiletTank", h, new Vector3(5.85f, 0.78f, -14.5f), new Vector3(0.45f, 0.85f, 0.95f), mWhite, true);
        Prim(PrimitiveType.Cube, "TowelRack", h, new Vector3(-7.4f, 1.45f, -14.5f), new Vector3(0.14f, 0.9f, 1.4f), mTeal);
        AddLamp(h, new Vector3(0f, 6.0f, -16f), Palette.Hex("#E3F4FF"), 20f, 16f);
        BuildSign("BathLbl", h, new Vector3(0f, 3.8f, -10.35f), "BATHROOM", Palette.ShadowDark, mIceBlue, new Vector3(3.2f, 0.65f, 0.12f), 0f);

        // ---- FULL KITCHEN & DINING (local x = +8..+24, z = -22..+4) ----
        Prim(PrimitiveType.Cube, "KitchenTile", h, new Vector3(16f, 0.11f, -9f), new Vector3(15.2f, 0.02f, 25f), mCreamTable);
        // L-Shaped marble countertop + overhead cabinets
        Prim(PrimitiveType.Cube, "CounterBack", h, new Vector3(16f, 0.52f, -20.2f), new Vector3(12f, 1.0f, 1.8f), mWood, true);
        Prim(PrimitiveType.Cube, "CounterBackTop", h, new Vector3(16f, 1.05f, -20.2f), new Vector3(12.2f, 0.10f, 1.9f), mMarbleWhite);
        Prim(PrimitiveType.Cube, "UpperCab", h, new Vector3(16f, 3.2f, -20.8f), new Vector3(11.6f, 1.4f, 0.9f), mMahogany);
        // 4-Burner Stove / Oven
        Prim(PrimitiveType.Cube, "Stove", h, new Vector3(14f, 0.54f, -20.1f), new Vector3(2.2f, 1.05f, 1.9f), mBlack, true);
        foreach (float bx in new[] { -0.5f, 0.5f })
            foreach (float bz in new[] { -0.4f, 0.4f })
                Prim(PrimitiveType.Cylinder, "Burner", h, new Vector3(14f + bx, 1.09f, -20.1f + bz), new Vector3(0.45f, 0.02f, 0.45f), mSparkCanSilver);
        // Stainless Steel Fridge + Handles + Kitchen Sink + Snacks!
        Prim(PrimitiveType.Cube, "Fridge", h, new Vector3(22.2f, 1.35f, -19.8f), new Vector3(2.0f, 2.7f, 1.8f), mSparkCanSilver, true);
        Prim(PrimitiveType.Cube, "FridgeHandle", h, new Vector3(21.45f, 1.45f, -18.86f), new Vector3(0.08f, 0.85f, 0.10f), mBlack);
        Prim(PrimitiveType.Cube, "KitchenSink", h, new Vector3(17.5f, 1.07f, -20.1f), new Vector3(1.5f, 0.08f, 1.0f), mBlack);
        Prim(PrimitiveType.Cylinder, "SinkFaucet", h, new Vector3(17.5f, 1.24f, -20.5f), new Vector3(0.08f, 0.22f, 0.08f), mSparkCanSilver);
        BuildSchweppesBottle(h, "KitSchweppes", new Vector3(19.2f, 1.12f, -20.0f), 1.0f);
        BuildLaysBag(h, "KitLays", new Vector3(20.1f, 1.24f, -20.0f), true, 0.95f);
        // Kitchen Dining Table + 4 legged chairs
        Prim(PrimitiveType.Cube, "KitTable", h, new Vector3(16f, 0.76f, -8f), new Vector3(4.2f, 0.10f, 2.4f), mWood, true);
        for (int lx = -1; lx <= 1; lx += 2)
            for (int lz = -1; lz <= 1; lz += 2)
                Prim(PrimitiveType.Cube, "KLeg", h, new Vector3(16f + lx * 1.8f, 0.37f, -8f + lz * 0.95f), new Vector3(0.12f, 0.74f, 0.12f), mWood);
        foreach (float cx in new[] { -1.1f, 1.1f })
            foreach (float cz in new[] { -1.6f, 1.6f })
            {
                Prim(PrimitiveType.Cube, "KChairSeat", h, new Vector3(16f + cx, 0.44f, -8f + cz), new Vector3(0.55f, 0.06f, 0.55f), mMahogany, true);
                Prim(PrimitiveType.Cube, "KChairBack", h, new Vector3(16f + cx, 0.76f, -8f + cz + (cz > 0 ? 0.24f : -0.24f)), new Vector3(0.55f, 0.58f, 0.06f), mMahogany);
                for (int lx = -1; lx <= 1; lx += 2)
                    for (int lz = -1; lz <= 1; lz += 2)
                        Prim(PrimitiveType.Cube, "KCLeg", h, new Vector3(16f + cx + lx * 0.21f, 0.22f, -8f + cz + lz * 0.21f), new Vector3(0.05f, 0.44f, 0.05f), mMahogany);
            }
        AddLamp(h, new Vector3(16f, 6.2f, -9f), Palette.Hex("#FFF0D2"), 24f, 20f);
        BuildSign("KitLbl", h, new Vector3(8.4f, 3.8f, -2.5f), "KITCHEN & DINING", Palette.ShadowDark, mPalaceGold, new Vector3(4.0f, 0.68f, 0.12f), -90f);

        // ---- ROOFTOP PYRAMID VIEW TERRACE (East ramp clear of Star View Inn & shifted Casino!) ----
        Prim(PrimitiveType.Cube, "RoofRamp", h, new Vector3(26.5f, 3.6f, -4f), new Vector3(4.5f, 0.4f, 20f), mMarbleWhite, true).transform.localRotation = Quaternion.Euler(21f, 0f, 0f);
        var terrace = new GameObject("RooftopTerrace").transform; terrace.SetParent(h, false);
        terrace.localPosition = new Vector3(0f, 7.40f, 0f);

        // Cream square terrace tiles across the expanded rooftop deck
        Prim(PrimitiveType.Cube, "TerraceTileFloor", terrace, new Vector3(0f, 0.01f, 11.5f), new Vector3(47.4f, 0.02f, 20.6f), mCreamTable);

        // Low stone curb + clear glass balustrade with dark metal posts facing ALL 3 Pyramids!
        Prim(PrimitiveType.Cube, "BalconyCurb", terrace, new Vector3(0f, 0.22f, 21.85f), new Vector3(47.6f, 0.44f, 0.42f), mStone, true);
        Prim(PrimitiveType.Cube, "BalconyGlassN", terrace, new Vector3(0f, 0.88f, 21.85f), new Vector3(47.2f, 0.92f, 0.06f), mGlassClear, true);
        Prim(PrimitiveType.Cube, "BalconyTopRail", terrace, new Vector3(0f, 1.35f, 21.85f), new Vector3(47.6f, 0.06f, 0.10f), mBlack);
        for (float px = -22f; px <= 22f; px += 5.5f)
            Prim(PrimitiveType.Cube, $"GlassPost_{px}", terrace, new Vector3(px, 0.88f, 21.85f), new Vector3(0.11f, 0.96f, 0.12f), mBlack);

        Prim(PrimitiveType.Cube, "BalconyGlassW", terrace, new Vector3(-23.6f, 0.85f, 11.5f), new Vector3(0.06f, 0.92f, 20.6f), mGlassClear, true);
        Prim(PrimitiveType.Cube, "BalconyGlassE", terrace, new Vector3(23.6f, 0.85f, 16.5f), new Vector3(0.06f, 0.92f, 10.6f), mGlassClear, true);

        for (float sx = -19.5f; sx <= 19.5f; sx += 6.5f)
        {
            Prim(PrimitiveType.Cylinder, "PlanterPot", terrace, new Vector3(sx, 0.26f, 20.6f), new Vector3(0.75f, 0.26f, 0.75f), mBlack);
            Prim(PrimitiveType.Sphere, "ShrubA", terrace, new Vector3(sx, 0.72f, 20.6f), new Vector3(0.95f, 0.65f, 0.85f), mLeaf);
            Prim(PrimitiveType.Sphere, "ShrubB", terrace, new Vector3(sx + 0.28f, 0.92f, 20.5f), new Vector3(0.55f, 0.45f, 0.52f), mLeaf);
        }

        BuildTerraceMezeSet(terrace, "TerraceTable_L", new Vector3(-7.0f, 0f, 15.8f));
        BuildTerraceMezeSet(terrace, "TerraceTable_R", new Vector3(7.0f, 0f, 15.8f));

        var suit = new GameObject("BlueRollingSuitcase").transform; suit.SetParent(terrace, false);
        suit.localPosition = new Vector3(11.0f, 0f, 16.5f); suit.localRotation = Quaternion.Euler(0f, -24f, 0f);
        Prim(PrimitiveType.Cube, "CaseBody", suit, new Vector3(0f, 0.40f, 0f), new Vector3(0.52f, 0.66f, 0.30f), mSuitcaseBlue, true);
        Prim(PrimitiveType.Cube, "CaseRib", suit, new Vector3(0f, 0.40f, 0.16f), new Vector3(0.36f, 0.50f, 0.02f), mBlue);
        Prim(PrimitiveType.Cylinder, "WheelL", suit, new Vector3(-0.18f, 0.05f, 0.08f), new Vector3(0.09f, 0.03f, 0.09f), mBlack).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        Prim(PrimitiveType.Cylinder, "WheelR", suit, new Vector3(0.18f, 0.05f, 0.08f), new Vector3(0.09f, 0.03f, 0.09f), mBlack).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        Prim(PrimitiveType.Cylinder, "HandleL", suit, new Vector3(-0.10f, 0.88f, -0.05f), new Vector3(0.025f, 0.22f, 0.025f), mSparkCanSilver);
        Prim(PrimitiveType.Cylinder, "HandleR", suit, new Vector3(0.10f, 0.88f, -0.05f), new Vector3(0.025f, 0.22f, 0.025f), mSparkCanSilver);
        Prim(PrimitiveType.Cube, "HandleBar", suit, new Vector3(0f, 1.09f, -0.05f), new Vector3(0.24f, 0.03f, 0.03f), mBlack);
    }

    private static void BuildNileGoldCasino(Transform w)
    {
        // Lush crimson-and-gold underground/strip casino right beside Star View Inn facing Hotel Blvd!
        var mVelvet = PBR("CasinoVelvet", Palette.Hex("#5B1222"), "pbr_carpet", new Vector2(4f, 4f), 0.10f, 0f, 0.7f);
        var mFelt = PBR("CasinoFelt", Palette.Hex("#0F6A3B"), null, null, 0.16f, 0f);
        var mNeonPink = PBR("CasinoNeonPink", Palette.Hex("#FF4FA8"), null, null, 0.7f, 0f, 0f, Palette.Hex("#FF3B9A") * 1.4f);
        var mNeonGold = PBR("CasinoNeonGold", Palette.Hex("#FFD24C"), null, null, 0.8f, 0.6f, 0f, Palette.Hex("#FFBC2B") * 1.25f);

        var c = new GameObject("NileGoldCasino").transform; c.SetParent(w, false);
        c.position = new Vector3(48f, 0f, -38f);
        c.rotation = Quaternion.Euler(0f, 180f, 0f); // Local -Z doorway opens North directly onto Hotel Blvd!

        float cw = 24f, cd = 18f, ch = 5.6f;
        Prim(PrimitiveType.Cube, "Floor", c, new Vector3(0f, 0.05f, 0f), new Vector3(cw, 0.10f, cd), mVelvet, true);
        Prim(PrimitiveType.Cube, "Ceil", c, new Vector3(0f, ch, 0f), new Vector3(cw + 0.4f, 0.36f, cd + 0.4f), mMahogany, true);
        Prim(PrimitiveType.Cube, "BackWall", c, new Vector3(0f, ch * 0.5f, cd * 0.5f), new Vector3(cw, ch, 0.5f), mMahogany, true);
        Prim(PrimitiveType.Cube, "SideL", c, new Vector3(-cw * 0.5f, ch * 0.5f, 0f), new Vector3(0.5f, ch, cd), mMahogany, true);
        Prim(PrimitiveType.Cube, "SideR", c, new Vector3(cw * 0.5f, ch * 0.5f, 0f), new Vector3(0.5f, ch, cd), mMahogany, true);
        // Wide open entrance facing North (+Z world = -Z local)
        Prim(PrimitiveType.Cube, "FrontL", c, new Vector3(-8.0f, ch * 0.5f, -cd * 0.5f), new Vector3(8.0f, ch, 0.5f), mMahogany, true);
        Prim(PrimitiveType.Cube, "FrontR", c, new Vector3(8.0f, ch * 0.5f, -cd * 0.5f), new Vector3(8.0f, ch, 0.5f), mMahogany, true);
        Prim(PrimitiveType.Cube, "FrontTop", c, new Vector3(0f, ch - 0.9f, -cd * 0.5f), new Vector3(8.4f, 1.8f, 0.5f), mMahogany, true);
        Prim(PrimitiveType.Cube, "TrimFront", c, new Vector3(0f, ch - 0.1f, -cd * 0.5f - 0.35f), new Vector3(cw + 0.6f, 0.25f, 0.25f), mNeonGold);
        Prim(PrimitiveType.Cube, "TrimPinkL", c, new Vector3(-4.2f, 2.2f, -cd * 0.5f - 0.32f), new Vector3(0.18f, 4.4f, 0.18f), mNeonPink);
        Prim(PrimitiveType.Cube, "TrimPinkR", c, new Vector3(4.2f, 2.2f, -cd * 0.5f - 0.32f), new Vector3(0.18f, 4.4f, 0.18f), mNeonPink);
        BuildSign("CasinoMarquee", c, new Vector3(0f, ch + 1.35f, -cd * 0.5f - 0.25f),
            "★ NILE GOLD CASINO ★\nSLOTS • ROULETTE • BLACKJACK", Palette.ShadowDark, mPalaceGold, new Vector3(13.5f, 2.1f, 0.38f), 0f);

        // Warm golden + magenta lounge pendant lights inside
        AddLamp(c, new Vector3(-5.8f, ch - 0.8f, 0f), Palette.Hex("#FFD88A"), 24f, 18f);
        AddLamp(c, new Vector3(5.8f, ch - 0.8f, 0f), Palette.Hex("#FF78BE"), 20f, 18f);
        AddLamp(c, new Vector3(0f, ch - 0.8f, -2.5f), Palette.Hex("#FFD88A"), 20f, 16f);

        // Red carpet entry runner
        Prim(PrimitiveType.Cube, "EntryRunner", c, new Vector3(0f, 0.11f, -5.0f), new Vector3(4.0f, 0.02f, 8.2f), mRed);

        // ---- 1) PHARAOH SLOTS (West wall — 2 flashy machines!) ----
        var slotsStation = new GameObject("CasinoSlotsStation").transform; slotsStation.SetParent(c, false);
        slotsStation.localPosition = new Vector3(-9.2f, 0.1f, -0.5f);
        slotsStation.localRotation = Quaternion.Euler(0f, 90f, 0f);
        foreach (float ox in new[] { -1.35f, 1.35f })
        {
            var m = new GameObject($"SlotMachine_{ox}").transform; m.SetParent(slotsStation, false);
            m.localPosition = new Vector3(ox, 0f, 0f);
            Prim(PrimitiveType.Cube, "Cab", m, new Vector3(0f, 1.05f, 0f), new Vector3(1.15f, 2.1f, 0.88f), mRed, true);
            Prim(PrimitiveType.Cube, "Trim", m, new Vector3(0f, 1.05f, 0.45f), new Vector3(1.22f, 2.16f, 0.06f), mPalaceGold);
            Prim(PrimitiveType.Cube, "Screen", m, new Vector3(0f, 1.35f, 0.49f), new Vector3(0.92f, 0.62f, 0.04f), mBlack);
            Prim(PrimitiveType.Cube, "Reel1", m, new Vector3(-0.26f, 1.35f, 0.52f), new Vector3(0.22f, 0.44f, 0.03f), mWhite);
            Prim(PrimitiveType.Cube, "Reel2", m, new Vector3(0f, 1.35f, 0.52f), new Vector3(0.22f, 0.44f, 0.03f), mWhite);
            Prim(PrimitiveType.Cube, "Reel3", m, new Vector3(0.26f, 1.35f, 0.52f), new Vector3(0.22f, 0.44f, 0.03f), mWhite);
            Prim(PrimitiveType.Cylinder, "Topper", m, new Vector3(0f, 2.25f, 0f), new Vector3(0.42f, 0.16f, 0.42f), mNeonGold);
            Prim(PrimitiveType.Cylinder, "LeverArm", m, new Vector3(0.68f, 1.25f, 0.05f), new Vector3(0.06f, 0.45f, 0.06f), mSparkCanSilver).transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
            Prim(PrimitiveType.Sphere, "LeverKnob", m, new Vector3(0.68f, 1.66f, 0.22f), Vector3.one * 0.16f, mNeonPink);
        }
        BuildSign("SlotsTag", slotsStation, new Vector3(0f, 3.0f, 0f), "PHARAOH SLOTS", Palette.ShadowDark, mGold, new Vector3(2.8f, 0.56f, 0.14f), 180f);
        var stSlots = slotsStation.gameObject.AddComponent<CairoCasinoStation>();
        stSlots.gameKind = CasinoGameKind.Slots; stSlots.stationLabel = "PHARAOH SLOTS"; stSlots.interactRadius = 3.8f;

        // ---- 2) CAIRO ROULETTE TABLE (East side!) ----
        var roul = new GameObject("CasinoRouletteTable").transform; roul.SetParent(c, false);
        roul.localPosition = new Vector3(5.6f, 0.1f, -0.5f);
        Prim(PrimitiveType.Cube, "Base", roul, new Vector3(0f, 0.46f, 0f), new Vector3(2.8f, 0.88f, 4.4f), mMahogany, true);
        Prim(PrimitiveType.Cube, "Felt", roul, new Vector3(0f, 0.94f, 0f), new Vector3(2.45f, 0.08f, 4.05f), mFelt);
        Prim(PrimitiveType.Cylinder, "WheelOuter", roul, new Vector3(0f, 1.06f, 1.1f), new Vector3(1.55f, 0.12f, 1.55f), mPalaceGold);
        Prim(PrimitiveType.Cylinder, "WheelInner", roul, new Vector3(0f, 1.12f, 1.1f), new Vector3(1.22f, 0.10f, 1.22f), mBlack);
        Prim(PrimitiveType.Cylinder, "WheelHub", roul, new Vector3(0f, 1.20f, 1.1f), new Vector3(0.28f, 0.10f, 0.28f), mPalaceGold);
        Prim(PrimitiveType.Sphere, "Ball", roul, new Vector3(0.45f, 1.22f, 1.1f), Vector3.one * 0.09f, mWhite);
        // Chip stacks on felt
        Prim(PrimitiveType.Cylinder, "ChipR", roul, new Vector3(-0.6f, 1.04f, -0.8f), new Vector3(0.20f, 0.08f, 0.20f), mRed);
        Prim(PrimitiveType.Cylinder, "ChipG", roul, new Vector3(0.2f, 1.04f, -1.1f), new Vector3(0.20f, 0.06f, 0.20f), mGold);
        Prim(PrimitiveType.Cylinder, "ChipB", roul, new Vector3(0.6f, 1.04f, -0.4f), new Vector3(0.20f, 0.10f, 0.20f), mBlue);
        BuildSign("RouletteTag", roul, new Vector3(0f, 2.75f, 0f), "CAIRO ROULETTE", Color.white, mAwningRed, new Vector3(3.0f, 0.56f, 0.14f), 0f);
        var stRoul = roul.gameObject.AddComponent<CairoCasinoStation>();
        stRoul.gameKind = CasinoGameKind.Roulette; stRoul.stationLabel = "CAIRO ROULETTE"; stRoul.interactRadius = 4.2f;

        // ---- 3) BLACKJACK 21 TABLE (Center-Back w/ suave Dealer!) ----
        var bj = new GameObject("CasinoBlackjackTable").transform; bj.SetParent(c, false);
        bj.localPosition = new Vector3(-0.8f, 0.1f, 3.8f);
        Prim(PrimitiveType.Cube, "Base", bj, new Vector3(0f, 0.46f, 0f), new Vector3(4.2f, 0.88f, 2.2f), mMahogany, true);
        Prim(PrimitiveType.Cube, "Felt", bj, new Vector3(0f, 0.94f, 0f), new Vector3(3.85f, 0.08f, 1.85f), mFelt);
        Prim(PrimitiveType.Cube, "Card1", bj, new Vector3(-0.35f, 1.00f, -0.35f), new Vector3(0.22f, 0.02f, 0.30f), mWhite);
        Prim(PrimitiveType.Cube, "Card2", bj, new Vector3(0.0f, 1.00f, -0.32f), new Vector3(0.22f, 0.02f, 0.30f), mWhite);
        Prim(PrimitiveType.Cube, "DealerCard", bj, new Vector3(-0.15f, 1.00f, 0.35f), new Vector3(0.22f, 0.02f, 0.30f), mRed);
        Prim(PrimitiveType.Cylinder, "Chips", bj, new Vector3(0.95f, 1.05f, -0.25f), new Vector3(0.22f, 0.09f, 0.22f), mGold);
        SpawnEgyptianNPC(bj, "BlackjackDealer", new Vector3(0f, 0f, 1.85f), 180f, "Suit", Palette.Hex("#1A2233"), keffiyeh: false, wave: true);
        BuildSign("BjTag", bj, new Vector3(0f, 2.95f, 0f), "BLACKJACK 21", Palette.ShadowDark, mAwningGold, new Vector3(2.8f, 0.56f, 0.14f), 0f);
        var stBj = bj.gameObject.AddComponent<CairoCasinoStation>();
        stBj.gameKind = CasinoGameKind.Blackjack; stBj.stationLabel = "BLACKJACK 21"; stBj.interactRadius = 4.2f;

        // Small VIP Lounge Drink Bar (East-back corner w/ ruby Schweppes + icy glass!)
        Prim(PrimitiveType.Cube, "BarCounter", c, new Vector3(8.8f, 0.56f, 6.2f), new Vector3(4.8f, 1.08f, 1.2f), mMahogany, true);
        Prim(PrimitiveType.Cube, "BarTop", c, new Vector3(8.8f, 1.14f, 6.2f), new Vector3(5.0f, 0.10f, 1.35f), mCreamTable);
        BuildSchweppesBottle(c, "BarSchweppes", new Vector3(8.0f, 1.19f, 6.2f), 1.05f);
        BuildSparklingCan(c, "BarSparkling", new Vector3(8.6f, 1.19f, 6.2f), 1.05f);
        SpawnEgyptianNPC(c, "CasinoPatron1", new Vector3(3.0f, 0.1f, 0.6f), -90f, "Casual_2", Palette.Hex("#2F8A6B"), keffiyeh: false, wave: false);
        SpawnEgyptianNPC(c, "CasinoPatron2", new Vector3(-6.2f, 0.1f, 3.6f), 90f, "Female_Casual", Palette.Hex("#9B5DE5"), keffiyeh: false, wave: false);
    }

    private static void BuildTerraceMezeSet(Transform p, string name, Vector3 pos)
    {
        var grp = new GameObject(name).transform; grp.SetParent(p, false); grp.localPosition = pos;
        // Round cream marble table on dark metal pedestal
        Prim(PrimitiveType.Cylinder, "Base", grp, new Vector3(0f, 0.04f, 0f), new Vector3(0.85f, 0.04f, 0.85f), mBlack);
        Prim(PrimitiveType.Cylinder, "Stem", grp, new Vector3(0f, 0.42f, 0f), new Vector3(0.10f, 0.38f, 0.10f), mBlack, true);
        Prim(PrimitiveType.Cylinder, "MarbleTop", grp, new Vector3(0f, 0.80f, 0f), new Vector3(1.85f, 0.05f, 1.85f), mCreamTable, true);

        // Small brown terracotta meze bowls on table (salad, hummus, tomato/cucumber, falafel)
        Material[] foods = { mFoodSalad, mFoodHummus, mFoodTomato, mFoodMolokhia };
        Vector3[] bPos =
        {
            new Vector3(-0.36f, 0.86f, 0.22f), new Vector3(0.32f, 0.86f, 0.28f),
            new Vector3(-0.22f, 0.86f, -0.34f), new Vector3(0.36f, 0.86f, -0.18f),
        };
        for (int i = 0; i < bPos.Length; i++)
        {
            Prim(PrimitiveType.Cylinder, $"Bowl_{i}", grp, bPos[i], new Vector3(0.34f, 0.04f, 0.34f), mClayBowl);
            Prim(PrimitiveType.Cylinder, $"Food_{i}", grp, bPos[i] + new Vector3(0f, 0.035f, 0f), new Vector3(0.28f, 0.02f, 0.28f), foods[i]);
        }

        // 2 Black woven-frame patio chairs facing each other & the Pyramid view
        float[] cAngles = { -65f, 115f };
        for (int i = 0; i < cAngles.Length; i++)
        {
            float rad = cAngles[i] * Mathf.Deg2Rad;
            var ch = new GameObject($"PatioChair_{i}").transform; ch.SetParent(grp, false);
            ch.localPosition = new Vector3(Mathf.Sin(rad) * 1.45f, 0f, Mathf.Cos(rad) * 1.45f);
            ch.localRotation = Quaternion.Euler(0f, cAngles[i] + 180f, 0f);
            Prim(PrimitiveType.Cube, "Seat", ch, new Vector3(0f, 0.45f, 0f), new Vector3(0.62f, 0.06f, 0.58f), mBlack, true);
            Prim(PrimitiveType.Cube, "Back", ch, new Vector3(0f, 0.78f, -0.26f), new Vector3(0.64f, 0.62f, 0.07f), mBlack);
            Prim(PrimitiveType.Cube, "ArmL", ch, new Vector3(-0.30f, 0.64f, 0f), new Vector3(0.06f, 0.05f, 0.56f), mBlack);
            Prim(PrimitiveType.Cube, "ArmR", ch, new Vector3(0.30f, 0.64f, 0f), new Vector3(0.06f, 0.05f, 0.56f), mBlack);
            for (int lx = -1; lx <= 1; lx += 2)
                for (int lz = -1; lz <= 1; lz += 2)
                    Prim(PrimitiveType.Cylinder, "Leg", ch, new Vector3(lx * 0.25f, 0.22f, lz * 0.23f), new Vector3(0.04f, 0.22f, 0.04f), mBlack);
        }
    }

    private static GameObject BuildWalkInStore(
        Transform p, string name, Vector3 pos, float yaw,
        float w, float d, Material awning, string signTitle, string clerkModel, Color clerkRobe,
        bool addKeffiyeh, CairoStopKind? storyKind = null, string prompt = null, bool skipDefaultClerk = false)
    {
        // Local -Z is the WIDE OPEN front doorway facing the street!
        var st = new GameObject(name).transform; st.SetParent(p, false);
        st.position = pos; st.rotation = Quaternion.Euler(0f, yaw, 0f);

        float h = 4.6f;
        Prim(PrimitiveType.Cube, "Floor", st, new Vector3(0f, 0.04f, 0f), new Vector3(w, 0.08f, d), mPlazaTile, true);
        Prim(PrimitiveType.Cube, "Ceil", st, new Vector3(0f, h, 0f), new Vector3(w + 0.4f, 0.36f, d + 0.4f), mStone, true);
        Prim(PrimitiveType.Cube, "BackWall", st, new Vector3(0f, h * 0.5f, d * 0.5f), new Vector3(w, h, 0.45f), mHotelWall, true);
        Prim(PrimitiveType.Cube, "SideL", st, new Vector3(-w * 0.5f, h * 0.5f, 0f), new Vector3(0.45f, h, d), mHotelWall, true);
        Prim(PrimitiveType.Cube, "SideR", st, new Vector3(w * 0.5f, h * 0.5f, 0f), new Vector3(0.45f, h, d), mHotelWall, true);
        Prim(PrimitiveType.Cube, "Awning", st, new Vector3(0f, h - 0.5f, -d * 0.5f - 1.1f), new Vector3(w + 0.6f, 0.25f, 2.4f), awning);
        Prim(PrimitiveType.Cube, "PilL", st, new Vector3(-w * 0.48f, h * 0.46f, -d * 0.5f), new Vector3(0.45f, h - 0.3f, 0.45f), mPalaceGold, true);
        Prim(PrimitiveType.Cube, "PilR", st, new Vector3(w * 0.48f, h * 0.46f, -d * 0.5f), new Vector3(0.45f, h - 0.3f, 0.45f), mPalaceGold, true);
        BuildSign($"Sign_{name}", st, new Vector3(0f, h + 1.0f, -d * 0.5f - 0.1f), signTitle, Color.white, awning, new Vector3(Mathf.Min(w, 9.2f), 1.45f, 0.25f), 0f);
        AddLamp(st, new Vector3(0f, h - 0.8f, 0f), Palette.Hex("#FFEAC2"), 18f, 16f);

        // Counter + Stocked Rear Shelf + Egyptian Clerk standing cleanly behind counter!
        Prim(PrimitiveType.Cube, "Counter", st, new Vector3(0f, 0.55f, d * 0.14f), new Vector3(w * 0.52f, 1.05f, 1.0f), mWood, true);
        Prim(PrimitiveType.Cube, "CounterTop", st, new Vector3(0f, 1.12f, d * 0.14f), new Vector3(w * 0.54f, 0.12f, 1.08f), mMarbleWhite);
        BuildStockedShelf(st, new Vector3(0f, 0.08f, d * 0.42f), w * 0.72f, awning);
        if (!skipDefaultClerk)
            SpawnEgyptianNPC(st, $"Clerk_{name}", new Vector3(0f, 0.08f, d * 0.28f), 180f, clerkModel, clerkRobe, keffiyeh: addKeffiyeh, wave: true);

        if (storyKind.HasValue)
        {
            var cs = st.gameObject.AddComponent<CairoStoryStop>();
            cs.stopKind = storyKind.Value;
            cs.promptLabel = prompt ?? $"[E] TALK TO CLERK";
            cs.interactRadius = Mathf.Max(w, d) * 0.75f;
        }
        return st.gameObject;
    }

    private static void BuildStockedShelf(Transform p, Vector3 pos, float width, Material accent)
    {
        var sh = new GameObject("StockedShelf").transform; sh.SetParent(p, false); sh.localPosition = pos;
        Prim(PrimitiveType.Cube, "Back", sh, new Vector3(0f, 1.4f, 0.22f), new Vector3(width, 2.8f, 0.1f), mWood);
        for (int r = 0; r < 3; r++)
        {
            float sy = 0.65f + r * 0.78f;
            Prim(PrimitiveType.Cube, $"Board_{r}", sh, new Vector3(0f, sy, 0f), new Vector3(width, 0.07f, 0.5f), mMarbleWhite);
            int items = Mathf.Max(4, Mathf.FloorToInt(width / 0.85f));
            for (int i = 0; i < items; i++)
            {
                float ix = -width * 0.42f + (i / (float)(items - 1)) * (width * 0.84f);
                var m = (i + r) % 3 == 0 ? mGold : ((i + r) % 3 == 1 ? accent : mTeal);
                Prim(PrimitiveType.Cylinder, "Jar", sh, new Vector3(ix, sy + 0.22f, 0f), new Vector3(0.24f, 0.18f, 0.24f), m);
            }
        }
    }

    private static void BuildSchweppesBottle(Transform p, string name, Vector3 localPos, float scale = 1f)
    {
        // Tall contoured 1L Egyptian ruby-red Schweppes plastic bottle w/ pink-yellow wrap label & YELLOW cap!
        var b = new GameObject(name).transform; b.SetParent(p, false); b.localPosition = localPos; b.localScale = Vector3.one * scale;
        Prim(PrimitiveType.Cylinder, "BaseRim", b, new Vector3(0f, 0.025f, 0f), new Vector3(0.118f, 0.025f, 0.118f), mSchGlass);
        Prim(PrimitiveType.Cylinder, "LowerBody", b, new Vector3(0f, 0.085f, 0f), new Vector3(0.112f, 0.055f, 0.112f), mSchGlass);
        Prim(PrimitiveType.Cylinder, "Waist", b, new Vector3(0f, 0.155f, 0f), new Vector3(0.108f, 0.045f, 0.108f), mSchGlass);
        Prim(PrimitiveType.Cylinder, "Label", b, new Vector3(0f, 0.150f, 0f), new Vector3(0.116f, 0.064f, 0.116f), mSchLabel);
        Prim(PrimitiveType.Cylinder, "UpperBody", b, new Vector3(0f, 0.228f, 0f), new Vector3(0.113f, 0.036f, 0.113f), mSchGlass);
        Prim(PrimitiveType.Sphere, "Shoulder", b, new Vector3(0f, 0.268f, 0f), new Vector3(0.112f, 0.095f, 0.112f), mSchGlass);
        Prim(PrimitiveType.Cylinder, "Neck", b, new Vector3(0f, 0.348f, 0f), new Vector3(0.052f, 0.052f, 0.052f), mSchNeck);
        Prim(PrimitiveType.Cylinder, "NeckRing", b, new Vector3(0f, 0.382f, 0f), new Vector3(0.058f, 0.008f, 0.058f), mSchCap);
        Prim(PrimitiveType.Cylinder, "Cap", b, new Vector3(0f, 0.405f, 0f), new Vector3(0.050f, 0.024f, 0.050f), mSchCap);
    }

    private static void BuildSparklingCan(Transform p, string name, Vector3 localPos, float scale = 1f)
    {
        // Slim tall metallic blue-and-silver sparkling soda can (matched to Peter's restaurant photo!)
        var c = new GameObject(name).transform; c.SetParent(p, false); c.localPosition = localPos; c.localScale = Vector3.one * scale;
        Prim(PrimitiveType.Cylinder, "BotRim", c, new Vector3(0f, 0.012f, 0f), new Vector3(0.072f, 0.012f, 0.072f), mSparkCanSilver);
        Prim(PrimitiveType.Cylinder, "BodyBlue", c, new Vector3(0f, 0.115f, 0f), new Vector3(0.076f, 0.096f, 0.076f), mSparkCanBlue);
        Prim(PrimitiveType.Cylinder, "SilverStripe", c, new Vector3(0f, 0.115f, 0f), new Vector3(0.078f, 0.022f, 0.078f), mSparkCanSilver);
        Prim(PrimitiveType.Cylinder, "SilverLabel", c, new Vector3(0f, 0.175f, 0f), new Vector3(0.0775f, 0.014f, 0.0775f), mSparkCanSilver);
        Prim(PrimitiveType.Cylinder, "TopRim", c, new Vector3(0f, 0.218f, 0f), new Vector3(0.072f, 0.014f, 0.072f), mSparkCanSilver);
        Prim(PrimitiveType.Cube, "PullTab", c, new Vector3(0f, 0.233f, 0f), new Vector3(0.024f, 0.006f, 0.036f), mSparkCanSilver);
    }

    private static GameObject BuildLaysBag(Transform p, string name, Vector3 localPos, bool paprika, float scale = 1f)
    {
        GameObject g;
        if (laysBagMesh != null)
        {
            g = new GameObject(name); g.transform.SetParent(p, false); g.transform.localPosition = localPos;
            g.transform.localScale = Vector3.one * scale;
            g.AddComponent<MeshFilter>().sharedMesh = laysBagMesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = paprika ? mLaysRed : mLaysYellow;
        }
        else
        {
            g = Prim(PrimitiveType.Cube, name, p, localPos, new Vector3(0.28f, 0.36f, 0.11f) * scale, paprika ? mLaysRed : mLaysYellow);
        }
        return g;
    }

    private static void BuildBlockSW_MiniMartAndShisha(Transform w)
    {
        var blk = new GameObject("BlockSW_MiniMartQuarter").transform; blk.SetParent(w, false);

        // 1. GIZA MINI-MART 24/7 facing East onto Al Mansoureya Rd (-28, 0, 30)
        var mm = BuildWalkInStore(blk, "GizaMiniMart", new Vector3(-28f, 0f, 30f), -90f, 14f, 12f, mAwningGold,
            "GIZA MINI-MART 24/7\nSCHWEPPES & LAY'S!", "Casual_2", Palette.Hex("#1E8A8A"), addKeffiyeh: true).transform;
        // Branded Schweppes fridge + Lay's rack + real Asset Store shop shelf
        var sch = Prim(PrimitiveType.Cube, "SchweppesFridge", mm, new Vector3(-5.0f, 1.4f, 1.5f), new Vector3(1.2f, 2.8f, 2.4f), mBlack, true);
        for (int r = 0; r < 3; r++)
            for (int c = 0; c < 3; c++)
                BuildSchweppesBottle(mm, $"Sch_{r}_{c}", new Vector3(-4.2f, 0.65f + r * 0.72f, 0.8f + c * 0.65f), 1.35f);
        sch.AddComponent<CairoStoreShelf>().snackKind = CairoSnackKind.Schweppes;
        BuildSign("SchTag", mm, new Vector3(-4.2f, 3.2f, 1.5f), "SCHWEPPES [E] $2", Palette.ShadowDark, mGold, new Vector3(2.8f, 0.75f, 0.16f), -90f);

        var lays = Prim(PrimitiveType.Cube, "LaysRack", mm, new Vector3(5.0f, 1.3f, 1.5f), new Vector3(1.2f, 2.6f, 2.4f), mRed, true);
        for (int r = 0; r < 3; r++)
            for (int c = 0; c < 3; c++)
                BuildLaysBag(mm, $"Lays_{r}_{c}", new Vector3(4.2f, 0.75f + r * 0.65f, 0.8f + c * 0.65f), c == 1, 1.25f).transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        lays.AddComponent<CairoStoreShelf>().snackKind = CairoSnackKind.Lays;
        BuildSign("LaysTag", mm, new Vector3(4.2f, 3.1f, 1.5f), "LAY'S [E] $2", Palette.AccentGold, mRed, new Vector3(2.8f, 0.75f, 0.16f), 90f);
        SpawnAsset("Assets/Polygon zombie package/Supermarket prefab/shop shelf prefab.prefab", mm, mm.position + new Vector3(-1.5f, 0.08f, -1.8f), 0f, 1.15f, addBoxCollider: true);

        // 2. Side-street store: SOUQ RUG & LANTERN SHOP facing West onto Bazaar Souq Ln (-54, 0, 32)
        BuildWalkInStore(blk, "RugShop", new Vector3(-54f, 0f, 32f), 90f, 12f, 10f, mAwningRed,
            "SOUQ RUGS & LANTERNS\nHANDMADE EGYPT", "Casual_2", Palette.Hex("#9B3328"), addKeffiyeh: true);

        // 3. Interactive Shisha Lounge courtyard on the south edge (Hotel Blvd)
        BuildHookahLounge(blk, new Vector3(-40f, 0f, 12f));
        // Fix Desert_Village_House_1 & House_3 inside blocks cleanly clear of side-street road curbs!
        SpawnAsset("Assets/Desert_Village_LowPoly_HDRP/Prefabs/Desert_Village_House_1.prefab", blk, new Vector3(-46f, 0.04f, 48f), 90f, 1.15f, addBoxCollider: true);
    }

    private static void BuildBlockSE_PerfumeCigBakery(Transform w)
    {
        var blk = new GameObject("BlockSE_PerfumeCigQuarter").transform; blk.SetParent(w, false);

        // 1. SUPA'S CIGARETTE SHOP facing West onto Al Mansoureya Rd (26, 0, 24)
        var cigShop = BuildWalkInStore(blk, "CigShop", new Vector3(26f, 0f, 24f), 90f, 11f, 10f, mAwningRed,
            "SUPA'S CIGS [E]\n$10 SCAM? (2 ZILLA!)", "Casual_2", Palette.Hex("#C24A2E"), addKeffiyeh: false,
            CairoStopKind.CigShop, "[E] SUPA'S CIG SHOP ($10 SCAM?)", skipDefaultClerk: true);
        CharacterRigBuilder.BuildSupaNPC(cigShop.transform, "Clerk_Supa_CigShop", new Vector3(0f, 0.08f, 2.8f), 180f);
        AddLamp(cigShop.transform, new Vector3(0f, 2.6f, 0.4f), Palette.Hex("#FFF2D8"), 16f, 20f);

        // 2. PERFUMES FOR SIRI facing North onto Market Cross Rd (34, 0, 48)
        BuildWalkInStore(blk, "PerfumeShop", new Vector3(34f, 0f, 48f), 180f, 12f, 10f, mAwningPurple,
            "PERFUMES FOR SIRI [E]\n$30 -> $0 BROKE!", "Casual_2", Palette.Hex("#6C3B8E"), addKeffiyeh: true,
            CairoStopKind.PerfumeStall, "[E] BUY PERFUMES FOR SIRI");

        // 3. Side-street store: DESERT BAKERY & FALAFEL facing East onto Taxi & Exchange St (54, 0, 32)
        BuildWalkInStore(blk, "DesertBakery", new Vector3(54f, 0f, 32f), -90f, 12f, 10f, mAwningOrange,
            "DESERT BAKERY\nFRESH PITA & FALAFEL", "Beach", Palette.Hex("#E3B25C"), addKeffiyeh: true);

        SpawnAsset("Assets/Desert_Village_LowPoly_HDRP/Prefabs/Desert_Village_House_2.prefab", blk, new Vector3(44f, 0.02f, 18f), 0f, 1.2f, addBoxCollider: true);
    }

    private static void BuildBlockNW_DinnerSpiceIceCream(Transform w)
    {
        var blk = new GameObject("BlockNW_DinnerSpiceBazaar").transform; blk.SetParent(w, false);

        // 1. FANCY CAIRO RESTAURANT (wood slats, glowing brass pendants, mahogany tables, blue sparkling cans & icy glasses!)
        var fancy = BuildWalkInStore(blk, "FancyRestaurant", new Vector3(-28f, 0f, 102f), -90f, 14f, 12f, mAwningTeal,
            "LUXURY BISTRO [E]\nFREE PITA & SPARKLING H2O", "Suit", Palette.Hex("#1E6B6B"), addKeffiyeh: false,
            CairoStopKind.Restaurant, "[E] EAT DINNER (PITA + SPARKLING H2O)").transform;

        // Vertical warm wood-slat accent wall panels inside the luxury restaurant
        for (float wx = -6.2f; wx <= 6.2f; wx += 0.65f)
            Prim(PrimitiveType.Cube, "WoodSlatB", fancy, new Vector3(wx, 2.3f, 5.65f), new Vector3(0.32f, 4.3f, 0.16f), mWoodSlat);
        for (float wz = -4.5f; wz <= 4.5f; wz += 0.72f)
        {
            Prim(PrimitiveType.Cube, "WoodSlatL", fancy, new Vector3(-6.68f, 2.3f, wz), new Vector3(0.14f, 4.3f, 0.32f), mWoodSlat);
            Prim(PrimitiveType.Cube, "WoodSlatR", fancy, new Vector3(6.68f, 2.3f, wz), new Vector3(0.14f, 4.3f, 0.32f), mWoodSlat);
        }

        // Hanging brass pendant lamps glowing softly over the mahogany tables
        Vector3[] luxTables = { new Vector3(-3.6f, 0f, -2.4f), new Vector3(3.6f, 0f, -2.4f), new Vector3(-3.6f, 0f, 0.4f) };
        for (int i = 0; i < luxTables.Length; i++)
        {
            var lp = luxTables[i];
            Prim(PrimitiveType.Cylinder, $"LampCord_{i}", fancy, new Vector3(lp.x, 3.65f, lp.z), new Vector3(0.03f, 0.85f, 0.03f), mBlack);
            Prim(PrimitiveType.Cylinder, $"LampShade_{i}", fancy, new Vector3(lp.x, 2.75f, lp.z), new Vector3(0.46f, 0.24f, 0.46f), mBrassLamp);
            AddLamp(fancy, new Vector3(lp.x, 2.55f, lp.z), Palette.Hex("#FFD88A"), 12f, 10f);

            // Dark varnished mahogany table + chairs
            var tbl = new GameObject($"LuxTable_{i}").transform; tbl.SetParent(fancy, false); tbl.localPosition = lp;
            Prim(PrimitiveType.Cube, "Top", tbl, new Vector3(0f, 0.78f, 0f), new Vector3(2.0f, 0.09f, 1.2f), mMahogany, true);
            Prim(PrimitiveType.Cylinder, "Ped", tbl, new Vector3(0f, 0.39f, 0f), new Vector3(0.22f, 0.38f, 0.22f), mBlack);
            Prim(PrimitiveType.Cube, "ChairL", tbl, new Vector3(-0.95f, 0.44f, 0f), new Vector3(0.46f, 0.06f, 0.48f), mMahogany, true);
            Prim(PrimitiveType.Cube, "ChairLBack", tbl, new Vector3(-1.16f, 0.76f, 0f), new Vector3(0.06f, 0.58f, 0.48f), mMahogany);
            Prim(PrimitiveType.Cube, "ChairR", tbl, new Vector3(0.95f, 0.44f, 0f), new Vector3(0.46f, 0.06f, 0.48f), mMahogany, true);
            Prim(PrimitiveType.Cube, "ChairRBack", tbl, new Vector3(1.16f, 0.76f, 0f), new Vector3(0.06f, 0.58f, 0.48f), mMahogany);
            foreach (float sx in new[] { -0.95f, 0.95f })
                for (int lx = -1; lx <= 1; lx += 2)
                    for (int lz = -1; lz <= 1; lz += 2)
                        Prim(PrimitiveType.Cube, "ChairLeg", tbl, new Vector3(sx + lx * 0.18f, 0.22f, lz * 0.19f), new Vector3(0.05f, 0.44f, 0.05f), mMahogany);

            // Wicker pita basket + slim blue sparkling water can + clear glass filled with ice!
            Prim(PrimitiveType.Cylinder, "WickerBasket", tbl, new Vector3(-0.48f, 0.88f, 0.16f), new Vector3(0.42f, 0.07f, 0.34f), mWicker);
            Prim(PrimitiveType.Cylinder, "Pita", tbl, new Vector3(-0.48f, 0.94f, 0.16f), new Vector3(0.32f, 0.02f, 0.26f), mPitaBread);
            BuildSparklingCan(tbl, "SparklingCan", new Vector3(0.34f, 0.82f, 0.08f), 1.05f);
            Prim(PrimitiveType.Cylinder, "IceGlass", tbl, new Vector3(0.04f, 0.95f, -0.18f), new Vector3(0.11f, 0.13f, 0.11f), mGlassClear);
            Prim(PrimitiveType.Cube, "IceCube1", tbl, new Vector3(0.03f, 0.98f, -0.18f), Vector3.one * 0.045f, mWhite);
            Prim(PrimitiveType.Cube, "IceCube2", tbl, new Vector3(0.05f, 0.92f, -0.17f), Vector3.one * 0.04f, mIceBlue);
        }
        SpawnEgyptianNPC(fancy, "LuxDiner_A", new Vector3(-4.8f, 0.08f, -2.4f), 90f, "Adventurer", Palette.Hex("#365C8C"), keffiyeh: false, wave: false);
        SpawnEgyptianNPC(fancy, "LuxDiner_B", new Vector3(4.8f, 0.08f, -2.4f), -90f, "Female_Casual", Palette.Hex("#8B3A5E"), keffiyeh: false, wave: false);

        // 2. Side-street store: SPICE & SOUVENIR MERCHANT facing West onto Bazaar Souq Ln (-54, 0, 104)
        BuildWalkInStore(blk, "SpiceMerchant", new Vector3(-54f, 0f, 104f), 90f, 12f, 10f, mAwningOrange,
            "CAIRO SPICE SOUQ\nSAFFRON • PAPRIKA", "Casual_2", Palette.Hex("#D97A26"), addKeffiyeh: true);

        // 3. ICE CREAM PARLOR (Hashish Paranoia stop!) facing North onto Plateau Gate Rd (-38, 0, 124)
        BuildWalkInStore(blk, "IceCreamParlor", new Vector3(-38f, 0f, 124f), 180f, 12f, 10f, mAwningPurple,
            "ICE CREAM PARLOR [E]\nHASHISH PARANOIA!!", "Female_Casual", Palette.Hex("#E86FA2"), addKeffiyeh: false,
            CairoStopKind.IceCreamParanoia, "[E] ICE CREAM (PARANOIA MODE)");

        SpawnAsset("Assets/Desert_Village_LowPoly_HDRP/Prefabs/Desert_Village_House_3.prefab", blk, new Vector3(-42f, 0.25f, 90f), 180f, 1.25f, addBoxCollider: true);
    }

    private static void BuildBlockNE_ExchangePawnKeffiyeh(Transform w)
    {
        var blk = new GameObject("BlockNE_ExchangePawnDistrict").transform; blk.SetParent(w, false);

        // 1. CAIRO PAWN & LUGGAGE DROP (R.E.P.O. / Lethal Company drop-off!) facing West onto Al Mansoureya Rd (28, 0, 104)
        var pawn = BuildWalkInStore(blk, "CairoPawnShop", new Vector3(28f, 0f, 104f), 90f, 12f, 11f, mAwningGreen,
            "CAIRO PAWN & DROP\nTOSS [G] LOOT FOR USD!", "Casual_2", Palette.Hex("#287D4E"), addKeffiyeh: true).transform;
        var pad = Prim(PrimitiveType.Cylinder, "DropPad", pawn, new Vector3(0f, 0.06f, -3.5f), new Vector3(5.2f, 0.04f, 5.2f), mTeal);
        pad.AddComponent<CairoPawnDropOff>().acceptRadius = 3.8f;
        BuildSign("DropSign", pawn, new Vector3(0f, 2.2f, -3.5f), "DROP LOOT [G] HERE\nINSTANT USD + PATIENCE!", Palette.ShadowDark, mTeal, new Vector3(4.2f, 0.9f, 0.16f), 0f);

        // 2. Side-street store: KEFFIYEH BOUTIQUE facing East onto Taxi & Exchange St (54, 0, 104)
        BuildWalkInStore(blk, "KeffiyehBoutique", new Vector3(54f, 0f, 104f), -90f, 12f, 10f, mAwningGold,
            "ROYAL KEFFIYEH SHOP\nAUTHENTIC SCARVES", "Casual_2", Palette.Hex("#C9A23A"), addKeffiyeh: true);

        // 3. Desert Building V5 framing the NE block!
        SpawnAsset("Assets/Desert Buildings/Prefabs/Desert_Building_V5.prefab", blk, new Vector3(42f, 1.75f, 124f), 180f, 1.15f, addBoxCollider: true);

        // 4. Extra Ground-Floor Baladi Meze corner (moved to SW/Hotel Blvd tower base so zero dupes!)
        // (Keep NE open courtyard nice & roomy around Exchange Vault!)
    }

    private static GameObject BuildInteractiveGreenBus(Transform parent, string name, Vector3 pos, float yaw,
        string routeLabel, string arrivalLine, Vector3 destPos, float destYaw)
    {
        var bus = new GameObject(name).transform; bus.SetParent(parent, false);
        bus.localPosition = pos; bus.localRotation = Quaternion.Euler(0f, yaw, 0f);
        Prim(PrimitiveType.Cube, "BusLower", bus, new Vector3(0f, 1.45f, 0f), new Vector3(2.65f, 2.2f, 9.6f), mBusGreen, true);
        Prim(PrimitiveType.Cube, "BusRearWhite", bus, new Vector3(0f, 1.5f, -4.82f), new Vector3(2.55f, 2.0f, 0.08f), mWhite);
        Prim(PrimitiveType.Cube, "BusFrontWhite", bus, new Vector3(0f, 1.5f, 4.82f), new Vector3(2.55f, 2.0f, 0.08f), mWhite);
        Prim(PrimitiveType.Cube, "BusWindows", bus, new Vector3(0f, 2.05f, 0f), new Vector3(2.70f, 0.85f, 8.8f), mAptWindow);
        Prim(PrimitiveType.Cube, "BusRoofAC", bus, new Vector3(0f, 2.75f, 0.6f), new Vector3(1.5f, 0.42f, 3.4f), mWhite);
        foreach (float wz in new[] { -3.1f, 3.1f })
            foreach (float wx in new[] { -1.28f, 1.28f })
                Prim(PrimitiveType.Cylinder, "BusWheel", bus, new Vector3(wx, 0.52f, wz), new Vector3(1.0f, 0.18f, 1.0f), mBlack).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        BuildSign("BusBackSign", bus, new Vector3(0f, 1.25f, -4.90f), "CAPITAL BUS\nROUTE 122", Palette.ShadowDark, mWhite, new Vector3(2.40f, 0.90f, 0.06f), 0f);
        BuildSign("BusBoardSign", bus, new Vector3(0f, 3.8f, 0f), $"[E] BUS TO\n{routeLabel}", Palette.ShadowDark, mGold, new Vector3(4.2f, 1.05f, 0.18f), 90f);

        var stop = bus.gameObject.AddComponent<CairoBusStop>();
        stop.routeLabel = routeLabel;
        stop.arrivalLine = arrivalLine;
        stop.destinationPos = destPos;
        stop.destinationYaw = destYaw;
        stop.interactRadius = 6.8f;
        return bus.gameObject;
    }

    private static void BuildGroundFloorLuxuryBistro(Transform p, Vector3 pos, float yaw)
    {
        var fancy = BuildWalkInStore(p, "HotelBlvd_LuxuryBistro", pos, yaw, 20f, 12f, mAwningTeal,
            "LUXURY BISTRO\nSPARKLING H2O • STEAK • PITA", "Suit", Palette.Hex("#1E6B6B"), addKeffiyeh: false).transform;
        for (float wx = -9.2f; wx <= 9.2f; wx += 0.75f)
            Prim(PrimitiveType.Cube, "WoodSlatB", fancy, new Vector3(wx, 2.3f, 5.65f), new Vector3(0.32f, 4.3f, 0.16f), mWoodSlat);
        Vector3[] luxTables = { new Vector3(-5.2f, 0f, -2.0f), new Vector3(0f, 0f, -2.0f), new Vector3(5.2f, 0f, -2.0f) };
        for (int i = 0; i < luxTables.Length; i++)
        {
            var lp = luxTables[i];
            Prim(PrimitiveType.Cylinder, $"LampCord_{i}", fancy, new Vector3(lp.x, 3.65f, lp.z), new Vector3(0.03f, 0.85f, 0.03f), mBlack);
            Prim(PrimitiveType.Cylinder, $"LampShade_{i}", fancy, new Vector3(lp.x, 2.75f, lp.z), new Vector3(0.46f, 0.24f, 0.46f), mBrassLamp);
            AddLamp(fancy, new Vector3(lp.x, 2.55f, lp.z), Palette.Hex("#FFD88A"), 14f, 12f);

            var tbl = new GameObject($"LuxTbl_{i}").transform; tbl.SetParent(fancy, false); tbl.localPosition = lp;
            Prim(PrimitiveType.Cube, "Top", tbl, new Vector3(0f, 0.78f, 0f), new Vector3(2.2f, 0.09f, 1.3f), mMahogany, true);
            Prim(PrimitiveType.Cylinder, "Ped", tbl, new Vector3(0f, 0.39f, 0f), new Vector3(0.22f, 0.38f, 0.22f), mBlack);
            foreach (float sx in new[] { -1.0f, 1.0f })
            {
                Prim(PrimitiveType.Cube, "Seat", tbl, new Vector3(sx, 0.44f, 0f), new Vector3(0.46f, 0.06f, 0.48f), mMahogany, true);
                Prim(PrimitiveType.Cube, "Back", tbl, new Vector3(sx + (sx > 0 ? 0.21f : -0.21f), 0.76f, 0f), new Vector3(0.06f, 0.58f, 0.48f), mMahogany);
                for (int lx = -1; lx <= 1; lx += 2)
                    for (int lz = -1; lz <= 1; lz += 2)
                        Prim(PrimitiveType.Cube, "Leg", tbl, new Vector3(sx + lx * 0.18f, 0.22f, lz * 0.19f), new Vector3(0.05f, 0.44f, 0.05f), mMahogany);
            }
            Prim(PrimitiveType.Cylinder, "Wicker", tbl, new Vector3(-0.5f, 0.88f, 0.16f), new Vector3(0.42f, 0.07f, 0.34f), mWicker);
            Prim(PrimitiveType.Cylinder, "Pita", tbl, new Vector3(-0.5f, 0.94f, 0.16f), new Vector3(0.32f, 0.02f, 0.26f), mPitaBread);
            BuildSparklingCan(tbl, "SparkCan", new Vector3(0.36f, 0.82f, 0.08f), 1.05f);
            Prim(PrimitiveType.Cylinder, "IceGlass", tbl, new Vector3(0.04f, 0.95f, -0.18f), new Vector3(0.11f, 0.13f, 0.11f), mGlassClear);
            Prim(PrimitiveType.Cube, "IceCube", tbl, new Vector3(0.04f, 0.96f, -0.18f), Vector3.one * 0.045f, mWhite);
        }
        SpawnEgyptianNPC(fancy, "BistroDiner_A", new Vector3(-6.4f, 0.08f, -2.0f), 90f, "Adventurer", Palette.Hex("#365C8C"), keffiyeh: false, wave: false);
        SpawnEgyptianNPC(fancy, "BistroDiner_B", new Vector3(6.4f, 0.08f, -2.0f), -90f, "Female_Casual", Palette.Hex("#8B3A5E"), keffiyeh: false, wave: false);
    }

    private static void BuildDowntownCairoCenter(Transform w)
    {
        var dt = new GameObject("DowntownCairoCenter").transform; dt.SetParent(w, false);
        dt.position = new Vector3(260f, 0f, 40f);

        // Asphalt plaza slightly raised above Giza desert sand + outer safety walls (120m x 120m playable district!)
        Prim(PrimitiveType.Cube, "PlazaFloor", dt, new Vector3(0f, -0.44f, 0f), new Vector3(120f, 1f, 120f), mRoadMain, true);
        Prim(PrimitiveType.Cube, "WallW", dt, new Vector3(-60f, 2.5f, 0f), new Vector3(2f, 5f, 122f), mStone, true);
        Prim(PrimitiveType.Cube, "WallE", dt, new Vector3(60f, 2.5f, 0f), new Vector3(2f, 5f, 122f), mStone, true);
        Prim(PrimitiveType.Cube, "WallN", dt, new Vector3(0f, 2.5f, 60f), new Vector3(122f, 5f, 2f), mStone, true);
        Prim(PrimitiveType.Cube, "WallS", dt, new Vector3(0f, 2.5f, -60f), new Vector3(122f, 5f, 2f), mStone, true);
        BuildSign("DtBanner", dt, new Vector3(0f, 9f, 56f), "★ DOWNTOWN CAIRO CENTER ★\nSHAWARMA • EXCHANGE • PLAZA", Palette.ShadowDark, mPalaceGold, new Vector3(22f, 2.8f, 0.4f), 0f);

        // Return Green Cairo Bus back to Star View Inn + covered transit shelter!
        BuildInteractiveGreenBus(dt, "DowntownReturnBus", new Vector3(0f, 0.02f, -28f), 90f,
            "GIZA HOTEL (STAR VIEW INN)", "Back at Star View Inn on Hotel Blvd!",
            new Vector3(48f, 0.25f, -8.5f), 180f);
        Prim(PrimitiveType.Cube, "BusShelterRoof", dt, new Vector3(0f, 3.2f, -35f), new Vector3(11f, 0.28f, 4.0f), mMetalPole, true);
        Prim(PrimitiveType.Cube, "BusShelterBack", dt, new Vector3(0f, 1.6f, -36.8f), new Vector3(10.8f, 3.2f, 0.22f), mGlassClear);
        Prim(PrimitiveType.Cube, "BusBench", dt, new Vector3(0f, 0.55f, -35.8f), new Vector3(6.0f, 0.16f, 0.85f), mWood, true);
        BuildSign("BusStopSign", dt, new Vector3(0f, 4.1f, -35f), "CAPITAL BUS 122 STOP\n→ STAR VIEW INN • GIZA", Palette.ShadowDark, mGold, new Vector3(6.2f, 1.05f, 0.22f), 0f);

        // Central Tahrir-style Nile Fountain + Obelisk + soft water mist + surrounding palms!
        Prim(PrimitiveType.Cylinder, "FountainRim", dt, new Vector3(0f, 0.45f, 6f), new Vector3(12f, 0.9f, 12f), mMarbleWhite, true);
        Prim(PrimitiveType.Cylinder, "FountainWater", dt, new Vector3(0f, 0.92f, 6f), new Vector3(10.6f, 0.08f, 10.6f), mIceBlue);
        Prim(PrimitiveType.Cube, "Obelisk", dt, new Vector3(0f, 6.5f, 6f), new Vector3(1.8f, 12f, 1.8f), mPalaceGold, true);
        AddLamp(dt, new Vector3(0f, 12.8f, 6f), Palette.Hex("#FFE094"), 24f, 18f);
        foreach (float px in new[] { -11f, 11f })
            foreach (float pz in new[] { -4f, 16f })
                SpawnAsset("Assets/Low Poly Arabian City Pack/Prefabs/Pieces/Trees/date_tree0.prefab", dt, dt.position + new Vector3(px, 0f, pz), px * 5f, 2.2f);

        // 6 tall Downtown Cairo apartment/office towers framing all sides!
        (Vector3 lp, float yaw, float bw, int fl, bool alt)[] dtTowers =
        {
            (new Vector3(-42f, 0f, -18f), 90f, 24f, 9, false),
            (new Vector3(-42f, 0f, 24f), 90f, 24f, 10, true),
            (new Vector3(42f, 0f, -18f), -90f, 24f, 10, true),
            (new Vector3(42f, 0f, 24f), -90f, 24f, 9, false),
            (new Vector3(-22f, 0f, 44f), 180f, 26f, 9, false),
            (new Vector3(22f, 0f, 44f), 180f, 26f, 10, true),
        };
        foreach (var twd in dtTowers)
        {
            var tw = new GameObject("DtTower").transform; tw.SetParent(dt, false);
            tw.localPosition = twd.lp; tw.localRotation = Quaternion.Euler(0f, twd.yaw, 0f);
            float th = twd.fl * 3.2f;
            Prim(PrimitiveType.Cube, "Body", tw, new Vector3(0f, th * 0.5f, 0f), new Vector3(twd.bw, th, 14f), twd.alt ? mAptConcreteAlt : mAptConcrete, true);
            Prim(PrimitiveType.Cube, "Parapet", tw, new Vector3(0f, th + 0.55f, 0f), new Vector3(twd.bw + 0.3f, 1.1f, 14.3f), mAptConcreteAlt);
            for (int f = 1; f < twd.fl; f++)
            {
                float fy = f * 3.2f + 1.4f;
                for (int c = -2; c <= 2; c++)
                {
                    Prim(PrimitiveType.Cube, "Win", tw, new Vector3(c * 4.2f, fy, 7.06f), new Vector3(2.2f, 1.5f, 0.14f), mAptWindow);
                    if (((f * 5 + c * 3) & 3) == 0)
                        Prim(PrimitiveType.Cube, "AC", tw, new Vector3(c * 4.2f + 1.25f, fy - 0.42f, 7.36f), new Vector3(0.75f, 0.5f, 0.4f), mWhite);
                }
            }
        }

        // Downtown Walk-In Café & Bistro (West plaza)
        BuildGroundFloorLuxuryBistro(dt, dt.position + new Vector3(-24f, 0f, 6f), -90f);

        // ---- DOWNTOWN 3-STOP MINI-QUEST ("The $200 USD Panic" -> +$40 Bonus!) ----
        // 1) Money Changer / Exchange Booth (East plaza)
        var dtEx = BuildWalkInStore(dt, "DowntownExchangeBooth", dt.position + new Vector3(24f, 0f, -8f), 90f, 10f, 9f, mAwningTeal,
            "DOWNTOWN EXCHANGE [E]\nUSD → VOUCHER + $10", "Suit", Palette.Hex("#1E5F6B"), addKeffiyeh: false);
        var ds1 = dtEx.AddComponent<CairoDowntownStop>();
        ds1.stopKind = DowntownStopKind.ExchangeBooth; ds1.promptLabel = "[E] EXCHANGE USD FOR VOUCHER"; ds1.interactRadius = 5.4f;

        // 2) Duty Free Liquor & Cigar Shop (North-West plaza)
        var dtDf = BuildWalkInStore(dt, "DowntownDutyFree", dt.position + new Vector3(-16f, 0f, 30f), 180f, 12f, 9f, mAwningPurple,
            "CAIRO DUTY FREE [E]\n2 BOTTLES / PASSPORT • CIGS", "Casual_2", Palette.Hex("#6C3B8E"), addKeffiyeh: false);
        BuildSchweppesBottle(dtDf.transform, "DfSch", new Vector3(-2.0f, 1.2f, 0.4f), 1.15f);
        BuildSparklingCan(dtDf.transform, "DfCan", new Vector3(2.0f, 1.2f, 0.4f), 1.15f);
        var ds2 = dtDf.AddComponent<CairoDowntownStop>();
        ds2.stopKind = DowntownStopKind.DutyFree; ds2.promptLabel = "[E] CLAIM DUTY FREE HAUL"; ds2.interactRadius = 5.8f;

        // 3) Street Shawarma & Fresh Juice Cart (North-East plaza)
        var dtSh = BuildWalkInStore(dt, "DowntownShawarma", dt.position + new Vector3(16f, 0f, 30f), 180f, 11f, 9f, mAwningOrange,
            "DOWNTOWN SHAWARMA [E]\nFRESH PITA • JUICE • $4", "Beach", Palette.Hex("#C96F24"), addKeffiyeh: true);
        var ds3 = dtSh.AddComponent<CairoDowntownStop>();
        ds3.stopKind = DowntownStopKind.ShawarmaCart; ds3.promptLabel = "[E] EAT DOWNTOWN SHAWARMA"; ds3.interactRadius = 5.6f;

        // Downtown Pawn Drop-Off Stall + 1 Bonus Duty Free Loot Bag ($20!)
        var dtPawn = Prim(PrimitiveType.Cylinder, "DowntownPawnPad", dt, new Vector3(22f, 0.08f, 18f), new Vector3(4.6f, 0.04f, 4.6f), mTeal);
        dtPawn.AddComponent<CairoPawnDropOff>().acceptRadius = 3.8f;
        BuildSign("DtPawnSign", dt, new Vector3(22f, 2.2f, 18f), "DOWNTOWN PAWN [G]\nDROP LOOT FOR USD!", Palette.ShadowDark, mTeal, new Vector3(3.8f, 0.85f, 0.16f), 0f);
        var dfLoot = Prim(PrimitiveType.Cube, "DUTY FREE BAG", dt, new Vector3(-16f, 0.50f, 22f), new Vector3(0.68f, 0.54f, 0.34f), mPurple, true);
        Prim(PrimitiveType.Cube, "DfCrest", dfLoot.transform, new Vector3(0f, 0.04f, 0.52f), new Vector3(0.45f, 0.28f, 0.08f), mPalaceGold);
        Prim(PrimitiveType.Cube, "DfHandle1", dfLoot.transform, new Vector3(0f, 0.68f, 0.32f), new Vector3(0.42f, 0.36f, 0.08f), mWhite);
        Prim(PrimitiveType.Cube, "DfHandle2", dfLoot.transform, new Vector3(0f, 0.68f, -0.32f), new Vector3(0.42f, 0.36f, 0.08f), mWhite);
        var dfGL = dfLoot.AddComponent<GrabbableLoot>();
        dfGL.lootLabel = "DUTY FREE BAG"; dfGL.sellValue = 20;

        // Downtown Treasure Chest ($35 + 2 Schweppes + 2 Lay's!)
        var ch = new GameObject("Chest_DowntownCairo").transform; ch.SetParent(dt, false); ch.localPosition = new Vector3(24f, 0.04f, 6f);
        Prim(PrimitiveType.Cube, "Box", ch, new Vector3(0f, 0.42f, 0f), new Vector3(1.4f, 0.8f, 0.9f), mWood, true);
        var lid = new GameObject("Lid").transform; lid.SetParent(ch, false); lid.localPosition = new Vector3(0f, 0.82f, 0.45f);
        Prim(PrimitiveType.Cube, "LidMesh", lid, new Vector3(0f, 0.14f, -0.45f), new Vector3(1.44f, 0.28f, 0.94f), mGold);
        var gc = ch.gameObject.AddComponent<GizaChest>();
        gc.lidPivot = lid; gc.chestLabel = "DOWNTOWN STASH"; gc.bonusDollars = 35; gc.bonusSchweppes = 2; gc.bonusLays = 2;
        BuildSign("Tag_DtChest", ch, new Vector3(0f, 2.0f, 0f), "DOWNTOWN CHEST [E]\n+$35 USD!", Palette.ShadowDark, mGold, new Vector3(3.2f, 0.82f, 0.16f), 0f);

        // 2 Downtown Street Hustlers (shovable ragdolls!)
        for (int i = 0; i < 2; i++)
        {
            Vector3 pa = dt.position + (i == 0 ? new Vector3(-12f, 0.06f, 18f) : new Vector3(12f, 0.06f, -4f));
            Vector3 pb = dt.position + (i == 0 ? new Vector3(12f, 0.06f, 18f) : new Vector3(-12f, 0.06f, -4f));
            var hg = new GameObject($"DtHustler_{i + 1}"); hg.transform.SetParent(dt, false); hg.transform.position = pa;
            var hTints = new Dictionary<string, Color> { { "Skin", Palette.Hex("#B3794D") }, { "LightBrown", Palette.Hex("#C93A2B") }, { "Red_Dark", Palette.Hex("#B83227") } };
            var hRig = CharacterRigBuilder.SpawnRig(i == 0 ? "Casual_2" : "Beach", hg.transform, 1.0f, hTints, defaultState: "Walk", runThreshold: 5.5f);
            if (hRig != null) CharacterRigBuilder.AttachEgyptianKeffiyeh(hRig, mWhite, mBlack);
            var ai = hg.AddComponent<CairoHustlerAI>();
            ai.pointA = pa; ai.pointB = pb; ai.speed = 3.8f; ai.scamDollars = 4; ai.scamLine = "welcome to Downtown bro! city tax $4!";
            hg.AddComponent<RagdollTrigger>();
        }

        // Streetlamps & locals around the fountain
        foreach (float lx in new[] { -14f, 14f })
            foreach (float lz in new[] { -10f, 22f })
                BuildLampPost(dt, new Vector3(lx, 0f, lz));
        SpawnEgyptianNPC(dt, "DtLocal1", new Vector3(-8f, 0.04f, 12f), 140f, "Casual_2", Palette.Hex("#2F8A6B"), keffiyeh: true, wave: true);
        SpawnEgyptianNPC(dt, "DtLocal2", new Vector3(9f, 0.04f, 14f), -135f, "Female_Casual", Palette.Hex("#9B5DE5"), keffiyeh: false, wave: false);
    }

    private static void BuildBaladiMezeRestaurant(Transform p, Vector3 pos, float yaw)
    {
        var r = BuildWalkInStore(p, "BaladiMezeDiner", pos, yaw, 16f, 10f, mAwningOrange,
            "BALADI MEZE & PITA\nSALAD • HUMMUS • MOLOKHIA", "Casual_2", Palette.Hex("#E8D8B8"), addKeffiyeh: false).transform;

        Vector3[] tbls = { new Vector3(-4.2f, 0f, -1.8f), new Vector3(4.2f, 0f, -1.8f) };
        for (int t = 0; t < tbls.Length; t++)
        {
            var tb = new GameObject($"MezeTable_{t}").transform; tb.SetParent(r, false); tb.localPosition = tbls[t];
            Prim(PrimitiveType.Cube, "Top", tb, new Vector3(0f, 0.76f, 0f), new Vector3(3.2f, 0.08f, 1.6f), mCreamTable, true);
            for (int lx = -1; lx <= 1; lx += 2)
                for (int lz = -1; lz <= 1; lz += 2)
                    Prim(PrimitiveType.Cube, "Leg", tb, new Vector3(lx * 1.4f, 0.37f, lz * 0.62f), new Vector3(0.10f, 0.74f, 0.10f), mWood, true);

            // Dark wooden chairs along both sides
            foreach (float cx in new[] { -0.9f, 0.9f })
            {
                foreach (float cz in new[] { -1.1f, 1.1f })
                {
                    Prim(PrimitiveType.Cube, "Seat", tb, new Vector3(cx, 0.44f, cz), new Vector3(0.46f, 0.06f, 0.46f), mWood, true);
                    Prim(PrimitiveType.Cube, "Back", tb, new Vector3(cx, 0.74f, cz + (cz > 0 ? 0.21f : -0.21f)), new Vector3(0.46f, 0.56f, 0.06f), mWood);
                    for (int lx = -1; lx <= 1; lx += 2)
                        for (int lz = -1; lz <= 1; lz += 2)
                            Prim(PrimitiveType.Cube, "CLeg", tb, new Vector3(cx + lx * 0.18f, 0.22f, cz + lz * 0.18f), new Vector3(0.05f, 0.44f, 0.05f), mWood);
                }
            }

            // Lots of small white plates (tomato salad, hummus, dark roasted eggplant) & brown clay molokhia bowls!
            (float x, float z, bool clay, Material food)[] dishes =
            {
                (-1.1f, -0.35f, false, mFoodTomato), (-0.45f, -0.40f, false, mFoodHummus), (0.20f, -0.32f, true, mFoodMolokhia),
                (-0.95f, 0.32f, true, mFoodMolokhia), (-0.25f, 0.28f, false, mFoodEggplant), (0.45f, 0.32f, false, mFoodTomato),
                (0.95f, -0.22f, false, mFoodHummus), (1.05f, 0.24f, false, mFoodSalad), (-1.25f, 0.02f, false, mFoodHummus),
            };
            for (int d = 0; d < dishes.Length; d++)
            {
                var di = dishes[d];
                var dishMat = di.clay ? mClayBowl : mWhite;
                float dh = di.clay ? 0.075f : 0.024f;
                Prim(PrimitiveType.Cylinder, $"Dish_{d}", tb, new Vector3(di.x, 0.80f + dh, di.z), new Vector3(0.38f, dh, 0.38f), dishMat);
                Prim(PrimitiveType.Cylinder, $"DishFood_{d}", tb, new Vector3(di.x, 0.80f + dh * 1.9f, di.z), new Vector3(0.30f, 0.022f, 0.30f), di.food);
            }

            // Purple plastic pita bread basket + tall clear mineral water bottle w/ blue cap!
            Prim(PrimitiveType.Cylinder, "PurplePitaBasket", tb, new Vector3(1.22f, 0.86f, 0.42f), new Vector3(0.56f, 0.08f, 0.42f), mPurple);
            Prim(PrimitiveType.Cylinder, "FlatPita1", tb, new Vector3(1.20f, 0.94f, 0.42f), new Vector3(0.42f, 0.025f, 0.34f), mPitaBread);
            Prim(PrimitiveType.Cylinder, "FlatPita2", tb, new Vector3(1.26f, 0.97f, 0.39f), new Vector3(0.38f, 0.022f, 0.30f), mPitaBread);
            Prim(PrimitiveType.Cylinder, "WaterBottle", tb, new Vector3(0.76f, 0.97f, 0.45f), new Vector3(0.11f, 0.17f, 0.11f), mGlassClear);
            Prim(PrimitiveType.Cylinder, "WaterCap", tb, new Vector3(0.76f, 1.16f, 0.45f), new Vector3(0.048f, 0.022f, 0.048f), mBlue);
        }

        // Diners actively hanging out & eating around the tables!
        SpawnEgyptianNPC(r, "BaladiDiner_1", new Vector3(-5.1f, 0.08f, -3.1f), 0f, "Casual_2", Palette.Hex("#20242A"), keffiyeh: false, wave: false);
        SpawnEgyptianNPC(r, "BaladiDiner_2", new Vector3(-3.3f, 0.08f, -0.5f), 180f, "Beach", Palette.Hex("#D8C6A3"), keffiyeh: false, wave: false);
        SpawnEgyptianNPC(r, "BaladiDiner_3", new Vector3(3.3f, 0.08f, -3.1f), 0f, "Adventurer", Palette.Hex("#365C8C"), keffiyeh: false, wave: false);
        SpawnEgyptianNPC(r, "BaladiDiner_4", new Vector3(5.1f, 0.08f, -0.5f), 180f, "Female_Casual", Palette.Hex("#7D44A8"), keffiyeh: false, wave: false);
    }

    private static void BuildWest_CamelStables(Transform w)
    {
        var st = new GameObject("West_CamelStables").transform; st.SetParent(w, false);
        SpawnAsset("Assets/Low Poly Arabian City Pack/Prefabs/Pieces/Others/big_tent.prefab", st, new Vector3(-112f, 0f, 70f), 90f, 0.95f);
        Prim(PrimitiveType.Cube, "FenceN", st, new Vector3(-108f, 0.8f, 106f), new Vector3(32f, 1.6f, 0.4f), mWood, true);
        Prim(PrimitiveType.Cube, "FenceS", st, new Vector3(-108f, 0.8f, 34f), new Vector3(32f, 1.6f, 0.4f), mWood, true);
        BuildSign("StablesSign", st, new Vector3(-92f, 4.5f, 64f), "CAMEL STABLES & CAMP\nRIDE CAMEL [E]", Color.white, mAwningRed, new Vector3(6.8f, 1.4f, 0.3f), 90f);

        // Rideable real Asset Store Camel_1 (saddle properly on hump!) + herd
        var c = new GameObject("RideableCamel").transform; c.SetParent(st, false); c.position = new Vector3(-98f, 0.04f, 52f); c.rotation = Quaternion.Euler(0f, 90f, 0f);
        var body = new GameObject("BodyBob").transform; body.SetParent(c, false);
        var rc = SpawnAsset("Assets/LowPoly Nature Pack/Prefabs/Animals/Camel_1.prefab", body, c.position, 90f, 0.85f, addBoxCollider: true);
        if (rc != null)
        {
            rc.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            rc.transform.localRotation = Quaternion.identity;
            foreach (var r in rc.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mCamelTan;
        }
        Prim(PrimitiveType.Cube, "Saddle", body, new Vector3(0f, 3.05f, -0.05f), new Vector3(0.95f, 0.18f, 1.05f), mAwningRed);
        var gv = c.gameObject.AddComponent<GizaVehicle>();
        gv.vehicleKind = GizaVehicleKind.Camel; gv.maxSpeed = 15.5f; gv.turnSpeed = 90f; gv.mountHeight = 3.25f; gv.headOrBodyBob = body;
        BuildSign("CamelTag", body, new Vector3(0f, 3.7f, 0f), "RIDE CAMEL [E]", Color.white, mAwningRed, new Vector3(2.8f, 0.65f, 0.14f));

        SpawnAsset("Assets/LowPoly Nature Pack/Prefabs/Animals/Camel_1.prefab", st, new Vector3(-112f, 0.76f, 44f), 65f, 0.82f, addBoxCollider: true);
        SpawnAsset("Assets/LowPoly Nature Pack/Prefabs/Animals/Camel_1.prefab", st, new Vector3(-114f, 0.76f, 92f), 115f, 0.85f, addBoxCollider: true);
        SpawnEgyptianNPC(st, "CamelHandler", new Vector3(-96f, 0.04f, 58f), 90f, "Casual_2", Palette.Hex("#C9965B"), keffiyeh: true, wave: true);
    }

    private static void BuildEast_TaxiDepot(Transform w)
    {
        var dp = new GameObject("East_TaxiDepot").transform; dp.SetParent(w, false);
        SpawnAsset("Assets/Desert Buildings/Prefabs/Desert_Building_V1.prefab", dp, new Vector3(114f, 0f, 90f), -90f, 1.4f, addBoxCollider: true);
        SpawnAsset("Assets/Desert_Village_LowPoly_HDRP/Prefabs/Desert_Village_House_4.prefab", dp, new Vector3(112f, 0.06f, 30f), -90f, 1.2f, addBoxCollider: true);
        SpawnAsset("Assets/Desert_Village_LowPoly_HDRP/Prefabs/Desert_Village_Tent_1.prefab", dp, new Vector3(106f, -2.53f, 60f), -20f, 1.2f);
        BuildSign("DepotSign", dp, new Vector3(92f, 4.5f, 60f), "GIZA GARAGE & TAXIS\nDRIVE TAXI [E]", Palette.ShadowDark, mGold, new Vector3(6.8f, 1.4f, 0.3f), -90f);

        // Drivable real Asset Store Cairo Taxis!
        BuildDrivableTaxi(dp, "Taxi_Hotel", new Vector3(15.5f, 0.04f, -6f), 90f);
        BuildDrivableTaxi(dp, "Taxi_Depot1", new Vector3(98f, 0.04f, 52f), 0f);
        BuildDrivableTaxi(dp, "Taxi_Depot2", new Vector3(98f, 0.04f, 78f), 180f);
        SpawnEgyptianNPC(dp, "DepotMechanic", new Vector3(102f, 0.04f, 66f), -90f, "Adventurer", Palette.Hex("#3A5F8C"), keffiyeh: false, wave: true);
    }

    private static void BuildDrivableTaxi(Transform p, string name, Vector3 pos, float yaw)
    {
        var t = new GameObject(name).transform; t.SetParent(p, false); t.position = pos; t.rotation = Quaternion.Euler(0f, yaw, 0f);
        var body = new GameObject("BodyBob").transform; body.SetParent(t, false);
        var rt = SpawnAsset("Assets/DavidJalbert/TinyLowPolyCars/prefabs/taxi sedan.prefab", body, pos, yaw, 1.0f, addBoxCollider: true);
        if (rt != null) { rt.transform.localPosition = Vector3.zero; rt.transform.localRotation = Quaternion.identity; }
        var hl = new GameObject("TaxiHeadlight"); hl.transform.SetParent(body, false); hl.transform.localPosition = new Vector3(0f, 0.85f, 2.0f);
        var sp = hl.AddComponent<Light>(); sp.type = LightType.Spot; sp.range = 28f; sp.spotAngle = 52f; sp.intensity = 16f; sp.color = Palette.Hex("#FFF3C2");
        var gv = t.gameObject.AddComponent<GizaVehicle>();
        gv.vehicleKind = GizaVehicleKind.CairoTaxi; gv.maxSpeed = 24f; gv.turnSpeed = 95f; gv.mountHeight = 1.95f; gv.headOrBodyBob = body;
        BuildSign("TaxiTag", body, new Vector3(0f, 2.85f, 0f), "DRIVE TAXI [E]", Palette.ShadowDark, mGold, new Vector3(2.6f, 0.62f, 0.14f));
    }

    private static void BuildNorth_GizaPlateau(Transform w)
    {
        var pl = new GameObject("North_GizaPlateau").transform; pl.SetParent(w, false);

        // Sandstone wall & grand ticket gate separating town from Pyramids!
        Prim(PrimitiveType.Cube, "GateWallL", pl, new Vector3(-86f, 2.2f, 158f), new Vector3(132f, 4.4f, 1.4f), mStone, true);
        Prim(PrimitiveType.Cube, "GateWallR", pl, new Vector3(86f, 2.2f, 158f), new Vector3(132f, 4.4f, 1.4f), mStone, true);
        Prim(PrimitiveType.Cube, "GateArch", pl, new Vector3(0f, 8.2f, 158f), new Vector3(40f, 2.2f, 1.8f), mPyramid, true);
        BuildSign("PlateauBanner", pl, new Vector3(0f, 8.2f, 156.9f), "★ GIZA PLATEAU • PYRAMIDS & SPHINX ★", Palette.ShadowDark, mAwningGold, new Vector3(24f, 1.6f, 0.25f), 0f);

        // Iconic Stepped Pyramids!
        BuildTieredPyramid(pl, "GreatPyramid_Khufu", new Vector3(0f, 0f, 260f), 78f, 14);
        BuildTieredPyramid(pl, "Pyramid_Khafre", new Vector3(-92f, 0f, 255f), 58f, 11);
        BuildTieredPyramid(pl, "Pyramid_Menkaure", new Vector3(92f, 0f, 256f), 42f, 9);

        // Mini Sphinx landmark
        var sph = new GameObject("MiniSphinx").transform; sph.SetParent(pl, false); sph.position = new Vector3(-46f, 0f, 206f);
        Prim(PrimitiveType.Cube, "Body", sph, new Vector3(0f, 2.2f, 0f), new Vector3(7f, 4.4f, 14f), mPyramid, true);
        Prim(PrimitiveType.Sphere, "Head", sph, new Vector3(0f, 6.2f, -5.5f), new Vector3(4.2f, 4.6f, 4.2f), mPyramid, true);
        Prim(PrimitiveType.Cube, "PawL", sph, new Vector3(-2.6f, 0.9f, -9.5f), new Vector3(1.8f, 1.8f, 6f), mPyramid, true);
        Prim(PrimitiveType.Cube, "PawR", sph, new Vector3(2.6f, 0.9f, -9.5f), new Vector3(1.8f, 1.8f, 6f), mPyramid, true);

        // Tourists snapping photos
        SpawnEgyptianNPC(pl, "Tourist_A", new Vector3(-22f, 0.04f, 198f), -35f, "Adventurer", Palette.Hex("#E38A2E"), keffiyeh: false, wave: true, holdSchweppes: true);
        SpawnEgyptianNPC(pl, "Tourist_B", new Vector3(24f, 0.04f, 192f), 25f, "Casual_2", Palette.Hex("#289E9E"), keffiyeh: false, wave: false);
    }

    private static void BuildTieredPyramid(Transform p, string name, Vector3 basePos, float baseSize, int tiers)
    {
        var g = new GameObject(name).transform; g.SetParent(p, false); g.position = basePos;
        float tierH = baseSize * 0.62f / tiers;
        for (int i = 0; i < tiers; i++)
        {
            float sz = Mathf.Lerp(baseSize, 4.5f, i / (float)(tiers - 1));
            Prim(PrimitiveType.Cube, $"Tier_{i}", g, new Vector3(0f, tierH * 0.5f + i * tierH, 0f), new Vector3(sz, tierH, sz), mPyramid, i < 3);
        }
    }

    private static void BuildHookahLounge(Transform p, Vector3 pos)
    {
        var hl = new GameObject("HookahLounge").transform; hl.SetParent(p, false); hl.position = pos;
        Prim(PrimitiveType.Cube, "Rug", hl.transform, new Vector3(0f, 0.04f, 0f), new Vector3(5.2f, 0.05f, 4.4f), mCarpet);
        Prim(PrimitiveType.Cylinder, "Table", hl.transform, new Vector3(0f, 0.45f, 0f), new Vector3(1.3f, 0.08f, 1.3f), mWood, true);
        Prim(PrimitiveType.Cylinder, "Base", hl.transform, new Vector3(0f, 0.72f, 0f), new Vector3(0.32f, 0.24f, 0.32f), mTeal);
        Prim(PrimitiveType.Cylinder, "Stem", hl.transform, new Vector3(0f, 1.15f, 0f), new Vector3(0.10f, 0.38f, 0.10f), mGold);
        Prim(PrimitiveType.Sphere, "Coal", hl.transform, new Vector3(0f, 1.56f, 0f), new Vector3(0.16f, 0.12f, 0.16f), mCigOrange);

        // Soft wispy smoke puffs (zero harsh white squares!)
        var sm = new GameObject("ShishaSmoke"); sm.transform.SetParent(hl.transform, false); sm.transform.localPosition = new Vector3(0f, 1.72f, 0f);
        var ps = sm.AddComponent<ParticleSystem>();
        var main = ps.main; main.loop = true; main.maxParticles = 32; main.startLifetime = 2.4f; main.startSpeed = 0.55f; main.startSize = 0.26f;
        main.startColor = new Color(0.95f, 0.96f, 1f, 0.25f);
        main.gravityModifier = -0.15f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 14f; shape.radius = 0.06f;
        sm.GetComponent<ParticleSystemRenderer>().sharedMaterial = mSmokeSoft;

        hl.gameObject.AddComponent<HookahLounge>().smokeBurst = ps;
        BuildSign("HookahSign", hl.transform, new Vector3(0f, 2.95f, 1.0f), "SHISHA LOUNGE [E]\nAPPLE HOOKAH", Color.white, mAwningTeal, new Vector3(3.4f, 0.85f, 0.16f), 0f);
        SpawnEgyptianNPC(hl.transform, "Local_Shisha", new Vector3(-2.0f, 0.04f, 0f), 90f, "Beach", Palette.Hex("#E8D8B8"), keffiyeh: true, wave: false, holdSchweppes: true);
    }

    private static void BuildStreetPropsAndSignage(Transform w)
    {
        var pr = new GameObject("StreetProps").transform; pr.SetParent(w, false);

        // Market stalls cleanly spaced along curbs
        Vector3[] stalls = { new Vector3(-16f, 0f, 18f), new Vector3(-16f, 0f, 48f), new Vector3(16f, 0f, 42f), new Vector3(-16f, 0f, 88f), new Vector3(16f, 0f, 122f) };
        float[] yaws = { -90f, -90f, 90f, -90f, 90f };
        for (int i = 0; i < stalls.Length; i++)
            SpawnAsset("Assets/Low Poly Pack - Environment Lite/Prefabs/Market_stall_1_2.prefab", pr, stalls[i], yaws[i], 1.35f, addBoxCollider: true);

        // Real Asset Store date palms framing the boulevard & side streets (zero collisions with patrol lanes!)
        Vector3[] palms =
        {
            new Vector3(-17.5f, 0f, 6f), new Vector3(17.5f, 0f, 6f),
            new Vector3(-14f, 0f, 58f), new Vector3(14f, 0f, 58f),
            new Vector3(-14f, 0f, 134f), new Vector3(14f, 0f, 134f),
            new Vector3(-63f, 0f, 58f), new Vector3(63f, 0f, 58f),
            new Vector3(-63f, 0f, 134f), new Vector3(63f, 0f, 134f),
            new Vector3(-28f, 0f, 174f), new Vector3(28f, 0f, 174f),
        };
        foreach (var pt in palms)
            SpawnAsset("Assets/Low Poly Arabian City Pack/Prefabs/Pieces/Trees/date_tree0.prefab", pr, pt, pt.x * 3f, 2.3f);

        // Ornate warm street lamps along Al Mansoureya Rd
        foreach (float z in new[] { 10f, 42f, 86f, 122f })
        {
            BuildLampPost(pr, new Vector3(-13.5f, 0f, z));
            BuildLampPost(pr, new Vector3(13.5f, 0f, z));
        }

        // 2 Golden Mosque Minarets on far skyline
        foreach (float mx in new[] { -135f, 135f })
        {
            var m = new GameObject($"Minaret_{mx}").transform; m.SetParent(pr, false); m.position = new Vector3(mx, 0f, 80f);
            Prim(PrimitiveType.Cylinder, "Shaft", m, new Vector3(0f, 22f, 0f), new Vector3(3.6f, 22f, 3.6f), mHotelWall);
            Prim(PrimitiveType.Sphere, "Dome", m, new Vector3(0f, 45f, 0f), new Vector3(3.2f, 5.2f, 3.2f), mGold);
        }

        // Gritty 7-9 story Cairo apartment towers, green Capital Transportation bus & white microbuses!
        BuildCairoApartmentTowersAndBus(pr);
    }

    private static void BuildCairoApartmentTowersAndBus(Transform pr)
    {
        var grp = new GameObject("CairoCitySkylineAndTraffic").transform; grp.SetParent(pr, false);

        // 6+ dusty beige concrete Cairo apartment towers framing ALL sides (leaving North Pyramid view wide open!)
        (string name, Vector3 pos, float yaw, float w, float d, int floors, bool alt)[] towers =
        {
            ("CairoTower_SW1", new Vector3(-118f, 0f, 16f), 90f, 22f, 14f, 8, false),
            ("CairoTower_SW2", new Vector3(-132f, 0f, 46f), 90f, 20f, 14f, 7, true),
            ("CairoTower_NW1", new Vector3(-130f, 0f, 122f), 90f, 24f, 14f, 9, false),
            ("CairoTower_SE1", new Vector3(124f, 0f, 16f), -90f, 22f, 14f, 8, true),
            ("CairoTower_SE2", new Vector3(132f, 0f, 48f), -90f, 20f, 13f, 7, false),
            ("CairoTower_NE1", new Vector3(132f, 0f, 124f), -90f, 24f, 14f, 9, true),
            // Towers flanking Hotel Blvd & behind Star View Inn (ground-floor restaurants built right below!)
            ("CairoTower_HotelLeft", new Vector3(-42f, 0f, -40f), 0f, 22f, 14f, 8, false),
            ("CairoTower_CasinoRight", new Vector3(78f, 0f, -40f), 0f, 22f, 14f, 8, true),
            ("CairoTower_BackSW", new Vector3(-42f, 0f, -76f), 0f, 26f, 12f, 7, true),
            ("CairoTower_BackMid", new Vector3(0f, 0f, -80f), 0f, 34f, 10f, 8, false),
            ("CairoTower_BackSE", new Vector3(54f, 0f, -76f), 0f, 26f, 12f, 7, true),
        };
        foreach (var t in towers)
        {
            bool groundFloorHollow = t.name == "CairoTower_HotelLeft" || t.name == "CairoTower_CasinoRight";
            float startY = groundFloorHollow ? 4.8f : 0f;
            var tw = new GameObject(t.name).transform; tw.SetParent(grp, false);
            tw.position = t.pos; tw.rotation = Quaternion.Euler(0f, t.yaw, 0f);
            float fh = 3.2f;
            float th = t.floors * fh;
            float bodyH = th - startY;
            Prim(PrimitiveType.Cube, "Body", tw, new Vector3(0f, startY + bodyH * 0.5f, 0f), new Vector3(t.w, bodyH, t.d), t.alt ? mAptConcreteAlt : mAptConcrete, true);
            Prim(PrimitiveType.Cube, "Parapet", tw, new Vector3(0f, th + 0.55f, 0f), new Vector3(t.w + 0.3f, 1.1f, t.d + 0.3f), mAptConcreteAlt);

            // Recessed dark windows, balconies & random white AC units across the street-facing (+Z) facade
            int firstF = groundFloorHollow ? 2 : 1;
            for (int f = firstF; f < t.floors; f++)
            {
                float fy = f * fh + 1.4f;
                Prim(PrimitiveType.Cube, $"Balcony_{f}", tw, new Vector3(0f, fy - 0.85f, t.d * 0.5f + 0.55f), new Vector3(t.w * 0.42f, 0.28f, 1.2f), mAptConcreteAlt);
                Prim(PrimitiveType.Cube, $"BalRail_{f}", tw, new Vector3(0f, fy - 0.35f, t.d * 0.5f + 1.05f), new Vector3(t.w * 0.42f, 0.82f, 0.16f), mAptConcrete);
                for (int c = -2; c <= 2; c++)
                {
                    float wx = c * (t.w * 0.18f);
                    Prim(PrimitiveType.Cube, $"Win_{f}_{c}", tw, new Vector3(wx, fy, t.d * 0.5f + 0.06f), new Vector3(2.1f, 1.45f, 0.14f), mAptWindow);
                    if (((f * 7 + c * 3 + t.floors) & 3) == 0)
                        Prim(PrimitiveType.Cube, $"AC_{f}_{c}", tw, new Vector3(wx + 1.15f, fy - 0.42f, t.d * 0.5f + 0.38f), new Vector3(0.75f, 0.52f, 0.42f), mWhite);
                }
            }
            // Rooftop rebar rods & satellite antenna
            for (int r = -2; r <= 2; r += 2)
                Prim(PrimitiveType.Cylinder, $"Rebar_{r}", tw, new Vector3(r * 3.5f, th + 1.6f, 2f), new Vector3(0.08f, 0.9f, 0.08f), mBlack);
        }

        // GROUND-FLOOR WALK-IN RESTAURANTS built directly into the apartment towers flanking our Hotel & Casino!
        BuildBaladiMezeRestaurant(grp, new Vector3(-42f, 0f, -40f), 180f);
        BuildGroundFloorLuxuryBistro(grp, new Vector3(78f, 0f, -40f), 180f);

        // Parked GREEN Cairo Bus ("Capital Transportation 122") -> DRIVABLE / FAST TRAVEL TO DOWNTOWN CAIRO CENTER!
        var bus = BuildInteractiveGreenBus(grp, "CairoGreenBus", new Vector3(48f, 0.02f, -13.2f), -90f,
            "DOWNTOWN CAIRO CENTER", "Welcome to Downtown Cairo! Check the Exchange Chest, Café & towers!",
            new Vector3(260f, 0.25f, 22f), 0f);

        // BUILD BRAND-NEW PLAYABLE DOWNTOWN CAIRO CENTER DISTRICT (bus destination!)
        BuildDowntownCairoCenter(pr.parent);

        // 2 White Cairo Microbus Vans parked cleanly along outer curb bays!
        Vector3[] vanPos = { new Vector3(31f, 0.02f, -13.2f), new Vector3(-31f, 0.02f, -13.2f) };
        for (int i = 0; i < vanPos.Length; i++)
        {
            var van = new GameObject($"CairoMicrobus_{i}").transform; van.SetParent(grp, false);
            van.position = vanPos[i]; van.rotation = Quaternion.Euler(0f, i == 0 ? -90f : 90f, 0f);
            Prim(PrimitiveType.Cube, "VanBody", van, new Vector3(0f, 1.15f, 0f), new Vector3(2.0f, 1.75f, 4.6f), mWhite, true);
            Prim(PrimitiveType.Cube, "VanWin", van, new Vector3(0f, 1.55f, 0.1f), new Vector3(2.04f, 0.62f, 3.6f), mAptWindow);
            foreach (float wz in new[] { -1.5f, 1.5f })
                foreach (float wx in new[] { -0.96f, 0.96f })
                    Prim(PrimitiveType.Cylinder, "VanWheel", van, new Vector3(wx, 0.36f, wz), new Vector3(0.68f, 0.14f, 0.68f), mBlack).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }
    }

    private static void BuildLampPost(Transform p, Vector3 pos)
    {
        // Tall curved grey Cairo streetlight pole (matched to street photo!)
        var l = new GameObject("StreetLamp").transform; l.SetParent(p, false); l.position = pos;
        float dirX = pos.x < 0 ? 1f : -1f;
        Prim(PrimitiveType.Cylinder, "Pole", l, new Vector3(0f, 4.2f, 0f), new Vector3(0.20f, 4.2f, 0.20f), mMetalPole, true);
        Prim(PrimitiveType.Cube, "CurvedArm", l, new Vector3(dirX * 0.9f, 8.3f, 0f), new Vector3(1.85f, 0.14f, 0.14f), mMetalPole).transform.localRotation = Quaternion.Euler(0f, 0f, dirX * -12f);
        Prim(PrimitiveType.Cube, "LampHead", l, new Vector3(dirX * 1.85f, 8.48f, 0f), new Vector3(0.65f, 0.14f, 0.32f), mWhite);
        AddLamp(l, new Vector3(dirX * 1.85f, 8.2f, 0f), Palette.Hex("#FFD685"), 22f, 16f);
    }

    private static float FindSupportY(Vector3 pos, float maxDrop, out bool needsPedestal)
    {
        Physics.SyncTransforms();
        if (Physics.Raycast(pos + Vector3.up * 0.18f, Vector3.down, out var hit, maxDrop))
        {
            float gap = pos.y - hit.point.y;
            needsPedestal = gap > 0.34f;
            return hit.point.y;
        }
        needsPedestal = pos.y > 0.34f;
        return 0.0f;
    }

    private static void AddDisplayPedestal(Transform parent, float topLocalY, float baseLocalY, bool stone)
    {
        float h = topLocalY - baseLocalY;
        if (h < 0.18f) return;
        if (stone)
        {
            Prim(PrimitiveType.Cube, "PedBase", parent, new Vector3(0f, baseLocalY + 0.07f, 0f), new Vector3(0.95f, 0.14f, 0.72f), mStone, true);
            Prim(PrimitiveType.Cube, "PedShaft", parent, new Vector3(0f, baseLocalY + h * 0.5f, 0f), new Vector3(0.62f, h, 0.44f), mPyramid, true);
            Prim(PrimitiveType.Cube, "PedCap", parent, new Vector3(0f, topLocalY - 0.04f, 0f), new Vector3(0.88f, 0.08f, 0.66f), mStone, true);
        }
        else
        {
            // Clean timber side table with 4 legs
            Prim(PrimitiveType.Cube, "TblTop", parent, new Vector3(0f, topLocalY - 0.035f, 0f), new Vector3(0.92f, 0.07f, 0.66f), mWood, true);
            float legH = Mathf.Max(0.10f, h - 0.07f);
            float legY = baseLocalY + legH * 0.5f;
            foreach (float lx in new[] { -0.37f, 0.37f })
                foreach (float lz in new[] { -0.24f, 0.24f })
                    Prim(PrimitiveType.Cube, "TblLeg", parent, new Vector3(lx, legY, lz), new Vector3(0.06f, legH, 0.06f), mBlack, true);
        }
    }

    private static void AddSoftClueGlow(Transform parent, float y, Color col, float ringScale)
    {
        var glowMat = PBR($"ClueMat_{ColorUtility.ToHtmlStringRGB(col)}", col * 0.75f, null, null, 0.45f, 0.15f, 0f, col * 0.25f);
        Prim(PrimitiveType.Cube, "BeaconRing", parent, new Vector3(0f, y, 0f), new Vector3(ringScale * 0.72f, 0.008f, ringScale * 0.56f), glowMat);
        AddLamp(parent, new Vector3(0f, y + 0.52f, 0f), col, 0.48f, 2.8f);
    }

    private static void BuildNoteProp(Transform p, string name, Vector3 pos, GizaNoteKind kind, int idx, string title, string template)
    {
        float groundY = FindSupportY(pos, 12f, out bool needsPed);
        float propY = needsPed ? Mathf.Max(groundY + 0.86f, pos.y) : groundY;
        var g = new GameObject(name);
        g.transform.SetParent(p, false);
        g.transform.position = new Vector3(pos.x, propY, pos.z);

        bool isTablet = kind == GizaNoteKind.SphinxOrder;
        bool isPhone = name.Contains("Wallet");
        bool isDiary = name.Contains("Diary") || name.Contains("KeffiyehHint");
        bool isBoardingPass = name.Contains("Room304") || name.Contains("Bakery");

        if (needsPed)
            AddDisplayPedestal(g.transform, 0f, groundY - propY, isTablet);

        if (isTablet)
        {
            // Carved stepped sandstone stele with recessed glowing teal hieroglyph bands
            var steleMat = PBR("TabletStone", Palette.Hex("#C5A678"), null, null, 0.28f, 0.05f);
            var glyphMat = PBR("TabletGlyph", Palette.Hex("#3FE0D0"), null, null, 0.6f, 0.3f, 0f, Palette.Hex("#1AA6A0") * 1.6f);
            Prim(PrimitiveType.Cube, "Plinth", g.transform, new Vector3(0f, 0.045f, 0f), new Vector3(0.62f, 0.09f, 0.28f), mStone);
            Prim(PrimitiveType.Cube, "Slab", g.transform, new Vector3(0f, 0.36f, 0f), new Vector3(0.48f, 0.56f, 0.14f), steleMat).transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
            Prim(PrimitiveType.Cube, "Crown", g.transform, new Vector3(0f, 0.66f, -0.04f), new Vector3(0.36f, 0.08f, 0.12f), mPalaceGold).transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
            Prim(PrimitiveType.Cube, "GlyphBand1", g.transform, new Vector3(0f, 0.48f, 0.06f), new Vector3(0.32f, 0.04f, 0.025f), glyphMat).transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
            Prim(PrimitiveType.Cube, "GlyphBand2", g.transform, new Vector3(0f, 0.36f, 0.075f), new Vector3(0.24f, 0.04f, 0.025f), glyphMat).transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
            Prim(PrimitiveType.Cube, "GlyphBand3", g.transform, new Vector3(0f, 0.24f, 0.09f), new Vector3(0.30f, 0.04f, 0.025f), glyphMat).transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
            AddSoftClueGlow(g.transform, 0.008f, Palette.Hex("#3FE0D0"), 0.72f);
        }
        else if (isPhone)
        {
            // Dark-bezel smartphone resting flat on table with glowing lock-screen
            var screenMat = PBR("PhoneGlow", Palette.Hex("#88D4FF"), null, null, 0.9f, 0.1f, 0f, Palette.Hex("#2F9EFF") * 1.1f);
            var phone = new GameObject("PhoneProp").transform;
            phone.SetParent(g.transform, false);
            phone.localRotation = Quaternion.Euler(0f, -18f, 0f);
            Prim(PrimitiveType.Cube, "Body", phone, new Vector3(0f, 0.014f, 0f), new Vector3(0.18f, 0.022f, 0.34f), mBlack);
            Prim(PrimitiveType.Cube, "Screen", phone, new Vector3(0f, 0.026f, 0f), new Vector3(0.155f, 0.004f, 0.29f), screenMat);
            Prim(PrimitiveType.Cube, "NotifBar", phone, new Vector3(0f, 0.029f, 0.07f), new Vector3(0.13f, 0.003f, 0.04f), mWhite);
            AddSoftClueGlow(g.transform, 0.008f, Palette.Hex("#5BC0FF"), 0.56f);
        }
        else if (isDiary)
        {
            // Leather-bound pocket diary with gold clasp & bookmark ribbon
            var leather = PBR("DiaryLeather", Palette.Hex("#6B3A26"), null, null, 0.32f, 0.05f);
            var book = new GameObject("DiaryProp").transform;
            book.SetParent(g.transform, false);
            book.localRotation = Quaternion.Euler(0f, 16f, 0f);
            Prim(PrimitiveType.Cube, "CoverBot", book, new Vector3(0f, 0.018f, 0f), new Vector3(0.32f, 0.036f, 0.42f), leather);
            Prim(PrimitiveType.Cube, "Pages", book, new Vector3(0.012f, 0.040f, 0f), new Vector3(0.29f, 0.024f, 0.39f), mWhite);
            Prim(PrimitiveType.Cube, "CoverTop", book, new Vector3(0f, 0.056f, 0f), new Vector3(0.32f, 0.016f, 0.42f), leather);
            Prim(PrimitiveType.Cube, "Spine", book, new Vector3(-0.155f, 0.036f, 0f), new Vector3(0.028f, 0.058f, 0.42f), mPalaceGold);
            Prim(PrimitiveType.Cube, "Ribbon", book, new Vector3(0.05f, 0.036f, 0.23f), new Vector3(0.03f, 0.008f, 0.14f), mRed);
            AddSoftClueGlow(g.transform, 0.008f, Palette.AccentGold, 0.58f);
        }
        else if (isBoardingPass)
        {
            // Slightly crumpled boarding pass / airline delay sheet with teal stripe & red stamp
            var paperMat = PBR("BoardingPaper", Palette.Hex("#F4EFE2"), null, null, 0.25f, 0.0f);
            var pass = new GameObject("BoardingPass").transform;
            pass.SetParent(g.transform, false);
            pass.localRotation = Quaternion.Euler(0f, 22f, 0f);
            Prim(PrimitiveType.Cube, "SheetA", pass, new Vector3(-0.07f, 0.014f, 0f), new Vector3(0.32f, 0.010f, 0.22f), paperMat).transform.localRotation = Quaternion.Euler(0f, 0f, 2f);
            Prim(PrimitiveType.Cube, "SheetB", pass, new Vector3(0.11f, 0.018f, 0.01f), new Vector3(0.18f, 0.010f, 0.21f), paperMat).transform.localRotation = Quaternion.Euler(2f, -4f, -7f);
            Prim(PrimitiveType.Cube, "AirlineStripe", pass, new Vector3(-0.02f, 0.022f, 0.075f), new Vector3(0.42f, 0.005f, 0.042f), mAwningTeal);
            Prim(PrimitiveType.Cube, "DelayStamp", pass, new Vector3(0.06f, 0.025f, -0.02f), new Vector3(0.11f, 0.005f, 0.052f), mRed);
            Prim(PrimitiveType.Cube, "Barcode", pass, new Vector3(-0.15f, 0.022f, -0.05f), new Vector3(0.09f, 0.004f, 0.06f), mBlack);
            AddSoftClueGlow(g.transform, 0.006f, Palette.Hex("#35526B"), 0.72f);
        }
        else
        {
            // Printed paper receipt / ledger slip with dark ink lines & brass clip
            var slipMat = PBR("ReceiptPaper", Palette.Hex("#F7F5EE"), null, null, 0.2f, 0.0f);
            var slip = new GameObject("ReceiptProp").transform;
            slip.SetParent(g.transform, false);
            slip.localRotation = Quaternion.Euler(0f, -15f, 0f);
            Prim(PrimitiveType.Cube, "Base", slip, new Vector3(0f, 0.010f, 0f), new Vector3(0.24f, 0.010f, 0.38f), slipMat);
            Prim(PrimitiveType.Cube, "Curl", slip, new Vector3(0f, 0.024f, -0.17f), new Vector3(0.24f, 0.008f, 0.08f), slipMat).transform.localRotation = Quaternion.Euler(26f, 0f, 0f);
            Prim(PrimitiveType.Cube, "Ink1", slip, new Vector3(0f, 0.017f, 0.11f), new Vector3(0.17f, 0.003f, 0.022f), mBlack);
            Prim(PrimitiveType.Cube, "Ink2", slip, new Vector3(-0.02f, 0.017f, 0.04f), new Vector3(0.13f, 0.003f, 0.016f), mBlack);
            Prim(PrimitiveType.Cube, "Ink3", slip, new Vector3(0f, 0.017f, -0.03f), new Vector3(0.16f, 0.003f, 0.016f), mBlack);
            Prim(PrimitiveType.Cube, "Clip", slip, new Vector3(-0.08f, 0.020f, 0.16f), new Vector3(0.055f, 0.012f, 0.035f), mPalaceGold);
            AddSoftClueGlow(g.transform, 0.008f, Palette.AccentGold, 0.56f);
        }

        var gn = g.AddComponent<GizaClueNote>();
        gn.noteKind = kind; gn.index = idx; gn.title = title; gn.bodyTemplate = template; gn.interactRadius = 4.2f;
    }

    private static void BuildGizaPuzzles(Transform w)
    {
        var pz = new GameObject("GizaPuzzles").transform; pz.SetParent(w, false);

        // 4 Hidden Vault Digit Scrolls across the big map!
        BuildNoteProp(pz, "Note1_Room304", new Vector3(-16.12f, 1.0f, -64.8f), GizaNoteKind.VaultDigit, 0,
            "ROOM 304 DELAY SHEET", "Krakow -> Frankfurt delayed!\n\nEXCHANGE VAULT DIGIT #{0}: {1}");
        BuildNoteProp(pz, "Note2_MiniMart", new Vector3(-33.5f, 0.9f, 34.5f), GizaNoteKind.VaultDigit, 1,
            "LAY'S RECEIPT", "Tucked beside Schweppes fridge!\n\nEXCHANGE VAULT DIGIT #{0}: {1}");
        BuildNoteProp(pz, "Note3_RugShop", new Vector3(-56f, 1.2f, 35f), GizaNoteKind.VaultDigit, 2,
            "RUG TAG", "Hidden inside Souq Rug Shop!\n\nEXCHANGE VAULT DIGIT #{0}: {1}");
        BuildNoteProp(pz, "Note4_TaxiDepot", new Vector3(108f, 1.1f, 56f), GizaNoteKind.VaultDigit, 3,
            "DISPATCH LOG", "Left in Taxi Depot!\n\nEXCHANGE VAULT DIGIT #{0}: {1}");

        // 3 Hidden Ancient Sphinx Tablets!
        BuildNoteProp(pz, "Tablet1_Lobby", new Vector3(-12f, 1.1f, -35f), GizaNoteKind.SphinxOrder, 0,
            "ANCIENT TABLET I", "On the marble table in Lobby:\n\nRUNE #{0}: {1}");
        BuildNoteProp(pz, "Tablet2_Stables", new Vector3(-110f, 1.0f, 72f), GizaNoteKind.SphinxOrder, 1,
            "ANCIENT TABLET II", "Under the Bedouin big tent:\n\nRUNE #{0}: {1}");
        BuildNoteProp(pz, "Tablet3_SpiceShop", new Vector3(-57f, 1.1f, 107f), GizaNoteKind.SphinxOrder, 2,
            "ANCIENT TABLET III", "Inside Spice Merchant shop:\n\nRUNE #{0}: {1}");

        // 5 Bonus Story Diary Pages (Resident Evil-style files filed automatically in [J] Journal!)
        BuildNoteProp(pz, "Diary1_PetersWallet", new Vector3(0f, 7.85f, -31f), GizaNoteKind.DiaryLore, 0,
            "PETER'S WALLET NOTE", "Exchanged ALL Polish zloty into USD!\nNobody in Giza takes USD except duty free.\nTIP: Collect 4 Vault Notes to unlock EGP!");
        BuildNoteProp(pz, "Diary2_SupasBackroom", new Vector3(29f, 1.25f, 20f), GizaNoteKind.DiaryLore, 1,
            "SUPA'S CIG LEDGER", "Real cig price: $2.\nTourist price: $10 (if they don't know!).\nTIP: Flex 2 Zilla [4] to save cash & grab cigs [3]!");
        BuildNoteProp(pz, "Diary3_BakeryNote", new Vector3(56f, 1.25f, 36f), GizaNoteKind.DiaryLore, 2,
            "BAKERY PITA RECEIPT", "Pita & still water were literally FREE.\nCasper offered water — Peter chose SPARKLING [5]!\nTIP: Keep Lay's [2] for Hashish Paranoia!");
        BuildNoteProp(pz, "Diary4_CasperDiary", new Vector3(-40f, 1.0f, 14f), GizaNoteKind.DiaryLore, 3,
            "CASPER'S TRIP DIARY", "Day 1 without Peter: thought Giza would kill us.\nDay 2: Peter arrived with all our bags!\nTIP: Press [7] for the White EGYPT Bucket Hat (-50% scams)!");
        BuildNoteProp(pz, "Diary5_KeffiyehHint", new Vector3(-44f, 1.1f, 200f), GizaNoteKind.DiaryLore, 4,
            "KEFFIYEH SELLER'S NOTE", "To recover Peter's passport at the Great Pyramid:\n1) Crack Exchange Vault (NE District)\n2) Solve Sphinx Pedestal (North Plateau)\n3) Complete all 4 Bazaar Story Stops!");

        // Exchange Vault (NE district — moved cleanly north of Baladi Meze Diner!)
        var vault = Prim(PrimitiveType.Cube, "ExchangeVault", pz, new Vector3(41f, 1.0f, 108f), new Vector3(1.8f, 2.0f, 1.6f), mBlack, true);
        var vLed = Prim(PrimitiveType.Sphere, "LED", vault.transform, new Vector3(0f, 0.35f, -0.58f), Vector3.one * 0.25f, mRed).GetComponent<Renderer>();
        var kv = vault.AddComponent<GizaKeypadVault>(); kv.statusLed = vLed; kv.unlockedMat = mTeal;
        BuildSign("VaultSign", pz, new Vector3(41f, 2.85f, 108f), "EXCHANGE VAULT [E]\n(4-DIGIT CODE -> EGP)", Color.white, mAwningTeal, new Vector3(4.2f, 1.05f, 0.2f), 0f);

        // Sphinx Rune Pedestal (North Plateau)
        var ped = Prim(PrimitiveType.Cylinder, "SphinxPedestal", pz, new Vector3(-36f, 0.85f, 196f), new Vector3(1.6f, 0.85f, 1.6f), mPyramid, true);
        var orb = Prim(PrimitiveType.Sphere, "Orb", ped.transform, new Vector3(0f, 1.55f, 0f), Vector3.one * 0.65f, mPurple).GetComponent<Renderer>();
        var sp = ped.AddComponent<GizaSphinxPuzzle>(); sp.statusGlow = orb; sp.solvedMat = mGold;
        BuildSign("SphinxSign", pz, new Vector3(-36f, 3.3f, 196f), "SPHINX RUNES [E]\n(3 TABLETS -> MEDALLION)", Color.white, mAwningPurple, new Vector3(4.6f, 1.1f, 0.2f), 0f);
    }

    private static void BuildGizaMinigames(Transform w)
    {
        var mg = new GameObject("GizaMinigames").transform; mg.SetParent(w, false);

        // 1. 2-ZILLA HAGGLE TIMING STALL on Al Mansoureya Rd (right opposite Mini-Mart!)
        var hs = new GameObject("HaggleStall").transform; hs.SetParent(mg, false); hs.position = new Vector3(15.5f, 0.04f, 12f);
        Prim(PrimitiveType.Cube, "Table", hs, new Vector3(0f, 0.5f, 0f), new Vector3(2.8f, 1.0f, 1.4f), mWood, true);
        Prim(PrimitiveType.Cube, "Canopy", hs, new Vector3(0f, 2.8f, 0f), new Vector3(3.2f, 0.22f, 2.2f), mAwningGold);
        Prim(PrimitiveType.Cylinder, "PostL", hs, new Vector3(-1.3f, 1.4f, 0.5f), new Vector3(0.14f, 1.4f, 0.14f), mBlack);
        Prim(PrimitiveType.Cylinder, "PostR", hs, new Vector3(1.3f, 1.4f, 0.5f), new Vector3(0.14f, 1.4f, 0.14f), mBlack);
        BuildSign("HaggleSign", hs, new Vector3(0f, 3.55f, 0f), "HAGGLE MINIGAME [E]\nWIN $15-$25!", Palette.ShadowDark, mAwningGold, new Vector3(4.0f, 1.05f, 0.2f), 90f);
        SpawnEgyptianNPC(hs, "HaggleMerchant", new Vector3(0.9f, 0.0f, 0f), -90f, "Casual_2", Palette.Hex("#2F8A6B"), keffiyeh: true, wave: true);
        hs.gameObject.AddComponent<CairoHaggleMinigame>();

        // 2. PYRAMID DASH 5-RING CHECKPOINT RACE (walk, drive Taxi, or ride Camel!)
        var startArch = new GameObject("RaceStartArch").transform; startArch.SetParent(mg, false); startArch.position = new Vector3(0f, 0.04f, 16f);
        Prim(PrimitiveType.Cylinder, "PilL", startArch, new Vector3(-10.5f, 3.0f, 0f), new Vector3(0.5f, 3.0f, 0.5f), mPalaceGold);
        Prim(PrimitiveType.Cylinder, "PilR", startArch, new Vector3(10.5f, 3.0f, 0f), new Vector3(0.5f, 3.0f, 0.5f), mPalaceGold);
        BuildSign("RaceBanner", startArch, new Vector3(0f, 6.2f, 0f), "★ PYRAMID DASH RACE [E] • 5 RINGS • WIN $35! ★", Palette.ShadowDark, mAwningTeal, new Vector3(16f, 1.3f, 0.25f), 0f);

        var mRing = PBR("RaceRingGlow", new Color(0.98f, 0.80f, 0.22f), null, null, 0.85f, 0.6f, 0f, new Color(1.5f, 1.0f, 0.1f));
        Vector3[] ringPositions =
        {
            new Vector3(0f, 2.2f, 48f),
            new Vector3(0f, 2.2f, 84f),
            new Vector3(0f, 2.2f, 118f),
            new Vector3(0f, 2.2f, 152f),
            new Vector3(0f, 2.2f, 186f),
        };
        var ringObjs = new GameObject[ringPositions.Length];
        for (int i = 0; i < ringPositions.Length; i++)
        {
            var r = Prim(PrimitiveType.Cylinder, $"RaceRing_{i + 1}", mg, ringPositions[i], new Vector3(7.5f, 0.18f, 7.5f), mRing);
            r.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            r.SetActive(false);
            ringObjs[i] = r;
        }
        var race = startArch.gameObject.AddComponent<GizaCheckpointRace>();
        race.rings = ringObjs;
        race.timeLimit = 45f;
    }

    private static void BuildGizaChests(Transform w)
    {
        var ch = new GameObject("GizaChests").transform; ch.SetParent(w, false);
        (string n, Vector3 p, float yaw, int usd, int sch, int lays, bool locked, bool key)[] defs =
        {
            ("Chest_Balcony", new Vector3(-11f, 7.45f, -31f), 0f, 8, 1, 1, false, false),
            ("Chest_RugAlley", new Vector3(-56f, 0.02f, 18f), 90f, 10, 2, 0, false, false),
            ("Chest_Stables", new Vector3(-116f, 0.02f, 68f), 90f, 12, 0, 2, false, false),
            ("Chest_DepotKey", new Vector3(108f, 0.02f, 40f), -90f, 14, 1, 1, false, true),
            ("Chest_SphinxLocked", new Vector3(-58f, 0.02f, 206f), 0f, 22, 2, 2, true, false),
            ("Chest_EastPlateauLocked", new Vector3(68f, 0.02f, 212f), 0f, 20, 2, 1, true, false),
        };
        foreach (var d in defs)
        {
            var r = new GameObject(d.n).transform; r.SetParent(ch, false); r.position = d.p; r.rotation = Quaternion.Euler(0f, d.yaw, 0f);
            Prim(PrimitiveType.Cube, "Box", r, new Vector3(0f, 0.42f, 0f), new Vector3(1.2f, 0.8f, 0.8f), d.locked ? mRed : mWood, true);
            var lid = new GameObject("Lid").transform; lid.SetParent(r, false); lid.localPosition = new Vector3(0f, 0.82f, 0.4f);
            Prim(PrimitiveType.Cube, "LidMesh", lid, new Vector3(0f, 0.14f, -0.4f), new Vector3(1.24f, 0.28f, 0.84f), mGold);
            var gc = r.gameObject.AddComponent<GizaChest>();
            gc.lidPivot = lid; gc.chestLabel = d.n; gc.bonusDollars = d.usd; gc.bonusSchweppes = d.sch; gc.bonusLays = d.lays;
            gc.requiresBrassKey = d.locked; gc.grantsBrassKey = d.key;
            BuildSign($"Tag_{d.n}", r, new Vector3(0f, 1.9f, 0f), d.key ? "KEY CHEST [E]" : (d.locked ? "LOCKED CHEST [E]" : "LOOT CHEST [E]"),
                d.locked ? Color.white : Palette.ShadowDark, d.locked ? mAwningRed : mGold, new Vector3(2.8f, 0.72f, 0.14f), 0f);
        }
    }

    private static void BuildGrabbableLootItems(Transform w)
    {
        // R.E.P.O. / Lethal Company carry & YEET items!
        // FRIEND BAGS (Peter's Suitcase & Casper's Bag) go to Star View Inn Room 304 -> [E] Open for cash & snacks!
        // Bazaar items go to Cairo Pawn & Drop for instant USD!
        var gl = new GameObject("GrabbableLootItems").transform; gl.SetParent(w, false);
        (string name, Vector3 pos, Vector3 sz, Material mat, int val, bool friendBag, int sch, int lays, int coins)[] items =
        {
            ("PETER'S SUITCASE", new Vector3(-8f, 0.45f, 2f), new Vector3(0.9f, 0.65f, 0.42f), mRed, 25, true, 1, 1, 0),
            ("GOLDEN AMPHORA", new Vector3(-46f, 0.55f, 22f), new Vector3(0.55f, 0.85f, 0.55f), mPalaceGold, 18, false, 0, 0, 0),
            ("PERFUME CRATE", new Vector3(44f, 0.45f, 44f), new Vector3(0.75f, 0.6f, 0.65f), mAwningPurple, 14, false, 0, 0, 0),
            ("SCHWEPPES PACK", new Vector3(-22f, 0.45f, 24f), new Vector3(0.7f, 0.5f, 0.5f), mGold, 10, false, 0, 0, 0),
            ("SPICE SACK", new Vector3(-58f, 0.45f, 94f), new Vector3(0.65f, 0.65f, 0.65f), mAwningOrange, 12, false, 0, 0, 0),
            ("CASPER'S BAG", new Vector3(92f, 0.45f, 44f), new Vector3(0.85f, 0.6f, 0.4f), mBlue, 22, true, 1, 0, 2),
            ("KEFFIYEH BUNDLE", new Vector3(60f, 0.45f, 118f), new Vector3(0.75f, 0.55f, 0.65f), mWhite, 13, false, 0, 0, 0),
            ("ANCIENT RELIC", new Vector3(-16f, 0.55f, 188f), new Vector3(0.65f, 0.8f, 0.65f), mTeal, 25, false, 0, 0, 0),
        };
        foreach (var it in items)
        {
            var box = Prim(PrimitiveType.Cube, it.name, gl, it.pos, it.sz, it.mat, true);
            // Layered hero prop details so luggage & artifacts look sculpted instead of plain cubes!
            if (it.name == "PETER'S SUITCASE")
            {
                Prim(PrimitiveType.Cube, "Rib", box.transform, new Vector3(0f, 0f, 0.52f), new Vector3(0.72f, 0.78f, 0.08f), mBlack);
                Prim(PrimitiveType.Cube, "HandleRailL", box.transform, new Vector3(-0.22f, 0.74f, 0f), new Vector3(0.06f, 0.55f, 0.12f), mSparkCanSilver);
                Prim(PrimitiveType.Cube, "HandleRailR", box.transform, new Vector3(0.22f, 0.74f, 0f), new Vector3(0.06f, 0.55f, 0.12f), mSparkCanSilver);
                Prim(PrimitiveType.Cube, "HandleGrip", box.transform, new Vector3(0f, 1.0f, 0f), new Vector3(0.55f, 0.10f, 0.18f), mBlack);
                Prim(PrimitiveType.Cylinder, "WhL", box.transform, new Vector3(-0.34f, -0.56f, 0f), new Vector3(0.20f, 0.12f, 0.20f), mBlack).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                Prim(PrimitiveType.Cylinder, "WhR", box.transform, new Vector3(0.34f, -0.56f, 0f), new Vector3(0.20f, 0.12f, 0.20f), mBlack).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            else if (it.name == "CASPER'S BAG")
            {
                Prim(PrimitiveType.Cube, "ZipperStripe", box.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.95f, 0.10f, 0.35f), mPalaceGold);
                Prim(PrimitiveType.Cube, "SidePocket", box.transform, new Vector3(0f, -0.05f, 0.55f), new Vector3(0.65f, 0.62f, 0.16f), mBlack);
                Prim(PrimitiveType.Cube, "Strap", box.transform, new Vector3(0f, 0.68f, 0f), new Vector3(0.62f, 0.32f, 0.14f), mBlack);
            }
            else if (it.name == "GOLDEN AMPHORA")
            {
                Prim(PrimitiveType.Sphere, "Belly", box.transform, new Vector3(0f, -0.08f, 0f), new Vector3(1.18f, 0.90f, 1.18f), mPalaceGold);
                Prim(PrimitiveType.Cylinder, "Neck", box.transform, new Vector3(0f, 0.58f, 0f), new Vector3(0.45f, 0.35f, 0.45f), mPalaceGold);
                Prim(PrimitiveType.Cylinder, "Rim", box.transform, new Vector3(0f, 0.90f, 0f), new Vector3(0.65f, 0.08f, 0.65f), mGold);
            }
            else if (it.name == "ANCIENT RELIC")
            {
                Prim(PrimitiveType.Cylinder, "BaseRing", box.transform, new Vector3(0f, -0.45f, 0f), new Vector3(1.15f, 0.10f, 1.15f), mPalaceGold);
                Prim(PrimitiveType.Sphere, "CoreOrb", box.transform, new Vector3(0f, 0.48f, 0f), new Vector3(0.75f, 0.65f, 0.75f), mGold);
            }
            else
            {
                Prim(PrimitiveType.Cube, "Band", box.transform, new Vector3(0f, 0f, 0f), new Vector3(1.04f, 0.18f, 1.04f), mPalaceGold);
            }
            var loot = box.AddComponent<GrabbableLoot>();
            loot.lootLabel = it.name;
            loot.sellValue = it.val;
            loot.isFriendBag = it.friendBag;
            loot.bonusSchweppes = it.sch;
            loot.bonusLays = it.lays;
            loot.bonusCoins = it.coins;
        }
    }

    private static void BuildCollectibles(Transform w)
    {
        var c = new GameObject("Memories").transform; c.SetParent(w, false);
        (string n, Vector3 p, string label, string line, int bonus)[] defs =
        {
            ("Clue_Receipt", new Vector3(24f, 0.90f, 16f), "DELAYED TICKET", "Krakow -> Frankfurt gate missed!", 5),
            ("Clue_USD", new Vector3(44f, 0.90f, 79f), "100 USD BILL", "bro nobody accepts USD in Cairo!", 6),
            ("Clue_2Zilla", new Vector3(-28f, 0.90f, 178f), "2 ZILLA COIN", "do you want 2 zilla??", 8),
            ("Clue_SiriNote", new Vector3(36f, 0.90f, 40f), "SIRI'S TEXT", "literally says: NO PERFUME!", 6),
            ("Clue_Sparkling", new Vector3(-24f, 0.90f, 112f), "SPARKLING H2O", "casper offered free still water!", 7),
        };
        var mUsd = PBR("UsdGreen", Palette.Hex("#4B8B4F"), null, null, 0.25f, 0.0f);
        var mPaper = PBR("TicketCream", Palette.Hex("#F4EFE2"), null, null, 0.25f, 0.0f);
        var mScreen = PBR("SiriScreen", Palette.Hex("#FF9AD0"), null, null, 0.9f, 0.1f, 0f, Palette.Hex("#FF5AA8") * 1.1f);
        var mWater = PBR("SparkWater", Palette.Hex("#78D2F5"), null, null, 0.92f, 0.1f);
        foreach (var d in defs)
        {
            float groundY = FindSupportY(d.p, 10f, out bool needsPed);
            float propY = needsPed ? Mathf.Max(groundY + 0.86f, d.p.y) : groundY;
            var g = new GameObject(d.n); g.transform.SetParent(c, false);
            g.transform.position = new Vector3(d.p.x, propY, d.p.z);
            if (needsPed)
                AddDisplayPedestal(g.transform, 0f, groundY - propY, d.n == "Clue_2Zilla");

            if (d.n == "Clue_Receipt")
            {
                Prim(PrimitiveType.Cube, "Ticket", g.transform, new Vector3(0f, 0.012f, 0f), new Vector3(0.42f, 0.014f, 0.22f), mPaper).transform.localRotation = Quaternion.Euler(0f, 18f, 0f);
                Prim(PrimitiveType.Cube, "RedStamp", g.transform, new Vector3(0.05f, 0.022f, 0.0f), new Vector3(0.14f, 0.005f, 0.07f), mRed).transform.localRotation = Quaternion.Euler(0f, 12f, 0f);
            }
            else if (d.n == "Clue_USD")
            {
                Prim(PrimitiveType.Cube, "BillStack", g.transform, new Vector3(0f, 0.032f, 0f), new Vector3(0.32f, 0.055f, 0.15f), mUsd).transform.localRotation = Quaternion.Euler(0f, -14f, 0f);
                Prim(PrimitiveType.Cube, "Band", g.transform, new Vector3(0f, 0.034f, 0f), new Vector3(0.08f, 0.060f, 0.156f), mWhite).transform.localRotation = Quaternion.Euler(0f, -14f, 0f);
            }
            else if (d.n == "Clue_2Zilla")
            {
                Prim(PrimitiveType.Cube, "Stand", g.transform, new Vector3(0f, 0.03f, 0f), new Vector3(0.34f, 0.06f, 0.22f), mRed);
                Prim(PrimitiveType.Cylinder, "CoinOuter", g.transform, new Vector3(0f, 0.21f, 0f), new Vector3(0.32f, 0.026f, 0.32f), mPalaceGold).transform.localRotation = Quaternion.Euler(78f, 12f, 0f);
                Prim(PrimitiveType.Cylinder, "CoinCore", g.transform, new Vector3(0f, 0.21f, 0f), new Vector3(0.20f, 0.030f, 0.20f), mSparkCanSilver).transform.localRotation = Quaternion.Euler(78f, 12f, 0f);
            }
            else if (d.n == "Clue_SiriNote")
            {
                Prim(PrimitiveType.Cube, "PhoneBody", g.transform, new Vector3(0f, 0.015f, 0f), new Vector3(0.18f, 0.022f, 0.34f), mBlack).transform.localRotation = Quaternion.Euler(0f, 20f, 0f);
                Prim(PrimitiveType.Cube, "Screen", g.transform, new Vector3(0f, 0.028f, 0f), new Vector3(0.155f, 0.004f, 0.29f), mScreen).transform.localRotation = Quaternion.Euler(0f, 20f, 0f);
            }
            else
            {
                Prim(PrimitiveType.Cylinder, "Bottle", g.transform, new Vector3(0f, 0.20f, 0f), new Vector3(0.14f, 0.20f, 0.14f), mGlassClear);
                Prim(PrimitiveType.Cylinder, "Liquid", g.transform, new Vector3(0f, 0.14f, 0f), new Vector3(0.125f, 0.13f, 0.125f), mWater);
                Prim(PrimitiveType.Cylinder, "Label", g.transform, new Vector3(0f, 0.16f, 0f), new Vector3(0.145f, 0.06f, 0.145f), mTeal);
                Prim(PrimitiveType.Cylinder, "Cap", g.transform, new Vector3(0f, 0.42f, 0f), new Vector3(0.065f, 0.03f, 0.065f), mBlue);
            }
            AddSoftClueGlow(g.transform, 0.008f, Palette.AccentGold, 0.58f);

            var cc = g.AddComponent<CairoCollectible>();
            cc.itemName = d.label; cc.chatLine = d.line; cc.bonusDollars = d.bonus;
        }
    }

    private static void SpawnEgyptianNPC(Transform p, string name, Vector3 pos, float yaw, string model, Color robeColor, bool keffiyeh, bool wave, bool holdSchweppes = false)
    {
        var r = new GameObject(name).transform; r.SetParent(p, false); r.localPosition = pos; r.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var tints = new Dictionary<string, Color>
        {
            { "LightBrown", robeColor },
            { "Red_Dark", robeColor },
            { "Purple", robeColor },
            { "Orange", robeColor },
            { "Skin", model == "Suit" || model == "Casual_Hoodie" ? Palette.Hex("#F0C8A8") : Palette.Hex("#B87E52") }
        };
        var rig = CharacterRigBuilder.SpawnRig(model, r, 1.0f, tints, periodicWave: wave, defaultState: "Idle");
        if (keffiyeh && rig != null)
            CharacterRigBuilder.AttachEgyptianKeffiyeh(rig, mWhite, mBlack);
        if (holdSchweppes && rig != null)
        {
            var rh = CharacterRigBuilder.FindBone(rig, "LowerArm.R");
            if (rh != null) BuildSchweppesBottle(rh, "HeldBottle", new Vector3(0.02f, 0.22f, 0.06f), 0.9f);
        }
    }

    private static void BuildHustlers(Transform w)
    {
        var hs = new GameObject("StreetHustlers").transform; hs.SetParent(w, false);
        // 12 Hustlers on CLEAN EMPTY ROAD LANES (zero props in path -> zero stuck/tweaking!)
        (string n, Vector3 a, Vector3 b, float spd, int amt, string line)[] defs =
        {
            ("Hustler_Main1", new Vector3(-7f, 0.02f, 22f), new Vector3(7f, 0.02f, 22f), 3.9f, 3, "quick $2 math trick — oops $3!"),
            ("Hustler_Main2", new Vector3(7f, 0.02f, 44f), new Vector3(-7f, 0.02f, 44f), 4.2f, 4, "ONLY camel to pyramids! $4!"),
            ("Hustler_Main3", new Vector3(-7f, 0.02f, 96f), new Vector3(7f, 0.02f, 96f), 4.4f, 5, "VIP souvenir tax! $5!"),
            ("Hustler_Main4", new Vector3(7f, 0.02f, 124f), new Vector3(-7f, 0.02f, 124f), 4.6f, 6, "no free road crossing! $6!"),
            ("Hustler_West1", new Vector3(-76f, 0.02f, 24f), new Vector3(-76f, 0.02f, 52f), 4.0f, 4, "best camel tour bro! $4!"),
            ("Hustler_West2", new Vector3(-76f, 0.02f, 92f), new Vector3(-76f, 0.02f, 126f), 4.2f, 5, "secret spice tax! $5!"),
            ("Hustler_East1", new Vector3(76f, 0.02f, 24f), new Vector3(76f, 0.02f, 54f), 4.2f, 6, "best exchange rate! -$6!"),
            ("Hustler_East2", new Vector3(76f, 0.02f, 94f), new Vector3(76f, 0.02f, 126f), 4.5f, 7, "VIP taxi meter broken! -$7!"),
            ("Hustler_CrossW", new Vector3(-56f, 0.02f, 72f), new Vector3(-20f, 0.02f, 72f), 4.3f, 4, "crossroad toll my friend!"),
            ("Hustler_CrossE", new Vector3(20f, 0.02f, 72f), new Vector3(56f, 0.02f, 72f), 4.3f, 5, "free perfume! oops $5!"),
            ("Hustler_PlatW", new Vector3(-52f, 0.02f, 178f), new Vector3(-16f, 0.02f, 178f), 4.8f, 6, "sphinx ticket check! -$6!"),
            ("Hustler_PlatE", new Vector3(16f, 0.02f, 178f), new Vector3(52f, 0.02f, 178f), 4.8f, 6, "pyramid photo fee! -$6!"),
        };
        string[] models = { "Casual_2", "Beach", "Adventurer" };
        for (int i = 0; i < defs.Length; i++)
        {
            var d = defs[i];
            var g = new GameObject(d.n); g.transform.SetParent(hs, false); g.transform.position = d.a;
            var tints = new Dictionary<string, Color>
            {
                { "Skin", Palette.Hex("#B3794D") },
                { "LightBrown", Palette.Hex("#C93A2B") },
                { "Green", Palette.Hex("#B83227") },
                { "Red_Dark", Palette.Hex("#B83227") }
            };
            var rig = CharacterRigBuilder.SpawnRig(models[i % models.Length], g.transform, 1.0f, tints, defaultState: "Walk", runThreshold: 5.5f);
            if (rig != null) CharacterRigBuilder.AttachEgyptianKeffiyeh(rig, mWhite, mBlack);
            var ai = g.AddComponent<CairoHustlerAI>();
            ai.pointA = d.a; ai.pointB = d.b; ai.speed = d.spd; ai.scamDollars = d.amt; ai.scamLine = d.line;
            g.AddComponent<RagdollTrigger>();
        }
    }

    private static void BuildPeterAndBoss(Transform w)
    {
        // Clean side-by-side crew lineup right outside Star View Inn ([P] cycles Peter's 4 skins!)
        // Supa stands separately behind the counter inside CigShop!
        var peter = new GameObject("PeterReunited").transform; peter.SetParent(w, false);
        peter.position = new Vector3(3.4f, 0.04f, -18f); peter.rotation = Quaternion.Euler(0f, 180f, 0f);
        CharacterRigBuilder.BuildCairoChaosPeter(peter, PeterSkinVariant.PyramidDrip, allowHotkeyCycle: true,
            out _, out _, out _, out _, out _);
        peter.gameObject.AddComponent<CairoCrewNPC>().member = CrewMemberKind.Peter;

        var casperGo = CharacterRigBuilder.BuildCasperNPC(w, "Crew_Casper", new Vector3(0.0f, 0.04f, -18f), 180f);
        if (casperGo != null) casperGo.AddComponent<CairoCrewNPC>().member = CrewMemberKind.Casper;
        var matGo = CharacterRigBuilder.BuildMateuszNPC(w, "Crew_Mateusz", new Vector3(-3.4f, 0.04f, -18f), 180f);
        if (matGo != null) matGo.AddComponent<CairoCrewNPC>().member = CrewMemberKind.Mateusz;

        // Keffiyeh Seller Boss waiting dramatically on the Giza Plateau in front of the Great Pyramid!
        var boss = new GameObject("KeffiyehSellerBoss").transform; boss.SetParent(w, false);
        boss.position = new Vector3(0f, 0.04f, 200f); boss.rotation = Quaternion.Euler(0f, 180f, 0f);
        var bTints = new Dictionary<string, Color>
        {
            { "Skin", Palette.Hex("#B87E52") },
            { "LightBrown", Palette.Hex("#CBE3F2") },
            { "White", Palette.Hex("#365C8C") },
            { "LightBlue", Palette.Hex("#365C8C") },
            { "Red_Dark", Palette.Hex("#365C8C") }
        };
        var bRig = CharacterRigBuilder.SpawnRig("Casual_2", boss, 1.12f, bTints, periodicWave: true);
        if (bRig != null)
            CharacterRigBuilder.DressKeffiyehBossAccessories(bRig, mBlack, mWhite, mRed, mLime, mTote, mWhite, mCigOrange);
        BuildSign("BossSign", boss, new Vector3(0f, 3.6f, 0f), "KEFFIYEH SELLER [E]\nBEST PRICE MY FRIEND!", Palette.ShadowDark, mAwningGold, new Vector3(4.8f, 1.25f, 0.24f), 180f);
        var ring = Prim(PrimitiveType.Cylinder, "BossBeacon", boss, new Vector3(0f, 0.02f, 0f), new Vector3(5.4f, 0.01f, 5.4f), mGold);
        var cs = boss.gameObject.AddComponent<CairoStoryStop>();
        cs.stopKind = CairoStopKind.KeffiyehBoss; cs.promptLabel = "[E] NEGOTIATE KEFFIYEH"; cs.interactRadius = 7.0f; cs.beaconRing = ring;
    }

    private static GameObject BuildPlayer(out FPPlayerController fp, out Camera cam, out GameObject schVM, out GameObject laysVM)
    {
        var go = new GameObject("FPPlayer_Cairo"); go.transform.position = new Vector3(2.4f, 0.15f, -51.5f);
        var cc = go.AddComponent<CharacterController>(); cc.height = 1.85f; cc.radius = 0.42f; cc.center = new Vector3(0f, 0.92f, 0f);
        var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera"; camGo.transform.SetParent(go.transform, false); camGo.transform.localPosition = new Vector3(0f, 1.62f, 0f);
        cam = camGo.AddComponent<Camera>(); cam.nearClipPlane = 0.08f; cam.farClipPlane = 500f; cam.fieldOfView = 68f;
        camGo.AddComponent<AudioListener>();
        var uac = camGo.AddComponent<UniversalAdditionalCameraData>(); uac.renderPostProcessing = true;

        fp = go.AddComponent<FPPlayerController>(); fp.playerCamera = cam; fp.walkSpeed = 7.8f; fp.sprintSpeed = 13.0f; fp.jumpVelocity = 7.6f;

        schVM = new GameObject("VM_Schweppes"); schVM.transform.SetParent(camGo.transform, false);
        schVM.transform.localPosition = new Vector3(0.42f, -0.34f, 0.72f); schVM.transform.localRotation = Quaternion.Euler(-8f, -12f, 8f);
        BuildSchweppesBottle(schVM.transform, "Bottle", Vector3.zero, 1.15f); schVM.SetActive(false);

        laysVM = new GameObject("VM_Lays"); laysVM.transform.SetParent(camGo.transform, false);
        laysVM.transform.localPosition = new Vector3(0.42f, -0.30f, 0.72f); laysVM.transform.localRotation = Quaternion.Euler(-8f, -18f, 10f);
        BuildLaysBag(laysVM.transform, "Bag", Vector3.zero, paprika: false, scale: 1.05f); laysVM.SetActive(false);

        // [3] Cigarette & Brass Lighter (sleek realistic proportions)
        var cigVM = new GameObject("VM_Cig"); cigVM.transform.SetParent(camGo.transform, false);
        cigVM.transform.localPosition = new Vector3(0.30f, -0.22f, 0.56f); cigVM.transform.localRotation = Quaternion.Euler(68f, -22f, 8f);
        cigVM.transform.localScale = Vector3.one * 0.72f;
        Prim(PrimitiveType.Cylinder, "Filter", cigVM.transform, new Vector3(0f, -0.09f, 0f), new Vector3(0.028f, 0.042f, 0.028f), mOrange);
        Prim(PrimitiveType.Cylinder, "Paper", cigVM.transform, new Vector3(0f, 0.03f, 0f), new Vector3(0.026f, 0.09f, 0.026f), mWhite);
        Prim(PrimitiveType.Sphere, "Ember", cigVM.transform, new Vector3(0f, 0.13f, 0f), new Vector3(0.030f, 0.030f, 0.030f), mCigOrange);
        Prim(PrimitiveType.Cube, "Lighter", cigVM.transform, new Vector3(0.11f, -0.02f, 0.03f), new Vector3(0.052f, 0.105f, 0.024f), mPalaceGold);
        cigVM.SetActive(false);

        // [4] 2 Zilla Coin (polished Polish 2 złoty decoy!)
        var coinVM = new GameObject("VM_2Zilla"); coinVM.transform.SetParent(camGo.transform, false);
        coinVM.transform.localPosition = new Vector3(0.34f, -0.24f, 0.58f); coinVM.transform.localRotation = Quaternion.Euler(65f, -18f, 12f);
        Prim(PrimitiveType.Cylinder, "OuterRing", coinVM.transform, Vector3.zero, new Vector3(0.16f, 0.018f, 0.16f), mPalaceGold);
        Prim(PrimitiveType.Cylinder, "InnerCore", coinVM.transform, Vector3.zero, new Vector3(0.105f, 0.022f, 0.105f), PBR("CoinSilver", new Color(0.86f, 0.88f, 0.92f), null, null, 0.92f, 0.96f));
        coinVM.SetActive(false);

        // [5] Sparkling Water slim metallic blue-and-silver can!
        var waterVM = new GameObject("VM_Water"); waterVM.transform.SetParent(camGo.transform, false);
        waterVM.transform.localPosition = new Vector3(0.40f, -0.32f, 0.68f); waterVM.transform.localRotation = Quaternion.Euler(-6f, -18f, 8f);
        BuildSparklingCan(waterVM.transform, "Can", Vector3.zero, 1.35f);
        waterVM.SetActive(false);

        // [6] Siri's Perfume bottle (luxury gold-trimmed crystal flacon!)
        var perfVM = new GameObject("VM_Perfume"); perfVM.transform.SetParent(camGo.transform, false);
        perfVM.transform.localPosition = new Vector3(0.34f, -0.28f, 0.62f); perfVM.transform.localRotation = Quaternion.Euler(-4f, -14f, 6f);
        var mPerfGlass = PBR("PerfumeGlass", new Color(0.84f, 0.60f, 0.94f), null, null, 0.96f, 0.25f);
        Prim(PrimitiveType.Cylinder, "BaseGold", perfVM.transform, new Vector3(0f, 0.00f, 0f), new Vector3(0.135f, 0.015f, 0.135f), mPalaceGold);
        Prim(PrimitiveType.Cylinder, "Flacon", perfVM.transform, new Vector3(0f, 0.085f, 0f), new Vector3(0.125f, 0.085f, 0.125f), mPerfGlass);
        Prim(PrimitiveType.Cylinder, "LabelBand", perfVM.transform, new Vector3(0f, 0.085f, 0f), new Vector3(0.129f, 0.028f, 0.129f), mWhite);
        Prim(PrimitiveType.Cylinder, "Shoulder", perfVM.transform, new Vector3(0f, 0.175f, 0f), new Vector3(0.075f, 0.02f, 0.075f), mPalaceGold);
        Prim(PrimitiveType.Cylinder, "Nozzle", perfVM.transform, new Vector3(0f, 0.215f, 0f), new Vector3(0.040f, 0.028f, 0.040f), mPalaceGold);
        Prim(PrimitiveType.Cylinder, "Cap", perfVM.transform, new Vector3(0f, 0.265f, 0f), new Vector3(0.056f, 0.028f, 0.056f), mBlack);
        perfVM.SetActive(false);

        // [7] White Bucket Hat with bold red "EGYPT" text!
        var hatVM = new GameObject("VM_EgyptHat"); hatVM.transform.SetParent(camGo.transform, false);
        hatVM.transform.localPosition = new Vector3(0.32f, -0.24f, 0.62f); hatVM.transform.localRotation = Quaternion.Euler(14f, -24f, 10f);
        var tHat = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_EgyptBucketHat.png");
        var mHatText = Lit("EgyptHatBand", Color.white, tHat, smooth: 0.14f);
        var mHatWhite = PBR("EgyptHatWhite", new Color(0.96f, 0.96f, 0.94f), null, null, smooth: 0.12f);
        var mHatRed = PBR("EgyptHatRed", new Color(0.82f, 0.12f, 0.12f), null, null, smooth: 0.18f);
        Prim(PrimitiveType.Cylinder, "Brim", hatVM.transform, new Vector3(0f, -0.04f, 0f), new Vector3(0.34f, 0.012f, 0.34f), mHatWhite);
        Prim(PrimitiveType.Cylinder, "BrimTrim", hatVM.transform, new Vector3(0f, -0.04f, 0f), new Vector3(0.346f, 0.008f, 0.346f), mHatRed);
        Prim(PrimitiveType.Cylinder, "Crown", hatVM.transform, new Vector3(0f, 0.045f, 0f), new Vector3(0.21f, 0.085f, 0.21f), mHatText);
        Prim(PrimitiveType.Cylinder, "Top", hatVM.transform, new Vector3(0f, 0.125f, 0f), new Vector3(0.195f, 0.015f, 0.195f), mHatWhite);
        hatVM.SetActive(false);

        var inv = go.AddComponent<CairoSnackInventory>();
        inv.schweppesViewmodel = schVM; inv.laysViewmodel = laysVM;
        inv.cigViewmodel = cigVM; inv.coinViewmodel = coinVM;
        inv.waterViewmodel = waterVM; inv.perfumeViewmodel = perfVM;
        inv.hatViewmodel = hatVM;
        return go;
    }

    private static RectTransform UIPanel(string n, Transform p, Vector2 ancMin, Vector2 ancMax, Vector2 pos, Vector2 sz, Color col)
    {
        var g = new GameObject(n, typeof(RectTransform), typeof(Image)); g.transform.SetParent(p, false);
        var rt = g.GetComponent<RectTransform>(); rt.anchorMin = ancMin; rt.anchorMax = ancMax; rt.anchoredPosition = pos; rt.sizeDelta = sz;
        var im = g.GetComponent<Image>(); im.sprite = solidSprite; im.color = col;
        return rt;
    }

    private static TextMeshProUGUI UIText(string n, Transform p, string txt, float sz, Color col, TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var g = new GameObject(n, typeof(RectTransform), typeof(TextMeshProUGUI)); g.transform.SetParent(p, false);
        var t = g.GetComponent<TextMeshProUGUI>(); if (tmpFont != null) t.font = tmpFont;
        t.text = txt; t.fontSize = sz; t.color = col; t.alignment = align;
        return t;
    }

    private static Button UIBtn(string n, Transform p, string label, Color bg, Color fg, Vector2 pos, Vector2 sz, out TextMeshProUGUI outLbl)
    {
        var rt = UIPanel(n, p, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, sz, bg);
        var b = rt.gameObject.AddComponent<Button>();
        outLbl = UIText("Lbl", rt, label, 20f, fg);
        outLbl.rectTransform.anchorMin = Vector2.zero; outLbl.rectTransform.anchorMax = Vector2.one; outLbl.rectTransform.sizeDelta = Vector2.zero;
        return b;
    }

    private static void BuildUI(CairoDirector dir, GameObject playerGo, GameObject schVM, GameObject laysVM, Camera cam)
    {
        var cGo = new GameObject("CairoCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var cv = cGo.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay;
        var cs = cGo.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1280f, 720f);

        // Title Overlay
        var title = UIPanel("TitlePanel", cGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.08f, 0.06f, 0.05f, 0.72f));
        var tt = UIText("T", title, "LEVEL 3: GIZA OPEN WORLD", 48f, Palette.AccentGold); tt.rectTransform.anchoredPosition = new Vector2(0f, 110f); tt.rectTransform.sizeDelta = new Vector2(1100f, 80f);
        var sub = UIText("S", title, "6 STREETS • 11 WALK-IN STORES • MINIMAP [TAB] • PAWN DROP [G] • 4-SKIN PETER [P]", 16f, Color.white); sub.rectTransform.anchoredPosition = new Vector2(0f, 40f); sub.rectTransform.sizeDelta = new Vector2(1100f, 40f);
        dir.playButton = UIBtn("PlayCairo", title, "WAKE UP IN STAR VIEW INN", Palette.HazardOrange, Color.white, new Vector2(0f, -50f), new Vector2(360f, 60f), out _);
        dir.titlePanel = title.gameObject;

        // HUD
        var hud = UIPanel("HUDPanel", cGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0));
        hud.GetComponent<Image>().raycastTarget = false;
        dir.hudPanel = hud.gameObject;

        // Top-Left ONE-AT-A-TIME Resident Evil Objective Card!
        var cl = UIPanel("Checklist", hud, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(182f, -56f), new Vector2(340f, 92f), new Color(0.06f, 0.09f, 0.14f, 0.88f));
        UIPanel("TaskGoldBar", cl, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(2f, 0f), new Vector2(4f, 0f), Palette.AccentGold).GetComponent<Image>().raycastTarget = false;
        dir.checklistText = UIText("Chk", cl, "", 13.0f, Palette.LightText, TextAlignmentOptions.TopLeft);
        dir.checklistText.richText = true;
        dir.checklistText.rectTransform.anchorMin = Vector2.zero; dir.checklistText.rectTransform.anchorMax = Vector2.one;
        dir.checklistText.rectTransform.offsetMin = new Vector2(14f, 8f); dir.checklistText.rectTransform.offsetMax = new Vector2(-10f, -10f);

        // Squad Patience Meter right under Active Task!
        var patBox = UIPanel("PatienceBox", hud, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(182f, -124f), new Vector2(340f, 26f), new Color(0.08f, 0.11f, 0.16f, 0.85f));
        var patFillRt = UIPanel("Fill", patBox, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.24f, 0.84f, 0.48f));
        var patFill = patFillRt.GetComponent<Image>(); patFill.type = Image.Type.Filled; patFill.fillMethod = Image.FillMethod.Horizontal; patFill.fillAmount = 0.85f;
        var patTxt = UIText("Lbl", patBox, "PATIENCE 85%  •  VIBING", 12.5f, Color.white);
        patTxt.rectTransform.anchorMin = Vector2.zero; patTxt.rectTransform.anchorMax = Vector2.one; patTxt.rectTransform.sizeDelta = Vector2.zero;
        var pat = patBox.gameObject.AddComponent<FriendsPatienceHUD>(); pat.fillBar = patFill; pat.labelText = patTxt;

        // Top-Center Zone Bar
        var zBar = UIPanel("ZoneBar", hud, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(460f, 32f), new Color(0.08f, 0.11f, 0.16f, 0.80f));
        dir.zoneText = UIText("Zone", zBar, "AL MANSOUREYA RD", 14.5f, Palette.PropTealLight);
        dir.zoneText.rectTransform.anchorMin = Vector2.zero; dir.zoneText.rectTransform.anchorMax = Vector2.one; dir.zoneText.rectTransform.sizeDelta = Vector2.zero;

        // Top-Right Wallet
        var wBar = UIPanel("WalletBar", hud, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-108f, -24f), new Vector2(196f, 36f), new Color(0.08f, 0.11f, 0.16f, 0.86f));
        dir.walletText = UIText("Wallet", wBar, "$40 USD", 20f, Palette.AccentGold);
        dir.walletText.rectTransform.anchorMin = Vector2.zero; dir.walletText.rectTransform.anchorMax = Vector2.one; dir.walletText.rectTransform.sizeDelta = Vector2.zero;

        // Top-Right REAL CORNER GPS MINIMAP ([Tab] expands!)
        var mmBox = UIPanel("Minimap", hud, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -54f), new Vector2(196f, 196f), new Color(0.08f, 0.10f, 0.14f, 0.92f));
        mmBox.pivot = new Vector2(1f, 1f);
        var mapImgGo = new GameObject("MapImg", typeof(RectTransform), typeof(RawImage)); mapImgGo.transform.SetParent(mmBox, false);
        var mapRt = mapImgGo.GetComponent<RectTransform>(); mapRt.anchorMin = Vector2.zero; mapRt.anchorMax = Vector2.one; mapRt.offsetMin = new Vector2(5f, 18f); mapRt.offsetMax = new Vector2(-5f, -5f);
        var arrowRt = UIPanel("PlayerArrow", mapRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12f, 12f), new Color(1f, 1f, 1f, 0.98f));
        UIText("Tip", arrowRt, "▲", 14f, Color.cyan).rectTransform.sizeDelta = new Vector2(16f, 16f);
        var mmHint = UIText("Hint", mmBox, "[TAB] BIG MAP", 10.5f, Palette.AccentGold);
        mmHint.rectTransform.anchorMin = new Vector2(0f, 0f); mmHint.rectTransform.anchorMax = new Vector2(1f, 0f); mmHint.rectTransform.anchoredPosition = new Vector2(0f, 9f); mmHint.rectTransform.sizeDelta = new Vector2(0f, 16f);
        var mm = mmBox.gameObject.AddComponent<GizaMinimap>();
        mm.player = playerGo.transform; mm.container = mmBox; mm.mapImage = mapImgGo.GetComponent<RawImage>(); mm.playerArrow = arrowRt; mm.hintText = mmHint;

        // Center Banner + Prompt Pill + Bottom Controls
        var bn = UIText("Banner", hud, "", 24f, Palette.AccentGold); bn.rectTransform.anchoredPosition = new Vector2(0f, 150f); bn.rectTransform.sizeDelta = new Vector2(960f, 44f); bn.gameObject.SetActive(false); dir.bannerText = bn;

        // Top-Center Objective Compass Readout + 3D Golden Beacon Pillar!
        var cmpBg = UIPanel("CompassBar", hud, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(460f, 26f), new Color(0.06f, 0.08f, 0.12f, 0.84f));
        var cmpTxt = UIText("CmpTxt", cmpBg, "▲ TARGET", 13.5f, Palette.AccentGold);
        cmpTxt.rectTransform.anchorMin = Vector2.zero; cmpTxt.rectTransform.anchorMax = Vector2.one; cmpTxt.rectTransform.sizeDelta = Vector2.zero;
        string bp = $"{MatDir}/MatCairo_ObjectiveBeacon.mat";
        var beaconMat = AssetDatabase.LoadAssetAtPath<Material>(bp);
        if (beaconMat == null)
        {
            beaconMat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(beaconMat, bp);
        }
        beaconMat.SetColor("_BaseColor", new Color(0.98f, 0.80f, 0.24f, 0.22f));
        beaconMat.renderQueue = 3000;
        EditorUtility.SetDirty(beaconMat);
        var beacon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        beacon.name = "ObjectiveBeacon";
        Object.DestroyImmediate(beacon.GetComponent<Collider>());
        beacon.GetComponent<Renderer>().sharedMaterial = beaconMat;
        beacon.SetActive(false);
        var wp = dir.gameObject.AddComponent<CairoObjectiveWaypoint>();
        wp.beaconPillar = beacon;
        wp.compassText = cmpTxt;

        // Race Timer HUD pill
        var raceTxt = UIText("RaceHud", hud, "", 24f, Palette.PropTealLight);
        raceTxt.rectTransform.anchorMin = new Vector2(0.5f, 1f); raceTxt.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        raceTxt.rectTransform.anchoredPosition = new Vector2(0f, -94f); raceTxt.rectTransform.sizeDelta = new Vector2(480f, 36f);
        var raceComp = Object.FindAnyObjectByType<GizaCheckpointRace>();
        if (raceComp != null) raceComp.raceHudText = raceTxt;

        // 2-Zilla Haggle Timing Minigame Modal
        var hm = UIPanel("HaggleModal", cGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 220f), new Color(0.08f, 0.11f, 0.16f, 0.96f));
        UIPanel("HGoldTop", hm, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -3f), new Vector2(0f, 6f), Palette.AccentGold).GetComponent<Image>().raycastTarget = false;
        var hTitle = UIText("HT", hm, "2 ZILLA HAGGLE • ROUND 1/3", 21f, Palette.AccentGold);
        hTitle.rectTransform.anchoredPosition = new Vector2(0f, 74f); hTitle.rectTransform.sizeDelta = new Vector2(500f, 34f);
        var hStat = UIText("HS", hm, "HIT [SPACE] IN THE GREEN SWEET SPOT!", 15f, Color.white);
        hStat.rectTransform.anchoredPosition = new Vector2(0f, 38f); hStat.rectTransform.sizeDelta = new Vector2(500f, 28f);
        var hBar = UIPanel("HBar", hm, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -12f), new Vector2(440f, 38f), new Color(0.20f, 0.22f, 0.26f, 1f));
        var hSweet = UIPanel("HSweet", hBar, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110f, 38f), new Color(0.20f, 0.84f, 0.44f, 0.95f));
        var hNeedle = UIPanel("HNeedle", hBar, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 54f), Palette.AccentGold);
        var hClose = UIBtn("HClose", hm, "CANCEL [ESC]", Palette.WallPanel, Color.white, new Vector2(0f, -76f), new Vector2(180f, 34f), out _);
        hm.gameObject.SetActive(false);
        var haggleComp = Object.FindAnyObjectByType<CairoHaggleMinigame>();
        if (haggleComp != null)
        {
            haggleComp.modal = hm.gameObject;
            haggleComp.barArea = hBar;
            haggleComp.sweetSpot = hSweet;
            haggleComp.needle = hNeedle;
            haggleComp.titleText = hTitle;
            haggleComp.statusText = hStat;
            haggleComp.closeBtn = hClose;
        }
        var pp = UIPanel("PromptPill", hud, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -155f), new Vector2(400f, 42f), new Color(0.08f, 0.11f, 0.16f, 0.90f));
        dir.promptPillText = UIText("PT", pp, "", 17f, Palette.AccentGold); dir.promptPillText.rectTransform.anchorMin = Vector2.zero; dir.promptPillText.rectTransform.anchorMax = Vector2.one; dir.promptPillText.rectTransform.sizeDelta = Vector2.zero;
        pp.gameObject.SetActive(false); dir.promptPill = pp.gameObject;

        // Subtle white-cotton bucket hat sun-brim overlay along top edge when worn ([7])!
        var brim = UIPanel("HatBrimOverlay", cGo.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -14f), new Vector2(0f, 28f), new Color(0.95f, 0.94f, 0.91f, 0.72f));
        brim.GetComponent<Image>().raycastTarget = false;
        UIPanel("HatRedLine", brim, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 2f), new Vector2(0f, 4f), new Color(0.80f, 0.12f, 0.12f, 0.92f)).GetComponent<Image>().raycastTarget = false;
        brim.gameObject.SetActive(false);

        var itemBar = UIPanel("ItemBelt", hud, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 58f), new Vector2(1140f, 32f), new Color(0.06f, 0.08f, 0.12f, 0.86f));
        var itemTxt = UIText("IT", itemBar, "", 11.4f, Color.white);
        itemTxt.rectTransform.anchorMin = Vector2.zero; itemTxt.rectTransform.anchorMax = Vector2.one; itemTxt.rectTransform.sizeDelta = Vector2.zero;
        var inv = playerGo.GetComponent<CairoSnackInventory>();
        if (inv != null) { inv.snackHudText = itemTxt; inv.hatBrimOverlay = brim.gameObject; }

        var bot = UIPanel("BottomBar", hud, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(1060f, 30f), new Color(0.08f, 0.11f, 0.16f, 0.78f));
        var bt = UIText("BT", bot, "WASD: WALK • E: INSPECT • J: JOURNAL • 1-7: ITEMS • LMB: USE • G: LOOT • F: SHOVE • P: PETER SKIN • TAB: MAP • C: CAM • T: TIME", 10.6f, Color.white);
        bt.rectTransform.anchorMin = Vector2.zero; bt.rectTransform.anchorMax = Vector2.one; bt.rectTransform.sizeDelta = Vector2.zero;

        // Chat Toast (lifted cleanly above the ItemBelt bar!)
        var ch = UIPanel("ChatBubble", hud, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(220f, 126f), new Vector2(400f, 70f), new Color(0.08f, 0.11f, 0.16f, 0.90f));
        dir.chatSenderText = UIText("CS", ch, "", 13f, Palette.AccentGold, TextAlignmentOptions.Left); dir.chatSenderText.rectTransform.anchoredPosition = new Vector2(0f, 18f); dir.chatSenderText.rectTransform.sizeDelta = new Vector2(370f, 22f);
        dir.chatMessageText = UIText("CM", ch, "", 14f, Color.white, TextAlignmentOptions.Left); dir.chatMessageText.rectTransform.anchoredPosition = new Vector2(0f, -10f); dir.chatMessageText.rectTransform.sizeDelta = new Vector2(370f, 36f);
        ch.gameObject.SetActive(false); dir.chatBubble = ch.gameObject;

        // Paranoia Vignette
        var pv = UIPanel("ParanoiaVig", cGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.55f, 0.16f, 0.85f, 0f));
        pv.GetComponent<Image>().raycastTarget = false; pv.SetAsFirstSibling(); dir.paranoiaVignette = pv.GetComponent<Image>();

        // Choice Modal
        var cm = UIPanel("ChoiceModal", cGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 300f), new Color(0.08f, 0.11f, 0.16f, 0.96f));
        dir.choiceTitleText = UIText("CT", cm, "", 24f, Palette.AccentGold); dir.choiceTitleText.rectTransform.anchoredPosition = new Vector2(0f, 102f); dir.choiceTitleText.rectTransform.sizeDelta = new Vector2(520f, 40f);
        dir.choiceBodyText = UIText("CB", cm, "", 16f, Color.white); dir.choiceBodyText.rectTransform.anchoredPosition = new Vector2(0f, 24f); dir.choiceBodyText.rectTransform.sizeDelta = new Vector2(500f, 96f);
        dir.choiceBtnA = UIBtn("BtnA", cm, "A", Palette.PropTeal, Color.white, new Vector2(0f, -52f), new Vector2(460f, 44f), out dir.choiceLabelA);
        dir.choiceBtnB = UIBtn("BtnB", cm, "B", Palette.HazardRed, Color.white, new Vector2(0f, -108f), new Vector2(460f, 44f), out dir.choiceLabelB);
        cm.gameObject.SetActive(false); dir.choiceModal = cm.gameObject;

        // Note Modal
        var nm = UIPanel("NoteModal", cGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460f, 260f), new Color(0.95f, 0.90f, 0.78f, 0.98f));
        dir.noteTitleText = UIText("NT", nm, "", 21f, Palette.ShadowDark); dir.noteTitleText.rectTransform.anchoredPosition = new Vector2(0f, 88f); dir.noteTitleText.rectTransform.sizeDelta = new Vector2(420f, 36f);
        dir.noteBodyText = UIText("NB", nm, "", 16f, Palette.ShadowDark); dir.noteBodyText.rectTransform.anchoredPosition = new Vector2(0f, 8f); dir.noteBodyText.rectTransform.sizeDelta = new Vector2(420f, 110f);
        dir.noteCloseBtn = UIBtn("Close", nm, "SAVED TO JOURNAL [ESC]", Palette.ShadowDark, Palette.AccentGold, new Vector2(0f, -86f), new Vector2(260f, 40f), out _);
        nm.gameObject.SetActive(false); dir.noteModal = nm.gameObject;

        // Resident Evil-style Trip Diary / Journal Modal ([J]!)
        var jm = UIPanel("JournalModal", cGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 480f), new Color(0.11f, 0.13f, 0.18f, 0.96f));
        UIPanel("JGoldTop", jm, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -3f), new Vector2(0f, 6f), Palette.AccentGold).GetComponent<Image>().raycastTarget = false;
        var jHdr = UIText("JHdr", jm, "TRIP JOURNAL  •  LOST PASSENGER", 22f, Palette.AccentGold, TextAlignmentOptions.Left);
        jHdr.rectTransform.anchoredPosition = new Vector2(-145f, 200f); jHdr.rectTransform.sizeDelta = new Vector2(450f, 36f);
        var jStepBg = UIPanel("JStepBg", jm, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 128f), new Vector2(740f, 82f), new Color(0.06f, 0.08f, 0.12f, 0.90f));
        var jStep = UIText("JStep", jStepBg, "", 15f, Color.white, TextAlignmentOptions.Left);
        jStep.richText = true;
        jStep.rectTransform.anchorMin = Vector2.zero; jStep.rectTransform.anchorMax = Vector2.one;
        jStep.rectTransform.offsetMin = new Vector2(16f, 8f); jStep.rectTransform.offsetMax = new Vector2(-16f, -8f);
        var jCodes = UIText("JCodes", jm, "", 16f, Palette.PropTealLight, TextAlignmentOptions.Left);
        jCodes.richText = true;
        jCodes.rectTransform.anchoredPosition = new Vector2(0f, 56f); jCodes.rectTransform.sizeDelta = new Vector2(740f, 48f);
        var jPage = UIPanel("JPage", jm, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -66f), new Vector2(740f, 178f), new Color(0.95f, 0.90f, 0.78f, 0.98f));
        var jCnt = UIText("JCnt", jm, "COLLECTED NOTES: 0 / 12", 13.5f, Palette.AccentGold, TextAlignmentOptions.Right);
        jCnt.rectTransform.anchoredPosition = new Vector2(210f, 200f); jCnt.rectTransform.sizeDelta = new Vector2(300f, 26f);
        var jEntryHdr = UIText("JEHdr", jPage, "NO NOTES YET", 18f, Palette.ShadowDark, TextAlignmentOptions.Left);
        jEntryHdr.rectTransform.anchoredPosition = new Vector2(0f, 60f); jEntryHdr.rectTransform.sizeDelta = new Vector2(690f, 32f);
        var jEntryBody = UIText("JEBody", jPage, "", 15.5f, Palette.ShadowDark, TextAlignmentOptions.TopLeft);
        jEntryBody.rectTransform.anchoredPosition = new Vector2(0f, -18f); jEntryBody.rectTransform.sizeDelta = new Vector2(690f, 114f);
        var jPrev = UIBtn("JPrev", jm, "< PREV", Palette.WallPanel, Color.white, new Vector2(-240f, -196f), new Vector2(140f, 40f), out _);
        var jClose = UIBtn("JClose", jm, "CLOSE [J / ESC]", Palette.HazardOrange, Color.white, new Vector2(0f, -196f), new Vector2(220f, 40f), out _);
        var jNext = UIBtn("JNext", jm, "NEXT >", Palette.WallPanel, Color.white, new Vector2(240f, -196f), new Vector2(140f, 40f), out _);
        jm.gameObject.SetActive(false);

        var journal = dir.gameObject.AddComponent<CairoJournal>();
        journal.journalModal = jm.gameObject;
        journal.activeStepText = jStep;
        journal.codesText = jCodes;
        journal.entryCountText = jCnt;
        journal.entryHeaderText = jEntryHdr;
        journal.entryBodyText = jEntryBody;
        journal.prevEntryBtn = jPrev;
        journal.nextEntryBtn = jNext;
        journal.closeBtn = jClose;

        // Vault Keypad Modal
        var vm = UIPanel("VaultModal", cGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360f, 420f), new Color(0.08f, 0.11f, 0.16f, 0.97f));
        dir.vaultDisplayText = UIText("VD", vm, "____", 34f, Palette.PropTealLight); dir.vaultDisplayText.rectTransform.anchoredPosition = new Vector2(0f, 160f); dir.vaultDisplayText.rectTransform.sizeDelta = new Vector2(300f, 48f);
        dir.vaultFeedbackText = UIText("VF", vm, "", 14f, Palette.AccentGold); dir.vaultFeedbackText.rectTransform.anchoredPosition = new Vector2(0f, 120f); dir.vaultFeedbackText.rectTransform.sizeDelta = new Vector2(300f, 28f);
        dir.vaultDigitBtns = new Button[10];
        for (int i = 0; i < 10; i++)
        {
            float bx = (i == 0) ? 0f : (((i - 1) % 3) - 1) * 78f;
            float by = (i == 0) ? -105f : 60f - ((i - 1) / 3) * 55f;
            dir.vaultDigitBtns[i] = UIBtn($"D_{i}", vm, i.ToString(), Palette.PanelDark, Color.white, new Vector2(bx, by), new Vector2(68f, 46f), out _);
        }
        dir.vaultClearBtn = UIBtn("VC", vm, "CLR", Palette.HazardRed, Color.white, new Vector2(-78f, -105f), new Vector2(68f, 46f), out _);
        dir.vaultEnterBtn = UIBtn("VE", vm, "OK", Palette.PropTeal, Color.white, new Vector2(78f, -105f), new Vector2(68f, 46f), out _);
        dir.vaultCloseBtn = UIBtn("VCl", vm, "CLOSE [ESC]", Palette.ShadowDark, Color.white, new Vector2(0f, -168f), new Vector2(180f, 36f), out _);
        vm.gameObject.SetActive(false); dir.vaultModal = vm.gameObject;

        // Sphinx Modal
        var sm = UIPanel("SphinxModal", cGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460f, 300f), new Color(0.10f, 0.08f, 0.16f, 0.97f));
        dir.sphinxDisplayText = UIText("SD", sm, "", 24f, Palette.AccentGold); dir.sphinxDisplayText.rectTransform.anchoredPosition = new Vector2(0f, 96f); dir.sphinxDisplayText.rectTransform.sizeDelta = new Vector2(420f, 40f);
        dir.sphinxFeedbackText = UIText("SF", sm, "", 14f, Palette.PropTealLight); dir.sphinxFeedbackText.rectTransform.anchoredPosition = new Vector2(0f, 54f); dir.sphinxFeedbackText.rectTransform.sizeDelta = new Vector2(420f, 28f);
        string[] rNames = { "SUN", "CAMEL", "SCARAB", "EYE" };
        dir.sphinxRuneBtns = new Button[4];
        for (int i = 0; i < 4; i++)
            dir.sphinxRuneBtns[i] = UIBtn($"R_{rNames[i]}", sm, rNames[i], Palette.Hex("#6C3B8E"), Color.white, new Vector2(-156f + i * 104f, -8f), new Vector2(96f, 48f), out _);
        dir.sphinxClearBtn = UIBtn("SC", sm, "RESET", Palette.HazardRed, Color.white, new Vector2(-80f, -88f), new Vector2(140f, 38f), out _);
        dir.sphinxCloseBtn = UIBtn("SCl", sm, "CLOSE [ESC]", Palette.ShadowDark, Color.white, new Vector2(80f, -88f), new Vector2(140f, 38f), out _);
        sm.gameObject.SetActive(false); dir.sphinxModal = sm.gameObject;

        // NILE GOLD CASINO Betting Modal (Slots, Roulette, Blackjack 21!)
        var casM = UIPanel("CasinoModal", cGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 470f), new Color(0.11f, 0.05f, 0.08f, 0.97f));
        UIPanel("CasGoldTop", casM, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -3f), new Vector2(0f, 6f), Palette.AccentGold).GetComponent<Image>().raycastTarget = false;
        var casTitle = UIText("CasTitle", casM, "NILE GOLD CASINO", 23f, Palette.AccentGold);
        casTitle.rectTransform.anchoredPosition = new Vector2(0f, 200f); casTitle.rectTransform.sizeDelta = new Vector2(640f, 36f);
        var casWallet = UIText("CasWallet", casM, "WALLET: $40 USD", 17f, Palette.AccentGold, TextAlignmentOptions.Left);
        casWallet.rectTransform.anchoredPosition = new Vector2(-180f, 164f); casWallet.rectTransform.sizeDelta = new Vector2(280f, 28f);
        var casBetLbl = UIText("CasBetLbl", casM, "CURRENT BET: $10 USD", 16f, Palette.PropTealLight, TextAlignmentOptions.Right);
        casBetLbl.rectTransform.anchoredPosition = new Vector2(180f, 164f); casBetLbl.rectTransform.sizeDelta = new Vector2(280f, 28f);

        // Game Tabs
        var tabSlots = UIBtn("TabSlots", casM, "SLOTS", Palette.Hex("#9E2A2B"), Color.white, new Vector2(-200f, 122f), new Vector2(180f, 34f), out _);
        var tabRoul = UIBtn("TabRoul", casM, "ROULETTE", Palette.Hex("#0F6A3B"), Color.white, new Vector2(0f, 122f), new Vector2(180f, 34f), out _);
        var tabBj = UIBtn("TabBj", casM, "BLACKJACK", Palette.Hex("#1E467A"), Color.white, new Vector2(200f, 122f), new Vector2(180f, 34f), out _);

        // Bet Size Picker
        var b5 = UIBtn("Bet5", casM, "BET $5", Palette.PanelDark, Palette.AccentGold, new Vector2(-130f, -128f), new Vector2(115f, 34f), out _);
        var b10 = UIBtn("Bet10", casM, "BET $10", Palette.PanelDark, Palette.AccentGold, new Vector2(0f, -128f), new Vector2(115f, 34f), out _);
        var b25 = UIBtn("Bet25", casM, "BET $25", Palette.PanelDark, Palette.AccentGold, new Vector2(130f, -128f), new Vector2(115f, 34f), out _);

        // Status Feedback + Close
        var casStatus = UIText("CasStatus", casM, "PICK A BET & PLAY!", 15.5f, Color.white);
        casStatus.rectTransform.anchoredPosition = new Vector2(0f, -168f); casStatus.rectTransform.sizeDelta = new Vector2(620f, 30f);
        var casClose = UIBtn("CasClose", casM, "LEAVE TABLE [ESC]", Palette.WallPanel, Color.white, new Vector2(0f, -206f), new Vector2(220f, 34f), out _);

        // Panel A: Pharaoh Slots
        var pSlots = UIPanel("SlotsPanel", casM, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(600f, 196f), new Color(0.18f, 0.06f, 0.09f, 0.96f));
        var reelTxts = new TextMeshProUGUI[3];
        for (int i = 0; i < 3; i++)
        {
            var rBox = UIPanel($"Reel_{i}", pSlots, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 145f, 22f), new Vector2(118f, 106f), new Color(0.97f, 0.94f, 0.86f, 1f));
            reelTxts[i] = UIText("Sym", rBox, "7", 54f, Palette.Hex("#9E2A2B"));
            reelTxts[i].rectTransform.anchorMin = Vector2.zero; reelTxts[i].rectTransform.anchorMax = Vector2.one; reelTxts[i].rectTransform.sizeDelta = Vector2.zero;
        }
        var spinBtn = UIBtn("SpinBtn", pSlots, "SPIN REELS!  (PAIR 2x • TRIPLE 5x • 777 10x)", Palette.HazardOrange, Color.white, new Vector2(0f, -66f), new Vector2(460f, 40f), out _);

        // Panel B: Cairo Roulette
        var pRoul = UIPanel("RoulettePanel", casM, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(600f, 196f), new Color(0.05f, 0.20f, 0.12f, 0.96f));
        var rBadge = UIPanel("RBadge", pRoul, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 34f), new Vector2(112f, 92f), new Color(0.10f, 0.62f, 0.30f, 1f));
        var rNum = UIText("RNum", rBadge, "0", 48f, Color.white);
        rNum.rectTransform.anchorMin = Vector2.zero; rNum.rectTransform.anchorMax = Vector2.one; rNum.rectTransform.sizeDelta = Vector2.zero;
        var rRed = UIBtn("BetRed", pRoul, "RED (2x)", Palette.Hex("#C62828"), Color.white, new Vector2(-175f, -58f), new Vector2(155f, 44f), out _);
        var rBlk = UIBtn("BetBlack", pRoul, "BLACK (2x)", Palette.Hex("#1A1C22"), Color.white, new Vector2(0f, -58f), new Vector2(155f, 44f), out _);
        var rGrn = UIBtn("BetGreen", pRoul, "GREEN 0 (14x)", Palette.Hex("#1B8E4A"), Color.white, new Vector2(175f, -58f), new Vector2(155f, 44f), out _);
        pRoul.gameObject.SetActive(false);

        // Panel C: Blackjack 21
        var pBj = UIPanel("BlackjackPanel", casM, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(600f, 196f), new Color(0.05f, 0.16f, 0.12f, 0.96f));
        var bjDealerTxt = UIText("BjDealer", pBj, "DEALER:  --", 22f, Color.white, TextAlignmentOptions.Left);
        bjDealerTxt.rectTransform.anchoredPosition = new Vector2(0f, 52f); bjDealerTxt.rectTransform.sizeDelta = new Vector2(540f, 40f);
        var bjPlayerTxt = UIText("BjPlayer", pBj, "YOU:  --", 24f, Palette.AccentGold, TextAlignmentOptions.Left);
        bjPlayerTxt.rectTransform.anchoredPosition = new Vector2(0f, 0f); bjPlayerTxt.rectTransform.sizeDelta = new Vector2(540f, 42f);
        var bjDeal = UIBtn("BjDeal", pBj, "DEAL", Palette.PropTeal, Color.white, new Vector2(-165f, -64f), new Vector2(150f, 42f), out _);
        var bjHit = UIBtn("BjHit", pBj, "HIT", Palette.HazardOrange, Color.white, new Vector2(0f, -64f), new Vector2(150f, 42f), out _);
        var bjStand = UIBtn("BjStand", pBj, "STAND", Palette.Hex("#1E467A"), Color.white, new Vector2(165f, -64f), new Vector2(150f, 42f), out _);
        pBj.gameObject.SetActive(false);

        casM.gameObject.SetActive(false);
        var casinoComp = dir.gameObject.AddComponent<CairoCasino>();
        casinoComp.casinoModal = casM.gameObject;
        casinoComp.titleText = casTitle;
        casinoComp.walletText = casWallet;
        casinoComp.statusText = casStatus;
        casinoComp.betLabelText = casBetLbl;
        casinoComp.bet5Btn = b5; casinoComp.bet10Btn = b10; casinoComp.bet25Btn = b25;
        casinoComp.tabSlotsBtn = tabSlots; casinoComp.tabRouletteBtn = tabRoul; casinoComp.tabBlackjackBtn = tabBj;
        casinoComp.closeBtn = casClose;
        casinoComp.slotsPanel = pSlots.gameObject; casinoComp.slotReelTexts = reelTxts; casinoComp.spinSlotsBtn = spinBtn;
        casinoComp.roulettePanel = pRoul.gameObject; casinoComp.rouletteBadgeBg = rBadge.GetComponent<Image>(); casinoComp.rouletteNumberText = rNum;
        casinoComp.betRedBtn = rRed; casinoComp.betBlackBtn = rBlk; casinoComp.betGreenBtn = rGrn;
        casinoComp.blackjackPanel = pBj.gameObject; casinoComp.dealerHandText = bjDealerTxt; casinoComp.playerHandText = bjPlayerTxt;
        casinoComp.dealBtn = bjDeal; casinoComp.hitBtn = bjHit; casinoComp.standBtn = bjStand;

        // End Panel
        var ep = UIPanel("EndPanel", cGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.06f, 0.08f, 0.12f, 0.92f));
        dir.endTitleText = UIText("ET", ep, "VICTORY!", 46f, Palette.AccentGold); dir.endTitleText.rectTransform.anchoredPosition = new Vector2(0f, 80f); dir.endTitleText.rectTransform.sizeDelta = new Vector2(900f, 70f);
        dir.endSubText = UIText("ES", ep, "", 20f, Color.white); dir.endSubText.rectTransform.anchoredPosition = new Vector2(0f, 0f); dir.endSubText.rectTransform.sizeDelta = new Vector2(900f, 80f);
        dir.restartButton = UIBtn("Restart", ep, "PLAY AGAIN [R]", Palette.PropTeal, Color.white, new Vector2(-115f, -90f), new Vector2(200f, 50f), out _);
        dir.menuButton = UIBtn("Menu", ep, "MAIN MENU [M]", Palette.HazardOrange, Color.white, new Vector2(115f, -90f), new Vector2(200f, 50f), out _);
        ep.gameObject.SetActive(false); dir.endPanel = ep.gameObject;

        // Wire Phone Camera ([4])
        var vf = UIPanel("CamViewfinder", cGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.14f));
        var vfSub = UIText("Subj", vf, "", 20f, Palette.AccentGold); vfSub.rectTransform.anchoredPosition = new Vector2(0f, -210f); vfSub.rectTransform.sizeDelta = new Vector2(600f, 40f);
        vf.gameObject.SetActive(false);
        var fl = UIPanel("CamFlash", cGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0f));
        fl.GetComponent<Image>().raycastTarget = false;
        var pc = playerGo.AddComponent<CairoPhoneCamera>();
        pc.playerCamera = cam;
        pc.viewfinderOverlay = vf.gameObject;
        pc.flashOverlay = fl.GetComponent<Image>();
        pc.subjectText = vfSub;
    }
}
