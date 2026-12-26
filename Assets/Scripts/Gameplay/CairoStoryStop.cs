using UnityEngine;
using UnityEngine.InputSystem;

namespace LostPassenger.FP
{
    public enum CairoStopKind
    {
        CigShop,
        PerfumeStall,
        Restaurant,
        IceCreamParanoia,
        KeffiyehBoss
    }

    /// <summary>
    /// Interactive story stall in Level 3: Cairo Reunion.
    /// Shows a crisp [E] prompt when close and triggers the comedy choice modal!
    /// </summary>
    public class CairoStoryStop : MonoBehaviour
    {
        public CairoStopKind stopKind;
        public string promptLabel = "[E] TALK";
        public float interactRadius = 4.6f;
        public GameObject beaconRing;

        public bool Completed { get; private set; }
        private InputAction interactKey;

        private void Awake()
        {
            interactKey = new InputAction($"CairoStop_{name}", InputActionType.Button, "<Keyboard>/e");
        }

        private void OnEnable() => interactKey?.Enable();
        private void OnDisable() => interactKey?.Disable();
        private void OnDestroy() => interactKey?.Dispose();

        public void MarkCompleted()
        {
            Completed = true;
            if (beaconRing != null) beaconRing.SetActive(false);
        }

        private void Update()
        {
            if (Completed) return;
            if (beaconRing != null)
                beaconRing.transform.Rotate(Vector3.up, 55f * Time.deltaTime, Space.World);

            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsModalOpen || dir.player == null) return;

            float d = Vector3.Distance(dir.player.transform.position, transform.position);
            if (d <= interactRadius && interactKey.WasPressedThisFrame() && dir.TryConsumeInteract())
            {
                dir.OpenStopChoice(this);
            }
        }
    }
}
