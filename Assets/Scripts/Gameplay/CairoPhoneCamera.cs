using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// First-person Trip Photo Camera ([C] hotkey, LMB snaps)!
    /// Shows a smartphone viewfinder, fires a white flash + shutter click, saves real PNGs
    /// to persistentDataPath/TripPhotos, and rewards +$4 USD for each unique Giza landmark photo!
    /// </summary>
    public class CairoPhoneCamera : MonoBehaviour
    {
        public Camera playerCamera;
        public GameObject viewfinderOverlay;
        public Image flashOverlay;
        public TextMeshProUGUI albumHudText;
        public TextMeshProUGUI subjectText;

        public bool IsCameraUp { get; private set; }
        public int UniquePhotosCount => snappedSubjects.Count;

        private readonly HashSet<string> snappedSubjects = new();
        private readonly (string objName, string label)[] targets =
        {
            ("GreatPyramid", "GREAT PYRAMID"),
            ("MiniSphinx", "MINI SPHINX"),
            ("KeffiyehSellerBoss", "KEFFIYEH SELLER"),
            ("PeterReunited", "PETER RUBCLUB"),
            ("CamelStables", "CAMEL STABLES"),
            ("RooftopPyramidBalcony", "ROOFTOP BALCONY")
        };

        private InputAction camToggleKey;
        private InputAction snapKey;
        private InputAction lowerKey;
        private float flashAlpha;
        private float snapCooldown;

        private void Awake()
        {
            camToggleKey = new InputAction("PhoneCamToggle", InputActionType.Button, "<Keyboard>/c");
            snapKey = new InputAction("PhoneCamSnap", InputActionType.Button, "<Mouse>/leftButton");
            lowerKey = new InputAction("PhoneCamLower", InputActionType.Button, "<Keyboard>/0");
        }

        private void OnEnable() { camToggleKey?.Enable(); snapKey?.Enable(); lowerKey?.Enable(); }
        private void OnDisable() { camToggleKey?.Disable(); snapKey?.Disable(); lowerKey?.Disable(); }
        private void OnDestroy() { camToggleKey?.Dispose(); snapKey?.Dispose(); lowerKey?.Dispose(); }

        public void SetCameraUp(bool up)
        {
            IsCameraUp = up;
            if (viewfinderOverlay != null) viewfinderOverlay.SetActive(up);
            if (up)
            {
                var inv = GetComponent<CairoSnackInventory>();
                if (inv != null) inv.Select(0);
            }
            RefreshUI();
        }

        private void RefreshUI()
        {
            if (albumHudText != null)
                albumHudText.text = $"[C] CAM  {UniquePhotosCount}/5";
        }

        private string DetectSubject()
        {
            if (playerCamera == null) return "";
            string best = "";
            float bestDot = 0.78f;
            Vector3 fwd = playerCamera.transform.forward;
            Vector3 origin = playerCamera.transform.position;

            foreach (var t in targets)
            {
                var go = GameObject.Find(t.objName);
                if (go == null) continue;
                Vector3 to = go.transform.position + Vector3.up * 2.0f - origin;
                float dist = to.magnitude;
                if (dist > 145f) continue;
                float dot = Vector3.Dot(fwd, to.normalized);
                if (dot > bestDot)
                {
                    bestDot = dot;
                    best = t.label;
                }
            }
            return best;
        }

        public void SnapPhoto()
        {
            var dir = CairoDirector.Instance;
            if (dir == null) return;
            snapCooldown = 0.7f;
            flashAlpha = 0.92f;
            AirportAudio.Instance?.PlayFlashlight();

            string folder = Path.Combine(Application.persistentDataPath, "TripPhotos");
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            string file = Path.Combine(folder, $"giza_{System.DateTime.Now:HHmmss}.png");
            ScreenCapture.CaptureScreenshot(file);

            string subj = DetectSubject();
            if (!string.IsNullOrEmpty(subj) && snappedSubjects.Add(subj))
            {
                dir.AddPhotoBonus(4, subj);
                RefreshUI();
            }
            else if (!string.IsNullOrEmpty(subj))
            {
                dir.ShowBanner($"SNAPPED {subj} (SAVED!)", Palette.PropTealLight);
            }
            else
            {
                dir.ShowBanner("PHOTO SAVED TO ALBUM!", Palette.AccentGold);
            }
        }

        private void Update()
        {
            if (flashOverlay != null && flashAlpha > 0.005f)
            {
                flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, Time.deltaTime * 3.4f);
                flashOverlay.color = new Color(1f, 0.98f, 0.92f, flashAlpha);
            }

            if (snapCooldown > 0f) snapCooldown -= Time.deltaTime;
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsModalOpen)
            {
                if (IsCameraUp) SetCameraUp(false);
                return;
            }

            if (camToggleKey.WasPressedThisFrame()) SetCameraUp(!IsCameraUp);
            if (lowerKey.WasPressedThisFrame() && IsCameraUp) SetCameraUp(false);

            if (!IsCameraUp) return;

            if (subjectText != null)
            {
                string s = DetectSubject();
                subjectText.text = string.IsNullOrEmpty(s)
                    ? "FRAME A LANDMARK  •  [LMB] SNAP"
                    : (snappedSubjects.Contains(s) ? $"IN FRAME: {s}  [ALREADY SAVED]" : $"NEW SHOT: {s} (+$4)  [LMB]");
            }

            if (snapKey.WasPressedThisFrame() && snapCooldown <= 0f && Cursor.lockState == CursorLockMode.Locked)
                SnapPhoto();
        }
    }
}
