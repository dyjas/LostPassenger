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
}
#endif
