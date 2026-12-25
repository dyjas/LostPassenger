#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using LostPassenger.FP;

/// <summary>
/// Shared Editor helper that spawns real rigged & animated CC0 Quaternius humanoid GLBs
/// (replacing all geometric primitive NPCs across Levels 1, 2, and 3) with seamless looping
/// AnimatorControllers, custom outfit tints, and bone-parented accessories (caps, glasses,
/// beard, lanyard, scarf, cigarette, crossbody bag).
/// </summary>
public static class CharacterRigBuilder
{
    private const string ModelDir = "Assets/Models/Characters";
    private const string CtrlDir = "Assets/Models/Characters/Controllers";
    private const string ClipDir = "Assets/Models/Characters/Clips";
    private const string TintMatDir = "Assets/Materials/NpcTints";

    private static readonly string[] RequiredStates = { "Idle", "Walk", "Run", "Wave", "Interact" };

    public static void EnsureDirs()
    {
        if (!AssetDatabase.IsValidFolder(CtrlDir))
            Directory.CreateDirectory(CtrlDir);
        if (!AssetDatabase.IsValidFolder(ClipDir))
            Directory.CreateDirectory(ClipDir);
        if (!AssetDatabase.IsValidFolder(TintMatDir))
            Directory.CreateDirectory(TintMatDir);
        AssetDatabase.Refresh();
    }

    public static RuntimeAnimatorController GetOrCreateController(string modelName)
    {
        EnsureDirs();
        string ctrlPath = $"{CtrlDir}/{modelName}.controller";
        var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
        if (existing != null && existing.layers.Length > 0 && existing.layers[0].stateMachine.states.Length >= 3)
            return existing;

        string glbPath = $"{ModelDir}/{modelName}.glb";
        var subAssets = AssetDatabase.LoadAllAssetsAtPath(glbPath);
        var sourceClips = new Dictionary<string, AnimationClip>();
        foreach (var o in subAssets)
        {
            if (o is AnimationClip ac && !ac.name.StartsWith("__preview"))
            {
                if (!sourceClips.ContainsKey(ac.name))
                    sourceClips[ac.name] = ac;
            }
        }

        if (sourceClips.Count == 0)
        {
            Debug.LogWarning($"[CharacterRigBuilder] No AnimationClips found in {glbPath}");
            return null;
        }

        if (existing != null) AssetDatabase.DeleteAsset(ctrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        var sm = ctrl.layers[0].stateMachine;

        AnimatorState defaultState = null;
        foreach (var stateName in RequiredStates)
        {
            AnimationClip src = null;
            if (sourceClips.TryGetValue(stateName, out var exact)) src = exact;
            else if (stateName == "Idle" && sourceClips.TryGetValue("Idle_Neutral", out var neut)) src = neut;
            else if (stateName == "Wave" && sourceClips.TryGetValue("Idle", out var fallbackIdle)) src = fallbackIdle;
            else if (stateName == "Interact" && sourceClips.TryGetValue("Idle", out var fallbackInt)) src = fallbackInt;
            if (src == null) continue;

            // Duplicate clip into standalone asset so loopTime=true persists in builds!
            string clipPath = $"{ClipDir}/{modelName}_{stateName}.anim";
            var clipAsset = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clipAsset == null)
            {
                clipAsset = Object.Instantiate(src);
                clipAsset.name = $"{modelName}_{stateName}";
                var settings = AnimationUtility.GetAnimationClipSettings(clipAsset);
                settings.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(clipAsset, settings);
                AssetDatabase.CreateAsset(clipAsset, clipPath);
            }
            var st = sm.AddState(stateName);
            st.motion = clipAsset;
            if (stateName == "Idle") defaultState = st;
        }

        if (defaultState != null) sm.defaultState = defaultState;
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        return ctrl;
    }

    /// <summary>
    /// Spawns a rigged humanoid character model parented under `parent` at local position zero.
    /// Returns the instantiated model GameObject (with Animator + NpcPoseDriver ready).
    /// </summary>
    public static GameObject SpawnRig(
        string modelName,
        Transform parent,
        float scale = 1.0f,
        Dictionary<string, Color> materialTints = null,
        bool periodicWave = false,
        string defaultState = "Idle",
        float runThreshold = 4.6f)
    {
        string glbPath = $"{ModelDir}/{modelName}.glb";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
        if (prefab == null)
        {
            Debug.LogError($"[CharacterRigBuilder] Missing model: {glbPath}");
            return null;
        }

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        if (inst == null) inst = Object.Instantiate(prefab, parent);
        inst.name = "CharacterRig_" + modelName;
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localRotation = Quaternion.identity;
        inst.transform.localScale = Vector3.one * scale;

        // Wire looping AnimatorController
        var anim = inst.GetComponentInChildren<Animator>();
        if (anim == null) anim = inst.AddComponent<Animator>();
        anim.applyRootMotion = false;
        anim.runtimeAnimatorController = GetOrCreateController(modelName);
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        // Tint specific material slots cleanly (persisted .mat assets for builds!)
        if (materialTints != null && materialTints.Count > 0)
            ApplyMaterialTints(inst, modelName, materialTints);

        // Attach runtime velocity-based animation driver on root NPC GameObject
        var driverHost = parent != null ? parent.gameObject : inst;
        var driver = driverHost.GetComponent<NpcPoseDriver>();
        if (driver == null) driver = driverHost.AddComponent<NpcPoseDriver>();
        driver.defaultIdleState = defaultState;
        driver.periodicWave = periodicWave;
        driver.runThreshold = runThreshold;

        return inst;
    }

    private static void ApplyMaterialTints(GameObject inst, string modelName, Dictionary<string, Color> tints)
    {
        EnsureDirs();
        var smrs = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach (var smr in smrs)
        {
            var mats = smr.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (m == null) continue;
                foreach (var kv in tints)
                {
                    if (m.name.Equals(kv.Key, System.StringComparison.OrdinalIgnoreCase) ||
                        m.name.StartsWith(kv.Key + " ", System.StringComparison.OrdinalIgnoreCase))
                    {
                        string hex = ColorUtility.ToHtmlStringRGB(kv.Value);
                        string matPath = $"{TintMatDir}/{modelName}_{kv.Key}_{hex}.mat";
                        var cloned = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                        if (cloned == null)
                        {
                            cloned = new Material(m);
                            cloned.name = $"{modelName}_{kv.Key}_{hex}";
                            if (cloned.HasProperty("baseColorFactor")) cloned.SetColor("baseColorFactor", kv.Value);
                            else if (cloned.HasProperty("_BaseColor")) cloned.SetColor("_BaseColor", kv.Value);
                            else if (cloned.HasProperty("_Color")) cloned.SetColor("_Color", kv.Value);
                            AssetDatabase.CreateAsset(cloned, matPath);
                        }
                        mats[i] = cloned;
                        changed = true;
                        break;
                    }
                }
            }
            if (changed) smr.sharedMaterials = mats;
        }
    }

    public static Transform FindBone(GameObject rigRoot, string boneName)
    {
        if (rigRoot == null) return null;
        foreach (var t in rigRoot.GetComponentsInChildren<Transform>(true))
            if (t.name == boneName) return t;
        return null;
    }

    /// <summary>
    /// Attaches a tiny accessory primitive to a real rig bone (moves with animation + ragdoll!).
    /// Coordinates are in bone-local meters converted safely for bone scale.
    /// </summary>
    public static GameObject AttachBoneProp(
        Transform bone, PrimitiveType type, string name,
        Vector3 localPos, Vector3 localScale, Material mat,
        Vector3 localEuler = default)
    {
        if (bone == null) return null;
        var g = GameObject.CreatePrimitive(type);
        g.name = name;
        g.transform.SetParent(bone, false);
        float inv = 1f / Mathf.Max(0.01f, bone.lossyScale.y);
        g.transform.localPosition = localPos * inv;
        g.transform.localScale = localScale * inv;
        g.transform.localRotation = Quaternion.Euler(localEuler);
        var col = g.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);
        if (mat != null) g.GetComponent<Renderer>().sharedMaterial = mat;
        return g;
    }

    /// <summary>
    /// Dresses a rigged humanoid as photo-accurate Peter Rubclub (snug Vans cap, glasses,
    /// subtle ginger goatee, crossbody grey bag, optional keffiyeh wrap).
    /// </summary>
    public static void DressPeterAccessories(
        GameObject rig, Material mCap, Material mCapPatch, Material mFrames,
        Material mLens, Material mBeard, Material mBag, Material mBagTrim,
        Material mKeff = null, Material mCig = null)
    {
        var head = FindBone(rig, "Head");
        var chest = FindBone(rig, "Chest");
        if (head != null)
        {
            // Sleek glasses snug on the sculpted face
            AttachBoneProp(head, PrimitiveType.Cube, "PeterFrameL", new Vector3(-0.048f, 0.140f, 0.120f), new Vector3(0.068f, 0.042f, 0.016f), mFrames);
            AttachBoneProp(head, PrimitiveType.Cube, "PeterFrameR", new Vector3(0.048f, 0.140f, 0.120f), new Vector3(0.068f, 0.042f, 0.016f), mFrames);
            AttachBoneProp(head, PrimitiveType.Cube, "PeterLensL", new Vector3(-0.048f, 0.140f, 0.128f), new Vector3(0.052f, 0.030f, 0.008f), mLens);
            AttachBoneProp(head, PrimitiveType.Cube, "PeterLensR", new Vector3(0.048f, 0.140f, 0.128f), new Vector3(0.052f, 0.030f, 0.008f), mLens);
            AttachBoneProp(head, PrimitiveType.Cube, "PeterBridge", new Vector3(0f, 0.146f, 0.124f), new Vector3(0.030f, 0.012f, 0.014f), mFrames);
            // Subtle ginger chin goatee
            AttachBoneProp(head, PrimitiveType.Sphere, "PeterGoatee", new Vector3(0f, 0.050f, 0.098f), new Vector3(0.072f, 0.065f, 0.058f), mBeard);
            if (mKeff != null)
            {
                AttachBoneProp(head, PrimitiveType.Sphere, "KeffWrap", new Vector3(0f, 0.220f, -0.005f), new Vector3(0.28f, 0.18f, 0.27f), mKeff);
                AttachBoneProp(head, PrimitiveType.Cube, "KeffBand", new Vector3(0f, 0.205f, 0.118f), new Vector3(0.18f, 0.034f, 0.025f), mFrames);
            }
            else
            {
                // Snug black Vans cap + curved brim + tiny white patch
                AttachBoneProp(head, PrimitiveType.Sphere, "VansCap", new Vector3(0f, 0.230f, -0.008f), new Vector3(0.255f, 0.155f, 0.255f), mCap);
                AttachBoneProp(head, PrimitiveType.Cube, "VansBrim", new Vector3(0f, 0.198f, 0.128f), new Vector3(0.19f, 0.018f, 0.115f), mCap, new Vector3(12f, 0f, 0f));
                AttachBoneProp(head, PrimitiveType.Cube, "VansPatch", new Vector3(0f, 0.258f, 0.112f), new Vector3(0.076f, 0.036f, 0.010f), mCapPatch);
            }
            if (mCig != null)
            {
                AttachBoneProp(head, PrimitiveType.Cylinder, "PeterCig", new Vector3(0.028f, 0.078f, 0.155f), new Vector3(0.012f, 0.042f, 0.012f), mCig, new Vector3(84f, 12f, 0f));
            }
        }
        if (chest != null)
        {
            AttachBoneProp(chest, PrimitiveType.Cube, "PeterBag", new Vector3(-0.14f, -0.15f, 0.145f), new Vector3(0.16f, 0.19f, 0.06f), mBag, new Vector3(0f, -15f, 4f));
            AttachBoneProp(chest, PrimitiveType.Cube, "PeterStrap", new Vector3(-0.02f, 0.03f, 0.128f), new Vector3(0.032f, 0.42f, 0.018f), mBagTrim, new Vector3(0f, 0f, -32f));
        }
    }

    /// <summary>
    /// Dresses the iconic Keffiyeh Seller Boss from the user's real Egypt photo
    /// (snug black/white cap w/ red patch, sunglasses, slim lime lanyard + ID badge, tote, cig).
    /// </summary>
    public static void DressKeffiyehBossAccessories(
        GameObject rig, Material mBlack, Material mWhite, Material mRed,
        Material mLime, Material mTote, Material mCig, Material mEmber)
    {
        var head = FindBone(rig, "Head");
        var chest = FindBone(rig, "Chest");
        if (head != null)
        {
            AttachBoneProp(head, PrimitiveType.Cube, "BossShades", new Vector3(0f, 0.140f, 0.122f), new Vector3(0.185f, 0.046f, 0.026f), mBlack);
            AttachBoneProp(head, PrimitiveType.Sphere, "BossCap", new Vector3(0f, 0.232f, -0.008f), new Vector3(0.255f, 0.155f, 0.255f), mBlack);
            AttachBoneProp(head, PrimitiveType.Cube, "BossWhiteBrim", new Vector3(0f, 0.198f, 0.130f), new Vector3(0.195f, 0.018f, 0.118f), mWhite, new Vector3(10f, 0f, 0f));
            AttachBoneProp(head, PrimitiveType.Cube, "BossRedPatch", new Vector3(0f, 0.262f, 0.114f), new Vector3(0.072f, 0.038f, 0.010f), mRed);
            AttachBoneProp(head, PrimitiveType.Cylinder, "BossCig", new Vector3(0.032f, 0.080f, 0.155f), new Vector3(0.013f, 0.042f, 0.013f), mCig, new Vector3(84f, 10f, 0f));
            AttachBoneProp(head, PrimitiveType.Sphere, "BossEmber", new Vector3(0.039f, 0.084f, 0.195f), new Vector3(0.020f, 0.020f, 0.020f), mEmber);
        }
        if (chest != null)
        {
            AttachBoneProp(chest, PrimitiveType.Cube, "LanyardL", new Vector3(-0.045f, 0.09f, 0.130f), new Vector3(0.018f, 0.28f, 0.012f), mLime, new Vector3(0f, 0f, -13f));
            AttachBoneProp(chest, PrimitiveType.Cube, "LanyardR", new Vector3(0.045f, 0.09f, 0.130f), new Vector3(0.018f, 0.28f, 0.012f), mLime, new Vector3(0f, 0f, 13f));
            AttachBoneProp(chest, PrimitiveType.Cube, "IDBadge", new Vector3(0f, -0.055f, 0.136f), new Vector3(0.095f, 0.068f, 0.016f), mWhite);
            AttachBoneProp(chest, PrimitiveType.Cube, "BossTote", new Vector3(-0.21f, -0.10f, 0.04f), new Vector3(0.11f, 0.28f, 0.22f), mTote);
        }
    }

    /// <summary>
    /// Exact port of Peter Rubclub from Cairo Chaos (all 3 iconic skins switchable via PeterSkinApplierLP!).
    /// Skins: PyramidDrip (0), KeffiyehLegend (1), CairoTank (2).
    /// </summary>
    public static PeterSkinApplierLP BuildCairoChaosPeter(
        Transform root,
        PeterSkinVariant skin,
        bool allowHotkeyCycle,
        out Transform outTorso, out Transform outLL, out Transform outRL, out Transform outLA, out Transform outRA)
    {
        EnsureDirs();
        var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("LostPassenger/Toon");
        Material T(string key, Color col, Texture2D tex = null, bool outline = true, Color? emission = null, float smooth = 0.28f, float metal = 0f)
        {
            string p = $"{TintMatDir}/PeterCC_{key}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null)
            {
                m = new Material(lit);
                m.name = $"PeterCC_{key}";
                AssetDatabase.CreateAsset(m, p);
            }
            m.shader = lit;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex != null ? tex : Texture2D.whiteTexture);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex != null ? tex : Texture2D.whiteTexture);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (emission.HasValue && m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value); }
            EditorUtility.SetDirty(m);
            return m;
        }
        GameObject P(PrimitiveType t, string n, Transform pr, Vector3 lp, Vector3 ls, Material mat, Vector3 euler = default)
        {
            var g = GameObject.CreatePrimitive(t);
            g.name = n; g.transform.SetParent(pr, false);
            g.transform.localPosition = lp; g.transform.localScale = ls; g.transform.localRotation = Quaternion.Euler(euler);
            var col = g.GetComponent<Collider>(); if (col != null) Object.DestroyImmediate(col);
            g.GetComponent<Renderer>().sharedMaterial = mat;
            return g;
        }

        var tTie = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_PeterTieDye.png");
        var tTee = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_PeterTee.png");
        var tDen = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_PeterDenim.png");
        var tPat = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Tex_PeterCapPatch.png");

        var mSkin = T("Skin", new Color(0.95f, 0.78f, 0.63f));
        var mHair = T("Hair", new Color(0.24f, 0.16f, 0.12f));
        var mBeard = T("Beard", new Color(0.60f, 0.34f, 0.18f));
        var mCap = T("Cap", new Color(0.11f, 0.12f, 0.15f));
        var mCapPatch = T("CapPatch", Color.white, tPat, false);
        var mTieDye = T("TieDye", Color.white, tTie);
        var mTee = T("Tee", Color.white, tTee);
        var mDenim = T("Denim", Color.white, tDen);
        var mBag = T("Bag", new Color(0.36f, 0.38f, 0.42f));
        var mBagTrim = T("BagTrim", new Color(0.12f, 0.13f, 0.16f));
        var mLens = T("Lens", new Color(0.68f, 0.85f, 0.96f), outline: false);
        var mBottleCap = T("BottleCap", new Color(0.15f, 0.50f, 0.92f));
        var mFilter = T("Filter", new Color(0.84f, 0.58f, 0.30f), outline: false);
        var mWhite = T("White", Color.white, outline: false);
        var mEmber = T("Ember", new Color(1f, 0.40f, 0.10f), outline: false, emission: new Color(2f, 0.6f, 0.1f));
        var mKeff = T("Keffiyeh", new Color(0.95f, 0.95f, 0.97f));
        var mKeffBand = T("KeffBand", new Color(0.82f, 0.22f, 0.20f));
        var mFlatCap = T("FlatCap", new Color(0.21f, 0.23f, 0.27f));
        var mTank = T("Tank", new Color(0.66f, 0.70f, 0.75f));
        var mJorts = T("Jorts", new Color(0.18f, 0.25f, 0.36f));
        var mShoe = T("Shoe", new Color(0.13f, 0.14f, 0.17f));
        var mTurtleneck = T("Turtleneck", new Color(0.11f, 0.12f, 0.13f));
        var mCharcoal = T("Charcoal", new Color(0.22f, 0.23f, 0.25f));
        var mSilver = T("Silver", new Color(0.84f, 0.86f, 0.90f), outline: false);
        var mTortoise = T("Tortoise", new Color(0.46f, 0.27f, 0.12f));
        var mBunBeard = T("BunBeard", new Color(0.38f, 0.26f, 0.16f));

        var torso = new GameObject("TorsoPivot").transform; torso.SetParent(root, false); torso.localPosition = new Vector3(0f, 0.86f, 0f);
        var coreTee = P(PrimitiveType.Cube, "GraphicTee", torso, new Vector3(0f, 0.16f, 0.04f), new Vector3(0.62f, 0.78f, 0.44f), mTee);
        var osBack = P(PrimitiveType.Cube, "OvershirtBack", torso, new Vector3(0f, 0.17f, -0.17f), new Vector3(0.76f, 0.80f, 0.16f), mTieDye);
        var osLeft = P(PrimitiveType.Cube, "OvershirtLeft", torso, new Vector3(-0.275f, 0.17f, 0.05f), new Vector3(0.18f, 0.79f, 0.45f), mTieDye);
        var osRight = P(PrimitiveType.Cube, "OvershirtRight", torso, new Vector3(0.275f, 0.17f, 0.05f), new Vector3(0.18f, 0.79f, 0.45f), mTieDye);
        var colL = P(PrimitiveType.Cube, "CollarL", torso, new Vector3(-0.20f, 0.56f, 0.16f), new Vector3(0.16f, 0.11f, 0.18f), mTieDye, new Vector3(22f, -20f, -14f));
        var colR = P(PrimitiveType.Cube, "CollarR", torso, new Vector3(0.20f, 0.56f, 0.16f), new Vector3(0.16f, 0.11f, 0.18f), mTieDye, new Vector3(22f, 20f, 14f));

        var tankShL = P(PrimitiveType.Sphere, "TankShoulderL", torso, new Vector3(-0.37f, 0.36f, 0f), new Vector3(0.24f, 0.22f, 0.24f), mSkin);
        var tankShR = P(PrimitiveType.Sphere, "TankShoulderR", torso, new Vector3(0.37f, 0.36f, 0f), new Vector3(0.24f, 0.22f, 0.24f), mSkin);
        var tankStL = P(PrimitiveType.Cube, "TankStrapL", torso, new Vector3(-0.20f, 0.53f, 0.04f), new Vector3(0.10f, 0.12f, 0.36f), mTank);
        var tankStR = P(PrimitiveType.Cube, "TankStrapR", torso, new Vector3(0.20f, 0.53f, 0.04f), new Vector3(0.10f, 0.12f, 0.36f), mTank);

        var strapF = P(PrimitiveType.Cube, "StrapFront", torso, new Vector3(-0.02f, 0.22f, 0.265f), new Vector3(0.09f, 0.86f, 0.05f), mBagTrim, new Vector3(0f, 0f, -31f));
        var strapB = P(PrimitiveType.Cube, "StrapBack", torso, new Vector3(-0.02f, 0.22f, -0.275f), new Vector3(0.09f, 0.86f, 0.05f), mBagTrim, new Vector3(0f, 0f, 31f));
        var pack = P(PrimitiveType.Cube, "CrossbodyBag", torso, new Vector3(-0.22f, -0.24f, 0.28f), new Vector3(0.32f, 0.36f, 0.12f), mBag, new Vector3(0f, -16f, 4f));
        P(PrimitiveType.Cube, "BagFlap", pack.transform, new Vector3(0f, 0.30f, 0.54f), new Vector3(0.92f, 0.10f, 0.12f), mBagTrim);
        P(PrimitiveType.Cube, "BagPocket", pack.transform, new Vector3(0f, -0.18f, 0.52f), new Vector3(0.84f, 0.38f, 0.14f), mBagTrim);

        // Skin 4 torso: black turtleneck collar + crisp front silver chain necklace!
        var bunCollar = P(PrimitiveType.Cylinder, "BunNeck", torso, new Vector3(0f, 0.59f, 0.02f), new Vector3(0.32f, 0.13f, 0.32f), mTurtleneck);
        var bunChainC = P(PrimitiveType.Cube, "SilverChainC", torso, new Vector3(0f, 0.42f, 0.272f), new Vector3(0.18f, 0.032f, 0.028f), mSilver);
        var bunChainL = P(PrimitiveType.Cube, "SilverChainL", torso, new Vector3(-0.145f, 0.46f, 0.270f), new Vector3(0.15f, 0.032f, 0.028f), mSilver, new Vector3(0f, 0f, -34f));
        var bunChainR = P(PrimitiveType.Cube, "SilverChainR", torso, new Vector3(0.145f, 0.46f, 0.270f), new Vector3(0.15f, 0.032f, 0.028f), mSilver, new Vector3(0f, 0f, 34f));
        var bunChainTL = P(PrimitiveType.Cube, "SilverChainTL", torso, new Vector3(-0.21f, 0.53f, 0.22f), new Vector3(0.03f, 0.12f, 0.12f), mSilver);
        var bunChainTR = P(PrimitiveType.Cube, "SilverChainTR", torso, new Vector3(0.21f, 0.53f, 0.22f), new Vector3(0.03f, 0.12f, 0.12f), mSilver);

        var bottle = P(PrimitiveType.Cylinder, "PocketBottle", torso, new Vector3(0.36f, -0.26f, 0.16f), new Vector3(0.11f, 0.16f, 0.11f), mLens, new Vector3(6f, 0f, -12f));
        P(PrimitiveType.Cylinder, "BottleCap", bottle.transform, new Vector3(0f, 1.05f, 0f), new Vector3(0.62f, 0.32f, 0.62f), mBottleCap);

        var head = new GameObject("HeadPivot").transform; head.SetParent(torso, false); head.localPosition = new Vector3(0f, 0.64f, 0.02f);
        P(PrimitiveType.Sphere, "Head", head, new Vector3(0f, 0.20f, 0f), new Vector3(0.54f, 0.54f, 0.52f), mSkin);
        P(PrimitiveType.Sphere, "EarL", head, new Vector3(-0.27f, 0.19f, 0f), new Vector3(0.10f, 0.14f, 0.09f), mSkin);
        P(PrimitiveType.Sphere, "EarR", head, new Vector3(0.27f, 0.19f, 0f), new Vector3(0.10f, 0.14f, 0.09f), mSkin);
        P(PrimitiveType.Sphere, "Nose", head, new Vector3(0f, 0.18f, 0.275f), new Vector3(0.12f, 0.11f, 0.14f), mSkin);
        var clG1 = P(PrimitiveType.Sphere, "Goatee", head, new Vector3(0f, -0.02f, 0.21f), new Vector3(0.22f, 0.18f, 0.18f), mBeard);
        var clG2 = P(PrimitiveType.Sphere, "GoateeTip", head, new Vector3(0f, -0.09f, 0.22f), new Vector3(0.14f, 0.11f, 0.14f), mBeard);
        var clM = P(PrimitiveType.Sphere, "Mustache", head, new Vector3(0f, 0.088f, 0.255f), new Vector3(0.22f, 0.068f, 0.085f), mBeard);
        P(PrimitiveType.Cube, "BrowL", head, new Vector3(-0.12f, 0.295f, 0.235f), new Vector3(0.14f, 0.032f, 0.04f), mHair);
        P(PrimitiveType.Cube, "BrowR", head, new Vector3(0.12f, 0.295f, 0.235f), new Vector3(0.14f, 0.032f, 0.04f), mHair);
        var clFL = P(PrimitiveType.Cube, "FrameL", head, new Vector3(-0.125f, 0.22f, 0.255f), new Vector3(0.19f, 0.13f, 0.045f), mBagTrim);
        var clFR = P(PrimitiveType.Cube, "FrameR", head, new Vector3(0.125f, 0.22f, 0.255f), new Vector3(0.19f, 0.13f, 0.045f), mBagTrim);
        var clLL = P(PrimitiveType.Cube, "LensL", head, new Vector3(-0.125f, 0.22f, 0.270f), new Vector3(0.145f, 0.088f, 0.028f), mLens);
        var clLR = P(PrimitiveType.Cube, "LensR", head, new Vector3(0.125f, 0.22f, 0.270f), new Vector3(0.145f, 0.088f, 0.028f), mLens);
        var clBr = P(PrimitiveType.Cube, "GlassesBridge", head, new Vector3(0f, 0.24f, 0.265f), new Vector3(0.08f, 0.032f, 0.04f), mBagTrim);

        // Skin 4 head: slicked-back hair + ponytail bun + tortoiseshell glasses + full trimmed brown beard!
        var bunHairTop = P(PrimitiveType.Sphere, "BunHairTop", head, new Vector3(0f, 0.32f, -0.05f), new Vector3(0.55f, 0.38f, 0.57f), mHair);
        var bunHairBack = P(PrimitiveType.Sphere, "BunHairBack", head, new Vector3(0f, 0.19f, -0.22f), new Vector3(0.52f, 0.34f, 0.28f), mHair);
        var bunTie = P(PrimitiveType.Cylinder, "BunTie", head, new Vector3(0f, 0.18f, -0.34f), new Vector3(0.12f, 0.05f, 0.12f), mBagTrim, new Vector3(90f, 0f, 0f));
        var bunTail = P(PrimitiveType.Sphere, "BunTail", head, new Vector3(0f, 0.15f, -0.43f), new Vector3(0.18f, 0.20f, 0.24f), mHair, new Vector3(-18f, 0f, 0f));
        var bunBeard = P(PrimitiveType.Sphere, "BunFullBeard", head, new Vector3(0f, 0.02f, 0.14f), new Vector3(0.46f, 0.26f, 0.32f), mBunBeard);
        var bunStache = P(PrimitiveType.Sphere, "BunStache", head, new Vector3(0f, 0.095f, 0.255f), new Vector3(0.24f, 0.072f, 0.09f), mBunBeard);
        var bunFL = P(PrimitiveType.Cube, "TortFrameL", head, new Vector3(-0.125f, 0.22f, 0.258f), new Vector3(0.20f, 0.16f, 0.046f), mTortoise);
        var bunFR = P(PrimitiveType.Cube, "TortFrameR", head, new Vector3(0.125f, 0.22f, 0.258f), new Vector3(0.20f, 0.16f, 0.046f), mTortoise);
        var bunLL = P(PrimitiveType.Cube, "TortLensL", head, new Vector3(-0.125f, 0.22f, 0.274f), new Vector3(0.145f, 0.112f, 0.024f), mLens);
        var bunLR = P(PrimitiveType.Cube, "TortLensR", head, new Vector3(0.125f, 0.22f, 0.274f), new Vector3(0.145f, 0.112f, 0.024f), mLens);
        var bunBr = P(PrimitiveType.Cube, "TortBridge", head, new Vector3(0f, 0.24f, 0.268f), new Vector3(0.08f, 0.032f, 0.04f), mTortoise);

        var cig = new GameObject("Cigarette"); cig.transform.SetParent(head, false); cig.transform.localPosition = new Vector3(0.04f, 0.055f, 0.27f); cig.transform.localRotation = Quaternion.Euler(108f, 16f, 0f);
        P(PrimitiveType.Cylinder, "CigFilter", cig.transform, new Vector3(0f, 0.04f, 0f), new Vector3(0.042f, 0.042f, 0.042f), mFilter);
        P(PrimitiveType.Cylinder, "CigPaper", cig.transform, new Vector3(0f, 0.15f, 0f), new Vector3(0.040f, 0.085f, 0.040f), mWhite);
        P(PrimitiveType.Sphere, "CigEmber", cig.transform, new Vector3(0f, 0.24f, 0f), new Vector3(0.042f, 0.042f, 0.042f), mEmber);

        var ch1 = P(PrimitiveType.Sphere, "HairBackTop", head, new Vector3(0f, 0.20f, -0.22f), new Vector3(0.56f, 0.36f, 0.28f), mHair);
        var ch2 = P(PrimitiveType.Sphere, "HairBackCurlL", head, new Vector3(-0.18f, 0.04f, -0.25f), new Vector3(0.24f, 0.24f, 0.20f), mHair, new Vector3(18f, -16f, 22f));
        var ch3 = P(PrimitiveType.Sphere, "HairBackCurlC", head, new Vector3(0f, 0.01f, -0.26f), new Vector3(0.28f, 0.26f, 0.22f), mHair);
        var ch4 = P(PrimitiveType.Sphere, "HairBackCurlR", head, new Vector3(0.18f, 0.04f, -0.25f), new Vector3(0.24f, 0.24f, 0.20f), mHair, new Vector3(18f, 16f, -22f));
        var ch5 = P(PrimitiveType.Sphere, "HairFlareL1", head, new Vector3(-0.31f, 0.24f, -0.06f), new Vector3(0.22f, 0.13f, 0.18f), mHair, new Vector3(0f, -10f, 28f));
        var ch6 = P(PrimitiveType.Sphere, "HairFlareL2", head, new Vector3(-0.30f, 0.13f, -0.12f), new Vector3(0.18f, 0.14f, 0.16f), mHair, new Vector3(0f, 0f, -18f));
        var ch7 = P(PrimitiveType.Sphere, "HairFlareR1", head, new Vector3(0.31f, 0.24f, -0.06f), new Vector3(0.22f, 0.13f, 0.18f), mHair, new Vector3(0f, 10f, -28f));
        var ch8 = P(PrimitiveType.Sphere, "HairFlareR2", head, new Vector3(0.30f, 0.13f, -0.12f), new Vector3(0.18f, 0.14f, 0.16f), mHair, new Vector3(0f, 0f, 18f));

        var vansGroup = new GameObject("Headgear_VansCap"); vansGroup.transform.SetParent(head, false);
        P(PrimitiveType.Sphere, "CapDome", vansGroup.transform, new Vector3(0f, 0.34f, -0.02f), new Vector3(0.58f, 0.36f, 0.57f), mCap);
        P(PrimitiveType.Sphere, "CapBrim", vansGroup.transform, new Vector3(0f, 0.30f, 0.26f), new Vector3(0.49f, 0.065f, 0.36f), mCap, new Vector3(10f, 0f, 0f));
        P(PrimitiveType.Sphere, "CapButton", vansGroup.transform, new Vector3(0f, 0.515f, -0.02f), new Vector3(0.08f, 0.05f, 0.08f), mCap);
        P(PrimitiveType.Cube, "VansPatch", vansGroup.transform, new Vector3(0f, 0.415f, 0.251f), new Vector3(0.20f, 0.10f, 0.006f), mCapPatch, new Vector3(-24f, 0f, 0f));

        var keffGroup = new GameObject("Headgear_Keffiyeh"); keffGroup.transform.SetParent(head, false);
        P(PrimitiveType.Sphere, "KeffTop", keffGroup.transform, new Vector3(0f, 0.33f, -0.02f), new Vector3(0.62f, 0.40f, 0.60f), mKeff);
        P(PrimitiveType.Sphere, "KeffSideL", keffGroup.transform, new Vector3(-0.27f, 0.12f, -0.02f), new Vector3(0.18f, 0.46f, 0.44f), mKeff, new Vector3(0f, 0f, 8f));
        P(PrimitiveType.Sphere, "KeffSideR", keffGroup.transform, new Vector3(0.27f, 0.12f, -0.02f), new Vector3(0.18f, 0.46f, 0.44f), mKeff, new Vector3(0f, 0f, -8f));
        P(PrimitiveType.Sphere, "KeffChin", keffGroup.transform, new Vector3(0f, -0.095f, 0.02f), new Vector3(0.56f, 0.20f, 0.42f), mKeff);
        P(PrimitiveType.Cube, "KeffBand", keffGroup.transform, new Vector3(0f, 0.355f, 0.24f), new Vector3(0.38f, 0.075f, 0.14f), mKeffBand, new Vector3(-12f, 0f, 0f));

        var flatGroup = new GameObject("Headgear_FlatCap"); flatGroup.transform.SetParent(head, false);
        P(PrimitiveType.Sphere, "FlatDome", flatGroup.transform, new Vector3(0f, 0.36f, 0.04f), new Vector3(0.60f, 0.25f, 0.66f), mFlatCap, new Vector3(6f, 0f, 0f));
        P(PrimitiveType.Sphere, "FlatBrim", flatGroup.transform, new Vector3(0f, 0.30f, 0.28f), new Vector3(0.50f, 0.055f, 0.28f), mFlatCap, new Vector3(8f, 0f, 0f));

        var la = new GameObject("LeftArm").transform; la.SetParent(torso, false); la.localPosition = new Vector3(-0.46f, 0.40f, 0f);
        var lSleeve = P(PrimitiveType.Cylinder, "LSleeve", la, new Vector3(0f, -0.12f, 0f), new Vector3(0.22f, 0.15f, 0.22f), mTieDye);
        var lArmSkin = P(PrimitiveType.Cylinder, "LArm", la, new Vector3(0f, -0.28f, 0f), new Vector3(0.155f, 0.23f, 0.155f), mSkin);
        var lArmBun = P(PrimitiveType.Cylinder, "LArmBun", la, new Vector3(0f, -0.24f, 0f), new Vector3(0.19f, 0.26f, 0.19f), mTurtleneck);
        P(PrimitiveType.Sphere, "LHand", la, new Vector3(0f, -0.52f, 0f), new Vector3(0.15f, 0.15f, 0.15f), mSkin);

        var ra = new GameObject("RightArm").transform; ra.SetParent(torso, false); ra.localPosition = new Vector3(0.46f, 0.40f, 0f);
        var rSleeve = P(PrimitiveType.Cylinder, "RSleeve", ra, new Vector3(0f, -0.12f, 0f), new Vector3(0.22f, 0.15f, 0.22f), mTieDye);
        var rArmSkin = P(PrimitiveType.Cylinder, "RArm", ra, new Vector3(0f, -0.28f, 0f), new Vector3(0.155f, 0.23f, 0.155f), mSkin);
        var rArmBun = P(PrimitiveType.Cylinder, "RArmBun", ra, new Vector3(0f, -0.24f, 0f), new Vector3(0.19f, 0.26f, 0.19f), mTurtleneck);
        P(PrimitiveType.Sphere, "RHand", ra, new Vector3(0f, -0.52f, 0f), new Vector3(0.15f, 0.15f, 0.15f), mSkin);

        var ll = new GameObject("LeftLeg").transform; ll.SetParent(root, false); ll.localPosition = new Vector3(-0.18f, 0.65f, 0f);
        var lPant = P(PrimitiveType.Cylinder, "LPant", ll, new Vector3(0f, -0.28f, 0f), new Vector3(0.205f, 0.28f, 0.205f), mDenim);
        var lCalf = P(PrimitiveType.Cylinder, "LCalf", ll, new Vector3(0f, -0.43f, 0f), new Vector3(0.165f, 0.14f, 0.165f), mSkin);
        P(PrimitiveType.Cube, "LShoe", ll, new Vector3(0f, -0.56f, 0.08f), new Vector3(0.21f, 0.11f, 0.34f), mShoe);
        P(PrimitiveType.Cube, "LSole", ll, new Vector3(0f, -0.625f, 0.08f), new Vector3(0.22f, 0.04f, 0.35f), mWhite);

        var rl = new GameObject("RightLeg").transform; rl.SetParent(root, false); rl.localPosition = new Vector3(0.18f, 0.65f, 0f);
        var rPant = P(PrimitiveType.Cylinder, "RPant", rl, new Vector3(0f, -0.28f, 0f), new Vector3(0.205f, 0.28f, 0.205f), mDenim);
        var rCalf = P(PrimitiveType.Cylinder, "RCalf", rl, new Vector3(0f, -0.43f, 0f), new Vector3(0.165f, 0.14f, 0.165f), mSkin);
        P(PrimitiveType.Cube, "RShoe", rl, new Vector3(0f, -0.56f, 0.08f), new Vector3(0.21f, 0.11f, 0.34f), mShoe);
        P(PrimitiveType.Cube, "RSole", rl, new Vector3(0f, -0.625f, 0.08f), new Vector3(0.22f, 0.04f, 0.35f), mWhite);

        var applier = root.gameObject.AddComponent<PeterSkinApplierLP>();
        applier.initialSkin = skin;
        applier.loadFromSavedSkin = allowHotkeyCycle;
        applier.allowHotkeyCycle = allowHotkeyCycle;
        applier.vansCapGroup = vansGroup;
        applier.keffiyehGroup = keffGroup;
        applier.flatCapGroup = flatGroup;
        applier.cigaretteObject = cig;
        applier.overshirtParts = new[] { osBack, osLeft, osRight, colL, colR };
        applier.shortSleeves = new[] { lSleeve, rSleeve };
        applier.tankOnlyParts = new[] { tankShL, tankShR, tankStL, tankStR };
        applier.pocketBottle = bottle;
        applier.torsoCoreRenderer = coreTee.GetComponent<Renderer>();
        applier.leftPantRenderer = lPant.GetComponent<Renderer>();
        applier.rightPantRenderer = rPant.GetComponent<Renderer>();
        applier.bareCalves = new[] { lCalf, rCalf };
        applier.classicHeadParts = new[] { clG1, clG2, clM, clFL, clFR, clLL, clLR, clBr, ch1, ch2, ch3, ch4, ch5, ch6, ch7, ch8 };
        applier.classicBagParts = new[] { strapF, strapB, pack };
        applier.classicArmSkinParts = new[] { lArmSkin, rArmSkin };
        applier.bunSkinOnlyParts = new[] { bunCollar, bunChainC, bunChainL, bunChainR, bunChainTL, bunChainTR, bunHairTop, bunHairBack, bunTie, bunTail, bunBeard, bunStache, bunFL, bunFR, bunLL, bunLR, bunBr, lArmBun, rArmBun };
        applier.graphicTeeMat = mTee;
        applier.tankTopMat = mTank;
        applier.turtleneckMat = mTurtleneck;
        applier.acidDenimMat = mDenim;
        applier.darkJortsMat = mJorts;
        applier.darkCharcoalMat = mCharcoal;
        applier.Apply(skin);

        outTorso = torso; outLL = ll; outRL = rl; outLA = la; outRA = ra;
        return applier;
    }

    private static Material CrewMat(string key, Color col, bool outline = true, float smooth = 0.25f, float metal = 0f)
    {
        EnsureDirs();
        var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("LostPassenger/Toon");
        string p = $"{TintMatDir}/Crew_{key}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(lit); m.name = $"Crew_{key}"; AssetDatabase.CreateAsset(m, p); }
        m.shader = lit;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
        if (m.HasProperty("_Color")) m.SetColor("_Color", col);
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", Texture2D.whiteTexture);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        EditorUtility.SetDirty(m);
        return m;
    }

    private static GameObject CrewPrim(PrimitiveType t, string n, Transform pr, Vector3 lp, Vector3 ls, Material mat, Vector3 euler = default)
    {
        var g = GameObject.CreatePrimitive(t);
        g.name = n; g.transform.SetParent(pr, false);
        g.transform.localPosition = lp; g.transform.localScale = ls; g.transform.localRotation = Quaternion.Euler(euler);
        var col = g.GetComponent<Collider>(); if (col != null) Object.DestroyImmediate(col);
        g.GetComponent<Renderer>().sharedMaterial = mat;
        return g;
    }

    private static void HidePart(GameObject rig, string partName)
    {
        if (rig == null) return;
        foreach (var t in rig.GetComponentsInChildren<Transform>(true))
            if (t.name.Equals(partName, System.StringComparison.OrdinalIgnoreCase))
                t.gameObject.SetActive(false);
    }

    private static void StripMaterialSubmesh(GameObject rig, string keyName, string matSlotName)
    {
        if (rig == null) return;
        EnsureDirs();
        foreach (var smr in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var mats = smr.sharedMaterials;
            bool hit = false;
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] != null && (mats[i].name.Equals(matSlotName, System.StringComparison.OrdinalIgnoreCase) || mats[i].name.StartsWith(matSlotName + " ", System.StringComparison.OrdinalIgnoreCase)))
                    hit = true;
            if (!hit || smr.sharedMesh == null) continue;

            string meshPath = $"{TintMatDir}/{keyName}_{smr.name}.asset";
            var cloned = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (cloned == null)
            {
                cloned = Object.Instantiate(smr.sharedMesh);
                cloned.name = $"{keyName}_{smr.name}";
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && (mats[i].name.Equals(matSlotName, System.StringComparison.OrdinalIgnoreCase) || mats[i].name.StartsWith(matSlotName + " ", System.StringComparison.OrdinalIgnoreCase)))
                        cloned.SetTriangles(System.Array.Empty<int>(), i);
                }
                AssetDatabase.CreateAsset(cloned, meshPath);
            }
            smr.sharedMesh = cloned;
        }
    }

    private static void OverridePartMaterial(GameObject rig, string partName, Material mat)
    {
        if (rig == null || mat == null) return;
        foreach (var smr in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (smr.name.Equals(partName, System.StringComparison.OrdinalIgnoreCase))
                smr.sharedMaterial = mat;
    }

    private static Material TransparentMat(string key, Color col)
    {
        EnsureDirs();
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        string p = $"{TintMatDir}/Crew_{key}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(lit); m.name = $"Crew_{key}"; AssetDatabase.CreateAsset(m, p); }
        m.shader = lit;
        m.SetFloat("_Surface", 1f); // Transparent
        m.SetFloat("_Blend", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
        m.SetColor("_BaseColor", col);
        m.SetFloat("_Smoothness", 0.94f);
        m.SetFloat("_Metallic", 0.1f);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>
    /// Supa — matches the Blender turnaround sheet closely!
    /// Ribbed low-poly charcoal beanie, long dark hair, TRUE translucent gold-wire aviator shades,
    /// slim curved chevron mustache (NO brown cuboid!), purple hoodie w/ white strings & hood,
    /// bright blue jacket w/ black shoulder yoke & red zipper trim, and dark charcoal pants!
    /// </summary>
    public static GameObject BuildSupaNPC(Transform parent, string name, Vector3 localPos, float yaw)
    {
        var root = new GameObject(name).transform; root.SetParent(parent, false);
        root.localPosition = localPos; root.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var mHair = CrewMat("SupaHair", new Color(0.18f, 0.13f, 0.10f), smooth: 0.22f);
        var mBeanie = CrewMat("SupaBeanie", new Color(0.20f, 0.21f, 0.23f), smooth: 0.12f);
        var mBlack = CrewMat("SupaBlack", new Color(0.12f, 0.13f, 0.15f), smooth: 0.18f);
        var mPants = CrewMat("SupaPants", new Color(0.18f, 0.19f, 0.22f), smooth: 0.20f);
        var mGold = CrewMat("SupaGold", new Color(0.88f, 0.72f, 0.30f), smooth: 0.88f, metal: 0.92f);
        var mGlass = TransparentMat("SupaGlassClear", new Color(0.82f, 0.70f, 0.34f, 0.32f));
        var mPurple = CrewMat("SupaPurple", new Color(0.46f, 0.28f, 0.56f), smooth: 0.16f);
        var mRed = CrewMat("SupaRedZip", new Color(0.82f, 0.17f, 0.17f), smooth: 0.35f);
        var mWhite = CrewMat("CrewWhite", new Color(0.94f, 0.94f, 0.94f), smooth: 0.15f);

        var tints = new Dictionary<string, Color>
        {
            { "Skin", new Color(0.94f, 0.77f, 0.62f) },
            { "Suit", new Color(0.18f, 0.46f, 0.78f) },     // bright blue long-sleeve jacket
            { "White", new Color(0.46f, 0.28f, 0.56f) },    // purple hoodie underneath
            { "Tie", new Color(0.46f, 0.28f, 0.56f) },
            { "Black", new Color(0.16f, 0.17f, 0.20f) },
            { "Eyebrows", new Color(0.16f, 0.12f, 0.09f) }
        };
        var rig = SpawnRig("Suit", root, 1.04f, tints, periodicWave: true, defaultState: "Idle");
        HidePart(rig, "Pistol");
        OverridePartMaterial(rig, "Suit_Legs", mPants);   // dark charcoal pants (not blue onesie!)
        StripMaterialSubmesh(rig, "Supa_SuitHead", "Hair");

        var head = FindBone(rig, "Head");
        var chest = FindBone(rig, "Chest");
        if (head != null)
        {
            // Faceted ribbed knit beanie tilted slightly back!
            CrewMeshBuilder.AttachMesh(head, "RibbedBeanie", CrewMeshBuilder.GetBeanieMesh(), mBeanie, new Vector3(0f, 0.145f, -0.008f), new Vector3(-8f, 0f, 0f), 1.04f);
            // Smooth dark hair flowing neatly out behind ears
            AttachBoneProp(head, PrimitiveType.Capsule, "HairSideL", new Vector3(-0.088f, 0.072f, -0.042f), new Vector3(0.052f, 0.118f, 0.070f), mHair, new Vector3(8f, 0f, -6f));
            AttachBoneProp(head, PrimitiveType.Capsule, "HairSideR", new Vector3(0.088f, 0.072f, -0.042f), new Vector3(0.052f, 0.118f, 0.070f), mHair, new Vector3(8f, 0f, 6f));
            AttachBoneProp(head, PrimitiveType.Cube, "HairBack", new Vector3(0f, 0.055f, -0.094f), new Vector3(0.185f, 0.205f, 0.052f), mHair);

            // TRUE thin gold-wire translucent glasses seated cleanly in front of eyes!
            float gz = 0.122f, gy = 0.118f, w = 0.056f, h = 0.036f, t = 0.0045f;
            AttachBoneProp(head, PrimitiveType.Cube, "WireBridge", new Vector3(0f, gy + 0.008f, gz), new Vector3(0.022f, t, t), mGold);
            foreach (float sx in new[] { -0.038f, 0.038f })
            {
                AttachBoneProp(head, PrimitiveType.Cube, "WT", new Vector3(sx, gy + h * 0.5f, gz), new Vector3(w, t, t), mGold);
                AttachBoneProp(head, PrimitiveType.Cube, "WB", new Vector3(sx, gy - h * 0.5f, gz), new Vector3(w, t, t), mGold);
                AttachBoneProp(head, PrimitiveType.Cube, "WL", new Vector3(sx - w * 0.5f, gy, gz), new Vector3(t, h, t), mGold);
                AttachBoneProp(head, PrimitiveType.Cube, "WR", new Vector3(sx + w * 0.5f, gy, gz), new Vector3(t, h, t), mGold);
                AttachBoneProp(head, PrimitiveType.Cube, "Lens", new Vector3(sx, gy, gz), new Vector3(w - 0.005f, h - 0.005f, 0.002f), mGlass);
            }

            // Slim curved low-poly chevron mustache hugging right under nose (ZERO brown cuboid!)
            CrewMeshBuilder.AttachMesh(head, "ChevronMustache", CrewMeshBuilder.GetMustacheMesh(), mHair, new Vector3(0f, 0.068f, 0.116f), default, 0.94f);
        }
        if (chest != null)
        {
            // Purple hoodie hood draped over fitted black shoulder yoke + white drawstrings + red jacket zip edges!
            CrewMeshBuilder.AttachMesh(chest, "PurpleHood", CrewMeshBuilder.GetHoodMesh(), mPurple, new Vector3(0f, 0.185f, -0.02f), default, 1.08f);
            AttachBoneProp(chest, PrimitiveType.Cube, "BlackYoke", new Vector3(0f, 0.140f, -0.055f), new Vector3(0.24f, 0.055f, 0.135f), mBlack);
            AttachBoneProp(chest, PrimitiveType.Cylinder, "StringL", new Vector3(-0.022f, 0.085f, 0.112f), new Vector3(0.007f, 0.068f, 0.007f), mWhite);
            AttachBoneProp(chest, PrimitiveType.Cylinder, "StringR", new Vector3(0.022f, 0.085f, 0.112f), new Vector3(0.007f, 0.068f, 0.007f), mWhite);
            AttachBoneProp(chest, PrimitiveType.Cube, "RedZipL", new Vector3(-0.044f, 0.035f, 0.106f), new Vector3(0.008f, 0.27f, 0.008f), mRed);
            AttachBoneProp(chest, PrimitiveType.Cube, "RedZipR", new Vector3(0.044f, 0.035f, 0.106f), new Vector3(0.008f, 0.27f, 0.008f), mRed);
        }
        return root.gameObject;
    }

    /// <summary>
    /// Casper — matches the Blender turnaround sheet closely!
    /// Long-sleeve olive-brown pullover hoodie (kangaroo pocket, drawstrings, sculpted hood),
    /// dark charcoal pants, smooth bald head, blue eyes, ear-to-ear sculpted low-poly beard + mustache!
    /// </summary>
    public static GameObject BuildCasperNPC(Transform parent, string name, Vector3 localPos, float yaw)
    {
        var root = new GameObject(name).transform; root.SetParent(parent, false);
        root.localPosition = localPos; root.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var mOlive = CrewMat("CasperOlive", new Color(0.42f, 0.37f, 0.29f), smooth: 0.14f);
        var mPants = CrewMat("CasperPants", new Color(0.22f, 0.23f, 0.25f), smooth: 0.20f);
        var mBeard = CrewMat("CasperBeard", new Color(0.36f, 0.25f, 0.16f), smooth: 0.18f);

        var tints = new Dictionary<string, Color>
        {
            { "Skin", new Color(0.94f, 0.77f, 0.62f) },
            { "Suit", new Color(0.42f, 0.37f, 0.29f) },      // olive-brown long-sleeve hoodie!
            { "White", new Color(0.42f, 0.37f, 0.29f) },
            { "Tie", new Color(0.42f, 0.37f, 0.29f) },
            { "Black", new Color(0.20f, 0.21f, 0.23f) },
            { "Eyebrows", new Color(0.34f, 0.24f, 0.16f) },
            { "Eye", new Color(0.22f, 0.56f, 0.90f) }        // bright blue eyes!
        };
        var rig = SpawnRig("Suit", root, 1.05f, tints, periodicWave: true, defaultState: "Idle");
        HidePart(rig, "Pistol");
        OverridePartMaterial(rig, "Suit_Legs", mPants);   // long dark charcoal pants!
        StripMaterialSubmesh(rig, "Casper_SuitHead", "Hair");

        var head = FindBone(rig, "Head");
        var chest = FindBone(rig, "Chest");
        if (head != null)
        {
            // Sculpted ear-to-ear low-poly full beard hugging jaw & chin + slim mustache!
            CrewMeshBuilder.AttachMesh(head, "FullBeard", CrewMeshBuilder.GetFullBeardMesh(), mBeard, new Vector3(0f, 0.056f, 0.022f), default, 1.06f);
            CrewMeshBuilder.AttachMesh(head, "Mustache", CrewMeshBuilder.GetMustacheMesh(), mBeard, new Vector3(0f, 0.068f, 0.116f), default, 0.98f);
        }
        if (chest != null)
        {
            // Draped olive hood + kangaroo pocket + matching olive drawstrings!
            CrewMeshBuilder.AttachMesh(chest, "OliveHood", CrewMeshBuilder.GetHoodMesh(), mOlive, new Vector3(0f, 0.185f, -0.03f), default, 1.12f);
            AttachBoneProp(chest, PrimitiveType.Cube, "KangarooPocket", new Vector3(0f, -0.075f, 0.098f), new Vector3(0.165f, 0.088f, 0.025f), mOlive);
            AttachBoneProp(chest, PrimitiveType.Cylinder, "StringL", new Vector3(-0.022f, 0.095f, 0.108f), new Vector3(0.007f, 0.065f, 0.007f), mOlive);
            AttachBoneProp(chest, PrimitiveType.Cylinder, "StringR", new Vector3(0.022f, 0.095f, 0.108f), new Vector3(0.007f, 0.065f, 0.007f), mOlive);
        }
        return root.gameObject;
    }

    /// <summary>
    /// Mateusz (YOU!) — rigged anatomical humanoid (NO BAG, NO PISTOL, NO BRIEFCASE!).
    /// Long straight golden-blonde parted hair, clean-shaven, black tee,
    /// glossy black leather jacket w/ silver zipper, dark-grey jeans.
    /// </summary>
    public static GameObject BuildMateuszNPC(Transform parent, string name, Vector3 localPos, float yaw)
    {
        var root = new GameObject(name).transform; root.SetParent(parent, false);
        root.localPosition = localPos; root.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var mBlonde = CrewMat("MateuszHair", new Color(0.68f, 0.52f, 0.30f), smooth: 0.38f);
        var mZip = CrewMat("MateuszZip", new Color(0.86f, 0.88f, 0.92f), smooth: 0.9f, metal: 0.95f);

        var tints = new Dictionary<string, Color>
        {
            { "Skin", new Color(0.94f, 0.77f, 0.62f) },
            { "Hair", new Color(0.68f, 0.52f, 0.30f) },
            { "Eyebrows", new Color(0.56f, 0.42f, 0.24f) },
            { "Suit", new Color(0.11f, 0.11f, 0.13f) },     // sleek black leather jacket & dark pants
            { "White", new Color(0.14f, 0.14f, 0.16f) },    // black tee underneath
            { "Tie", new Color(0.14f, 0.14f, 0.16f) },
            { "Black", new Color(0.09f, 0.09f, 0.11f) }
        };
        var rig = SpawnRig("Suit", root, 1.04f, tints, periodicWave: true, defaultState: "Idle");
        HidePart(rig, "Pistol");
        var head = FindBone(rig, "Head");
        var chest = FindBone(rig, "Chest");
        if (head != null)
        {
            // Sleek tapered blonde hair strands hugging the cheeks & flowing down back (zero boxy blocks!)
            AttachBoneProp(head, PrimitiveType.Sphere, "HairCrown", new Vector3(0f, 0.195f, -0.010f), new Vector3(0.232f, 0.14f, 0.232f), mBlonde);
            AttachBoneProp(head, PrimitiveType.Capsule, "HairSideL", new Vector3(-0.092f, 0.07f, -0.015f), new Vector3(0.052f, 0.135f, 0.095f), mBlonde, new Vector3(4f, 0f, -8f));
            AttachBoneProp(head, PrimitiveType.Capsule, "HairSideR", new Vector3(0.092f, 0.07f, -0.015f), new Vector3(0.052f, 0.135f, 0.095f), mBlonde, new Vector3(4f, 0f, 8f));
            AttachBoneProp(head, PrimitiveType.Cube, "HairBack", new Vector3(0f, 0.045f, -0.092f), new Vector3(0.195f, 0.26f, 0.055f), mBlonde);
        }
        if (chest != null)
        {
            AttachBoneProp(chest, PrimitiveType.Cube, "ZipL", new Vector3(-0.040f, 0.04f, 0.106f), new Vector3(0.008f, 0.26f, 0.008f), mZip);
            AttachBoneProp(chest, PrimitiveType.Cube, "ZipR", new Vector3(0.040f, 0.04f, 0.106f), new Vector3(0.008f, 0.26f, 0.008f), mZip);
        }
        return root.gameObject;
    }

    /// <summary>
    /// Adds a clean white desert keffiyeh / shemagh headwrap + dark agal cord to a rigged humanoid
    /// so Giza locals, merchants, and camel handlers look unmistakably Egyptian!
    /// </summary>
    public static void AttachEgyptianKeffiyeh(GameObject rig, Material clothMat, Material cordMat)
    {
        var head = FindBone(rig, "Head");
        if (head == null) return;
        AttachBoneProp(head, PrimitiveType.Sphere, "ShemaghTop", new Vector3(0f, 0.220f, -0.008f), new Vector3(0.285f, 0.175f, 0.275f), clothMat);
        AttachBoneProp(head, PrimitiveType.Cylinder, "ShemaghBack", new Vector3(0f, 0.08f, -0.095f), new Vector3(0.23f, 0.14f, 0.10f), clothMat);
        AttachBoneProp(head, PrimitiveType.Cylinder, "AgalCord", new Vector3(0f, 0.235f, -0.005f), new Vector3(0.27f, 0.022f, 0.265f), cordMat);
    }
}
#endif
