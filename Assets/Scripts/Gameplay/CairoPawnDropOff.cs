using UnityEngine;

namespace LostPassenger.FP
{
    /// <summary>
    /// Cairo Pawn & Luggage Drop pad (Lethal Company / R.E.P.O. delivery loop!).
    /// Carry or toss any GrabbableLoot into the glowing zone for instant USD + Squad Patience!
    /// </summary>
    public class CairoPawnDropOff : MonoBehaviour
    {
        public float acceptRadius = 4.2f;
        public int totalDelivered { get; private set; }
        public int totalEarned { get; private set; }

        private void Update()
        {
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning) return;

            var loots = FindObjectsByType<GrabbableLoot>();
            foreach (var l in loots)
            {
                if (l == null || l.Delivered) continue;
                if (l.isFriendBag) continue; // Friend bags belong in Star View Inn Room 304!
                float d = Vector3.Distance(new Vector3(l.transform.position.x, 0f, l.transform.position.z),
                                           new Vector3(transform.position.x, 0f, transform.position.z));
                if (d <= acceptRadius)
                {
                    int val = l.sellValue;
                    string label = l.lootLabel;
                    l.MarkDelivered();
                    totalDelivered++;
                    totalEarned += val;
                    AirportAudio.Instance?.PlayCashRegister();
                    dir.AddPhotoBonus(val, $"PAWNED {label}");
                    FriendsPatienceHUD.Instance?.AddPatience(+10f, $"SOLD {label} +${val}");
                }
            }
        }
    }
}
