using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Generates tangent-space Sobel Normal Maps from every albedo PNG in Assets/Textures/PBR,
/// tunes TextureImporter settings (Repeat, aniso 8, NormalMap flag), upgrades PC_RPAsset shadows,
/// and creates a real ACES cinematic GizaRealisticVolume.asset + Skybox/Procedural desert material!
/// </summary>
public static class GeneratePBRMaps
{
    private const string Dir = "Assets/Textures/PBR";

    public static string All()
    {
        string[] names =
        {
            "pbr_sand", "pbr_asphalt", "pbr_plaster", "pbr_pyramid",
            "pbr_marble", "pbr_carpet", "pbr_wood", "pbr_tile"
        };
        float[] strengths = { 2.8f, 3.2f, 3.5f, 4.2f, 0.9f, 2.2f, 2.6f, 2.8f };

        AssetDatabase.Refresh();
        int built = 0;

        for (int i = 0; i < names.Length; i++)
        {
            string albPath = $"{Dir}/{names[i]}.png";
            string nrmPath = $"{Dir}/{names[i]}_nrm.png";
            if (!File.Exists(albPath)) continue;

            // Load raw PNG bytes so we don't depend on importer isReadable state
            byte[] bytes = File.ReadAllBytes(albPath);
            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            src.LoadImage(bytes);

            int w = src.width, h = src.height;
            var pixels = src.GetPixels();
            float L(int x, int y)
            {
                x = (x + w) % w;
                y = (y + h) % h;
                var c = pixels[y * w + x];
                return c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
            }

            var nrm = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var outPx = new Color[w * h];
            float str = strengths[i];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (L(x + 1, y - 1) + 2f * L(x + 1, y) + L(x + 1, y + 1))
                             - (L(x - 1, y - 1) + 2f * L(x - 1, y) + L(x - 1, y + 1));
                    float dy = (L(x - 1, y + 1) + 2f * L(x, y + 1) + L(x + 1, y + 1))
                             - (L(x - 1, y - 1) + 2f * L(x, y - 1) + L(x + 1, y - 1));
                    var v = new Vector3(-dx * str, -dy * str, 1f).normalized;
                    outPx[y * w + x] = new Color(v.x * 0.5f + 0.5f, v.y * 0.5f + 0.5f, v.z * 0.5f + 0.5f, 1f);
                }
            }
            nrm.SetPixels(outPx);
            nrm.Apply();
            File.WriteAllBytes(nrmPath, nrm.EncodeToPNG());
            Object.DestroyImmediate(src);
            Object.DestroyImmediate(nrm);
            built++;
        }

        AssetDatabase.Refresh();

        foreach (var name in names)
        {
            ConfigureImporter($"{Dir}/{name}.png", isNormal: false);
            ConfigureImporter($"{Dir}/{name}_nrm.png", isNormal: true);
        }

        BuildDesertSkybox();
        BuildRealisticVolume();
        UpgradeRPShadows();

        AssetDatabase.SaveAssets();
        return $"Generated {built} PBR normal maps + procedural Egyptian skybox + ACES Volume + 4K shadows!";
    }

    private static void ConfigureImporter(string path, bool isNormal)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        imp.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        imp.sRGBTexture = !isNormal;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.anisoLevel = 8;
        imp.maxTextureSize = 1024;
        imp.mipmapEnabled = true;
        imp.SaveAndReimport();
    }

    private static void BuildDesertSkybox()
    {
        string p = "Assets/Materials/MatCairo_SkyProcedural.mat";
        var sh = Shader.Find("Skybox/Procedural");
        if (sh == null) return;
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
        m.shader = sh;
        m.SetFloat("_SunDisk", 2f); // High Quality
        m.SetFloat("_SunSize", 0.036f);
        m.SetFloat("_SunSizeConvergence", 6f);
        m.SetFloat("_AtmosphereThickness", 1.18f);
        m.SetColor("_SkyTint", new Color(0.56f, 0.72f, 0.94f));
        m.SetColor("_GroundColor", new Color(0.76f, 0.61f, 0.43f));
        m.SetFloat("_Exposure", 1.12f);
        EditorUtility.SetDirty(m);
    }

    private static void BuildRealisticVolume()
    {
        string p = "Assets/Settings/GizaRealisticVolume.asset";
        var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(p);
        if (prof == null)
        {
            prof = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(prof, p);
        }

        // Remove any broken null entries
        prof.components.RemoveAll(c => c == null);

        T Ensure<T>() where T : VolumeComponent
        {
            if (prof.TryGet<T>(out var existing)) return existing;
            var c = prof.Add<T>(true);
            AssetDatabase.AddObjectToAsset(c, prof);
            return c;
        }

        var tm = Ensure<Tonemapping>();
        tm.mode.overrideState = true;
        tm.mode.value = TonemappingMode.ACES;

        var ca = Ensure<ColorAdjustments>();
        ca.postExposure.overrideState = true; ca.postExposure.value = 0.08f;
        ca.contrast.overrideState = true; ca.contrast.value = 14f;
        ca.saturation.overrideState = true; ca.saturation.value = 8f;

        var bloom = Ensure<Bloom>();
        bloom.threshold.overrideState = true; bloom.threshold.value = 1.05f;
        bloom.intensity.overrideState = true; bloom.intensity.value = 0.35f;
        bloom.scatter.overrideState = true; bloom.scatter.value = 0.68f;

        var vig = Ensure<Vignette>();
        vig.intensity.overrideState = true; vig.intensity.value = 0.24f;
        vig.smoothness.overrideState = true; vig.smoothness.value = 0.45f;

        var wb = Ensure<WhiteBalance>();
        wb.temperature.overrideState = true; wb.temperature.value = 8f; // warm Egyptian sunlight
        wb.tint.overrideState = true; wb.tint.value = 2f;

        EditorUtility.SetDirty(prof);
    }

    private static void UpgradeRPShadows()
    {
        var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        if (rp == null) return;
        var so = new SerializedObject(rp);
        var res = so.FindProperty("m_MainLightShadowmapResolution");
        if (res != null) res.intValue = 4096;
        var dist = so.FindProperty("m_ShadowDistance");
        if (dist != null) dist.floatValue = 135f;
        var casc = so.FindProperty("m_ShadowCascadeCount");
        if (casc != null) casc.intValue = 4;
        var soft = so.FindProperty("m_SoftShadowsSupported");
        if (soft != null) soft.boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(rp);
    }
}
