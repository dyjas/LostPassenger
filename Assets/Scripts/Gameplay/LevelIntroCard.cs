using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LostPassenger.FP
{
    /// <summary>
    /// Lightweight self-contained story bridge card that briefly fades in when a level starts
    /// so Kraków -> Frankfurt (Delayed) -> 3:00 AM Airport -> Day 2 Cairo all connect cleanly!
    /// </summary>
    public class LevelIntroCard : MonoBehaviour
    {
        public static void Show(string title, string subtitle, float holdSeconds = 2.6f)
        {
            var go = new GameObject("LevelIntroCardCanvas");
            var cv = go.AddComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay;
            cv.sortingOrder = 950;
            var sc = go.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1280f, 720f);

            var bg = new GameObject("BG", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(go.transform, false);
            var brt = bg.GetComponent<RectTransform>();
            brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.sizeDelta = Vector2.zero;
            var bImg = bg.GetComponent<Image>();
            bImg.color = new Color(0.04f, 0.05f, 0.08f, 0.94f);
            bImg.raycastTarget = false;

            var tGo = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            tGo.transform.SetParent(bg.transform, false);
            var tTxt = tGo.GetComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) tTxt.font = TMP_Settings.defaultFontAsset;
            tTxt.text = title;
            tTxt.fontSize = 36f;
            tTxt.color = new Color(0.98f, 0.80f, 0.28f, 1f);
            tTxt.alignment = TextAlignmentOptions.Center;
            tTxt.raycastTarget = false;
            tTxt.rectTransform.anchoredPosition = new Vector2(0f, 28f);
            tTxt.rectTransform.sizeDelta = new Vector2(1000f, 60f);

            var sGo = new GameObject("Sub", typeof(RectTransform), typeof(TextMeshProUGUI));
            sGo.transform.SetParent(bg.transform, false);
            var sTxt = sGo.GetComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) sTxt.font = TMP_Settings.defaultFontAsset;
            sTxt.text = subtitle;
            sTxt.fontSize = 20f;
            sTxt.color = new Color(0.90f, 0.93f, 0.96f, 1f);
            sTxt.alignment = TextAlignmentOptions.Center;
            sTxt.raycastTarget = false;
            sTxt.rectTransform.anchoredPosition = new Vector2(0f, -26f);
            sTxt.rectTransform.sizeDelta = new Vector2(960f, 60f);

            var card = go.AddComponent<LevelIntroCard>();
            card.StartCoroutine(card.FadeOutRoutine(bImg, tTxt, sTxt, holdSeconds));
        }

        private IEnumerator FadeOutRoutine(Image bg, TextMeshProUGUI title, TextMeshProUGUI sub, float hold)
        {
            yield return new WaitForSecondsRealtime(hold);
            float t = 0f;
            const float dur = 0.75f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float a = 1f - Mathf.Clamp01(t / dur);
                if (bg != null) bg.color = new Color(0.04f, 0.05f, 0.08f, a * 0.94f);
                if (title != null) title.color = new Color(0.98f, 0.80f, 0.28f, a);
                if (sub != null) sub.color = new Color(0.90f, 0.93f, 0.96f, a);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
