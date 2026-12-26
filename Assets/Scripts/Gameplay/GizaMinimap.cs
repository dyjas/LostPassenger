using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LostPassenger.FP
{
    /// <summary>
    /// GTA / Schedule I-style live corner GPS Minimap for the 520m x 520m Giza Open World!
    /// Shows all 6 streets, color-coded districts/stores, rotating player arrow, live hustlers,
    /// taxis, rideable camel, and active objective ping. Press [Tab] to toggle Big Map!
    /// </summary>
    public class GizaMinimap : MonoBehaviour
    {
        public Transform player;
        public RectTransform container;
        public RawImage mapImage;
        public RectTransform playerArrow;
        public TextMeshProUGUI mapLabel;
        public TextMeshProUGUI hintText;

        // World bounds mapped onto the 256x256 GPS texture
        public float minX = -150f, maxX = 150f;
        public float minZ = -90f, maxZ = 290f;

        private const int TexSize = 256;
        private Texture2D baseTex;
        private Color32[] basePixels;
        private Color32[] framePixels;
        private InputAction expandKey;
        private bool expanded;

        private readonly List<(Transform tr, Color32 col, int size)> dynamicPins = new();
        private float refreshTimer;

        private void Awake()
        {
            expandKey = new InputAction("ExpandMap", binding: "<Keyboard>/tab");
            expandKey.Enable();
            BuildBaseMap();
            CacheDynamicPins();
        }

        private void OnDestroy()
        {
            expandKey?.Disable();
            expandKey?.Dispose();
            if (baseTex != null) Destroy(baseTex);
        }

        private void CacheDynamicPins()
        {
            dynamicPins.Clear();
            foreach (var h in FindObjectsByType<CairoHustlerAI>())
                dynamicPins.Add((h.transform, new Color32(235, 64, 52, 255), 3));
            foreach (var v in FindObjectsByType<GizaVehicle>())
                dynamicPins.Add((v.transform, v.vehicleKind == GizaVehicleKind.Camel
                    ? new Color32(255, 165, 35, 255)
                    : new Color32(66, 175, 255, 255), 4));
            foreach (var s in FindObjectsByType<CairoStoryStop>())
                dynamicPins.Add((s.transform, new Color32(255, 215, 65, 255), s.stopKind == CairoStopKind.KeffiyehBoss ? 6 : 4));
            foreach (var p in FindObjectsByType<CairoPawnDropOff>())
                dynamicPins.Add((p.transform, new Color32(80, 235, 145, 255), 4));
            foreach (var c in FindObjectsByType<GizaKeypadVault>())
                dynamicPins.Add((c.transform, new Color32(60, 225, 225, 255), 4));
            foreach (var sp in FindObjectsByType<GizaSphinxPuzzle>())
                dynamicPins.Add((sp.transform, new Color32(195, 120, 255, 255), 4));
            foreach (var bs in FindObjectsByType<CairoBusStop>())
                dynamicPins.Add((bs.transform, new Color32(48, 210, 82, 255), 5));
            foreach (var ch in FindObjectsByType<GizaChest>())
                dynamicPins.Add((ch.transform, new Color32(255, 198, 52, 255), 3));
            if (HotelBagDrop.Instance != null)
                dynamicPins.Add((HotelBagDrop.Instance.transform, new Color32(255, 224, 96, 255), 4));
        }

        private int WxToPx(float x) => Mathf.Clamp(Mathf.RoundToInt((x - minX) / (maxX - minX) * (TexSize - 1)), 0, TexSize - 1);
        private int WzToPy(float z) => Mathf.Clamp(Mathf.RoundToInt((z - minZ) / (maxZ - minZ) * (TexSize - 1)), 0, TexSize - 1);

        private void FillRectWorld(Color32[] px, float x0, float z0, float x1, float z1, Color32 col)
        {
            int px0 = WxToPx(x0), px1 = WxToPx(x1);
            int py0 = WzToPy(z0), py1 = WzToPy(z1);
            for (int y = py0; y <= py1; y++)
                for (int x = px0; x <= px1; x++)
                    px[y * TexSize + x] = col;
        }

        private void BuildBaseMap()
        {
            baseTex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            basePixels = new Color32[TexSize * TexSize];
            framePixels = new Color32[TexSize * TexSize];

            // Warm sandy desert background
            var sand = new Color32(168, 134, 88, 255);
            for (int i = 0; i < basePixels.Length; i++) basePixels[i] = sand;

            // Dusty paved road grid (matching BuildCairo.cs EXACT coordinates!)
            var road = new Color32(62, 66, 74, 255);
            var mainRoad = new Color32(48, 52, 60, 255);
            FillRectWorld(basePixels, -12f, -40f, 12f, 158f, mainRoad);   // Al Mansoureya Rd
            FillRectWorld(basePixels, -86f, -40f, -66f, 158f, road);      // Bazaar Souq Ln
            FillRectWorld(basePixels, 66f, -40f, 86f, 158f, road);        // Taxi & Exchange St
            FillRectWorld(basePixels, -130f, -16f, 130f, 4f, road);       // Hotel Blvd
            FillRectWorld(basePixels, -130f, 62f, 130f, 82f, road);       // Market Cross Rd
            FillRectWorld(basePixels, -130f, 136f, 130f, 156f, road);     // Plateau Gate Rd

            // City Blocks / Districts (updated to match expanded Hotel, Casino & ground-floor restaurants!)
            FillRectWorld(basePixels, -24f, -70f, 24f, -26f, new Color32(236, 228, 206, 255)); // Star View Inn Suite 304 + Lobby
            FillRectWorld(basePixels, -53f, -47f, -31f, -33f, new Color32(232, 134, 48, 255)); // Baladi Meze Restaurant
            FillRectWorld(basePixels, 36f, -47f, 60f, -29f, new Color32(182, 42, 92, 255));    // Nile Gold Casino
            FillRectWorld(basePixels, 67f, -47f, 89f, -33f, new Color32(34, 162, 152, 255));   // Luxury Bistro
            FillRectWorld(basePixels, -62f, 8f, -16f, 58f, new Color32(138, 108, 72, 255));    // SW Mini-Mart Quarter
            FillRectWorld(basePixels, 16f, 8f, 62f, 58f, new Color32(138, 108, 72, 255));      // SE Perfume/Cig Quarter
            FillRectWorld(basePixels, -62f, 86f, -16f, 132f, new Color32(138, 108, 72, 255));  // NW Dinner/Spice Quarter
            FillRectWorld(basePixels, 16f, 86f, 62f, 132f, new Color32(138, 108, 72, 255));    // NE Exchange/Pawn Quarter
            FillRectWorld(basePixels, -126f, 16f, -90f, 116f, new Color32(150, 102, 58, 255)); // Camel Stables
            FillRectWorld(basePixels, 90f, 16f, 126f, 116f, new Color32(115, 118, 122, 255));  // Taxi Depot

            // North Giza Plateau + Pyramids + Sphinx
            FillRectWorld(basePixels, -150f, 158f, 150f, 290f, new Color32(204, 168, 106, 255));
            FillRectWorld(basePixels, -26f, 232f, 26f, 282f, new Color32(182, 140, 74, 255));  // Great Pyramid
            FillRectWorld(basePixels, -110f, 235f, -72f, 272f, new Color32(174, 134, 70, 255));// Khafre
            FillRectWorld(basePixels, 74f, 240f, 102f, 268f, new Color32(174, 134, 70, 255));  // Menkaure
            FillRectWorld(basePixels, -58f, 198f, -34f, 214f, new Color32(148, 116, 178, 255));// Sphinx

            // Storefront badges on map
            FillRectWorld(basePixels, -50f, 22f, -30f, 38f, new Color32(240, 190, 42, 255));   // Mini-Mart
            FillRectWorld(basePixels, 22f, 18f, 38f, 32f, new Color32(215, 70, 62, 255));      // Cig Shop
            FillRectWorld(basePixels, 22f, 40f, 38f, 54f, new Color32(158, 78, 210, 255));     // Perfumes
            FillRectWorld(basePixels, -38f, 96f, -22f, 110f, new Color32(42, 172, 168, 255));  // Restaurant
            FillRectWorld(basePixels, -54f, 116f, -38f, 128f, new Color32(255, 160, 195, 255));// Ice Cream
            FillRectWorld(basePixels, 26f, 100f, 44f, 116f, new Color32(72, 224, 136, 255));   // Pawn Drop

            if (mapImage != null) mapImage.texture = baseTex;
        }

        private void DrawDot(Color32[] px, int cx, int cy, int r, Color32 col)
        {
            for (int dy = -r; dy <= r; dy++)
            {
                int y = cy + dy;
                if (y < 0 || y >= TexSize) continue;
                for (int dx = -r; dx <= r; dx++)
                {
                    int x = cx + dx;
                    if (x < 0 || x >= TexSize) continue;
                    if (dx * dx + dy * dy <= r * r)
                        px[y * TexSize + x] = col;
                }
            }
        }

        private void Update()
        {
            if (expandKey != null && expandKey.WasPressedThisFrame() && container != null)
            {
                expanded = !expanded;
                container.sizeDelta = expanded ? new Vector2(430f, 430f) : new Vector2(196f, 196f);
                container.anchoredPosition = expanded ? new Vector2(-24f, -72f) : new Vector2(-18f, -66f);
            }
            if (hintText != null && player != null)
            {
                bool inDt = player.position.x > 195f;
                hintText.text = inDt ? "DOWNTOWN CAIRO (BUS)" : (expanded ? "[TAB] SHRINK MAP" : "[TAB] BIG MAP");
            }

            refreshTimer -= Time.deltaTime;
            if (refreshTimer <= 0f)
            {
                refreshTimer = 0.08f;
                System.Array.Copy(basePixels, framePixels, basePixels.Length);
                foreach (var pin in dynamicPins)
                {
                    if (pin.tr == null || !pin.tr.gameObject.activeInHierarchy) continue;
                    DrawDot(framePixels, WxToPx(pin.tr.position.x), WzToPy(pin.tr.position.z), pin.size, pin.col);
                }
                baseTex.SetPixels32(framePixels);
                baseTex.Apply(false);
            }

            if (player != null && playerArrow != null && mapImage != null)
            {
                float u = Mathf.Clamp01((player.position.x - minX) / (maxX - minX));
                float v = Mathf.Clamp01((player.position.z - minZ) / (maxZ - minZ));
                var r = mapImage.rectTransform.rect;
                playerArrow.anchoredPosition = new Vector2((u - 0.5f) * r.width, (v - 0.5f) * r.height);
                playerArrow.localRotation = Quaternion.Euler(0f, 0f, -player.eulerAngles.y);
            }
        }
    }
}
