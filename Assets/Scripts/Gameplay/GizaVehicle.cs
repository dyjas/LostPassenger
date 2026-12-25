using UnityEngine;
using UnityEngine.InputSystem;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    public enum GizaVehicleKind { Camel, CairoTaxi }

    /// <summary>
    /// Rideable Desert Camel or drivable black-and-white Cairo Taxi!
    /// Press [E] close by to mount/drive, WASD to steer, Shift for turbo gallop/boost,
    /// and [E] again to dismount safely beside the vehicle. Protects against street hustlers!
    /// </summary>
    public class GizaVehicle : MonoBehaviour
    {
        public GizaVehicleKind vehicleKind = GizaVehicleKind.CairoTaxi;
        public float maxSpeed = 21f;
        public float turnSpeed = 92f;
        public float mountHeight = 1.95f;
        public float interactRadius = 4.6f;
        public Transform headOrBodyBob;

        public bool IsRidden { get; private set; }

        private InputAction moveKey;
        private InputAction sprintKey;
        private InputAction eKey;
        private float currentSpeed;
        private float bobPhase;
        private float cd;
        private float baseBobY;

        private void Awake()
        {
            moveKey = new InputAction($"VehMove_{name}", InputActionType.Value);
            var wasd = moveKey.AddCompositeBinding("2DVector");
            wasd.With("Up", "<Keyboard>/w");
            wasd.With("Down", "<Keyboard>/s");
            wasd.With("Left", "<Keyboard>/a");
            wasd.With("Right", "<Keyboard>/d");
            sprintKey = new InputAction($"VehBoost_{name}", InputActionType.Button, "<Keyboard>/leftShift");
            eKey = new InputAction($"VehE_{name}", InputActionType.Button, "<Keyboard>/e");
            if (headOrBodyBob != null) baseBobY = headOrBodyBob.localPosition.y;
        }

        private void OnEnable() { moveKey?.Enable(); sprintKey?.Enable(); eKey?.Enable(); }
        private void OnDisable() { moveKey?.Disable(); sprintKey?.Disable(); eKey?.Disable(); }
        private void OnDestroy() { moveKey?.Dispose(); sprintKey?.Dispose(); eKey?.Dispose(); }

        public void SetRidden(bool ride)
        {
            var dir = CairoDirector.Instance;
            if (dir == null || dir.player == null) return;

            IsRidden = ride;
            currentSpeed = 0f;
            cd = 0.45f;
            if (ride)
            {
                dir.SetRidingVehicle(this);
                dir.player.ControlsActive = false;
                AirportAudio.Instance?.PlayDoorOpen();
                string msg = vehicleKind == GizaVehicleKind.Camel
                    ? "RIDING CAMEL! [WASD] STEER  •  [SHIFT] GALLOP  •  [E] DISMOUNT"
                    : "DRIVING CAIRO TAXI! [WASD] DRIVE  •  [SHIFT] BOOST  •  [E] EXIT";
                dir.ShowBanner(msg, Palette.AccentGold);
                dir.ShowChat(vehicleKind == GizaVehicleKind.Camel ? "CAMEL HANDLER" : "TAXI DRIVER",
                    vehicleKind == GizaVehicleKind.Camel ? "careful bro, faster than walking to the Pyramids!" : "NO METER! DRIVE LIKE A CAIRO LEGEND!",
                    Palette.PropTealLight);
            }
            else
            {
                dir.SetRidingVehicle(null);
                Vector3 dismount = transform.position + transform.right * 2.6f;
                dismount.y = 0.15f;
                dir.player.TeleportTo(dismount);
                dir.player.ControlsActive = true;
                AirportAudio.Instance?.PlayDoorOpen();
            }
        }

        private void Update()
        {
            if (cd > 0f) cd -= Time.deltaTime;
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsModalOpen || dir.player == null) return;

            if (!IsRidden)
            {
                if (dir.ActiveVehicle == null && cd <= 0f &&
                    Vector3.Distance(dir.player.transform.position, transform.position) <= interactRadius &&
                    eKey.WasPressedThisFrame())
                {
                    SetRidden(true);
                }
                return;
            }

            if (cd <= 0f && eKey.WasPressedThisFrame())
            {
                SetRidden(false);
                return;
            }

            Vector2 inp = moveKey.ReadValue<Vector2>();
            bool boost = sprintKey.IsPressed();
            float targetSpd = inp.y * maxSpeed * (boost ? 1.35f : 1f);
            currentSpeed = Mathf.Lerp(currentSpeed, targetSpd, Time.deltaTime * 4.5f);

            if (Mathf.Abs(currentSpeed) > 0.35f)
            {
                float dirSign = currentSpeed >= 0f ? 1f : -1f;
                transform.Rotate(Vector3.up, inp.x * turnSpeed * dirSign * Time.deltaTime);
            }

            Vector3 next = transform.position + transform.forward * (currentSpeed * Time.deltaTime);
            next.x = Mathf.Clamp(next.x, -92f, 92f);
            next.z = Mathf.Clamp(next.z, -8f, 128f);
            next.y = 0.04f;
            transform.position = next;

            // Ramming street hustlers in a speeding Taxi or galloping Camel sends them into full RAGDOLL physics!
            if (Mathf.Abs(currentSpeed) > 4.2f)
            {
                var hustlers = FindObjectsByType<RagdollTrigger>();
                foreach (var rt in hustlers)
                {
                    if (rt == null || rt.IsRagdolled) continue;
                    Vector3 diff = rt.transform.position - transform.position;
                    diff.y = 0f;
                    if (diff.magnitude < 2.8f)
                    {
                        Vector3 launch = transform.forward * Mathf.Clamp(Mathf.Abs(currentSpeed) * 0.7f, 6f, 15f) + Vector3.up * 6.5f;
                        rt.LaunchRagdoll(launch, 6.5f);
                        dir.ShowBanner("RAGDOLL BONK!!", Palette.AccentGold);
                        dir.ShowChat("HUSTLER", "WHOA BRO WATCH THE TAXI!! MY SPINE!!", Palette.HazardOrange);
                    }
                }
            }

            // Tactile camera ride bob & forward steering view!
            float speedNorm = Mathf.Clamp01(Mathf.Abs(currentSpeed) / Mathf.Max(1f, maxSpeed));
            if (speedNorm > 0.05f) bobPhase += Time.deltaTime * (vehicleKind == GizaVehicleKind.Camel ? 9.5f : 14f) * speedNorm;
            float bobY = Mathf.Sin(bobPhase) * (vehicleKind == GizaVehicleKind.Camel ? 0.14f : 0.03f) * speedNorm;

            if (headOrBodyBob != null)
            {
                var lp = headOrBodyBob.localPosition;
                lp.y = baseBobY + bobY;
                headOrBodyBob.localPosition = lp;
            }

            Vector3 eyePos = transform.position + Vector3.up * (mountHeight + bobY) - transform.forward * (vehicleKind == GizaVehicleKind.CairoTaxi ? 0.2f : 0.0f);
            dir.player.TeleportTo(eyePos - Vector3.up * 1.45f);
            dir.player.transform.rotation = transform.rotation;
        }
    }
}
