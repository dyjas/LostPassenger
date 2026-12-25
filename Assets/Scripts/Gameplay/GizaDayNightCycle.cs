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

            Color skyCol = Color.Lerp(Color.Lerp(Palette.Hex("#99C9FF"), Palette.Hex("#FF9C66"), sunsetBlend), Palette.Hex("#1A2642"), nightBlend);
            Color eqCol = Color.Lerp(Color.Lerp(Palette.Hex("#F7D49A"), Palette.Hex("#E37652"), sunsetBlend), Palette.Hex("#202940"), nightBlend);
            RenderSettings.ambientSkyColor = skyCol;
            RenderSettings.ambientEquatorColor = eqCol;
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(Palette.Hex("#EDD09E"), Palette.Hex("#D9855D"), sunsetBlend), Palette.Hex("#1A2238"), nightBlend);

            if (eveningLights != null)
            {
                float lampPow = Mathf.Lerp(0.4f, 1.9f, Mathf.Max(sunsetBlend * 0.7f, nightBlend));
                foreach (var l in eveningLights)
                    if (l != null) l.intensity = 6.2f * lampPow;
            }
        }
    }
}
