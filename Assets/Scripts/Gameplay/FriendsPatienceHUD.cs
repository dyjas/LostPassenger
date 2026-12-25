using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LostPassenger.FP
{
    /// <summary>
    /// Live "RV There Yet"-style Friends' Patience Meter (Casper & Mate)!
    /// Scams & bad decisions drain patience; delivering loot, grabbing Schweppes/Lay's,
    /// taking trip photos, or ragdolling hustlers restores it!
    /// </summary>
    public class FriendsPatienceHUD : MonoBehaviour
    {
        public static FriendsPatienceHUD Instance { get; private set; }

        [Range(0f, 100f)] public float patience = 85f;
        public Image fillBar;
        public TextMeshProUGUI labelText;

        private void Awake()
        {
            Instance = this;
        }

        public void AddPatience(float delta, string reason = null)
        {
            patience = Mathf.Clamp(patience + delta, 0f, 100f);
            Refresh();
            if (!string.IsNullOrEmpty(reason) && CairoDirector.Instance != null)
            {
                string sign = delta >= 0 ? "+" : "";
                Color col = delta >= 0 ? new Color(0.32f, 0.90f, 0.56f) : new Color(0.95f, 0.36f, 0.32f);
                CairoDirector.Instance.ShowChat("SQUAD PATIENCE", $"{reason} ({sign}{delta:0}%)", col);
            }
        }

        private void Start() => Refresh();

        private void Refresh()
        {
            if (fillBar != null)
            {
                fillBar.fillAmount = patience / 100f;
                fillBar.color = patience > 60f
                    ? new Color(0.24f, 0.84f, 0.48f)
                    : (patience > 30f ? new Color(0.95f, 0.72f, 0.22f) : new Color(0.94f, 0.28f, 0.25f));
            }
            if (labelText != null)
            {
                string mood = patience > 75f ? "VIBING" : (patience > 45f ? "ANNOYED" : (patience > 20f ? "PISSED" : "LEAVING U"));
                labelText.text = $"PATIENCE {patience:0}%  •  {mood}";
            }
        }
    }
}
