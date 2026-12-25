using UnityEngine;
using UnityEngine.InputSystem;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// Dynamic Giza Noon -> Golden Sunset -> Deep Cairo Night cycle!
    /// Press [T] anytime to jump straight to the next time of day and watch the
    /// Pyramids & Rooftop Balcony string lanterns glow against the evening sky!
    /// </summary>
    public class GizaDayNightCycle : MonoBehaviour
    {
        public Light sunLight;
        public Light[] eveningLights;
        public float fullCycleSeconds = 240f;
        [Range(0f, 1f)] public float timeOfDay = 0.18f; // starts bright late-afternoon gold

        private InputAction skipKey;

        private void Awake()
        {
            skipKey = new InputAction("SkipTime", InputActionType.Button, "<Keyboard>/t");
        }

        private void OnEnable() => skipKey?.Enable();
        private void OnDisable() => skipKey?.Disable();
        private void OnDestroy() => skipKey?.Dispose();

        public string PhaseLabel => timeOfDay < 0.35f ? "DAY" : (timeOfDay < 0.65f ? "SUNSET" : "NIGHT");

        public void SkipToNextPhase()
        {
            timeOfDay = timeOfDay < 0.35f ? 0.52f : (timeOfDay < 0.65f ? 0.80f : 0.18f);
            ApplyLighting();
            CairoDirector.Instance?.ShowBanner($"TIME: {PhaseLabel}", Palette.AccentGold);
        }

        private void Update()
        {
            if (skipKey.WasPressedThisFrame() && CairoDirector.Instance != null && CairoDirector.Instance.IsRunning && !CairoDirector.Instance.IsModalOpen)
            {
                SkipToNextPhase();
                return;
            }
            if (fullCycleSeconds > 10f)
                timeOfDay = (timeOfDay + Time.deltaTime / fullCycleSeconds) % 1f;
            ApplyLighting();
        }

        public void ApplyLighting()
        {
            // 0..0.35 = warm day, 0.35..0.65 = rich golden/orange sunset, 0.65..1.0 = starry Cairo dusk/night
            float sunsetBlend = Mathf.Clamp01((timeOfDay - 0.25f) / 0.30f);
            float nightBlend = Mathf.Clamp01((timeOfDay - 0.56f) / 0.22f);

            Color sunDay = Palette.Hex("#FFE6B3");
            Color sunSet = Palette.Hex("#FF7D3B");
            Color sunNight = Palette.Hex("#6B8EC7");
            Color sunCol = Color.Lerp(Color.Lerp(sunDay, sunSet, sunsetBlend), sunNight, nightBlend);

            float sunPitch = Mathf.Lerp(38f, 10f, sunsetBlend);
            if (nightBlend > 0.01f) sunPitch = Mathf.Lerp(10f, 44f, nightBlend);

            if (sunLight != null)
            {
                sunLight.color = sunCol;
                sunLight.intensity = Mathf.Lerp(Mathf.Lerp(1.65f, 1.25f, sunsetBlend), 0.42f, nightBlend);
                sunLight.transform.rotation = Quaternion.Euler(sunPitch, -38f + timeOfDay * 65f, 0f);
            }

            Color skyCol = Color.Lerp(Color.Lerp(Palette.Hex("#8FC3F5"), Palette.Hex("#F5A66E"), sunsetBlend), Palette.Hex("#1A2642"), nightBlend);
            Color eqCol = Color.Lerp(Color.Lerp(Palette.Hex("#E8D6B8"), Palette.Hex("#D9825A"), sunsetBlend), Palette.Hex("#202940"), nightBlend);
            RenderSettings.ambientSkyColor = skyCol;
            RenderSettings.ambientEquatorColor = eqCol;
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(Palette.Hex("#E5D1B4"), Palette.Hex("#C9835D"), sunsetBlend), Palette.Hex("#141B2D"), nightBlend);

            if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_Exposure"))
            {
                RenderSettings.skybox.SetFloat("_Exposure", Mathf.Lerp(Mathf.Lerp(1.08f, 0.90f, sunsetBlend), 0.16f, nightBlend));
                if (RenderSettings.skybox.HasProperty("_AtmosphereThickness"))
                    RenderSettings.skybox.SetFloat("_AtmosphereThickness", Mathf.Lerp(0.82f, 1.85f, sunsetBlend * (1f - nightBlend)));
                if (RenderSettings.skybox.HasProperty("_SkyTint"))
                    RenderSettings.skybox.SetColor("_SkyTint", Color.Lerp(Color.Lerp(new Color(0.40f, 0.62f, 0.95f), new Color(0.78f, 0.48f, 0.34f), sunsetBlend), new Color(0.08f, 0.12f, 0.24f), nightBlend));
            }

            if (eveningLights != null)
            {
                float lampPow = Mathf.Lerp(0.5f, 2.2f, Mathf.Max(sunsetBlend * 0.7f, nightBlend));
                foreach (var l in eveningLights)
                    if (l != null) l.intensity = 9.0f * lampPow;
            }
        }
    }
}
