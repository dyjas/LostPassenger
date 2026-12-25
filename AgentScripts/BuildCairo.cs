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
    private static Material mHotelWall, mCarpet, mWood, mGlass, mTaxiBlack, mCamelTan, mAsphalt;
    private static Material mBrick, mConcrete, mDustSand, mMarbleWhite, mPalaceGold, mRustDrum;
    private static Material mSchGlass, mSchLabel, mSchCap, mLaysYellow, mLaysRed;
    private static Mesh laysBagMesh;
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
        BuildNazletElSemmanTown(world.transform);
        BuildGizaSkyline(world.transform);
        BuildGizaHotel(world.transform);
        BuildRooftopBalcony(world.transform);
        BuildMiniMart(world.transform);
        BuildBazaarDistricts(world.transform);
        BuildStoryStalls(world.transform);
        BuildGizaPuzzles(world.transform);
        BuildGizaChests(world.transform);
        BuildVehiclesAndTraffic(world.transform);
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

        // Wire Giza Day -> Golden Sunset -> Night Cycle!
        var dn = sys.AddComponent<GizaDayNightCycle>();
        dn.sunLight = RenderSettings.sun;
        dn.eveningLights = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        var pts = new System.Collections.Generic.List<Light>();
        foreach (var l in dn.eveningLights)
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

    private static Texture2D SaveTex(string name, Texture2D tex)
    {
        const string dir = "Assets/Textures";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets", "Textures");
        string path = $"{dir}/{name}.png";
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null) { imp.wrapMode = TextureWrapMode.Clamp; imp.mipmapEnabled = true; imp.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Texture2D MakeSchweppesLabelTex()
    {
        const int w = 256, h = 128;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color gold = Palette.Hex("#F7C600");
        Color goldDeep = Palette.Hex("#D99B00");
        Color black = Palette.Hex("#141518");
        Color white = Palette.Hex("#FAFBFC");
        Color red = Palette.Hex("#C82328");

        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float v = y / (float)h;
                float u = x / (float)w;
                // Subtle golden gradient + tiny tonic bubbles
                Color c = Color.Lerp(goldDeep, gold, Mathf.Sin(v * Mathf.PI));
                float bub = Mathf.PerlinNoise(u * 28f, v * 16f);
                if (bub > 0.78f && v > 0.14f && v < 0.86f) c = Color.Lerp(c, white, 0.25f);

                // Top & bottom black borders + thin gold pinstripe
                if (y < 10 || y > h - 11) c = black;
                else if (y == 13 || y == h - 14) c = white;

                // Iconic diagonal black sash centered around both sides of the bottle!
                float wave = Mathf.Sin((u * 2f - 0.5f) * Mathf.PI * 2f) * 14f;
                float bandCenter = h * 0.5f + wave * 0.35f;
                float dy = Mathf.Abs(y - bandCenter);
                if (dy < 22f)
                {
                    c = black;
                    if (dy > 18f) c = red;
                    // Stylized bold white "SCHWEPPES" letter strokes along the sash!
                    float tx = (u * 22f) % 1f;
                    if (dy < 9f && u > 0.08f && u < 0.92f && tx > 0.22f && tx < 0.78f)
                    {
                        bool stroke = (dy > 5.5f) || (tx < 0.36f) || (Mathf.Sin(u * 62f) > 0.2f && dy < 2.2f);
                        if (stroke) c = white;
                    }
                }
                // Small "1783" gold medallion near lower center
                float du = (u - 0.5f) * 4.5f;
                float dv = (v - 0.22f) * 4.5f;
                if (du * du + dv * dv < 0.14f) c = red;
                if (du * du + dv * dv < 0.08f) c = gold;

                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return SaveTex("Tex_SchweppesLabel", tex);
    }

    private static Texture2D MakeLaysBagTex(bool paprikaRed)
    {
        const int w = 256, h = 256;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color baseTop = paprikaRed ? Palette.Hex("#E3262A") : Palette.Hex("#FFE01B");
        Color baseBot = paprikaRed ? Palette.Hex("#A81418") : Palette.Hex("#F2AE00");
        Color red = Palette.Hex("#D92329");
        Color sunGold = Palette.Hex("#FFDD00");
        Color white = Color.white;
        Color chip = Palette.Hex("#F5C358");
        Color chipEdge = Palette.Hex("#C88A22");

        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w;
                float v = y / (float)h;
                Color c = Color.Lerp(baseBot, baseTop, v);

                // Foil crimp ridges at top & bottom of bag!
                if (y < 20 || y > h - 21)
                {
                    float rib = Mathf.Sin(x * 0.9f) * 0.12f;
                    c = Color.Lerp(c, white, 0.22f) + new Color(rib, rib, rib, 0f);
                    tex.SetPixel(x, y, c);
                    continue;
                }

                // Radiant Lay's sunburst halo centered upper-middle!
                float dx = u - 0.5f;
                float dy = v - 0.62f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx);
                if (r < 0.34f && r > 0.19f && Mathf.Sin(ang * 16f) > 0.15f)
                    c = Color.Lerp(c, white, 0.35f);
                if (r < 0.21f) c = sunGold;
                if (r < 0.185f) c = Color.Lerp(sunGold, Palette.Hex("#FFAE00"), r * 3f);

                // Iconic red ribbon banner straight across the yellow sun!
                if (Mathf.Abs(dy) < 0.058f && Mathf.Abs(dx) < 0.24f)
                {
                    c = red;
                    if (Mathf.Abs(dy) > 0.048f) c = white;
                    // Bold white letter blocks ("Lay's")
                    float lx = (dx + 0.20f) / 0.40f;
                    float seg = (lx * 5f) % 1f;
                    if (lx > 0.04f && lx < 0.96f && Mathf.Abs(dy) < 0.032f && seg > 0.2f && seg < 0.8f)
                    {
                        bool ink = (seg < 0.40f) || (dy < -0.015f) || (Mathf.Abs(dy) < 0.009f && lx > 0.2f);
                        if (ink) c = white;
                    }
                }

                // Golden rippled potato chips piled along the lower half!
                (float cx, float cy, float rx, float ry)[] chips =
                {
                    (0.32f, 0.26f, 0.14f, 0.08f),
                    (0.52f, 0.22f, 0.16f, 0.09f),
                    (0.70f, 0.28f, 0.14f, 0.08f),
                    (0.42f, 0.35f, 0.13f, 0.075f),
                    (0.62f, 0.36f, 0.12f, 0.07f),
                };
                foreach (var ch in chips)
                {
                    float ndx = (u - ch.cx) / ch.rx;
                    float ndy = (v - ch.cy) / ch.ry;
                    float d2 = ndx * ndx + ndy * ndy;
                    if (d2 < 1f)
                    {
                        float shade = Mathf.Sin((u * 38f + v * 14f)) * 0.08f;
                        c = (d2 > 0.72f ? chipEdge : chip) + new Color(shade, shade, 0f, 0f);
                    }
                }

                // Glossy vertical foil highlight sheen!
                float shine = Mathf.Exp(-Mathf.Pow((u - 0.22f) * 9f, 2f)) * 0.25f;
                c = Color.Lerp(c, white, shine);
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return SaveTex(paprikaRed ? "Tex_LaysBagRed" : "Tex_LaysBag", tex);
    }

    private static Mesh GetOrCreateLaysBagMesh()
    {
        const string meshPath = "Assets/Data/LaysBagMesh.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (existing != null) return existing;

        const int nx = 14, ny = 16;
        var verts = new Vector3[(nx + 1) * (ny + 1) * 2];
        var uvs = new Vector2[verts.Length];
        var tris = new int[nx * ny * 12];
        int vi = 0;

        for (int side = 0; side < 2; side++)
        {
            float s = side == 0 ? 1f : -1f;
            for (int iy = 0; iy <= ny; iy++)
            {
                float v = iy / (float)ny;
                // Puffed pillow belly! Flat pinched foil seals at v=0 & v=1!
                float puffY = Mathf.Sin(v * Mathf.PI);
                puffY = Mathf.Pow(Mathf.Max(0f, puffY), 0.72f);
                float widthAtY = Mathf.Lerp(0.14f, 0.125f, Mathf.Abs(v - 0.5f) * 2f);
                if (v < 0.09f || v > 0.91f) widthAtY = 0.145f; // flared crimp ends
                for (int ix = 0; ix <= nx; ix++)
                {
                    float u = ix / (float)nx;
                    float x = (u - 0.5f) * 2f * widthAtY;
                    float y = (v - 0.5f) * 0.36f;
                    float puffX = Mathf.Sin(u * Mathf.PI);
                    float z = s * (0.006f + puffY * puffX * 0.068f);
                    verts[vi] = new Vector3(x, y, z);
                    uvs[vi] = new Vector2(side == 0 ? u : (1f - u), v);
                    vi++;
                }
            }
        }

        int ti = 0;
        int stride = (nx + 1) * (ny + 1);
        for (int side = 0; side < 2; side++)
        {
            int off = side * stride;
            for (int iy = 0; iy < ny; iy++)
                for (int ix = 0; ix < nx; ix++)
                {
                    int a = off + iy * (nx + 1) + ix;
                    int b = a + 1;
                    int c = a + (nx + 1);
                    int d = c + 1;
                    if (side == 0) { tris[ti++] = a; tris[ti++] = c; tris[ti++] = b; tris[ti++] = b; tris[ti++] = c; tris[ti++] = d; }
                    else { tris[ti++] = a; tris[ti++] = b; tris[ti++] = c; tris[ti++] = b; tris[ti++] = d; tris[ti++] = c; }
                }
        }

        var m = new Mesh { name = "LaysBagMesh", vertices = verts, uv = uvs, triangles = tris };
        m.RecalculateNormals();
        AssetDatabase.CreateAsset(m, meshPath);
        return m;
    }

    private static Material GlossyMat(string name, Color col, Texture2D tex, float smooth, float metallic = 0f)
    {
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets", "Materials");
        string path = $"{MatDir}/MatCairo_{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = sh;
        mat.SetColor("_BaseColor", col);
        mat.SetFloat("_Smoothness", smooth);
        mat.SetFloat("_Metallic", metallic);
        if (tex != null) mat.SetTexture("_BaseMap", tex);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static GameObject BuildSchweppesBottle(Transform parent, string name, Vector3 pos, float scale = 1f)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.localPosition = pos;
        root.transform.localScale = Vector3.one * scale;

        // Glossy amber-gold fizzy PET/glass bottle silhouette!
        Prim(PrimitiveType.Cylinder, "Heel", root.transform, new Vector3(0f, 0.045f, 0f), new Vector3(0.095f, 0.045f, 0.095f), mSchGlass);
        Prim(PrimitiveType.Cylinder, "LabelBody", root.transform, new Vector3(0f, 0.145f, 0f), new Vector3(0.098f, 0.068f, 0.098f), mSchLabel);
        Prim(PrimitiveType.Sphere, "Shoulder", root.transform, new Vector3(0f, 0.22f, 0f), new Vector3(0.096f, 0.088f, 0.096f), mSchGlass);
        Prim(PrimitiveType.Cylinder, "Neck", root.transform, new Vector3(0f, 0.285f, 0f), new Vector3(0.036f, 0.042f, 0.036f), mSchGlass);
        Prim(PrimitiveType.Cylinder, "Cap", root.transform, new Vector3(0f, 0.335f, 0f), new Vector3(0.042f, 0.018f, 0.042f), mSchCap);
        Prim(PrimitiveType.Cylinder, "NeckRing", root.transform, new Vector3(0f, 0.312f, 0f), new Vector3(0.044f, 0.006f, 0.044f), mWhite);
        return root;
    }

    private static GameObject BuildLaysBag(Transform parent, string name, Vector3 pos, bool paprika = false, float scale = 1f)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = Vector3.one * scale;
        g.AddComponent<MeshFilter>().sharedMesh = laysBagMesh;
        g.AddComponent<MeshRenderer>().sharedMaterial = paprika ? mLaysRed : mLaysYellow;
        return g;
    }

    private static void MakeMaterials()
    {
        AssetDatabase.ImportAsset("Assets/Shaders/LostPassengerToon.shader", ImportAssetOptions.ForceSynchronousImport);
        var tSchLbl = MakeSchweppesLabelTex();
        var tLaysY = MakeLaysBagTex(false);
        var tLaysR = MakeLaysBagTex(true);
        laysBagMesh = GetOrCreateLaysBagMesh();

        mSchGlass = GlossyMat("SchGlass", Palette.Hex("#F5C300"), null, 0.90f, 0.08f);
        mSchLabel = GlossyMat("SchLabel", Color.white, tSchLbl, 0.65f, 0.05f);
        mSchCap = GlossyMat("SchCap", Palette.Hex("#1A1B1E"), null, 0.72f, 0.2f);
        mLaysYellow = GlossyMat("LaysYellow", Color.white, tLaysY, 0.72f, 0.32f);
        mLaysRed = GlossyMat("LaysRed", Color.white, tLaysR, 0.72f, 0.32f);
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
        mAsphalt = Toon("Asphalt", Palette.Hex("#2F333B"), false);
        mBrick = Toon("TerracottaBrick", Palette.Hex("#A8624C"), false, tex: tWall, tiling: new Vector2(4f, 4f));
        mConcrete = Toon("DustyConcrete", Palette.Hex("#B3A79A"), false, tex: tWall, tiling: new Vector2(3f, 3f));
        mDustSand = Toon("DustLane", Palette.Hex("#CBB592"), false, tex: tTile, tiling: new Vector2(12f, 20f));
        mMarbleWhite = GlossyMat("PalaceMarble", Palette.Hex("#F8F4EC"), tTile, 0.88f, 0.08f);
        mMarbleWhite.SetTextureScale("_BaseMap", new Vector2(6f, 6f));
        mPalaceGold = GlossyMat("PalaceGold", Palette.Hex("#E8B93A"), null, 0.86f, 0.78f);
        mRustDrum = Toon("RustDrum", Palette.Hex("#7D442B"), true, 0.022f);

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

    private static void BuildChandelier(Transform p, Vector3 pos)
    {
        var ch = new GameObject("Chandelier").transform; ch.SetParent(p, false); ch.localPosition = pos;
        Prim(PrimitiveType.Cylinder, "Chain", ch, new Vector3(0f, 0.45f, 0f), new Vector3(0.08f, 0.45f, 0.08f), mPalaceGold);
        Prim(PrimitiveType.Cylinder, "Ring", ch, Vector3.zero, new Vector3(1.6f, 0.12f, 1.6f), mPalaceGold);
        for (int i = 0; i < 6; i++)
        {
            float a = (i / 6f) * Mathf.PI * 2f;
            Prim(PrimitiveType.Sphere, $"Bulb_{i}", ch, new Vector3(Mathf.Cos(a) * 0.72f, 0.06f, Mathf.Sin(a) * 0.72f), new Vector3(0.24f, 0.24f, 0.24f), mGold);
        }
        AddLamp(ch, new Vector3(0f, -0.35f, 0f), Palette.Hex("#FFE6AA"), 20f, 8.5f);
    }

    private static void BuildGizaHotel(Transform p)
    {
        // STAR VIEW INN — Opulent Palace-Like Interior contrasting sharply with poor broken Al Mansoureya Rd outside!
        var h = new GameObject("StarViewInnBuilding").transform; h.SetParent(p, false);

        // Room 304 — Royal Marble & Gold Palace Suite (z=-38..-26, x=-7..7)
        Prim(PrimitiveType.Cube, "RoomFloor", h, new Vector3(0f, 0.01f, -32f), new Vector3(14f, 0.05f, 12f), mMarbleWhite, true);
        Prim(PrimitiveType.Cube, "RoomRug", h, new Vector3(0f, 0.04f, -32.2f), new Vector3(7.4f, 0.04f, 6.6f), mCarpet);
        Prim(PrimitiveType.Cube, "RugBorder", h, new Vector3(0f, 0.035f, -32.2f), new Vector3(8.0f, 0.03f, 7.2f), mPalaceGold);
        Prim(PrimitiveType.Cube, "RoomCeil", h, new Vector3(0f, 4.4f, -32f), new Vector3(14.6f, 0.4f, 12.6f), mMarbleWhite);
        Prim(PrimitiveType.Cube, "RoomBack", h, new Vector3(0f, 2.2f, -38f), new Vector3(14.6f, 4.4f, 0.5f), mHotelWall, true);
        Prim(PrimitiveType.Cube, "RoomW", h, new Vector3(-7.1f, 2.2f, -32f), new Vector3(0.5f, 4.4f, 12.6f), mHotelWall, true);
        Prim(PrimitiveType.Cube, "RoomE", h, new Vector3(7.1f, 2.2f, -32f), new Vector3(0.5f, 4.4f, 12.6f), mHotelWall, true);
        // Gold baseboards, crown molding, ornate wall mirror & glowing chandelier!
        Prim(PrimitiveType.Cube, "GoldTrimS", h, new Vector3(0f, 0.16f, -37.7f), new Vector3(14f, 0.32f, 0.18f), mPalaceGold);
        Prim(PrimitiveType.Cube, "GoldCrownS", h, new Vector3(0f, 4.08f, -37.7f), new Vector3(14f, 0.28f, 0.22f), mPalaceGold);
        Prim(PrimitiveType.Cube, "MirrorFrame", h, new Vector3(0f, 2.2f, -37.68f), new Vector3(3.2f, 2.0f, 0.12f), mPalaceGold);
        Prim(PrimitiveType.Cube, "MirrorGlass", h, new Vector3(0f, 2.2f, -37.62f), new Vector3(2.8f, 1.6f, 0.08f), mGlass);
        BuildChandelier(h, new Vector3(0f, 3.65f, -32f));

        // Royal gold-framed king bed, velvet teal pillows, marble desk & rescued bags!
        Prim(PrimitiveType.Cube, "BedFrame", h, new Vector3(-4.2f, 0.35f, -34.2f), new Vector3(2.9f, 0.7f, 4.1f), mPalaceGold, true);
        Prim(PrimitiveType.Cube, "Headboard", h, new Vector3(-4.2f, 1.25f, -36.25f), new Vector3(3.1f, 1.9f, 0.28f), mPalaceGold);
        Prim(PrimitiveType.Cube, "HeadVelvet", h, new Vector3(-4.2f, 1.25f, -36.12f), new Vector3(2.7f, 1.5f, 0.16f), mCarpet);
        Prim(PrimitiveType.Cube, "Mattress", h, new Vector3(-4.2f, 0.78f, -34.2f), new Vector3(2.65f, 0.38f, 3.85f), mWhite);
        Prim(PrimitiveType.Cube, "PillowL", h, new Vector3(-4.8f, 1.04f, -35.6f), new Vector3(0.95f, 0.22f, 0.55f), mTeal);
        Prim(PrimitiveType.Cube, "PillowR", h, new Vector3(-3.6f, 1.04f, -35.6f), new Vector3(0.95f, 0.22f, 0.55f), mTeal);
        Prim(PrimitiveType.Cube, "Desk", h, new Vector3(4.6f, 0.55f, -34.2f), new Vector3(2.6f, 1.1f, 1.6f), mMarbleWhite, true);
        Prim(PrimitiveType.Cube, "DeskGoldTrim", h, new Vector3(4.6f, 1.06f, -34.2f), new Vector3(2.7f, 0.10f, 1.7f), mPalaceGold);
        Prim(PrimitiveType.Cube, "Bag1", h, new Vector3(4.4f, 0.36f, -30.5f), new Vector3(1.0f, 0.72f, 0.45f), mOrange, true);
        Prim(PrimitiveType.Cube, "Bag2", h, new Vector3(5.6f, 0.36f, -30.5f), new Vector3(1.0f, 0.72f, 0.45f), mBlue, true);
        BuildSign("RoomSign", h, new Vector3(0f, 3.60f, -26.4f), "STAR VIEW INN • SUITE 304 [E]", Palette.ShadowDark, mPalaceGold, new Vector3(5.0f, 0.85f, 0.2f));

        // Divider between Room 304 & Lobby (z=-26) with real 5.0m door!
        Prim(PrimitiveType.Cube, "DivR_L", h, new Vector3(-5.0f, 2.2f, -26f), new Vector3(5.0f, 4.4f, 0.5f), mHotelWall, true);
        Prim(PrimitiveType.Cube, "DivR_R", h, new Vector3(5.0f, 2.2f, -26f), new Vector3(5.0f, 4.4f, 0.5f), mHotelWall, true);
        Prim(PrimitiveType.Cube, "DivR_Top", h, new Vector3(0f, 4.0f, -26f), new Vector3(5.0f, 0.8f, 0.5f), mHotelWall);
        BuildCairoDoorObj(h, "ROOM 304", new Vector3(0f, 0f, -26f), 5.0f, isGlass: false);

        // Grand Palace Lobby (z=-26..-12, x=-14..14)
        Prim(PrimitiveType.Cube, "LobbyFloor", h, new Vector3(0f, 0.01f, -19f), new Vector3(28f, 0.05f, 14f), mMarbleWhite, true);
        Prim(PrimitiveType.Cube, "LobbyRunner", h, new Vector3(0f, 0.04f, -19f), new Vector3(4.2f, 0.03f, 14f), mCarpet);
        Prim(PrimitiveType.Cube, "RunnerGoldL", h, new Vector3(-2.15f, 0.045f, -19f), new Vector3(0.22f, 0.03f, 14f), mPalaceGold);
        Prim(PrimitiveType.Cube, "RunnerGoldR", h, new Vector3(2.15f, 0.045f, -19f), new Vector3(0.22f, 0.03f, 14f), mPalaceGold);
        Prim(PrimitiveType.Cube, "LobbyCeil", h, new Vector3(0f, 5.2f, -19f), new Vector3(28.6f, 0.4f, 14.6f), mMarbleWhite);
        Prim(PrimitiveType.Cube, "LobbyBackW", h, new Vector3(-10.5f, 2.6f, -26f), new Vector3(7.4f, 5.2f, 0.5f), mHotelWall, true);
        Prim(PrimitiveType.Cube, "LobbyBackE", h, new Vector3(10.5f, 2.6f, -26f), new Vector3(7.4f, 5.2f, 0.5f), mHotelWall, true);
        Prim(PrimitiveType.Cube, "LobbyW", h, new Vector3(-14.1f, 2.6f, -19f), new Vector3(0.5f, 5.2f, 14.6f), mHotelWall, true);
        Prim(PrimitiveType.Cube, "LobbyE", h, new Vector3(14.1f, 2.6f, -19f), new Vector3(0.5f, 5.2f, 14.6f), mHotelWall, true);
        // Ornate gold-capped marble columns flanking the palace lobby!
        foreach (float cx in new[] { -4.2f, 4.2f })
            foreach (float cz in new[] { -22.5f, -15.5f })
            {
                Prim(PrimitiveType.Cylinder, "ColShaft", h, new Vector3(cx, 2.6f, cz), new Vector3(0.75f, 2.6f, 0.75f), mMarbleWhite, true);
                Prim(PrimitiveType.Cylinder, "ColBase", h, new Vector3(cx, 0.22f, cz), new Vector3(1.05f, 0.22f, 1.05f), mPalaceGold);
                Prim(PrimitiveType.Cylinder, "ColCap", h, new Vector3(cx, 4.88f, cz), new Vector3(1.05f, 0.22f, 1.05f), mPalaceGold);
            }
        BuildChandelier(h, new Vector3(0f, 4.35f, -19f));

        // Glass Front Facade looking out straight at poor broken Al Mansoureya Rd & the Pyramids!
        Prim(PrimitiveType.Cube, "FrontL", h, new Vector3(-8.4f, 2.6f, -12f), new Vector3(11.6f, 5.2f, 0.4f), mGlass, true);
        Prim(PrimitiveType.Cube, "FrontR", h, new Vector3(8.4f, 2.6f, -12f), new Vector3(11.6f, 5.2f, 0.4f), mGlass, true);
        Prim(PrimitiveType.Cube, "FrontTop", h, new Vector3(0f, 4.4f, -12f), new Vector3(5.6f, 1.6f, 0.5f), mHotelWall);
        BuildCairoDoorObj(h, "HOTEL EXIT", new Vector3(0f, 0f, -12f), 5.2f, isGlass: true);

        // Marble Reception Desk + Gold-trimmed Velvet Sofa + STAR VIEW INN exterior signage!
        Prim(PrimitiveType.Cube, "ReceptionDesk", h, new Vector3(-8.2f, 0.6f, -19f), new Vector3(1.8f, 1.2f, 6.2f), mMarbleWhite, true);
        Prim(PrimitiveType.Cube, "RecGold", h, new Vector3(-8.2f, 1.22f, -19f), new Vector3(1.9f, 0.12f, 6.3f), mPalaceGold);
        Prim(PrimitiveType.Cylinder, "Receptionist", h, new Vector3(-10.2f, 1.2f, -19f), new Vector3(0.7f, 0.7f, 0.7f), mTeal);
        Prim(PrimitiveType.Sphere, "RecHead", h, new Vector3(-10.2f, 2.05f, -19f), new Vector3(0.55f, 0.55f, 0.55f), mSkinOlive);
        Prim(PrimitiveType.Cube, "Sofa", h, new Vector3(8.6f, 0.45f, -19f), new Vector3(2.0f, 0.9f, 5.2f), mCarpet, true);
        Prim(PrimitiveType.Cube, "SofaGold", h, new Vector3(8.6f, 0.92f, -19f), new Vector3(2.1f, 0.12f, 5.3f), mPalaceGold);
        BuildSign("HotelExtSign", h, new Vector3(0f, 6.0f, -11.4f), "★ STAR VIEW INN ★\nAL MANSOUREYA ROAD • GIZA", Palette.ShadowDark, mPalaceGold, new Vector3(13.5f, 2.0f, 0.35f), 180f);
        BuildSign("LobbyExitSign", h, new Vector3(0f, 4.1f, -12.6f), "EXIT TO AL MANSOUREYA RD [E]", Color.white, mAwningTeal, new Vector3(6.8f, 1.0f, 0.25f));
    }

    private static void BuildGizaBuilding(Transform p, string name, Vector3 pos, float w, float h, float d, bool useBrick, bool withRebar = true)
    {
        var b = Prim(PrimitiveType.Cube, name, p, new Vector3(pos.x, h * 0.5f, pos.z), new Vector3(w, h, d), useBrick ? mBrick : mConcrete, true);
        // Parapet roof rim + dark recessed apartment windows
        Prim(PrimitiveType.Cube, "RoofTrim", b.transform, new Vector3(0f, 0.51f, 0f), new Vector3(1.03f, 0.05f, 1.03f), mConcrete);
        Prim(PrimitiveType.Cube, "Win1", b.transform, new Vector3(0f, 0.24f, 0f), new Vector3(1.01f, 0.11f, 0.58f), mBlack);
        Prim(PrimitiveType.Cube, "Win2", b.transform, new Vector3(0f, 0.00f, 0f), new Vector3(1.01f, 0.11f, 0.58f), mBlack);
        Prim(PrimitiveType.Cube, "Win3", b.transform, new Vector3(0f, -0.24f, 0f), new Vector3(1.01f, 0.11f, 0.58f), mBlack);

        if (withRebar)
        {
            // Authentic unfinished Egyptian rooftop concrete columns + satellite dish!
            for (int rx = -1; rx <= 1; rx += 2)
                for (int rz = -1; rz <= 1; rz += 2)
                    Prim(PrimitiveType.Cylinder, "Rebar", p, new Vector3(pos.x + rx * (w * 0.42f), h + 0.65f, pos.z + rz * (d * 0.42f)), new Vector3(0.24f, 0.65f, 0.24f), mConcrete);
            Prim(PrimitiveType.Sphere, "Dish", p, new Vector3(pos.x + w * 0.18f, h + 0.75f, pos.z), new Vector3(1.2f, 1.0f, 0.4f), mWhite).transform.localRotation = Quaternion.Euler(28f, -32f, 0f);
        }
    }

    private static void BuildNazletElSemmanTown(Transform p)
    {
        var town = new GameObject("NazletElSemmanTown").transform; town.SetParent(p, false);

        // Dusty sandy Giza street lanes (ZERO overlapping asphalt!)
        Prim(PrimitiveType.Cube, "SphinxStreet", town, new Vector3(0f, 0.015f, 25f), new Vector3(18f, 0.04f, 74f), mDustSand);
        Prim(PrimitiveType.Cube, "WestStablesLane", town, new Vector3(-36f, 0.012f, 26f), new Vector3(14f, 0.04f, 68f), mDustSand);
        Prim(PrimitiveType.Cube, "EastMarketLane", town, new Vector3(36f, 0.012f, 26f), new Vector3(14f, 0.04f, 68f), mDustSand);
        Prim(PrimitiveType.Cube, "HotelPlazaLane", town, new Vector3(0f, 0.014f, -4f), new Vector3(92f, 0.04f, 11f), mDustSand);

        // Authentic dense Nazlet El Semman exposed terracotta-brick & concrete building blocks!
        // West Town Spine (between Sphinx Street and Camel Stables — cleanly frames side alleys!)
        BuildGizaBuilding(town, "BlockW_1", new Vector3(-22f, 0f, 16f), 11f, 11.5f, 10f, useBrick: true);
        BuildGizaBuilding(town, "BlockW_2", new Vector3(-24f, 0f, 32f), 12f, 14.0f, 11f, useBrick: false);
        BuildGizaBuilding(town, "BlockW_3", new Vector3(-22f, 0f, 50f), 11f, 10.5f, 10f, useBrick: true);
        BuildGizaBuilding(town, "BlockW_Far", new Vector3(-52f, 0f, 14f), 12f, 13.0f, 16f, useBrick: false);
        BuildGizaBuilding(town, "BlockW_Far2", new Vector3(-54f, 0f, 40f), 14f, 15.5f, 18f, useBrick: true);

        // East Town Spine (between Sphinx Street and East Market / Taxi Alley!)
        BuildGizaBuilding(town, "BlockE_1", new Vector3(23f, 0f, 10f), 11f, 12.5f, 11f, useBrick: false);
        BuildGizaBuilding(town, "BlockE_2", new Vector3(24f, 0f, 28f), 12f, 10.0f, 10f, useBrick: true);
        BuildGizaBuilding(town, "BlockE_3", new Vector3(23f, 0f, 46f), 11f, 13.5f, 11f, useBrick: false);
        BuildGizaBuilding(town, "BlockE_Far", new Vector3(54f, 0f, 14f), 12f, 14.5f, 16f, useBrick: true);
        BuildGizaBuilding(town, "BlockE_Far2", new Vector3(56f, 0f, 42f), 14f, 12.0f, 16f, useBrick: false);

        // Antiquity Plateau Separation Fence Wall at z = 62 (sharp real-life contrast: dense town -> vast desert!)
        Prim(PrimitiveType.Cube, "PlateauFenceW", town, new Vector3(-42f, 1.35f, 62f), new Vector3(64f, 2.7f, 0.9f), mStone, true);
        Prim(PrimitiveType.Cube, "PlateauFenceE", town, new Vector3(42f, 1.35f, 62f), new Vector3(64f, 2.7f, 0.9f), mStone, true);
        Prim(PrimitiveType.Cube, "GatePillarL", town, new Vector3(-10f, 2.4f, 62f), new Vector3(2.2f, 4.8f, 2.2f), mPyramid, true);
        Prim(PrimitiveType.Cube, "GatePillarR", town, new Vector3(10f, 2.4f, 62f), new Vector3(2.2f, 4.8f, 2.2f), mPyramid, true);
        BuildSign("PlateauGateSign", town, new Vector3(0f, 4.8f, 61.5f), "GIZA PLATEAU  •  PYRAMIDS & SPHINX", Palette.ShadowDark, mAwningGold, new Vector3(14f, 1.3f, 0.3f));
    }

    private static void BuildChestObj(Transform p, string name, Vector3 pos, float yaw, int usd, int sch, int lays, bool locked, bool givesKey)
    {
        var root = new GameObject(name).transform; root.SetParent(p, false); root.position = pos; root.rotation = Quaternion.Euler(0f, yaw, 0f);
        Prim(PrimitiveType.Cube, "Body", root, new Vector3(0f, 0.42f, 0f), new Vector3(1.5f, 0.84f, 0.95f), locked ? mAwningRed : mWood, true);
        Prim(PrimitiveType.Cube, "TrimF", root, new Vector3(0f, 0.42f, 0.49f), new Vector3(1.54f, 0.16f, 0.06f), mGold);
        Prim(PrimitiveType.Cube, "Lock", root, new Vector3(0f, 0.65f, 0.50f), new Vector3(0.24f, 0.28f, 0.08f), locked ? mGold : mWhite);

        var lidPivot = new GameObject("LidPivot").transform; lidPivot.SetParent(root, false); lidPivot.localPosition = new Vector3(0f, 0.84f, -0.47f);
        Prim(PrimitiveType.Cube, "Lid", lidPivot, new Vector3(0f, 0.14f, 0.47f), new Vector3(1.52f, 0.28f, 0.96f), locked ? mAwningRed : mGold);

        var ch = root.gameObject.AddComponent<GizaChest>();
        ch.chestLabel = givesKey ? "KEY CHEST" : (locked ? "GOLDEN CHEST" : "SUPPLY CHEST");
        ch.lidPivot = lidPivot; ch.bonusDollars = usd; ch.bonusSchweppes = sch; ch.bonusLays = lays;
        ch.requiresBrassKey = locked; ch.grantsBrassKey = givesKey;

        string tag = givesKey ? "KEY CHEST [E]" : (locked ? "LOCKED CHEST [E]\n(NEEDS BRASS KEY)" : "LOOT CHEST [E]");
        BuildSign($"Tag_{name}", root, new Vector3(0f, 1.95f, 0f), tag, locked ? Color.white : Palette.ShadowDark, locked ? mAwningRed : mGold, new Vector3(3.0f, 0.8f, 0.16f), 180f);
    }

    private static void BuildGizaChests(Transform p)
    {
        var ch = new GameObject("GizaChests").transform; ch.SetParent(p, false);
        BuildChestObj(ch, "Chest_Balcony", new Vector3(-11.0f, 5.45f, -33.0f), 90f, 8, 1, 1, locked: false, givesKey: false);
        BuildChestObj(ch, "Chest_MiniMartAlley", new Vector3(-34.2f, 0.02f, -3.5f), 0f, 10, 2, 0, locked: false, givesKey: false);
        BuildChestObj(ch, "Chest_Stables", new Vector3(-47.0f, 0.02f, 34.0f), 90f, 10, 0, 2, locked: false, givesKey: false);
        BuildChestObj(ch, "Chest_SmallPyramidKey", new Vector3(44.0f, 0.02f, 82.0f), 180f, 12, 1, 1, locked: false, givesKey: true);
        BuildChestObj(ch, "Chest_PyramidGoldLocked", new Vector3(-40.0f, 0.02f, 82.0f), 145f, 20, 2, 2, locked: true, givesKey: false);
        BuildChestObj(ch, "Chest_EastAlleyLocked", new Vector3(49.5f, 0.02f, 24.0f), -90f, 18, 2, 1, locked: true, givesKey: false);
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

    private static void BuildDrivableTaxi(Transform p, string name, Vector3 pos, float yaw)
    {
        var t = new GameObject(name).transform; t.SetParent(p, false); t.position = pos; t.rotation = Quaternion.Euler(0f, yaw, 0f);
        var body = new GameObject("BodyBob").transform; body.SetParent(t, false);
        var realTaxi = SpawnAsset("Assets/DavidJalbert/TinyLowPolyCars/prefabs/taxi sedan.prefab", body, pos, yaw, 1.08f, addBoxCollider: true);
        if (realTaxi == null)
        {
            Prim(PrimitiveType.Cube, "Base", body, new Vector3(0f, 0.65f, 0f), new Vector3(2.2f, 0.9f, 4.4f), mTaxiBlack, true);
            Prim(PrimitiveType.Cube, "Cab", body, new Vector3(0f, 1.35f, -0.2f), new Vector3(2.0f, 0.8f, 2.4f), mWhite, true);
        }
        else { realTaxi.transform.localPosition = Vector3.zero; realTaxi.transform.localRotation = Quaternion.identity; }
        var hl = new GameObject("TaxiHeadlight"); hl.transform.SetParent(body, false); hl.transform.localPosition = new Vector3(0f, 0.85f, 2.1f);
        var sp = hl.AddComponent<Light>(); sp.type = LightType.Spot; sp.range = 26f; sp.spotAngle = 52f; sp.intensity = 16f; sp.color = Palette.Hex("#FFF3C2");

        var gv = t.gameObject.AddComponent<GizaVehicle>();
        gv.vehicleKind = GizaVehicleKind.CairoTaxi; gv.maxSpeed = 22f; gv.turnSpeed = 95f; gv.mountHeight = 2.05f; gv.headOrBodyBob = body;
        BuildSign("TaxiTag", body, new Vector3(0f, 3.05f, 0f), "DRIVE TAXI [E]", Palette.ShadowDark, mGold, new Vector3(2.6f, 0.62f, 0.14f));
    }

    private static void BuildRideableCamel(Transform p, string name, Vector3 pos, float yaw)
    {
        var c = new GameObject(name).transform; c.SetParent(p, false); c.position = pos; c.rotation = Quaternion.Euler(0f, yaw, 0f);
        var body = new GameObject("BodyBob").transform; body.SetParent(c, false);
        var realCamel = SpawnAsset("Assets/LowPoly Nature Pack/Prefabs/Animals/Camel_1.prefab", body, pos, yaw, 0.85f, addBoxCollider: true);
        if (realCamel != null)
        {
            realCamel.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            realCamel.transform.localRotation = Quaternion.identity;
            foreach (var r in realCamel.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mCamelTan;
        }
        else
        {
            Prim(PrimitiveType.Cube, "Body", body, new Vector3(0f, 1.6f, 0f), new Vector3(1.2f, 1.2f, 2.8f), mCamelTan, true);
        }
        // Colorful red woven Egyptian saddle blanket sitting right across the hump!
        Prim(PrimitiveType.Cube, "Saddle", body, new Vector3(0f, 3.05f, -0.05f), new Vector3(0.95f, 0.18f, 1.05f), mAwningRed);

        var gv = c.gameObject.AddComponent<GizaVehicle>();
        gv.vehicleKind = GizaVehicleKind.Camel; gv.maxSpeed = 14.5f; gv.turnSpeed = 88f; gv.mountHeight = 3.25f; gv.headOrBodyBob = body;
        BuildSign("CamelTag", body, new Vector3(0f, 3.65f, 0f), "RIDE CAMEL [E]", Color.white, mAwningRed, new Vector3(2.8f, 0.65f, 0.14f));
    }

    private static void BuildTrafficCar(Transform p, string name, Vector3[] loop, float startOffset, float spd)
    {
        var t = new GameObject(name).transform; t.SetParent(p, false); t.position = loop[0];
        Prim(PrimitiveType.Cube, "Base", t, new Vector3(0f, 0.65f, 0f), new Vector3(2.2f, 0.9f, 4.4f), mTaxiBlack);
        Prim(PrimitiveType.Cube, "Cab", t, new Vector3(0f, 1.35f, -0.2f), new Vector3(2.0f, 0.8f, 2.4f), mWhite);
        Prim(PrimitiveType.Cube, "TaxiSign", t, new Vector3(0f, 1.88f, -0.2f), new Vector3(0.7f, 0.22f, 0.35f), mGold);
        var hl = new GameObject("HL"); hl.transform.SetParent(t, false); hl.transform.localPosition = new Vector3(0f, 0.72f, 2.4f);
        var sp = hl.AddComponent<Light>(); sp.type = LightType.Spot; sp.range = 20f; sp.spotAngle = 48f; sp.intensity = 12f; sp.color = Palette.Hex("#FFF3C2");
        var tc = t.gameObject.AddComponent<CairoTrafficCar>(); tc.loopPoints = loop; tc.speed = spd;
        t.position = Vector3.Lerp(loop[0], loop[1], startOffset);
    }

    private static void BuildVehiclesAndTraffic(Transform p)
    {
        var vh = new GameObject("GizaVehicles").transform; vh.SetParent(p, false);
        // Cleanly parked in open sandy lanes — zero overlap with ANY store or building!
        BuildDrivableTaxi(vh, "PlayerTaxi_Hotel", new Vector3(11.5f, 0.04f, -4.0f), 90f);
        BuildDrivableTaxi(vh, "PlayerTaxi_Alley", new Vector3(36.0f, 0.04f, 8.0f), 0f);
        BuildRideableCamel(vh, "RideableCamel", new Vector3(-35.0f, 0.04f, 22.0f), 0f);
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

        // Authentic Unity Asset Store Desert Village Houses & Textured Desert Buildings framing Giza!
        SpawnAsset("Assets/Desert Buildings/Prefabs/Desert_Building_V5.prefab", sky, new Vector3(-28f, 1.75f, 44f), 90f, 1.25f, addBoxCollider: true);
        SpawnAsset("Assets/Desert Buildings/Prefabs/Desert_Building_V1.prefab", sky, new Vector3(28f, 0.0f, 44f), -90f, 1.35f, addBoxCollider: true);
        SpawnAsset("Assets/Desert_Village_LowPoly_HDRP/Prefabs/Desert_Village_House_1.prefab", sky, new Vector3(-34f, 0.04f, -22f), 90f, 1.3f, addBoxCollider: true);
        SpawnAsset("Assets/Desert_Village_LowPoly_HDRP/Prefabs/Desert_Village_House_2.prefab", sky, new Vector3(34f, 0.04f, -20f), -90f, 1.25f, addBoxCollider: true);
        SpawnAsset("Assets/Desert_Village_LowPoly_HDRP/Prefabs/Desert_Village_House_3.prefab", sky, new Vector3(-48f, 0.25f, -4f), 0f, 1.3f, addBoxCollider: true);
        SpawnAsset("Assets/Desert_Village_LowPoly_HDRP/Prefabs/Desert_Village_House_4.prefab", sky, new Vector3(48f, 0.06f, -4f), 180f, 1.2f, addBoxCollider: true);
        SpawnAsset("Assets/Low Poly Arabian City Pack/Prefabs/Pieces/Others/big_tent.prefab", sky, new Vector3(-38f, 0.0f, 54f), 15f, 0.90f);
        SpawnAsset("Assets/Desert_Village_LowPoly_HDRP/Prefabs/Desert_Village_Tent_1.prefab", sky, new Vector3(24f, -2.53f, 56f), -25f, 1.15f);
        SpawnAsset("Assets/Low Poly Pack - Environment Lite/Prefabs/Market_stall_1_2.prefab", sky, new Vector3(-13.5f, 0f, 16f), 90f, 1.35f, addBoxCollider: true);
        SpawnAsset("Assets/Low Poly Pack - Environment Lite/Prefabs/Market_stall_1_2.prefab", sky, new Vector3(13.5f, 0f, 38f), -90f, 1.35f, addBoxCollider: true);
        SpawnAsset("Assets/Low Poly Arabian City Pack/Prefabs/Pieces/Trees/date_tree0.prefab", sky, new Vector3(-20f, 0f, 10f), 20f, 2.2f);
        SpawnAsset("Assets/Low Poly Arabian City Pack/Prefabs/Pieces/Trees/date_tree0.prefab", sky, new Vector3(20f, 0f, 10f), -45f, 2.1f);
        SpawnAsset("Assets/Low Poly Arabian City Pack/Prefabs/Pieces/Trees/date_tree0.prefab", sky, new Vector3(-28f, 0f, 68f), 110f, 2.35f);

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
        // Real sculpted Schweppes bottle + puffed Lay's bag on the balcony patio table!
        BuildSchweppesBottle(rb, "TableSchweppes", new Vector3(-2.95f, y + 0.82f, -16f), 1.35f);
        BuildLaysBag(rb, "TableLays", new Vector3(-2.05f, y + 1.06f, -15.9f), paprika: false, scale: 1.25f).transform.localRotation = Quaternion.Euler(0f, 18f, 0f);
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

        // Glowing SCHWEPPES Drink Fridge stocked with 9 real sculpted Schweppes bottles!
        var sch = Prim(PrimitiveType.Cube, "SchweppesFridge", mm, new Vector3(-5.2f, 1.45f, 3.4f), new Vector3(1.5f, 2.9f, 2.8f), mBlack, true);
        Prim(PrimitiveType.Cube, "BackLit", sch.transform, new Vector3(0.45f, 0f, 0f), new Vector3(0.08f, 0.86f, 0.88f), mGold);
        for (int row = 0; row < 3; row++)
        {
            float sy = 0.65f + row * 0.72f;
            Prim(PrimitiveType.Cube, $"Shelf_{row}", mm, new Vector3(-4.42f, sy - 0.04f, 3.4f), new Vector3(0.55f, 0.05f, 2.4f), mWhite);
            for (int col = 0; col < 3; col++)
                BuildSchweppesBottle(mm, $"Bottle_{row}_{col}", new Vector3(-4.35f, sy, 2.65f + col * 0.72f), 1.42f);
        }
        BuildSign("SchSign", mm, new Vector3(-4.4f, 3.35f, 3.4f), "SCHWEPPES [E]\n$2 COLD BOTTLE", Palette.ShadowDark, mGold, new Vector3(2.8f, 0.9f, 0.18f), -90f);
        sch.AddComponent<CairoStoreShelf>().snackKind = CairoSnackKind.Schweppes;

        // Glowing LAY'S Chip Rack stocked with 9 real puffed yellow & red Lay's bags!
        var lays = Prim(PrimitiveType.Cube, "LaysRack", mm, new Vector3(-5.2f, 1.3f, -3.4f), new Vector3(1.5f, 2.6f, 2.8f), mRed, true);
        for (int row = 0; row < 3; row++)
        {
            float sy = 0.75f + row * 0.68f;
            Prim(PrimitiveType.Cube, $"LaysShelf_{row}", mm, new Vector3(-4.42f, sy - 0.22f, -3.4f), new Vector3(0.55f, 0.05f, 2.4f), mGold);
            for (int col = 0; col < 3; col++)
            {
                var bg = BuildLaysBag(mm, $"LaysBag_{row}_{col}", new Vector3(-4.35f, sy, -4.15f + col * 0.75f), paprika: (col == 1), scale: 1.35f);
                bg.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            }
        }
        BuildSign("LaysSign", mm, new Vector3(-4.4f, 3.1f, -3.4f), "LAY'S CHIPS [E]\n$2 BAG", Palette.AccentGold, mRed, new Vector3(2.8f, 0.9f, 0.18f), -90f);
        lays.AddComponent<CairoStoreShelf>().snackKind = CairoSnackKind.Lays;

        // Real Asset Store supermarket shelf beside the glowing snack walls!
        SpawnAsset("Assets/Polygon zombie package/Supermarket prefab/shop shelf prefab.prefab", mm, mm.position + new Vector3(4.8f, 0.02f, -2.2f), -90f, 1.25f, addBoxCollider: true);

        // Checkout Counter + Smiling Egyptian Cashier NPC
        Prim(PrimitiveType.Cube, "Counter", mm, new Vector3(1.6f, 0.55f, 4.2f), new Vector3(3.6f, 1.1f, 1.2f), mWood, true);
        BuildNiceNPC(mm, "MartCashier", new Vector3(1.6f, 0.02f, 5.4f), 180f, mAwningTeal, mJeans, mSkinOlive, mBlack, holdSchweppes: false);
    }

    private static void BuildNiceNPC(Transform p, string name, Vector3 pos, float yaw, Material shirt, Material pants, Material skin, Material hair, bool holdSchweppes)
    {
        // Authentic Egyptian/Giza cast — NO construction workers / yellow hard hats!
        var r = new GameObject(name).transform; r.SetParent(p, false); r.position = pos; r.rotation = Quaternion.Euler(0f, yaw, 0f);
        string model = "Casual_2";
        bool wave = false;
        bool addKeffiyeh = false;
        var tints = new System.Collections.Generic.Dictionary<string, Color>();
        if (name.Contains("Casper")) { model = "Casual_2"; tints["LightBrown"] = Palette.Hex("#2F7AD6"); tints["White"] = Palette.Hex("#2C3E50"); wave = true; }
        else if (name.Contains("Mate")) { model = "Casual_Hoodie"; tints["Purple"] = Palette.Hex("#1E9E89"); wave = true; }
        else if (name.Contains("Cashier")) { model = "Casual_2"; tints["LightBrown"] = Palette.Hex("#1E8A8A"); tints["Skin"] = Palette.Hex("#B87E52"); addKeffiyeh = true; }
        else if (name.Contains("CamelHandler")) { model = "Casual_2"; tints["LightBrown"] = Palette.Hex("#D9C39E"); tints["White"] = Palette.Hex("#7D5A3B"); tints["Skin"] = Palette.Hex("#A96E44"); addKeffiyeh = true; }
        else if (name.Contains("Tea1")) { model = "Beach"; tints["Red_Dark"] = Palette.Hex("#E8D8B8"); tints["Skin"] = Palette.Hex("#B87E52"); addKeffiyeh = true; }
        else if (name.Contains("Tea2")) { model = "Female_Casual"; tints["Orange"] = Palette.Hex("#8E4EC6"); tints["Skin"] = Palette.Hex("#C28A60"); }
        else if (name.Contains("Tourist_A")) { model = "Adventurer"; wave = true; }
        else if (name.Contains("Tourist_B")) { model = "Casual_2"; tints["LightBrown"] = Palette.Hex("#229999"); }
        else if (name.Contains("Vendor"))
        {
            model = "Casual_2";
            Color robeCol = Palette.Hex("#D8B98A");
            if (shirt != null && shirt.HasProperty("_BaseColor")) robeCol = shirt.GetColor("_BaseColor");
            tints["LightBrown"] = robeCol;
            tints["White"] = Palette.Hex("#2F2B28");
            tints["Skin"] = Palette.Hex("#B57B4E");
            addKeffiyeh = true;
            wave = true;
        }

        if (!tints.ContainsKey("Skin") && skin != null && skin.HasProperty("_BaseColor"))
            tints["Skin"] = skin.GetColor("_BaseColor");
        var rig = CharacterRigBuilder.SpawnRig(model, r, 1.0f, tints, periodicWave: wave, defaultState: "Idle");
        if (addKeffiyeh && rig != null)
            CharacterRigBuilder.AttachEgyptianKeffiyeh(rig, mWhite, mBlack);
        if (holdSchweppes && rig != null)
        {
            var rHand = CharacterRigBuilder.FindBone(rig, "LowerArm.R");
            if (rHand != null)
                BuildSchweppesBottle(rHand, "HeldBottle", new Vector3(0.02f, 0.22f, 0.06f), 0.90f);
        }
    }

    private static void BuildNoteProp(Transform p, string name, Vector3 pos, GizaNoteKind kind, int idx, string title, string template)
    {
        // NO giant spoiling billboard tags! Real subtle rolled scroll / carved stele props hidden in the world!
        bool tablet = kind == GizaNoteKind.SphinxOrder;
        GameObject g;
        if (tablet)
        {
            g = new GameObject(name); g.transform.SetParent(p, false); g.transform.position = pos;
            Prim(PrimitiveType.Cylinder, "Stele", g.transform, Vector3.zero, new Vector3(0.46f, 0.42f, 0.16f), mPyramid);
            Prim(PrimitiveType.Sphere, "ArchTop", g.transform, new Vector3(0f, 0.40f, 0f), new Vector3(0.46f, 0.28f, 0.16f), mPyramid);
            Prim(PrimitiveType.Sphere, "RuneGlint", g.transform, new Vector3(0f, 0.12f, 0.10f), new Vector3(0.14f, 0.14f, 0.08f), mTeal);
        }
        else
        {
            g = new GameObject(name); g.transform.SetParent(p, false); g.transform.position = pos;
            Prim(PrimitiveType.Cylinder, "Scroll", g.transform, Vector3.zero, new Vector3(0.14f, 0.30f, 0.14f), mWhite).transform.localRotation = Quaternion.Euler(0f, 24f, 90f);
            Prim(PrimitiveType.Cylinder, "WaxSeal", g.transform, new Vector3(0f, 0.03f, 0.02f), new Vector3(0.16f, 0.06f, 0.16f), mRed).transform.localRotation = Quaternion.Euler(0f, 24f, 90f);
            Prim(PrimitiveType.Sphere, "SubtleGlint", g.transform, new Vector3(0f, 0.18f, 0f), Vector3.one * 0.10f, mGold);
        }
        var gn = g.AddComponent<GizaClueNote>();
        gn.noteKind = kind; gn.index = idx; gn.title = title; gn.bodyTemplate = template;
        gn.interactRadius = 3.8f;
    }

    private static void BuildGizaPuzzles(Transform p)
    {
        var pz = new GameObject("GizaPuzzles").transform; pz.SetParent(p, false);

        // 4 Hidden Vault Digit Scrolls (actually look around to find them!)
        BuildNoteProp(pz, "Note1_Room304", new Vector3(5.35f, 1.18f, -34.6f), GizaNoteKind.VaultDigit, 0,
            "ROOM 304 DELAY SHEET", "Kraków -> Frankfurt flight delayed...\n\nEXCHANGE VAULT DIGIT #{0}:   {1}");
        BuildNoteProp(pz, "Note2_Balcony", new Vector3(-3.15f, 6.26f, -15.35f), GizaNoteKind.VaultDigit, 1,
            "BALCONY SCHWEPPES TAB", "Peter drank __ bottles of Schweppes\nbefore noon!\n\nEXCHANGE VAULT DIGIT #{0}:   {1}");
        BuildNoteProp(pz, "Note3_MiniMart", new Vector3(-28.6f, 0.65f, -5.2f), GizaNoteKind.VaultDigit, 2,
            "LAY'S RECEIPT", "Tucked behind the chip rack!\n\nEXCHANGE VAULT DIGIT #{0}:   {1}");
        BuildNoteProp(pz, "Note4_Stables", new Vector3(-44.8f, 0.55f, 31.8f), GizaNoteKind.VaultDigit, 3,
            "CAMEL PRICE SIGN", "Tucked beside the camel trough!\n\nEXCHANGE VAULT DIGIT #{0}:   {1}");

        // 3 Hidden Ancient Sphinx Rune Tablets!
        BuildNoteProp(pz, "Tablet1_Lobby", new Vector3(-9.6f, 1.32f, -21.8f), GizaNoteKind.SphinxOrder, 0,
            "ANCIENT TABLET I", "Wedged behind reception urns:\n\nRUNE #{0}:   {1}");
        BuildNoteProp(pz, "Tablet2_Stables", new Vector3(-45.2f, 0.85f, 21.0f), GizaNoteKind.SphinxOrder, 1,
            "ANCIENT TABLET II", "Hidden under the camel canopy:\n\nRUNE #{0}:   {1}");
        Prim(PrimitiveType.Cube, "EastPlateauPillar", pz, new Vector3(22.0f, 1.2f, 76.0f), new Vector3(1.6f, 2.4f, 1.6f), mPyramid, true);
        BuildNoteProp(pz, "Tablet3_Plateau", new Vector3(22.6f, 1.15f, 77.3f), GizaNoteKind.SphinxOrder, 2,
            "ANCIENT TABLET III", "Behind the eastern pyramid pillar:\n\nRUNE #{0}:   {1}");

        // Locked Steel EXCHANGE VAULT in East Taxi Alley!
        var vault = Prim(PrimitiveType.Cube, "ExchangeVault", pz, new Vector3(40.2f, 0.95f, 20.5f), new Vector3(1.5f, 1.9f, 1.4f), mBlack, true);
        var vLed = Prim(PrimitiveType.Sphere, "LED", vault.transform, new Vector3(-0.55f, 0.35f, 0f), new Vector3(0.24f, 0.2f, 0.2f), mRed).GetComponent<Renderer>();
        var kv = vault.AddComponent<GizaKeypadVault>(); kv.statusLed = vLed; kv.unlockedMat = mTeal;
        BuildSign("VaultSign", pz, new Vector3(40.2f, 2.75f, 20.5f), "EXCHANGE VAULT [E]\n(4-DIGIT CODE -> EGP)", Color.white, mAwningTeal, new Vector3(4.2f, 1.05f, 0.22f), -90f);

        // Ancient SPHINX 3-RUNE PEDESTAL beside the Mini Sphinx!
        var ped = Prim(PrimitiveType.Cylinder, "SphinxPedestal", pz, new Vector3(-19.5f, 0.85f, 81.5f), new Vector3(1.5f, 0.85f, 1.5f), mPyramid, true);
        var orb = Prim(PrimitiveType.Sphere, "Orb", ped.transform, new Vector3(0f, 1.55f, 0f), new Vector3(0.65f, 0.65f, 0.65f), mPurple).GetComponent<Renderer>();
        var sp = ped.AddComponent<GizaSphinxPuzzle>(); sp.statusGlow = orb; sp.solvedMat = mGold;
        BuildSign("SphinxSign", pz, new Vector3(-19.5f, 3.2f, 81.5f), "SPHINX RUNES [E]\n(3 TABLETS -> MEDALLION)", Color.white, mAwningPurple, new Vector3(4.6f, 1.1f, 0.22f), 180f);
    }

    private static void BuildStreetNPCs(Transform p)
    {
        var npcs = new GameObject("GizaNPCs").transform; npcs.SetParent(p, false);
        // Local tea/café loungers sitting along the boulevard!
        BuildNiceNPC(npcs, "Local_Tea1", new Vector3(-9.2f, 0f, 22f), 90f, mIceBlue, mBlack, mSkinOlive, mHair, holdSchweppes: true);
        BuildNiceNPC(npcs, "Local_Tea2", new Vector3(9.2f, 0f, 28f), -90f, mAwningPurple, mJeans, mSkinOlive, mBlack, holdSchweppes: false);
        // Interactive Boulevard Hookah / Shisha Lounge beside Local_Tea1!
        BuildHookahLounge(npcs, new Vector3(-8.2f, 0f, 22.8f));
        // Ornate street lamp posts + ceramic urns flanking Al Mansoureya Rd!
        foreach (float lz in new[] { 4f, 24f, 44f, 64f })
        {
            BuildOrnamentalLamp(npcs, $"LampL_{lz}", new Vector3(-8.6f, 0f, lz));
            BuildOrnamentalLamp(npcs, $"LampR_{lz}", new Vector3(8.6f, 0f, lz));
        }
        BuildUrn(npcs, new Vector3(-6.4f, 0f, -11.2f), 1.05f, mPalaceGold);
        BuildUrn(npcs, new Vector3(6.4f, 0f, -11.2f), 1.05f, mPalaceGold);
        BuildUrn(npcs, new Vector3(-8.8f, 0f, 60.2f), 1.25f, mBrick);
        BuildUrn(npcs, new Vector3(8.8f, 0f, 60.2f), 1.25f, mBrick);
        // Camel handler in West Stables
        BuildNiceNPC(npcs, "CamelHandler", new Vector3(-37.5f, 0f, 24f), 85f, mCamelTan, mBlack, mSkinOlive, mWhite, holdSchweppes: false);
        // Tourists snapping photos near the Sphinx & Great Pyramid!
        BuildNiceNPC(npcs, "Tourist_A", new Vector3(-16f, 0f, 76f), -42f, mOrange, mDenim, mSkin, mHair, holdSchweppes: true);
        BuildNiceNPC(npcs, "Tourist_B", new Vector3(14f, 0f, 70f), 32f, mTeal, mJeans, mSkin, mBeard, holdSchweppes: false);
    }

    private static void BuildHookahLounge(Transform p, Vector3 pos)
    {
        var hl = new GameObject("HookahLounge"); hl.transform.SetParent(p, false); hl.transform.position = pos;
        Prim(PrimitiveType.Cube, "Rug", hl.transform, new Vector3(0f, 0.03f, 0f), new Vector3(2.8f, 0.05f, 2.8f), mCarpet);
        Prim(PrimitiveType.Cylinder, "Table", hl.transform, new Vector3(0f, 0.45f, 0f), new Vector3(1.1f, 0.08f, 1.1f), mWood, true);
        Prim(PrimitiveType.Cylinder, "Base", hl.transform, new Vector3(0f, 0.72f, 0f), new Vector3(0.32f, 0.24f, 0.32f), mTeal);
        Prim(PrimitiveType.Cylinder, "Stem", hl.transform, new Vector3(0f, 1.15f, 0f), new Vector3(0.10f, 0.38f, 0.10f), mGold);
        Prim(PrimitiveType.Sphere, "Coal", hl.transform, new Vector3(0f, 1.56f, 0f), new Vector3(0.16f, 0.12f, 0.16f), mCigOrange);
        Prim(PrimitiveType.Cube, "Cushion1", hl.transform, new Vector3(1.0f, 0.22f, 0f), new Vector3(0.65f, 0.38f, 0.85f), mRed, true);

        var sm = new GameObject("ShishaSmoke"); sm.transform.SetParent(hl.transform, false); sm.transform.localPosition = new Vector3(0f, 1.68f, 0f);
        var ps = sm.AddComponent<ParticleSystem>();
        var main = ps.main; main.loop = true; main.maxParticles = 60; main.startLifetime = 2.6f; main.startSpeed = 0.65f; main.startSize = 0.36f;
        main.startColor = new Color(0.95f, 0.96f, 1f, 0.55f);
        main.gravityModifier = -0.18f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 18f; shape.radius = 0.08f;
        sm.GetComponent<ParticleSystemRenderer>().sharedMaterial = mWhite;

        var comp = hl.AddComponent<HookahLounge>(); comp.smokeBurst = ps;
        BuildSign("HookahSign", hl.transform, new Vector3(0f, 2.95f, 0.85f), "SHISHA LOUNGE [E]\nAPPLE HOOKAH", Color.white, mAwningTeal, new Vector3(2.9f, 0.82f, 0.16f), -90f);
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

        BuildSign("WelcomeSign", p, new Vector3(0f, 5.4f, 3.5f), "AL MANSOUREYA RD  •  STAR VIEW INN  •  PYRAMIDS ↑", Palette.ShadowDark, mAwningGold, new Vector3(14f, 1.4f, 0.35f));

        // Gritty "poor broken Giza" street rubble, broken brick piles & rusted oil drums outside the palace hotel!
        var grit = new GameObject("BrokenGizaDetails").transform; grit.SetParent(p, false);
        (Vector3 pos, float yaw, bool drum)[] junk =
        {
            (new Vector3(-8.8f, 0f, -8.5f), 18f, false),
            (new Vector3(-10.6f, 0f, -7.2f), 0f, true),
            (new Vector3(9.4f, 0f, -9.2f), -28f, false),
            (new Vector3(-13.8f, 0f, 26.5f), 12f, false),
            (new Vector3(14.2f, 0f, 34.0f), 40f, true),
            (new Vector3(-12.5f, 0f, 54.0f), -15f, false),
            (new Vector3(11.8f, 0f, 41.5f), 62f, true),
        };
        foreach (var j in junk)
        {
            if (j.drum)
                Prim(PrimitiveType.Cylinder, "RustDrum", grit, j.pos + new Vector3(0f, 0.55f, 0f), new Vector3(0.68f, 0.55f, 0.68f), mRustDrum, true);
            else
            {
                var r = Prim(PrimitiveType.Cube, "Rubble", grit, j.pos + new Vector3(0f, 0.28f, 0f), new Vector3(1.8f, 0.56f, 1.1f), mBrick, true);
                r.transform.localRotation = Quaternion.Euler(0f, j.yaw, 8f);
                Prim(PrimitiveType.Cube, "Slab", grit, j.pos + new Vector3(0.8f, 0.16f, 0.6f), new Vector3(1.1f, 0.32f, 0.9f), mConcrete, true).transform.localRotation = Quaternion.Euler(-6f, j.yaw + 22f, 0f);
            }
        }
    }

    private static void BuildCamel(Transform p, Vector3 pos, float yaw)
    {
        var realCamel = SpawnAsset("Assets/LowPoly Nature Pack/Prefabs/Animals/Camel_1.prefab", p, pos + new Vector3(0f, 0.72f, 0f), yaw, 0.85f, addBoxCollider: true);
        if (realCamel != null)
        {
            foreach (var r in realCamel.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mCamelTan;
            return;
        }
        var c = new GameObject("Camel").transform; c.SetParent(p, false); c.position = pos; c.rotation = Quaternion.Euler(0f, yaw, 0f);
        Prim(PrimitiveType.Cube, "Body", c, new Vector3(0f, 1.6f, 0f), new Vector3(1.2f, 1.2f, 2.8f), mCamelTan, true);
    }

    private static void BuildTaxi(Transform p, Vector3 pos, float yaw)
    {
        var realTaxi = SpawnAsset("Assets/DavidJalbert/TinyLowPolyCars/prefabs/taxi sedan.prefab", p, pos, yaw, 1.08f, addBoxCollider: true);
        if (realTaxi != null) return;
        var t = new GameObject("CairoTaxi").transform; t.SetParent(p, false); t.position = pos; t.rotation = Quaternion.Euler(0f, yaw, 0f);
        Prim(PrimitiveType.Cube, "Base", t, new Vector3(0f, 0.65f, 0f), new Vector3(2.2f, 0.9f, 4.4f), mTaxiBlack, true);
    }

    private static void BuildPalm(Transform p, Vector3 pos)
    {
        var g = new GameObject("Palm").transform; g.SetParent(p, false); g.position = pos;
        // Curved multi-segment tapered trunk!
        float x = 0f, y = 0f;
        for (int s = 0; s < 5; s++)
        {
            float t = s / 4f;
            float r = Mathf.Lerp(0.58f, 0.34f, t);
            var seg = Prim(PrimitiveType.Cylinder, $"Trunk_{s}", g, new Vector3(x, y + 0.72f, 0f), new Vector3(r, 0.78f, r), mTrunk, s < 2);
            seg.transform.localRotation = Quaternion.Euler(0f, 0f, -5f - s * 1.8f);
            x += 0.14f + s * 0.04f;
            y += 1.32f;
        }
        // Coconut cluster + 8 drooping arched palm fronds (2 lush tiers!)
        Vector3 crown = new Vector3(x, y + 0.1f, 0f);
        for (int c = 0; c < 3; c++)
        {
            float ca = c * 120f * Mathf.Deg2Rad;
            Prim(PrimitiveType.Sphere, "Coco", g, crown + new Vector3(Mathf.Cos(ca) * 0.28f, -0.25f, Mathf.Sin(ca) * 0.28f), Vector3.one * 0.32f, mRustDrum);
        }
        for (int tier = 0; tier < 2; tier++)
        {
            float droop = tier == 0 ? 34f : 12f;
            float len = tier == 0 ? 3.8f : 2.9f;
            for (int i = 0; i < 6; i++)
            {
                float yaw = i * 60f + tier * 30f;
                var leaf = Prim(PrimitiveType.Sphere, $"Frond_{tier}_{i}", g, crown, new Vector3(0.68f, 0.14f, len), mLeaf);
                leaf.transform.localRotation = Quaternion.Euler(droop, yaw, 0f);
                leaf.transform.localPosition += Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * (len * 0.48f) + Vector3.down * (tier == 0 ? 0.45f : -0.1f);
            }
        }
    }

    private static void BuildUrn(Transform p, Vector3 pos, float scale = 1f, Material mat = null)
    {
        var u = new GameObject("AmphoraUrn").transform; u.SetParent(p, false); u.position = pos; u.localScale = Vector3.one * scale;
        var m = mat != null ? mat : mBrick;
        Prim(PrimitiveType.Cylinder, "Base", u, new Vector3(0f, 0.12f, 0f), new Vector3(0.42f, 0.12f, 0.42f), m);
        Prim(PrimitiveType.Sphere, "Belly", u, new Vector3(0f, 0.56f, 0f), new Vector3(0.76f, 0.78f, 0.76f), m);
        Prim(PrimitiveType.Cylinder, "Neck", u, new Vector3(0f, 1.02f, 0f), new Vector3(0.32f, 0.22f, 0.32f), m);
        Prim(PrimitiveType.Cylinder, "Rim", u, new Vector3(0f, 1.24f, 0f), new Vector3(0.44f, 0.06f, 0.44f), mPalaceGold);
    }

    private static void BuildSpiceBowl(Transform p, Vector3 pos, Material spiceMat)
    {
        var b = new GameObject("SpiceBowl").transform; b.SetParent(p, false); b.position = pos;
        Prim(PrimitiveType.Cylinder, "Bowl", b, new Vector3(0f, 0.12f, 0f), new Vector3(0.56f, 0.12f, 0.56f), mWood);
        Prim(PrimitiveType.Sphere, "Mound", b, new Vector3(0f, 0.22f, 0f), new Vector3(0.48f, 0.32f, 0.48f), spiceMat);
    }

    private static void BuildOrnamentalLamp(Transform p, string name, Vector3 pos)
    {
        var l = new GameObject(name).transform; l.SetParent(p, false); l.position = pos;
        Prim(PrimitiveType.Cylinder, "Foot", l, new Vector3(0f, 0.2f, 0f), new Vector3(0.52f, 0.2f, 0.52f), mBlack);
        Prim(PrimitiveType.Cylinder, "PostLow", l, new Vector3(0f, 1.4f, 0f), new Vector3(0.22f, 1.2f, 0.22f), mBlack);
        Prim(PrimitiveType.Cylinder, "PostHi", l, new Vector3(0f, 3.2f, 0f), new Vector3(0.14f, 1.0f, 0.14f), mBlack);
        Prim(PrimitiveType.Sphere, "Collar", l, new Vector3(0f, 2.35f, 0f), new Vector3(0.32f, 0.20f, 0.32f), mPalaceGold);
        Prim(PrimitiveType.Sphere, "GlassCage", l, new Vector3(0f, 4.35f, 0f), new Vector3(0.48f, 0.56f, 0.48f), mGold);
        Prim(PrimitiveType.Cylinder, "Cap", l, new Vector3(0f, 4.72f, 0f), new Vector3(0.56f, 0.08f, 0.56f), mBlack);
        AddLamp(l, new Vector3(0f, 4.35f, 0f), Palette.Hex("#FFC970"), 22f, 5.5f);
    }

    private static void BuildStockedShelf(Transform parent, Vector3 pos, float yaw, Material itemA, Material itemB)
    {
        var sh = new GameObject("StockedShelf").transform; sh.SetParent(parent, false); sh.localPosition = pos; sh.localRotation = Quaternion.Euler(0f, yaw, 0f);
        Prim(PrimitiveType.Cube, "PostL", sh, new Vector3(-1.35f, 1.15f, 0f), new Vector3(0.12f, 2.3f, 0.65f), mTrim);
        Prim(PrimitiveType.Cube, "PostR", sh, new Vector3(1.35f, 1.15f, 0f), new Vector3(0.12f, 2.3f, 0.65f), mTrim);
        for (int row = 0; row < 3; row++)
        {
            float ry = 0.55f + row * 0.68f;
            Prim(PrimitiveType.Cube, $"Plank_{row}", sh, new Vector3(0f, ry, 0f), new Vector3(2.8f, 0.08f, 0.62f), mWood);
            for (int c = -2; c <= 2; c++)
            {
                bool flask = ((row + c) & 1) == 0;
                var m = flask ? itemA : itemB;
                if (flask)
                {
                    Prim(PrimitiveType.Sphere, "Flask", sh, new Vector3(c * 0.48f, ry + 0.18f, 0f), new Vector3(0.24f, 0.28f, 0.24f), m);
                    Prim(PrimitiveType.Cylinder, "Neck", sh, new Vector3(c * 0.48f, ry + 0.36f, 0f), new Vector3(0.08f, 0.12f, 0.08f), mPalaceGold);
                }
                else
                {
                    Prim(PrimitiveType.Cylinder, "Jar", sh, new Vector3(c * 0.48f, ry + 0.20f, 0f), new Vector3(0.20f, 0.18f, 0.20f), m);
                    Prim(PrimitiveType.Cylinder, "Lid", sh, new Vector3(c * 0.48f, ry + 0.38f, 0f), new Vector3(0.22f, 0.04f, 0.22f), mBlack);
                }
            }
        }
    }

    private static void BuildStall(Transform p, string name, Vector3 pos, float yaw, Material awning, string title, CairoStopKind kind)
    {
        // REAL WALK-IN EGYPTIAN STORE INTERIOR (not a flat box on sand!)
        var root = new GameObject(name); root.transform.SetParent(p, false);
        root.transform.position = pos; root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        // Stucco walls, tiled floor, ceiling & arched doorway trim!
        Prim(PrimitiveType.Cube, "Floor", root.transform, new Vector3(0f, 0.02f, 1.4f), new Vector3(7.4f, 0.06f, 6.2f), mPlazaTile, true);
        Prim(PrimitiveType.Cube, "Ceil", root.transform, new Vector3(0f, 4.1f, 1.4f), new Vector3(7.8f, 0.35f, 6.6f), mConcrete);
        Prim(PrimitiveType.Cube, "BackWall", root.transform, new Vector3(0f, 2.05f, 4.35f), new Vector3(7.6f, 4.1f, 0.45f), mHotelWall, true);
        Prim(PrimitiveType.Cube, "WallL", root.transform, new Vector3(-3.65f, 2.05f, 1.4f), new Vector3(0.45f, 4.1f, 6.2f), mHotelWall, true);
        Prim(PrimitiveType.Cube, "WallR", root.transform, new Vector3(3.65f, 2.05f, 1.4f), new Vector3(0.45f, 4.1f, 6.2f), mHotelWall, true);
        // Decorative arched entrance pilasters + striped awning canopy!
        Prim(PrimitiveType.Cylinder, "ArchL", root.transform, new Vector3(-3.2f, 1.95f, -1.55f), new Vector3(0.42f, 1.95f, 0.42f), mPalaceGold);
        Prim(PrimitiveType.Cylinder, "ArchR", root.transform, new Vector3(3.2f, 1.95f, -1.55f), new Vector3(0.42f, 1.95f, 0.42f), mPalaceGold);
        Prim(PrimitiveType.Cube, "Awning", root.transform, new Vector3(0f, 3.85f, -2.0f), new Vector3(7.4f, 0.28f, 2.2f), awning).transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
        BuildSign("Sign", root.transform, new Vector3(0f, 4.95f, -1.8f), title, Color.white, awning, new Vector3(6.2f, 1.35f, 0.26f), 0f);
        AddLamp(root.transform, new Vector3(0f, 3.35f, 1.2f), Palette.Hex("#FFE3A8"), 15f, 6.2f);

        // Real stocked multi-tier shelves inside the shop!
        BuildStockedShelf(root.transform, new Vector3(-1.8f, 0f, 3.65f), 0f, awning, mGold);
        BuildStockedShelf(root.transform, new Vector3(1.8f, 0f, 3.65f), 0f, mTeal, mOrange);
        BuildUrn(root.transform, new Vector3(-2.75f, 0f, -0.55f), 0.72f, awning);
        BuildSpiceBowl(root.transform, new Vector3(2.45f, 0.92f, 1.2f), mGold);

        // Carved checkout counter & full-detail smiling vendor NPC!
        Prim(PrimitiveType.Cube, "Counter", root.transform, new Vector3(0f, 0.55f, 1.2f), new Vector3(4.2f, 1.1f, 1.2f), mWood, true);
        Prim(PrimitiveType.Cube, "CounterTop", root.transform, new Vector3(0f, 1.12f, 1.2f), new Vector3(4.4f, 0.10f, 1.35f), mMarbleWhite);
        BuildNiceNPC(root.transform, "Vendor", new Vector3(0f, 0.02f, 2.35f), 180f, awning, mJeans, mSkinOlive, mBlack, holdSchweppes: (kind == CairoStopKind.Restaurant));

        var ring = Prim(PrimitiveType.Cylinder, "BeaconRing", root.transform, new Vector3(0f, 0.08f, -1.2f), new Vector3(2.8f, 0.04f, 2.8f), mGold);
        var cs = root.AddComponent<CairoStoryStop>();
        cs.stopKind = kind; cs.promptLabel = $"[E] {title}"; cs.interactRadius = 5.4f; cs.beaconRing = ring;
    }

    private static void BuildStoryStalls(Transform p)
    {
        // Spread naturally across distinct street corners — ALL 4 open fronts face straight onto Al Mansoureya Rd!
        BuildStall(p, "Stall_CigShop", new Vector3(-13.5f, 0f, 12.0f), -90f, mAwningRed, "HOTEL CIG SHOP [E]\n($10 SCAM?)", CairoStopKind.CigShop);
        BuildStall(p, "Stall_Perfume", new Vector3(13.5f, 0f, 21.0f), 90f, mAwningPurple, "PERFUMES FOR SIRI [E]", CairoStopKind.PerfumeStall);
        BuildStall(p, "Stall_Restaurant", new Vector3(-13.5f, 0f, 40.5f), -90f, mAwningTeal, "FANCY RESTAURANT [E]\n(FREE PITA!)", CairoStopKind.Restaurant);
        BuildStall(p, "Stall_IceCream", new Vector3(13.5f, 0f, 52.0f), 90f, mAwningGold, "ICE CREAM & HASH [E]", CairoStopKind.IceCreamParanoia);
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
        BuildHustlerUnit(p, "Hustler_East", new Vector3(32f, 0f, 18f), new Vector3(32f, 0f, 32f), 4.4f, 7, "BOSS SCAM: best exchange rate bro! -$7!");
        BuildHustlerUnit(p, "Hustler_PyrW", new Vector3(-32f, 0f, 74f), new Vector3(-16f, 0f, 74f), 4.6f, 5, "Sphinx ticket inspection! $5!");
        BuildHustlerUnit(p, "Hustler_PyrE", new Vector3(16f, 0f, 74f), new Vector3(36f, 0f, 74f), 4.6f, 5, "Pyramid VIP photo tax! $5!");
        BuildHustlerUnit(p, "Hustler_North", new Vector3(-18f, 0f, 62f), new Vector3(18f, 0f, 62f), 4.8f, 6, "no free road crossing my friend! -$6!");
    }

    private static void BuildHustlerUnit(Transform p, string name, Vector3 a, Vector3 b, float spd, int amt, string line)
    {
        // Authentic Egyptian desert hustlers (keffiyeh + bold robes, NO straw hats / NO construction hard hats!)
        var g = new GameObject(name); g.transform.SetParent(p, false); g.transform.position = a;
        string[] models = { "Casual_2", "Beach", "Adventurer" };
        string model = models[Mathf.Abs(name.GetHashCode()) % models.Length];
        var tints = new System.Collections.Generic.Dictionary<string, Color>
        {
            { "Skin", Palette.Hex("#B3794D") },
            { "LightBrown", Palette.Hex("#C93A2B") },
            { "Green", Palette.Hex("#B83227") },
            { "Red_Dark", Palette.Hex("#B83227") }
        };
        var rig = CharacterRigBuilder.SpawnRig(model, g.transform, 1.0f, tints, defaultState: "Walk", runThreshold: 5.5f);
        if (rig != null)
            CharacterRigBuilder.AttachEgyptianKeffiyeh(rig, mWhite, mBlack);

        var ai = g.AddComponent<CairoHustlerAI>();
        ai.pointA = a; ai.pointB = b; ai.speed = spd; ai.scamDollars = amt; ai.scamLine = line;
        g.AddComponent<RagdollTrigger>();
    }

    private static void BuildFriendsOutside(Transform p)
    {
        // EXACT Peter Rubclub from Cairo Chaos with ALL 3 skins ([P] cycles Pyramid Drip / Keffiyeh Legend / Cairo Tank!)
        var r = new GameObject("PeterReunited").transform; r.SetParent(p, false);
        r.position = new Vector3(3.8f, 0.02f, -6.0f); r.rotation = Quaternion.Euler(0f, -155f, 0f);
        CharacterRigBuilder.BuildCairoChaosPeter(r, PeterSkinVariant.PyramidDrip, allowHotkeyCycle: true,
            out _, out _, out _, out _, out _);
    }

    private static void BuildKeffiyehSeller(Transform p, Vector3 pos)
    {
        var root = new GameObject("KeffiyehSellerBoss"); root.transform.SetParent(p, false);
        root.transform.position = pos; root.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        var tints = new System.Collections.Generic.Dictionary<string, Color>
        {
            { "Skin", Palette.Hex("#B87E52") },
            { "LightBrown", Palette.Hex("#CBE3F2") },
            { "White", Palette.Hex("#365C8C") },
            { "LightBlue", Palette.Hex("#365C8C") },
            { "Red_Dark", Palette.Hex("#365C8C") }
        };
        var rig = CharacterRigBuilder.SpawnRig("Casual_2", root.transform, 1.12f, tints, periodicWave: true);
        if (rig != null)
            CharacterRigBuilder.DressKeffiyehBossAccessories(rig, mBlack, mWhite, mRed, mLime, mTote, mWhite, mCigOrange);

        BuildSign("BossSign", root.transform, new Vector3(0f, 3.60f, 0f), "KEFFIYEH SELLER [E]\nBEST PRICE MY FRIEND!", Palette.ShadowDark, mAwningGold, new Vector3(4.8f, 1.25f, 0.24f), 180f);
        var ring = Prim(PrimitiveType.Cylinder, "BossBeacon", root.transform, new Vector3(0f, 0.02f, 0f), new Vector3(5.2f, 0.01f, 5.2f), mGold);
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

        // Real sculpted first-person Schweppes Bottle & puffed Lay's Foil Bag viewmodels!
        schVM = BuildSchweppesBottle(camGo.transform, "VM_Schweppes", new Vector3(0.32f, -0.36f, 0.52f), 1.05f);
        schVM.transform.localRotation = Quaternion.Euler(8f, 165f, 8f);
        schVM.SetActive(false);

        laysVM = BuildLaysBag(camGo.transform, "VM_Lays", new Vector3(0.32f, -0.20f, 0.54f), paprika: false, scale: 1.05f);
        laysVM.transform.localRotation = Quaternion.Euler(10f, -18f, 4f);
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

    private static void BuildUI(CairoDirector dir, GameObject playerGo, GameObject schVM, GameObject laysVM, Camera cam)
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

        var snackBg = Panel("SnackBar", hud, Palette.WithAlpha(Palette.PanelDark, 0.88f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-430f, 52f), new Vector2(430f, 94f));
        var snackTxt = Txt("SnackTxt", snackBg, "[1] SCHWEPPES x1   •   [2] LAY'S x1   •   [LMB] CONSUME", 16f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.02f, 0f), new Vector2(0.76f, 1f), Vector2.zero, Vector2.zero);
        var albumTxt = Txt("AlbumTxt", snackBg, "[4] CAM  0/5", 16f, Palette.PropTealLight, TextAlignmentOptions.Center, new Vector2(0.77f, 0f), new Vector2(0.98f, 1f), Vector2.zero, Vector2.zero);
        var inv = playerGo.AddComponent<CairoSnackInventory>();
        inv.schweppesViewmodel = schVM; inv.laysViewmodel = laysVM; inv.snackHudText = snackTxt;

        // Phone Camera Viewfinder Overlay + White Shutter Flash!
        var vf = new GameObject("CamViewfinder", typeof(RectTransform)).GetComponent<RectTransform>();
        vf.SetParent(hud, false); vf.anchorMin = Vector2.zero; vf.anchorMax = Vector2.one; vf.offsetMin = Vector2.zero; vf.offsetMax = Vector2.zero;
        Panel("BarT", vf, new Color(0f, 0f, 0f, 0.72f), new Vector2(0f, 0.90f), Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>().raycastTarget = false;
        Panel("BarB", vf, new Color(0f, 0f, 0f, 0.72f), Vector2.zero, new Vector2(1f, 0.12f), Vector2.zero, Vector2.zero).GetComponent<Image>().raycastTarget = false;
        Panel("CrL", vf, Palette.AccentGold, new Vector2(0.16f, 0.18f), new Vector2(0.163f, 0.82f), Vector2.zero, Vector2.zero).GetComponent<Image>().raycastTarget = false;
        Panel("CrR", vf, Palette.AccentGold, new Vector2(0.837f, 0.18f), new Vector2(0.84f, 0.82f), Vector2.zero, Vector2.zero).GetComponent<Image>().raycastTarget = false;
        var subjTxt = Txt("CamSubj", vf, "FRAME A LANDMARK  •  [LMB] SNAP", 22f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.15f, 0.90f), new Vector2(0.85f, 0.99f), Vector2.zero, Vector2.zero);
        vf.gameObject.SetActive(false);

        var flash = Panel("CamFlash", cGo.transform, new Color(1f, 0.98f, 0.92f, 0f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();
        flash.raycastTarget = false;

        var phoneCam = playerGo.AddComponent<CairoPhoneCamera>();
        phoneCam.playerCamera = cam; phoneCam.viewfinderOverlay = vf.gameObject; phoneCam.flashOverlay = flash;
        phoneCam.albumHudText = albumTxt; phoneCam.subjectText = subjTxt;

        var ppRoot = Panel("PromptPill", hud, Palette.WithAlpha(Palette.ShadowDark, 0.90f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-230f, -108f), new Vector2(230f, -62f));
        dir.promptPillText = Txt("PPTxt", ppRoot, "[E] INSPECT", 18f, Palette.AccentGold, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        ppRoot.gameObject.SetActive(false); dir.promptPill = ppRoot.gameObject;

        Txt("Hints", hud, "WASD: WALK  •  E: INTERACT  •  F: SHOVE (RAGDOLL)  •  1-2: SNACKS  •  4: CAM  •  T: TIME  •  M: MENU", 13.5f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0.14f, 0.01f), new Vector2(0.92f, 0.05f), Vector2.zero, Vector2.zero);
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
        dir.endTitleText = Txt("ET", end, "PASSPORT RECOVERED!!", 62f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.76f), Vector2.zero, Vector2.zero);
        dir.endSubText = Txt("ES", end, "", 24f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0.10f, 0.40f), new Vector2(0.90f, 0.56f), Vector2.zero, Vector2.zero);
        dir.restartButton = Btn("ReBtn", end, "PLAY AGAIN (NEW CODES)", Palette.PeterShirt, new Vector2(0.5f, 0.26f), new Vector2(-185f, 0f), new Vector2(330f, 76f), 22f);
        dir.menuButton = Btn("MenuBtn", end, "MAIN MENU", Palette.WallPanel, new Vector2(0.5f, 0.26f), new Vector2(185f, 0f), new Vector2(280f, 76f), 24f);
        end.gameObject.SetActive(false);

        BuildPuzzleModals(dir, cGo.transform);
    }

    private static void BuildPuzzleModals(CairoDirector dir, Transform canvasRoot)
    {
        // 1. Readable Note / Ancient Tablet Modal
        var nBg = Panel("NoteModal", canvasRoot, Palette.WithAlpha(Palette.ShadowDark, 0.74f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var nCard = Panel("NCard", nBg, Palette.Hex("#F7EDD0"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-340f, -210f), new Vector2(340f, 210f));
        dir.noteTitleText = Txt("NT", nCard, "CLUE NOTE", 30f, Palette.ShadowDark, TextAlignmentOptions.Center, new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.94f), Vector2.zero, Vector2.zero);
        dir.noteBodyText = Txt("NB", nCard, "", 24f, Palette.Hex("#262936"), TextAlignmentOptions.Center, new Vector2(0.08f, 0.24f), new Vector2(0.92f, 0.74f), Vector2.zero, Vector2.zero);
        dir.noteBodyText.textWrappingMode = TextWrappingModes.Normal;
        dir.noteCloseBtn = Btn("NoteClose", nCard, "CLOSE [ESC]", Palette.Trim, new Vector2(0.5f, 0.12f), Vector2.zero, new Vector2(220f, 54f), 22f);
        nBg.gameObject.SetActive(false); dir.noteModal = nBg.gameObject;

        // 2. Clickable 4-Digit Exchange Vault Keypad Modal
        var vBg = Panel("VaultModal", canvasRoot, Palette.WithAlpha(Palette.ShadowDark, 0.80f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var vCard = Panel("VCard", vBg, Palette.Hex("#1A2232"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-240f, -310f), new Vector2(240f, 310f));
        Txt("VT", vCard, "EXCHANGE VAULT (EGP)", 24f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.89f), new Vector2(0.95f, 0.97f), Vector2.zero, Vector2.zero);
        var disp = Panel("Disp", vCard, Palette.ShadowDark, new Vector2(0.10f, 0.76f), new Vector2(0.90f, 0.87f), Vector2.zero, Vector2.zero);
        dir.vaultDisplayText = Txt("DT", disp, "____", 44f, Palette.PropTealLight, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dir.vaultFeedbackText = Txt("VF", vCard, "4-DIGIT CODE", 16f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0.08f, 0.69f), new Vector2(0.92f, 0.75f), Vector2.zero, Vector2.zero);
        dir.vaultDigitBtns = new Button[10];
        for (int i = 1; i <= 9; i++)
        {
            int row = (i - 1) / 3; int col = (i - 1) % 3;
            dir.vaultDigitBtns[i] = Btn($"VKey_{i}", vCard, i.ToString(), Palette.WallPanel, new Vector2(0.5f, 0.5f), new Vector2(-112f + col * 112f, 78f - row * 78f), new Vector2(96f, 64f), 28f);
        }
        dir.vaultClearBtn = Btn("VKey_CLR", vCard, "CLR", Palette.HazardOrange, new Vector2(0.5f, 0.5f), new Vector2(-112f, -156f), new Vector2(96f, 64f), 20f);
        dir.vaultDigitBtns[0] = Btn("VKey_0", vCard, "0", Palette.WallPanel, new Vector2(0.5f, 0.5f), new Vector2(0f, -156f), new Vector2(96f, 64f), 28f);
        dir.vaultEnterBtn = Btn("VKey_OK", vCard, "OK", Palette.PeterShirt, new Vector2(0.5f, 0.5f), new Vector2(112f, -156f), new Vector2(96f, 64f), 22f);
        dir.vaultCloseBtn = Btn("VClose", vCard, "CLOSE [ESC]", Palette.Trim, new Vector2(0.5f, 0.5f), new Vector2(0f, -248f), new Vector2(220f, 52f), 20f);
        vBg.gameObject.SetActive(false); dir.vaultModal = vBg.gameObject;

        // 3. Ancient Sphinx 3-Rune Pedestal Modal!
        var sBg = Panel("SphinxModal", canvasRoot, Palette.WithAlpha(Palette.ShadowDark, 0.80f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var sCard = Panel("SCard", sBg, Palette.Hex("#2C2135"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-340f, -250f), new Vector2(340f, 250f));
        Txt("ST", sCard, "SPHINX RUNE PEDESTAL", 28f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.06f, 0.85f), new Vector2(0.94f, 0.96f), Vector2.zero, Vector2.zero);
        var sDisp = Panel("SDisp", sCard, Palette.ShadowDark, new Vector2(0.08f, 0.67f), new Vector2(0.92f, 0.81f), Vector2.zero, Vector2.zero);
        dir.sphinxDisplayText = Txt("SD", sDisp, "___  •  ___  •  ___", 32f, Palette.PropTealLight, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dir.sphinxFeedbackText = Txt("SF", sCard, "MATCH 3 TABLETS IN ORDER", 18f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.65f), Vector2.zero, Vector2.zero);

        string[] runes = { "SUN", "CAMEL", "SCARAB", "EYE" };
        dir.sphinxRuneBtns = new Button[4];
        for (int i = 0; i < 4; i++)
        {
            float bx = (i % 2 == 0) ? -145f : 145f;
            float by = (i < 2) ? -10f : -98f;
            dir.sphinxRuneBtns[i] = Btn($"Rune_{runes[i]}", sCard, runes[i], Palette.LuggagePlum, new Vector2(0.5f, 0.5f), new Vector2(bx, by), new Vector2(256f, 68f), 24f);
        }
        dir.sphinxClearBtn = Btn("Rune_RST", sCard, "RESET", Palette.HazardOrange, new Vector2(0.5f, 0.12f), new Vector2(-120f, 0f), new Vector2(180f, 50f), 20f);
        dir.sphinxCloseBtn = Btn("Rune_CLS", sCard, "CLOSE [ESC]", Palette.Trim, new Vector2(0.5f, 0.12f), new Vector2(120f, 0f), new Vector2(200f, 50f), 20f);
        sBg.gameObject.SetActive(false); dir.sphinxModal = sBg.gameObject;
    }
}
