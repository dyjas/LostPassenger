using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LostPassenger.FP
{
    /// <summary>
    /// Clean title screen & level-select launcher for Lost Passenger with selectable Peter skin (all 4 skins!).
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        public Button level1Button;
        public Button level2Button;
        public Button level3Button;
        public Button quitButton;
        public Button prevSkinButton;
        public Button nextSkinButton;
        public TextMeshProUGUI skinLabelText;
        public PeterSkinApplierLP previewPeter;
        public Transform showcasePivot;
        public float showcaseSpinSpeed = 14f;

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (level1Button != null)
                level1Button.onClick.AddListener(() => SceneManager.LoadScene("Level1_FrankfurtFP"));
            if (level2Button != null)
                level2Button.onClick.AddListener(() => SceneManager.LoadScene("Level2_FrankfurtNight"));
            if (level3Button != null)
                level3Button.onClick.AddListener(() => SceneManager.LoadScene("Level3_CairoReunion"));
            if (quitButton != null)
                quitButton.onClick.AddListener(() =>
                {
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                });

            if (prevSkinButton != null) prevSkinButton.onClick.AddListener(() => CycleSkin(-1));
            if (nextSkinButton != null) nextSkinButton.onClick.AddListener(() => CycleSkin(+1));
            RefreshSkinUI();
        }

        private void CycleSkin(int delta)
        {
            int idx = ((int)PeterSkinApplierLP.SavedSkin + delta + 4) % 4;
            PeterSkinApplierLP.SavedSkin = (PeterSkinVariant)idx;
            RefreshSkinUI();
        }

        private void RefreshSkinUI()
        {
            var cur = PeterSkinApplierLP.SavedSkin;
            if (skinLabelText != null)
                skinLabelText.text = $"PETER SKIN:  {PeterSkinApplierLP.GetDisplayName(cur)}  ({(int)cur + 1}/4)";
            if (previewPeter != null)
                previewPeter.Apply(cur);
        }

        private void Update()
        {
            if (showcasePivot != null)
                showcasePivot.Rotate(Vector3.up, showcaseSpinSpeed * Time.unscaledDeltaTime);
        }
    }
}
