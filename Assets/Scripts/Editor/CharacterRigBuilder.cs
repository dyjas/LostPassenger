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
        var toon = Shader.Find("LostPassenger/Toon") ?? Shader.Find("Universal Render Pipeline/Lit");
        Material T(string key, Color col, Texture2D tex = null, bool outline = true, Color? emission = null)
        {
            string p = $"{TintMatDir}/PeterCC_{key}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null)
            {
                m = new Material(toon);
                m.name = $"PeterCC_{key}";
                AssetDatabase.CreateAsset(m, p);
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex != null ? tex : Texture2D.whiteTexture);
            if (m.HasProperty("_BaseMap") && tex != null) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_OutlineWidth")) m.SetFloat("_OutlineWidth", outline ? 0.025f : 0f);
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

    private static Material CrewMat(string key, Color col, bool outline = true)
    {
        EnsureDirs();
        var toon = Shader.Find("LostPassenger/Toon") ?? Shader.Find("Universal Render Pipeline/Lit");
        string p = $"{TintMatDir}/Crew_{key}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(toon); m.name = $"Crew_{key}"; AssetDatabase.CreateAsset(m, p); }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
        if (m.HasProperty("_Color")) m.SetColor("_Color", col);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", Texture2D.whiteTexture);
        if (m.HasProperty("_OutlineWidth")) m.SetFloat("_OutlineWidth", outline ? 0.025f : 0f);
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

    /// <summary>
    /// Supa — NPC selling cigarettes! Beanie, long dark hair, gold-wire shades, chevron mustache,
    /// purple hoodie w/ white strings, open bright-blue jacket w/ black yoke & red zipper trim, chunky sneakers.
    /// Styled identically to initial CairoChaos Peter!
    /// </summary>
    public static GameObject BuildSupaNPC(Transform parent, string name, Vector3 localPos, float yaw)
    {
        var root = new GameObject(name).transform; root.SetParent(parent, false);
        root.localPosition = localPos; root.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var mSkin = CrewMat("SkinFair", new Color(0.94f, 0.77f, 0.62f));
        var mHair = CrewMat("SupaHair", new Color(0.20f, 0.14f, 0.10f));
        var mBeanie = CrewMat("SupaBeanie", new Color(0.20f, 0.21f, 0.23f));
        var mBlue = CrewMat("SupaBlue", new Color(0.18f, 0.46f, 0.78f));
        var mPurple = CrewMat("SupaPurple", new Color(0.46f, 0.28f, 0.56f));
        var mBlack = CrewMat("SupaBlack", new Color(0.13f, 0.14f, 0.17f));
        var mRed = CrewMat("SupaRedZip", new Color(0.82f, 0.19f, 0.18f), false);
        var mGold = CrewMat("SupaGold", new Color(0.85f, 0.70f, 0.26f), false);
        var mTint = CrewMat("SupaLens", new Color(0.75f, 0.68f, 0.46f), false);
        var mPants = CrewMat("SupaPants", new Color(0.19f, 0.20f, 0.23f));
        var mWhite = CrewMat("CrewWhite", Color.white, false);

        var torso = new GameObject("Torso").transform; torso.SetParent(root, false); torso.localPosition = new Vector3(0f, 0.86f, 0f);
        CrewPrim(PrimitiveType.Cube, "HoodieCore", torso, new Vector3(0f, 0.16f, 0.04f), new Vector3(0.58f, 0.76f, 0.42f), mPurple);
        CrewPrim(PrimitiveType.Cube, "HoodBack", torso, new Vector3(0f, 0.52f, -0.22f), new Vector3(0.44f, 0.24f, 0.24f), mPurple, new Vector3(-22f, 0f, 0f));
        CrewPrim(PrimitiveType.Cylinder, "StringL", torso, new Vector3(-0.10f, 0.36f, 0.26f), new Vector3(0.03f, 0.16f, 0.03f), mWhite);
        CrewPrim(PrimitiveType.Cylinder, "StringR", torso, new Vector3(0.10f, 0.36f, 0.26f), new Vector3(0.03f, 0.16f, 0.03f), mWhite);
        // Open blue jacket w/ black shoulder yoke & red zipper trim
        CrewPrim(PrimitiveType.Cube, "JktBack", torso, new Vector3(0f, 0.17f, -0.17f), new Vector3(0.70f, 0.80f, 0.18f), mBlue);
        CrewPrim(PrimitiveType.Cube, "JktYoke", torso, new Vector3(0f, 0.44f, -0.01f), new Vector3(0.72f, 0.22f, 0.48f), mBlack);
        CrewPrim(PrimitiveType.Cube, "JktL", torso, new Vector3(-0.24f, 0.17f, 0.06f), new Vector3(0.22f, 0.80f, 0.46f), mBlue);
        CrewPrim(PrimitiveType.Cube, "JktR", torso, new Vector3(0.24f, 0.17f, 0.06f), new Vector3(0.22f, 0.80f, 0.46f), mBlue);
        CrewPrim(PrimitiveType.Cube, "ZipL", torso, new Vector3(-0.135f, 0.17f, 0.295f), new Vector3(0.028f, 0.78f, 0.02f), mRed);
        CrewPrim(PrimitiveType.Cube, "ZipR", torso, new Vector3(0.135f, 0.17f, 0.295f), new Vector3(0.028f, 0.78f, 0.02f), mRed);
        CrewPrim(PrimitiveType.Cylinder, "Neck", torso, new Vector3(0f, 0.58f, 0.02f), new Vector3(0.20f, 0.10f, 0.20f), mSkin);

        var head = new GameObject("Head").transform; head.SetParent(torso, false); head.localPosition = new Vector3(0f, 0.64f, 0.02f);
        CrewPrim(PrimitiveType.Sphere, "Skull", head, new Vector3(0f, 0.20f, 0f), new Vector3(0.54f, 0.54f, 0.52f), mSkin);
        CrewPrim(PrimitiveType.Sphere, "Nose", head, new Vector3(0f, 0.18f, 0.27f), new Vector3(0.11f, 0.11f, 0.13f), mSkin);
        // Classic chevron mustache
        CrewPrim(PrimitiveType.Cube, "Stache", head, new Vector3(0f, 0.095f, 0.26f), new Vector3(0.22f, 0.055f, 0.06f), mHair);
        // Gold-wire sunglasses
        CrewPrim(PrimitiveType.Cube, "GL", head, new Vector3(-0.125f, 0.22f, 0.26f), new Vector3(0.19f, 0.12f, 0.036f), mGold);
        CrewPrim(PrimitiveType.Cube, "GR", head, new Vector3(0.125f, 0.22f, 0.26f), new Vector3(0.19f, 0.12f, 0.036f), mGold);
        CrewPrim(PrimitiveType.Cube, "LL", head, new Vector3(-0.125f, 0.22f, 0.274f), new Vector3(0.15f, 0.09f, 0.02f), mTint);
        CrewPrim(PrimitiveType.Cube, "LR", head, new Vector3(0.125f, 0.22f, 0.274f), new Vector3(0.15f, 0.09f, 0.02f), mTint);
        // Long dark hair flowing behind beanie
        CrewPrim(PrimitiveType.Cube, "HairL", head, new Vector3(-0.26f, 0.04f, -0.06f), new Vector3(0.11f, 0.42f, 0.28f), mHair);
        CrewPrim(PrimitiveType.Cube, "HairR", head, new Vector3(0.26f, 0.04f, -0.06f), new Vector3(0.11f, 0.42f, 0.28f), mHair);
        CrewPrim(PrimitiveType.Cube, "HairB", head, new Vector3(0f, 0.02f, -0.22f), new Vector3(0.50f, 0.46f, 0.14f), mHair);
        // Charcoal ribbed knit beanie
        CrewPrim(PrimitiveType.Sphere, "BeanieDome", head, new Vector3(0f, 0.36f, -0.01f), new Vector3(0.58f, 0.46f, 0.57f), mBeanie);
        CrewPrim(PrimitiveType.Cylinder, "BeanieCuff", head, new Vector3(0f, 0.32f, -0.01f), new Vector3(0.60f, 0.09f, 0.59f), mBlack);

        foreach (float sx in new[] { -0.43f, 0.43f })
        {
            CrewPrim(PrimitiveType.Sphere, "Shoulder", torso, new Vector3(sx * 0.94f, 0.42f, 0f), new Vector3(0.23f, 0.21f, 0.23f), mBlack);
            CrewPrim(PrimitiveType.Cylinder, "Arm", torso, new Vector3(sx, 0.16f, 0f), new Vector3(0.21f, 0.27f, 0.21f), mBlue);
            CrewPrim(PrimitiveType.Sphere, "Hand", torso, new Vector3(sx, -0.14f, 0f), new Vector3(0.145f, 0.145f, 0.145f), mSkin);
        }
        foreach (float lx in new[] { -0.18f, 0.18f })
        {
            CrewPrim(PrimitiveType.Cylinder, "Leg", root, new Vector3(lx, 0.37f, 0f), new Vector3(0.21f, 0.30f, 0.21f), mPants);
            CrewPrim(PrimitiveType.Cube, "Shoe", root, new Vector3(lx, 0.09f, 0.08f), new Vector3(0.22f, 0.12f, 0.35f), mBlack);
            CrewPrim(PrimitiveType.Cube, "Sole", root, new Vector3(lx, 0.025f, 0.08f), new Vector3(0.23f, 0.045f, 0.36f), mWhite);
        }
        return root.gameObject;
    }

    /// <summary>
    /// Casper — standing NPC mate! Bald head, blue eyes, friendly smile, full brown beard,
    /// olive-brown pullover hoodie w/ hood & pocket, dark charcoal pants.
    /// </summary>
    public static GameObject BuildCasperNPC(Transform parent, string name, Vector3 localPos, float yaw)
    {
        var root = new GameObject(name).transform; root.SetParent(parent, false);
        root.localPosition = localPos; root.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var mSkin = CrewMat("SkinFair", new Color(0.94f, 0.77f, 0.62f));
        var mBeard = CrewMat("CasperBeard", new Color(0.32f, 0.22f, 0.14f));
        var mHoodie = CrewMat("CasperOlive", new Color(0.42f, 0.37f, 0.29f));
        var mPants = CrewMat("CasperPants", new Color(0.22f, 0.23f, 0.25f));
        var mBlueEye = CrewMat("CasperEye", new Color(0.24f, 0.56f, 0.88f), false);
        var mWhite = CrewMat("CrewWhite", Color.white, false);

        var torso = new GameObject("Torso").transform; torso.SetParent(root, false); torso.localPosition = new Vector3(0f, 0.86f, 0f);
        CrewPrim(PrimitiveType.Cube, "HoodieBody", torso, new Vector3(0f, 0.16f, 0.04f), new Vector3(0.68f, 0.78f, 0.48f), mHoodie);
        CrewPrim(PrimitiveType.Cylinder, "Neck", torso, new Vector3(0f, 0.58f, 0.02f), new Vector3(0.22f, 0.10f, 0.22f), mSkin);
        CrewPrim(PrimitiveType.Cube, "Pocket", torso, new Vector3(0f, -0.06f, 0.30f), new Vector3(0.46f, 0.22f, 0.06f), mHoodie);
        CrewPrim(PrimitiveType.Sphere, "HoodBack", torso, new Vector3(0f, 0.48f, -0.24f), new Vector3(0.50f, 0.30f, 0.28f), mHoodie);
        CrewPrim(PrimitiveType.Cylinder, "StringL", torso, new Vector3(-0.08f, 0.38f, 0.30f), new Vector3(0.025f, 0.14f, 0.025f), mHoodie);
        CrewPrim(PrimitiveType.Cylinder, "StringR", torso, new Vector3(0.08f, 0.38f, 0.30f), new Vector3(0.025f, 0.14f, 0.025f), mHoodie);

        var head = new GameObject("Head").transform; head.SetParent(torso, false); head.localPosition = new Vector3(0f, 0.64f, 0.02f);
        CrewPrim(PrimitiveType.Sphere, "BaldSkull", head, new Vector3(0f, 0.22f, 0f), new Vector3(0.54f, 0.58f, 0.53f), mSkin);
        CrewPrim(PrimitiveType.Sphere, "Nose", head, new Vector3(0f, 0.18f, 0.27f), new Vector3(0.11f, 0.11f, 0.13f), mSkin);
        CrewPrim(PrimitiveType.Sphere, "EyeWL", head, new Vector3(-0.11f, 0.24f, 0.25f), new Vector3(0.09f, 0.07f, 0.04f), mWhite);
        CrewPrim(PrimitiveType.Sphere, "EyeWR", head, new Vector3(0.11f, 0.24f, 0.25f), new Vector3(0.09f, 0.07f, 0.04f), mWhite);
        CrewPrim(PrimitiveType.Sphere, "IrisL", head, new Vector3(-0.11f, 0.24f, 0.272f), new Vector3(0.045f, 0.045f, 0.02f), mBlueEye);
        CrewPrim(PrimitiveType.Sphere, "IrisR", head, new Vector3(0.11f, 0.24f, 0.272f), new Vector3(0.045f, 0.045f, 0.02f), mBlueEye);
        CrewPrim(PrimitiveType.Cube, "BrowL", head, new Vector3(-0.11f, 0.31f, 0.245f), new Vector3(0.13f, 0.036f, 0.04f), mBeard);
        CrewPrim(PrimitiveType.Cube, "BrowR", head, new Vector3(0.11f, 0.31f, 0.245f), new Vector3(0.13f, 0.036f, 0.04f), mBeard);
        CrewPrim(PrimitiveType.Sphere, "FullBeard", head, new Vector3(0f, 0.01f, 0.15f), new Vector3(0.46f, 0.28f, 0.34f), mBeard);
        CrewPrim(PrimitiveType.Sphere, "Mustache", head, new Vector3(0f, 0.10f, 0.26f), new Vector3(0.24f, 0.068f, 0.08f), mBeard);

        foreach (float sx in new[] { -0.44f, 0.44f })
        {
            CrewPrim(PrimitiveType.Sphere, "Shoulder", torso, new Vector3(sx * 0.94f, 0.42f, 0f), new Vector3(0.24f, 0.22f, 0.24f), mHoodie);
            CrewPrim(PrimitiveType.Cylinder, "Arm", torso, new Vector3(sx, 0.16f, 0f), new Vector3(0.22f, 0.27f, 0.22f), mHoodie);
            CrewPrim(PrimitiveType.Sphere, "Hand", torso, new Vector3(sx, -0.14f, 0f), new Vector3(0.15f, 0.15f, 0.15f), mSkin);
        }
        foreach (float lx in new[] { -0.18f, 0.18f })
        {
            CrewPrim(PrimitiveType.Cylinder, "Leg", root, new Vector3(lx, 0.37f, 0f), new Vector3(0.22f, 0.30f, 0.22f), mPants);
            CrewPrim(PrimitiveType.Cube, "Shoe", root, new Vector3(lx, 0.09f, 0.08f), new Vector3(0.22f, 0.12f, 0.35f), mPants);
            CrewPrim(PrimitiveType.Cube, "Sole", root, new Vector3(lx, 0.025f, 0.08f), new Vector3(0.23f, 0.045f, 0.36f), mWhite);
        }
        return root.gameObject;
    }

    /// <summary>
    /// Mateusz (YOU!) — standing NPC in CairoChaos toon style (NO BAG!).
    /// Long straight blonde/golden-brown parted hair, clean-shaven, black tee,
    /// glossy black leather cargo jacket w/ silver zipper & chest flap pockets, baggy charcoal jeans.
    /// </summary>
    public static GameObject BuildMateuszNPC(Transform parent, string name, Vector3 localPos, float yaw)
    {
        var root = new GameObject(name).transform; root.SetParent(parent, false);
        root.localPosition = localPos; root.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var mSkin = CrewMat("SkinFair", new Color(0.94f, 0.77f, 0.62f));
        var mBlonde = CrewMat("MateuszHair", new Color(0.66f, 0.50f, 0.30f));
        var mLeather = CrewMat("MateuszLeather", new Color(0.09f, 0.09f, 0.11f));
        var mTee = CrewMat("MateuszTee", new Color(0.12f, 0.12f, 0.14f));
        var mJeans = CrewMat("MateuszJeans", new Color(0.23f, 0.24f, 0.27f));
        var mZip = CrewMat("MateuszZip", new Color(0.82f, 0.84f, 0.88f), false);
        var mEye = CrewMat("MateuszEye", new Color(0.22f, 0.20f, 0.18f), false);

        var torso = new GameObject("Torso").transform; torso.SetParent(root, false); torso.localPosition = new Vector3(0f, 0.88f, 0f);
        CrewPrim(PrimitiveType.Cube, "TeeCore", torso, new Vector3(0f, 0.16f, 0.04f), new Vector3(0.56f, 0.78f, 0.40f), mTee);
        // Oversized open black leather cargo jacket w/ chest flap pockets & silver zipper!
        CrewPrim(PrimitiveType.Cube, "LthBack", torso, new Vector3(0f, 0.18f, -0.17f), new Vector3(0.68f, 0.80f, 0.18f), mLeather);
        CrewPrim(PrimitiveType.Cube, "LthL", torso, new Vector3(-0.24f, 0.18f, 0.05f), new Vector3(0.20f, 0.80f, 0.46f), mLeather);
        CrewPrim(PrimitiveType.Cube, "LthR", torso, new Vector3(0.24f, 0.18f, 0.05f), new Vector3(0.20f, 0.80f, 0.46f), mLeather);
        CrewPrim(PrimitiveType.Cube, "PocketL", torso, new Vector3(-0.24f, 0.18f, 0.29f), new Vector3(0.16f, 0.20f, 0.05f), mLeather);
        CrewPrim(PrimitiveType.Cube, "PocketR", torso, new Vector3(0.24f, 0.18f, 0.29f), new Vector3(0.16f, 0.20f, 0.05f), mLeather);
        CrewPrim(PrimitiveType.Cube, "ZipL", torso, new Vector3(-0.14f, 0.18f, 0.285f), new Vector3(0.025f, 0.76f, 0.02f), mZip);
        CrewPrim(PrimitiveType.Cube, "ZipR", torso, new Vector3(0.14f, 0.18f, 0.285f), new Vector3(0.025f, 0.76f, 0.02f), mZip);
        CrewPrim(PrimitiveType.Cylinder, "Neck", torso, new Vector3(0f, 0.59f, 0.02f), new Vector3(0.19f, 0.10f, 0.19f), mSkin);

        var head = new GameObject("Head").transform; head.SetParent(torso, false); head.localPosition = new Vector3(0f, 0.65f, 0.02f);
        CrewPrim(PrimitiveType.Sphere, "Skull", head, new Vector3(0f, 0.20f, 0f), new Vector3(0.50f, 0.54f, 0.48f), mSkin);
        CrewPrim(PrimitiveType.Sphere, "Nose", head, new Vector3(0f, 0.18f, 0.25f), new Vector3(0.09f, 0.10f, 0.11f), mSkin);
        CrewPrim(PrimitiveType.Sphere, "EyeL", head, new Vector3(-0.10f, 0.23f, 0.235f), new Vector3(0.05f, 0.05f, 0.03f), mEye);
        CrewPrim(PrimitiveType.Sphere, "EyeR", head, new Vector3(0.10f, 0.23f, 0.235f), new Vector3(0.05f, 0.05f, 0.03f), mEye);
        CrewPrim(PrimitiveType.Cube, "BrowL", head, new Vector3(-0.10f, 0.29f, 0.225f), new Vector3(0.12f, 0.028f, 0.03f), mBlonde);
        CrewPrim(PrimitiveType.Cube, "BrowR", head, new Vector3(0.10f, 0.29f, 0.225f), new Vector3(0.12f, 0.028f, 0.03f), mBlonde);
        // Long straight golden-blonde hair parted down middle flowing past shoulders!
        CrewPrim(PrimitiveType.Sphere, "HairTop", head, new Vector3(0f, 0.34f, -0.02f), new Vector3(0.54f, 0.30f, 0.52f), mBlonde);
        CrewPrim(PrimitiveType.Cube, "HairSideL", head, new Vector3(-0.25f, -0.02f, -0.02f), new Vector3(0.12f, 0.66f, 0.32f), mBlonde);
        CrewPrim(PrimitiveType.Cube, "HairSideR", head, new Vector3(0.25f, -0.02f, -0.02f), new Vector3(0.12f, 0.66f, 0.32f), mBlonde);
        CrewPrim(PrimitiveType.Cube, "HairBack", head, new Vector3(0f, -0.04f, -0.22f), new Vector3(0.52f, 0.72f, 0.14f), mBlonde);

        foreach (float sx in new[] { -0.43f, 0.43f })
        {
            CrewPrim(PrimitiveType.Sphere, "Shoulder", torso, new Vector3(sx * 0.94f, 0.42f, 0f), new Vector3(0.23f, 0.21f, 0.23f), mLeather);
            CrewPrim(PrimitiveType.Cylinder, "Arm", torso, new Vector3(sx, 0.16f, 0f), new Vector3(0.21f, 0.27f, 0.21f), mLeather);
            CrewPrim(PrimitiveType.Sphere, "Hand", torso, new Vector3(sx, -0.14f, 0f), new Vector3(0.145f, 0.145f, 0.145f), mSkin);
        }
        // Baggy dark-grey wide-leg jeans + black sneakers (NO BAG!)
        foreach (float lx in new[] { -0.18f, 0.18f })
        {
            CrewPrim(PrimitiveType.Cylinder, "Leg", root, new Vector3(lx, 0.39f, 0f), new Vector3(0.26f, 0.32f, 0.26f), mJeans);
            CrewPrim(PrimitiveType.Cube, "Shoe", root, new Vector3(lx, 0.08f, 0.08f), new Vector3(0.23f, 0.12f, 0.35f), mLeather);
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
