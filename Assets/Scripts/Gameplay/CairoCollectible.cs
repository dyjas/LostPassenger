using UnityEngine;

namespace LostPassenger.FP
{
    /// <summary>
    /// Open-world Giza exploration collectible (grounded trip receipts, USD bill stack,
    /// 2 Zilla souvenir coin, Siri's phone text, sparkling water bottle).
    /// Rewards players who explore Star View Inn, Bazaar alleys, and the Plateau!
    /// </summary>
    public class CairoCollectible : MonoBehaviour
    {
        public string itemName = "TRIP MEMORY";
        public string chatLine = "found something weird from the trip!";
        public int bonusDollars = 5;
        public float grabRadius = 2.8f;

        private Transform beaconRing;
        private Vector3 baseRingScale = Vector3.one;
        private bool collected;

        private void Awake()
        {
            var ring = transform.Find("BeaconRing");
            if (ring != null)
            {
                beaconRing = ring;
                baseRingScale = ring.localScale;
            }
        }

        private void Update()
        {
            if (collected) return;
            if (beaconRing != null)
            {
                float s = 1f + Mathf.Sin(Time.time * 3.0f) * 0.08f;
                beaconRing.localScale = new Vector3(baseRingScale.x * s, baseRingScale.y, baseRingScale.z * s);
            }

            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsModalOpen || PauseMenuController.IsPaused || dir.player == null) return;

            if (Vector3.Distance(dir.player.transform.position, transform.position) <= grabRadius)
            {
                collected = true;
                AirportAudio.Instance?.PlayPickup();
                dir.CollectMemory(itemName, chatLine, bonusDollars);
                Destroy(gameObject);
            }
        }
    }
}
