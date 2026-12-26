using TMPro;
using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// Floating golden 3D light pillar beacon + top-center compass readout guiding the player
    /// straight to their ONE current Resident Evil objective across the 520m Giza map!
    /// </summary>
    public class CairoObjectiveWaypoint : MonoBehaviour
    {
        public GameObject beaconPillar;
        public TextMeshProUGUI compassText;

        private Transform cachedTarget;
        private string cachedLabel = "";
        private float cacheTimer;
        private float pulse;

        private Transform FindCurrentTarget(CairoDirector dir, out string label)
        {
            label = "";
            if (dir == null || dir.player == null) return null;
            Vector3 pp = dir.player.transform.position;
            var j = CairoJournal.Instance;

            Transform NearestNote(GizaNoteKind kind, string fallbackLabel, out string foundLabel)
            {
                GizaClueNote best = null;
                float bestD = float.MaxValue;
                foreach (var n in FindObjectsByType<GizaClueNote>())
                {
                    if (n.noteKind != kind) continue;
                    if (j != null && j.HasReadNote(n.name)) continue;
                    float d = Vector3.Distance(pp, n.transform.position);
                    if (d < bestD) { bestD = d; best = n; }
                }
                if (best != null) { foundLabel = best.title; return best.transform; }
                foundLabel = fallbackLabel;
                return null;
            }

            if (!dir.HasEgpPack)
            {
                if (j == null || j.VaultDigitsFoundCount() < 4)
                    return NearestNote(GizaNoteKind.VaultDigit, "VAULT NOTE", out label);
                label = "EXCHANGE VAULT";
                var v = GameObject.Find("ExchangeVault");
                return v != null ? v.transform : null;
            }

            if (!dir.HasSphinxMedallion)
            {
                if (j == null || j.RunesFoundCount() < 3)
                    return NearestNote(GizaNoteKind.SphinxOrder, "SPHINX TABLET", out label);
                label = "SPHINX PEDESTAL";
                var s = GameObject.Find("SphinxPedestal");
                return s != null ? s.transform : null;
            }

            if (dir.StopsDone < dir.totalStops)
            {
                string obj = !dir.CigDone ? "CigShop" :
                             (!dir.PerfumeDone ? "PerfumeShop" :
                             (!dir.DinnerDone ? "FancyRestaurant" : "IceCreamParlor"));
                label = !dir.CigDone ? "SUPA'S CIGS" :
                        (!dir.PerfumeDone ? "PERFUME SHOP" :
                        (!dir.DinnerDone ? "RESTAURANT" : "ICE CREAM"));
                var st = GameObject.Find(obj);
                return st != null ? st.transform : null;
            }

            label = "KEFFIYEH BOSS";
            var b = GameObject.Find("KeffiyehSellerBoss");
            return b != null ? b.transform : null;
        }

        private void Update()
        {
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.player == null)
            {
                if (beaconPillar != null) beaconPillar.SetActive(false);
                if (compassText != null) compassText.gameObject.SetActive(false);
                return;
            }

            cacheTimer -= Time.deltaTime;
            if (cacheTimer <= 0f || cachedTarget == null)
            {
                cacheTimer = 0.25f;
                cachedTarget = FindCurrentTarget(dir, out cachedLabel);
            }
            var target = cachedTarget;
            string lbl = cachedLabel;
            if (target == null)
            {
                if (beaconPillar != null) beaconPillar.SetActive(false);
                if (compassText != null) compassText.gameObject.SetActive(false);
                return;
            }

            pulse += Time.deltaTime * 2.5f;
            if (beaconPillar != null)
            {
                beaconPillar.SetActive(true);
                beaconPillar.transform.position = new Vector3(target.position.x, target.position.y + 18f, target.position.z);
                float s = 0.72f + Mathf.Sin(pulse) * 0.14f;
                beaconPillar.transform.localScale = new Vector3(s, 18f, s);
            }

            if (compassText != null)
            {
                compassText.gameObject.SetActive(true);
                Vector3 to = target.position - dir.player.transform.position;
                to.y = 0f;
                int dist = Mathf.RoundToInt(to.magnitude);
                float ang = Vector3.SignedAngle(dir.player.transform.forward, to.normalized, Vector3.up);
                string arrow = ang < -28f ? "◄" : (ang > 28f ? "►" : "▲");
                compassText.text = $"{arrow}  TARGET: {lbl}  •  {dist}m";
            }
        }
    }
}
