using UnityEngine;
using UnityEngine.InputSystem;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// Interactive Green Cairo Bus (Capital Transportation 122)!
    /// Press [E] near the bus on Hotel Blvd to ride to Downtown Cairo Center,
    /// and press [E] on the Downtown return bus to ride right back to Star View Inn!
    /// </summary>
    public class CairoBusStop : MonoBehaviour
    {
        public string routeLabel = "DOWNTOWN CAIRO CENTER";
        public string arrivalLine = "Welcome to Downtown Cairo! Check the Exchange Chest, Café & towers!";
        public Vector3 destinationPos = new Vector3(260f, 0.2f, 22f);
        public float destinationYaw = 0f;
        public float interactRadius = 6.5f;

        private InputAction eKey;
        private float cooldown;

        private void Awake()
        {
            eKey = new InputAction($"BusE_{gameObject.name}", InputActionType.Button, "<Keyboard>/e");
        }

        private void OnEnable() => eKey?.Enable();
        private void OnDisable() => eKey?.Disable();
        private void OnDestroy() => eKey?.Dispose();

        private void Update()
        {
            if (cooldown > 0f) cooldown -= Time.deltaTime;
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsModalOpen || dir.player == null || cooldown > 0f) return;
            if (dir.ActiveVehicle != null) return;

            if (Vector3.Distance(dir.player.transform.position, transform.position) <= interactRadius &&
                eKey.WasPressedThisFrame() && dir.TryConsumeInteract())
            {
                cooldown = 1.2f;
                BoardBus(dir);
            }
        }

        public void BoardBus(CairoDirector dir)
        {
            var cc = dir.player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            dir.player.transform.position = destinationPos;
            dir.player.transform.rotation = Quaternion.Euler(0f, destinationYaw, 0f);
            if (cc != null) cc.enabled = true;

            AirportAudio.Instance?.PlayCanClink();
            dir.ShowBanner($"CAPITAL BUS 122 → {routeLabel}!", Palette.AccentGold);
            dir.ShowChat("BUS DRIVER", arrivalLine, Palette.PropTealLight);
        }
    }
}
