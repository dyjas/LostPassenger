using UnityEngine;

namespace LostPassenger.FP
{
    /// <summary>
    /// Open-world Giza exploration collectible (old trip receipts, Poland cigar, Siri wishlist,
    /// Egyptian cash note!). Rewards players who explore the hotel, alleys, and camel stables!
    /// </summary>
    public class CairoCollectible : MonoBehaviour
    {
        public string itemName = "TRIP MEMORY";
        public string chatLine = "found something weird from the trip!";
        public int bonusDollars = 5;
        public float grabRadius = 2.6f;

        private Vector3 basePos;
        private bool collected;

        private void Awake()
        {
            basePos = transform.position;
        }

        private void Update()
        {
            if (collected) return;
            transform.position = basePos + new Vector3(0f, Mathf.Sin(Time.time * 2.8f) * 0.14f, 0f);
            transform.Rotate(Vector3.up, 52f * Time.deltaTime, Space.World);

            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsModalOpen || dir.player == null) return;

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
