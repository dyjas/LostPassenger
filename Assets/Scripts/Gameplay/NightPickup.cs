using UnityEngine;

namespace LostPassenger.FP
{
    public enum NightKeyItem
    {
        WeaponBottle,
        ChargerCable,
        RedKeycard,
        LostBag,
        Battery,
        EnergySnack,
        BlueKeycard,
        GreenKeycard,
        Fuse
    }

    /// <summary>
    /// Resident Evil-style glowing pickup item inside dark Frankfurt Airport at 3:00 AM.
    /// Includes a solid Physics.Raycast check so items CANNOT be grabbed through walls/locked doors!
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

            float dist = Vector3.Distance(dir.player.transform.position, transform.position);
            if (dist <= grabRadius)
            {
                // Anti-noclip check: no grabbing bags or keycards through walls or locked doors!
                Vector3 from = dir.player.transform.position + Vector3.up * 1.1f;
                Vector3 to = transform.position;
                if (Physics.Raycast(from, (to - from).normalized, out RaycastHit hit, dist - 0.1f))
                {
                    if (hit.collider.gameObject != gameObject && hit.collider.GetComponentInParent<FPPlayerController>() == null)
                        return;
                }
                taken = true;
                AirportAudio.Instance?.PlayPickup();
                dir.OnPickupCollected(kind, label);
                Destroy(gameObject);
            }
        }
    }
}
