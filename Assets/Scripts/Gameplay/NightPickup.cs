using UnityEngine;

namespace LostPassenger.FP
{
    public enum NightKeyItem
    {
        WeaponBottle,
        ChargerCable,
        RedKeycard,
        LostBag,
        EnergySnack
    }

    /// <summary>
    /// Resident Evil-style glowing pickup item inside dark Frankfurt Airport at 3:00 AM.
    /// Walk near it (or press E) to grab!
    /// </summary>
    public class NightPickup : MonoBehaviour
    {
        public NightKeyItem kind;
        public string label = "ITEM";
        public float grabRadius = 2.6f;

        private Vector3 basePos;
        private bool taken;

        private void Awake()
        {
            basePos = transform.position;
        }

        private void Update()
        {
            if (taken) return;
            transform.position = basePos + new Vector3(0f, Mathf.Sin(Time.time * 3.0f) * 0.14f, 0f);
            transform.Rotate(Vector3.up, 48f * Time.deltaTime);

            var dir = NightAirportDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.player == null) return;

            if (Vector3.Distance(dir.player.transform.position, transform.position) <= grabRadius)
            {
                taken = true;
                AirportAudio.Instance?.PlayPickup();
                dir.OnPickupCollected(kind, label);
                Destroy(gameObject);
            }
        }
    }
}
