using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// Interactive Green Cairo Bus (Capital Transportation 122)!
    /// Press [E] to board for a smooth fade-to-black bus ride transition between
    /// Giza (Star View Inn on Hotel Blvd) and Downtown Cairo Center!
    /// </summary>
    public class CairoBusStop : MonoBehaviour
    {
        public string routeLabel = "DOWNTOWN CAIRO CENTER";
        public string arrivalLine = "Welcome to Downtown Cairo! Try the Exchange Booth, Duty Free & Shawarma!";
        public Vector3 destinationPos = new Vector3(260f, 0.25f, 22f);
        public float destinationYaw = 0f;
        public float interactRadius = 6.5f;

        public static bool IsRiding { get; private set; }

        private static Image fadeImage;
        private static TextMeshProUGUI fadeText;
        private static Canvas fadeCanvas;

        private InputAction eKey;
        private float cooldown;

        private void Awake()
        {
            eKey = new InputAction($"BusE_{gameObject.name}", InputActionType.Button, "<Keyboard>/e");
        }

        private void OnEnable() => eKey?.Enable();
        private void OnDisable() => eKey?.Disable();
        private void OnDestroy() => eKey?.Dispose();

        private static void EnsureFadeUI()
        {
            if (fadeCanvas != null) return;
            var go = new GameObject("BusFadeCanvas");
            DontDestroyOnLoad(go);
            fadeCanvas = go.AddComponent<Canvas>();
            fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            fadeCanvas.sortingOrder = 999;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);

            var bg = new GameObject("FadeBG", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(go.transform, false);
            var rt = bg.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero;
            fadeImage = bg.GetComponent<Image>();
            fadeImage.color = new Color(0.03f, 0.04f, 0.06f, 0f);
            fadeImage.raycastTarget = false;

            var tGo = new GameObject("FadeLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            tGo.transform.SetParent(bg.transform, false);
            fadeText = tGo.GetComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) fadeText.font = TMP_Settings.defaultFontAsset;
            fadeText.fontSize = 30f;
            fadeText.color = new Color(0.98f, 0.80f, 0.28f, 0f);
            fadeText.alignment = TextAlignmentOptions.Center;
            fadeText.raycastTarget = false;
            var trt = fadeText.rectTransform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.sizeDelta = Vector2.zero;
            go.SetActive(false);
        }

        private void Update()
        {
            if (cooldown > 0f) cooldown -= Time.deltaTime;
            if (IsRiding) return;
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsModalOpen || dir.player == null || cooldown > 0f) return;
            if (dir.ActiveVehicle != null) return;

            if (Vector3.Distance(dir.player.transform.position, transform.position) <= interactRadius &&
                eKey.WasPressedThisFrame() && dir.TryConsumeInteract())
            {
                cooldown = 1.6f;
                StartCoroutine(BusRideRoutine(dir));
            }
        }

        public void BoardBus(CairoDirector dir)
        {
            if (dir == null || dir.player == null) return;
            bool paid = dir.TrySpend(2);
            var cc = dir.player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            dir.player.transform.position = destinationPos;
            dir.player.transform.rotation = Quaternion.Euler(0f, destinationYaw, 0f);
            if (cc != null) cc.enabled = true;

            AirportAudio.Instance?.PlayBusDoorChime();
            dir.ShowBanner(paid ? $"CAPITAL BUS 122 (-$2) → {routeLabel}!" : $"CAPITAL BUS 122 (FREE!) → {routeLabel}!", Palette.AccentGold);
            dir.ShowChat("BUS DRIVER", paid ? arrivalLine : "no $2 fare? hop in the back this once my friend! " + arrivalLine, Palette.PropTealLight);
        }

        private IEnumerator BusRideRoutine(CairoDirector dir)
        {
            IsRiding = true;
            EnsureFadeUI();
            if (dir.player != null) dir.player.ControlsActive = false;

            fadeCanvas.gameObject.SetActive(true);
            fadeText.text = $"CAPITAL BUS 122\n→  {routeLabel}";
            AirportAudio.Instance?.PlayBusDoorChime();
            AirportAudio.Instance?.PlayBusEngine();

            // Fade to black
            float t = 0f;
            while (t < 0.40f)
            {
                t += Time.unscaledDeltaTime;
                float a = Mathf.Clamp01(t / 0.40f);
                fadeImage.color = new Color(0.03f, 0.04f, 0.06f, a);
                fadeText.color = new Color(0.98f, 0.80f, 0.28f, a);
                yield return null;
            }

            BoardBus(dir);
            yield return new WaitForSecondsRealtime(0.45f);

            // Fade back in
            t = 0f;
            while (t < 0.50f)
            {
                t += Time.unscaledDeltaTime;
                float a = 1f - Mathf.Clamp01(t / 0.50f);
                fadeImage.color = new Color(0.03f, 0.04f, 0.06f, a);
                fadeText.color = new Color(0.98f, 0.80f, 0.28f, a);
                yield return null;
            }

            fadeCanvas.gameObject.SetActive(false);
            if (dir.player != null && dir.IsRunning && !dir.IsModalOpen) dir.player.ControlsActive = true;
            IsRiding = false;
        }
    }
}
