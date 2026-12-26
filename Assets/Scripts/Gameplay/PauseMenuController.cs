using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// Self-contained Pause Menu ([ESC] when no modal is open) shared across Levels 1, 2, and 3.
    /// Provides Resume, Restart Level, Back to Main Menu, and Quit. Pure Input System.
    /// </summary>
    public class PauseMenuController : MonoBehaviour
    {
        public static PauseMenuController Instance { get; private set; }
        public static bool IsPaused { get; private set; }

        private Canvas pauseCanvas;
        private GameObject panelRoot;
        private TextMeshProUGUI sceneSubtitle;
        private InputAction escKey;
        private bool prevCursorLocked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureExists()
        {
            if (Instance != null) return;
            var go = new GameObject("PauseMenuController");
            DontDestroyOnLoad(go);
            go.AddComponent<PauseMenuController>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            escKey = new InputAction("PauseEsc", InputActionType.Button, "<Keyboard>/escape");
            BuildUI();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnEnable() => escKey?.Enable();
        private void OnDisable() => escKey?.Disable();

        private void OnDestroy()
        {
            escKey?.Dispose();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (IsPaused)
            {
                Time.timeScale = 1f;
                IsPaused = false;
            }
            if (Instance == this) Instance = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (IsPaused) SetPaused(false, restorePlayer: false);
            Time.timeScale = 1f;
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private bool CanOpenPauseInCurrentScene()
        {
            string s = SceneManager.GetActiveScene().name;
            if (s == "MainMenu") return false;

            var fDir = FrankfurtDirector.Instance;
            if (fDir != null) return fDir.IsRunning;

            var nDir = NightAirportDirector.Instance;
            if (nDir != null)
                return nDir.IsRunning && !nDir.IsModalOpen && nDir.LastModalCloseFrame != Time.frameCount;

            var cDir = CairoDirector.Instance;
            if (cDir != null)
                return cDir.IsRunning && !cDir.IsModalOpen && cDir.LastModalCloseFrame != Time.frameCount && !CairoBusStop.IsRiding;

            return false;
        }

        private FPPlayerController FindPlayer()
        {
            if (CairoDirector.Instance != null && CairoDirector.Instance.player != null)
                return CairoDirector.Instance.player;
            if (NightAirportDirector.Instance != null && NightAirportDirector.Instance.player != null)
                return NightAirportDirector.Instance.player;
            if (FrankfurtDirector.Instance != null && FrankfurtDirector.Instance.player != null)
                return FrankfurtDirector.Instance.player;
            return FindAnyObjectByType<FPPlayerController>();
        }

        private void Update()
        {
            if (escKey == null || !escKey.WasPressedThisFrame()) return;

            if (IsPaused)
            {
                Resume();
            }
            else if (CanOpenPauseInCurrentScene())
            {
                SetPaused(true, restorePlayer: true);
            }
        }

        public void Resume()
        {
            AirportAudio.Instance?.PlayFlashlight();
            SetPaused(false, restorePlayer: true);
        }

        public void RestartLevel()
        {
            AirportAudio.Instance?.PlayPickup();
            SetPaused(false, restorePlayer: false);
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void BackToMainMenu()
        {
            AirportAudio.Instance?.PlayPickup();
            SetPaused(false, restorePlayer: false);
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("MainMenu");
        }

        public void QuitGame()
        {
            AirportAudio.Instance?.PlayDoorLocked();
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void SetPaused(bool paused, bool restorePlayer = true)
        {
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            if (panelRoot != null) panelRoot.SetActive(paused);

            var player = FindPlayer();
            if (paused)
            {
                EnsureEventSystem();
                prevCursorLocked = Cursor.lockState == CursorLockMode.Locked;
                if (sceneSubtitle != null)
                    sceneSubtitle.text = FriendlySceneName(SceneManager.GetActiveScene().name);
                if (player != null) player.ControlsActive = false;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                AirportAudio.Instance?.PlayFlashlight();
            }
            else if (restorePlayer && player != null)
            {
                bool modalOpen = (CairoDirector.Instance != null && CairoDirector.Instance.IsModalOpen) ||
                                 (NightAirportDirector.Instance != null && NightAirportDirector.Instance.IsModalOpen);
                bool running = (CairoDirector.Instance != null && CairoDirector.Instance.IsRunning) ||
                               (NightAirportDirector.Instance != null && NightAirportDirector.Instance.IsRunning) ||
                               (FrankfurtDirector.Instance != null && FrankfurtDirector.Instance.IsRunning);
                bool hidden = NightAirportDirector.Instance != null && NightAirportDirector.Instance.IsPlayerHidden;
                player.ControlsActive = running && !modalOpen && !hidden;
                bool relock = running && !modalOpen && (prevCursorLocked || true);
                player.SetCursorLocked(relock);
            }
        }

        private static string FriendlySceneName(string raw) => raw switch
        {
            "Level1_FrankfurtFP" => "DAY 1  •  FRANKFURT LAYOVER",
            "Level2_FrankfurtNight" => "3:00 AM  •  FRANKFURT AIRPORT",
            "Level3_CairoReunion" => "DAY 2  •  CAIRO & GIZA",
            _ => raw.ToUpperInvariant()
        };

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        private void BuildUI()
        {
            var cvGo = new GameObject("PauseMenuCanvas");
            cvGo.transform.SetParent(transform, false);
            pauseCanvas = cvGo.AddComponent<Canvas>();
            pauseCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            pauseCanvas.sortingOrder = 1000;
            var scaler = cvGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            cvGo.AddComponent<GraphicRaycaster>();

            panelRoot = new GameObject("PauseBackdrop", typeof(RectTransform), typeof(Image));
            panelRoot.transform.SetParent(cvGo.transform, false);
            var bRt = panelRoot.GetComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero; bRt.anchorMax = Vector2.one; bRt.sizeDelta = Vector2.zero;
            panelRoot.GetComponent<Image>().color = new Color(0.05f, 0.07f, 0.11f, 0.78f);

            var card = new GameObject("PauseCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(panelRoot.transform, false);
            var cRt = card.GetComponent<RectTransform>();
            cRt.sizeDelta = new Vector2(440f, 430f);
            cRt.anchoredPosition = Vector2.zero;
            card.GetComponent<Image>().color = new Color(0.11f, 0.15f, 0.21f, 0.96f);

            var accent = new GameObject("TopAccent", typeof(RectTransform), typeof(Image));
            accent.transform.SetParent(card.transform, false);
            var aRt = accent.GetComponent<RectTransform>();
            aRt.anchorMin = new Vector2(0f, 1f); aRt.anchorMax = new Vector2(1f, 1f);
            aRt.pivot = new Vector2(0.5f, 1f);
            aRt.sizeDelta = new Vector2(0f, 6f);
            accent.GetComponent<Image>().color = Palette.AccentGold;

            CreateText(card.transform, "Title", "PAUSED", 40f, Palette.AccentGold, new Vector2(0f, 148f), new Vector2(380f, 54f));
            sceneSubtitle = CreateText(card.transform, "Subtitle", "DAY 2  •  CAIRO & GIZA", 16f, Palette.MutedText, new Vector2(0f, 108f), new Vector2(380f, 30f));

            CreateButton(card.transform, "ResumeBtn", "RESUME  [ESC]", new Vector2(0f, 46f), Palette.PropTeal, Color.white, Resume);
            CreateButton(card.transform, "RestartBtn", "RESTART LEVEL", new Vector2(0f, -18f), Palette.PanelDark, Palette.LightText, RestartLevel);
            CreateButton(card.transform, "MenuBtn", "BACK TO MAIN MENU", new Vector2(0f, -82f), Palette.PanelDark, Palette.LightText, BackToMainMenu);
            CreateButton(card.transform, "QuitBtn", "QUIT", new Vector2(0f, -146f), new Color(0.45f, 0.15f, 0.15f, 1f), Color.white, QuitGame);

            panelRoot.SetActive(false);
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, string text, float size, Color color, Vector2 pos, Vector2 sz)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = sz;
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 pos, Color bg, Color fg, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(320f, 48f);
            var img = go.GetComponent<Image>();
            img.color = bg;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = Color.Lerp(bg, Color.white, 0.18f);
            colors.pressedColor = Color.Lerp(bg, Color.black, 0.18f);
            btn.colors = colors;
            btn.onClick.AddListener(onClick);

            CreateText(go.transform, "Label", label, 18f, fg, Vector2.zero, new Vector2(300f, 42f));
            return btn;
        }
    }
}
