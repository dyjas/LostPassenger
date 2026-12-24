using UnityEngine;

namespace LostPassenger.FP
{
    /// <summary>
    /// Collectible suitcase for Level 1 (Frankfurt Last Call).
    /// Walks near it to grab your friend's lost bag and bring it to Gate B42!
    /// </summary>
    public class LuggagePickup : MonoBehaviour
    {
        public string ownerLabel = "FRIEND'S BAG";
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
            transform.Rotate(Vector3.up, 42f * Time.deltaTime);

            var dir = FrankfurtDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.player == null) return;

            if (Vector3.Distance(dir.player.transform.position, transform.position) <= grabRadius)
            {
                collected = true;
                dir.CollectBag(ownerLabel);
                Destroy(gameObject);
            }
        }
    }
}
