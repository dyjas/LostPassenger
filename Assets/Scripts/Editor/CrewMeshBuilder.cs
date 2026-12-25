#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds clean, faceted low-poly procedural accessories (ribbed beanie, curved chevron mustache,
/// sculpted ear-to-ear full beard, sleek folded hood, translucent wire-frame glasses) saved as
/// reusable Mesh assets so characters match the user's Blender turnaround sheets cleanly.
/// </summary>
public static class CrewMeshBuilder
{
    private const string MeshDir = "Assets/Models/CrewParts";

    private static void EnsureDir()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Models")) AssetDatabase.CreateFolder("Assets", "Models");
        if (!AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.CreateFolder("Assets/Models", "CrewParts");
    }

    private static Mesh SaveFaceted(string name, List<Vector3> verts, List<int> tris, bool twoSided = false)
    {
        EnsureDir();
        // Flip winding or emit both sides with crisp per-triangle normals so zero facets ever cull away!
        int mult = twoSided ? 2 : 1;
        var fv = new Vector3[tris.Count * mult];
        var ft = new int[tris.Count * mult];
        for (int i = 0; i < tris.Count; i += 3)
        {
            Vector3 a = verts[tris[i]], b = verts[tris[i + 1]], c = verts[tris[i + 2]];
            fv[i] = a; fv[i + 1] = b; fv[i + 2] = c;
            ft[i] = i; ft[i + 1] = i + 1; ft[i + 2] = i + 2;
            if (twoSided)
            {
                int o = tris.Count + i;
                fv[o] = a; fv[o + 1] = c; fv[o + 2] = b;
                ft[o] = o; ft[o + 1] = o + 1; ft[o + 2] = o + 2;
            }
        }
        string path = $"{MeshDir}/{name}.asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool exists = m != null;
        if (!exists) m = new Mesh { name = name };
        m.Clear();
        m.vertices = fv;
        m.triangles = ft;
        m.RecalculateNormals();
        m.RecalculateBounds();
        if (!exists) AssetDatabase.CreateAsset(m, path);
        else EditorUtility.SetDirty(m);
        return m;
    }

    public static GameObject AttachMesh(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos, Vector3 localEuler = default, float scale = 1f)
    {
        if (parent == null || mesh == null) return null;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        float inv = 1f / Mathf.Max(0.01f, parent.lossyScale.y);
        go.transform.localPosition = localPos * inv;
        go.transform.localRotation = Quaternion.Euler(localEuler);
        go.transform.localScale = Vector3.one * (scale * inv);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        return go;
    }

    /// <summary>Tapered faceted low-poly ribbed knit beanie with rolled cuff.</summary>
    public static Mesh GetBeanieMesh()
    {
        var v = new List<Vector3>();
        var t = new List<int>();
        int seg = 14;
        // (radius, y) profile from lower cuff edge up to gathered peak
        (float r, float y)[] prof =
        {
            (0.118f, 0.000f),
            (0.124f, 0.018f),
            (0.122f, 0.044f),
            (0.115f, 0.048f),
            (0.114f, 0.082f),
            (0.104f, 0.118f),
            (0.082f, 0.148f),
            (0.046f, 0.168f),
            (0.006f, 0.175f),
        };
        for (int r = 0; r < prof.Length; r++)
        {
            for (int s = 0; s < seg; s++)
            {
                float a = s * Mathf.PI * 2f / seg;
                float rib = (r >= 1 && r <= 6) ? (s % 2 == 0 ? 1.03f : 0.97f) : 1f;
                float rad = prof[r].r * rib;
                // Slightly elongated front-to-back like a real human skull
                v.Add(new Vector3(Mathf.Cos(a) * rad * 0.95f, prof[r].y, Mathf.Sin(a) * rad * 1.04f));
            }
        }
        for (int r = 0; r < prof.Length - 1; r++)
        {
            for (int s = 0; s < seg; s++)
            {
                int s2 = (s + 1) % seg;
                int a = r * seg + s, b = r * seg + s2;
                int c = (r + 1) * seg + s, d = (r + 1) * seg + s2;
                t.Add(a); t.Add(c); t.Add(b);
                t.Add(b); t.Add(c); t.Add(d);
            }
        }
        return SaveFaceted("CrewMesh_Beanie", v, t, twoSided: true);
    }

    /// <summary>Slim curved chevron mustache tapering down gently at both corners.</summary>
    public static Mesh GetMustacheMesh()
    {
        var v = new List<Vector3>();
        var t = new List<int>();
        // 7 cross-sections arching gently from left lip corner to right lip corner
        float[] xs = { -0.042f, -0.029f, -0.014f, 0f, 0.014f, 0.029f, 0.042f };
        float[] ys = { -0.010f, -0.002f,  0.004f, 0.005f, 0.004f, -0.002f, -0.010f };
        float[] zs = { -0.012f, -0.004f,  0.002f, 0.004f, 0.002f, -0.004f, -0.012f };
        float[] th = {  0.0045f, 0.009f,  0.011f, 0.0095f, 0.011f, 0.009f, 0.0045f };
        for (int i = 0; i < xs.Length; i++)
        {
            float r = th[i];
            v.Add(new Vector3(xs[i], ys[i] + r, zs[i]));        // top
            v.Add(new Vector3(xs[i], ys[i],     zs[i] + r));    // front
            v.Add(new Vector3(xs[i], ys[i] - r, zs[i]));        // bottom
            v.Add(new Vector3(xs[i], ys[i],     zs[i] - r));    // back
        }
        for (int i = 0; i < xs.Length - 1; i++)
        {
            for (int k = 0; k < 4; k++)
            {
                int k2 = (k + 1) % 4;
                int a = i * 4 + k, b = i * 4 + k2;
                int c = (i + 1) * 4 + k, d = (i + 1) * 4 + k2;
                t.Add(a); t.Add(b); t.Add(c);
                t.Add(b); t.Add(d); t.Add(c);
            }
        }
        return SaveFaceted("CrewMesh_Mustache", v, t, twoSided: true);
    }

    /// <summary>Sculpted ear-to-ear low-poly full beard hugging jaw and chin (Casper).</summary>
    public static Mesh GetFullBeardMesh()
    {
        var v = new List<Vector3>();
        var t = new List<int>();
        int seg = 11;
        // Upper jawline rim (-100 deg to +100 deg), mid cheek/chin, lower pointed beard edge
        for (int i = 0; i < seg; i++)
        {
            float u = i / (float)(seg - 1);
            float ang = Mathf.Lerp(-1.55f, 1.55f, u);
            float sinA = Mathf.Sin(ang), cosA = Mathf.Cos(ang);
            float centerWeight = Mathf.Clamp01(cosA); // fuller at chin!

            float rTop = 0.095f;
            float yTop = Mathf.Lerp(0.055f, 0.008f, centerWeight);
            v.Add(new Vector3(sinA * rTop * 0.96f, yTop, cosA * rTop * 1.05f));

            float rMid = 0.104f + 0.012f * centerWeight;
            float yMid = Mathf.Lerp(-0.008f, -0.048f, centerWeight);
            v.Add(new Vector3(sinA * rMid * 0.98f, yMid, cosA * rMid * 1.08f));

            float rBot = 0.068f + 0.024f * centerWeight;
            float yBot = Mathf.Lerp(-0.032f, -0.088f, centerWeight);
            v.Add(new Vector3(sinA * rBot * 0.92f, yBot, cosA * rBot * 0.98f));
        }
        for (int i = 0; i < seg - 1; i++)
        {
            for (int r = 0; r < 2; r++)
            {
                int a = i * 3 + r, b = i * 3 + r + 1;
                int c = (i + 1) * 3 + r, d = (i + 1) * 3 + r + 1;
                t.Add(a); t.Add(c); t.Add(b);
                t.Add(b); t.Add(c); t.Add(d);
            }
        }
        // Close back-inner chin underside softly
        int center = v.Count;
        v.Add(new Vector3(0f, -0.04f, -0.01f));
        for (int i = 0; i < seg - 1; i++)
        {
            t.Add(i * 3 + 2); t.Add((i + 1) * 3 + 2); t.Add(center);
        }
        return SaveFaceted("CrewMesh_FullBeard", v, t, twoSided: true);
    }

    /// <summary>Folded low-poly hoodie hood draped cleanly behind the neck collar.</summary>
    public static Mesh GetHoodMesh()
    {
        var v = new List<Vector3>();
        var t = new List<int>();
        int seg = 9;
        for (int i = 0; i < seg; i++)
        {
            float u = i / (float)(seg - 1);
            float ang = Mathf.Lerp(-1.3f, 1.3f, u);
            float s = Mathf.Sin(ang), c = Mathf.Cos(ang);
            float w = 0.115f;
            // Front collar edge -> puffed outer drape -> bottom tucked hem
            v.Add(new Vector3(s * w, 0.055f, -c * 0.055f));
            v.Add(new Vector3(s * (w * 1.18f), 0.018f - c * 0.030f, -c * 0.145f));
            v.Add(new Vector3(s * (w * 0.85f), -0.055f - c * 0.018f, -c * 0.095f));
        }
        for (int i = 0; i < seg - 1; i++)
        {
            for (int r = 0; r < 2; r++)
            {
                int a = i * 3 + r, b = i * 3 + r + 1;
                int c = (i + 1) * 3 + r, d = (i + 1) * 3 + r + 1;
                t.Add(a); t.Add(b); t.Add(c);
                t.Add(b); t.Add(d); t.Add(c);
            }
        }
        return SaveFaceted("CrewMesh_Hood", v, t, twoSided: true);
    }
}
#endif
