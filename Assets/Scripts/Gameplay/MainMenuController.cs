using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LostPassenger.FP
{
    /// <summary>
    /// Clean title screen & level-select prototype launcher for Lost Passenger.
    /// Lets players jump straight into Level 1 (Frankfurt Sprint) or Level 2 (3AM Night Airport).
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        public Button level1Button;
        public Button level2Button;
        public Button level3Button;
        public Button quitButton;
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
        }

        private void Update()
        {
            if (showcasePivot != null)
                showcasePivot.Rotate(Vector3.up, showcaseSpinSpeed * Time.unscaledDeltaTime);
        }
    }
}
