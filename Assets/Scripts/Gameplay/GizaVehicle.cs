using UnityEngine;
using UnityEngine.InputSystem;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    public enum GizaVehicleKind { Camel, CairoTaxi }

    /// <summary>
    /// Rideable Desert Camel or drivable Cairo Taxi with a smooth THIRD-PERSON CHASE CAMERA!
    /// Press [E] to mount/exit, WASD to steer, Shift to gallop/boost, [H] to honk!
    /// Roams the ENTIRE 520m Giza district right up to the Sphinx & Great Pyramid!
    /// </summary>
    public class GizaVehicle : MonoBehaviour
    {
        public GizaVehicleKind vehicleKind = GizaVehicleKind.CairoTaxi;
        public float maxSpeed = 22f;
        public float turnSpeed = 92f;
        public float mountHeight = 1.95f;
        public float interactRadius = 5.0f;
        public Transform headOrBodyBob;

        public bool IsRidden { get; private set; }

        private InputAction moveKey;
        private InputAction sprintKey;
        private InputAction eKey;
        private InputAction honkKey;
        private float currentSpeed;
        private float bobPhase;
        private float cd;
        private float baseBobY;

        private Transform camTr;
        private Vector3 savedCamLocalPos;
        private Quaternion savedCamLocalRot;
        private bool savedCamState;

        private GameObject tagObj;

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
            honkKey = new InputAction($"VehHorn_{name}", InputActionType.Button, "<Keyboard>/h");
            if (headOrBodyBob != null) baseBobY = headOrBodyBob.localPosition.y;
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == "CamelTag" || t.name == "TaxiTag") { tagObj = t.gameObject; break; }
        }

        private void OnEnable() { moveKey?.Enable(); sprintKey?.Enable(); eKey?.Enable(); honkKey?.Enable(); }
        private void OnDisable() { moveKey?.Disable(); sprintKey?.Disable(); eKey?.Disable(); honkKey?.Disable(); }
        private void OnDestroy() { moveKey?.Dispose(); sprintKey?.Dispose(); eKey?.Dispose(); honkKey?.Dispose(); }

        public void SetRidden(bool ride)
        {
            var dir = CairoDirector.Instance;
            if (dir == null || dir.player == null) return;

            IsRidden = ride;
            if (tagObj != null) tagObj.SetActive(!ride);
            currentSpeed = 0f;
            cd = 0.45f;
            camTr = dir.playerCamera != null ? dir.playerCamera.transform : (Camera.main != null ? Camera.main.transform : null);

            if (ride)
            {
                dir.SetRidingVehicle(this);
                dir.player.ControlsActive = false;
                var inv = dir.player.GetComponent<CairoSnackInventory>();
                if (inv != null) inv.Select(0); // clear viewmodels so 3rd-person view is spotless!

                if (camTr != null && !savedCamState)
                {
                    savedCamLocalPos = camTr.localPosition;
                    savedCamLocalRot = camTr.localRotation;
                    savedCamState = true;
                }

                AirportAudio.Instance?.PlayDoorOpen();
                string msg = vehicleKind == GizaVehicleKind.Camel
                    ? "RIDING CAMEL (3RD PERSON)! [WASD] • [SHIFT] GALLOP • [H] SHOUT • [E] DISMOUNT"
                    : "DRIVING CAIRO TAXI (3RD PERSON)! [WASD] • [SHIFT] BOOST • [H] HORN • [E] EXIT";
                dir.ShowBanner(msg, Palette.AccentGold);
                dir.ShowChat(vehicleKind == GizaVehicleKind.Camel ? "CAMEL HANDLER" : "TAXI DRIVER",
                    vehicleKind == GizaVehicleKind.Camel ? "faster than walking to the Pyramids my friend!" : "NO METER! DRIVE STRAIGHT TO THE SPHINX!",
                    Palette.PropTealLight);
                SnapChaseCamera();
            }
            else
            {
                dir.SetRidingVehicle(null);
                if (camTr != null && savedCamState)
                {
                    camTr.localPosition = savedCamLocalPos;
                    camTr.localRotation = savedCamLocalRot;
                    savedCamState = false;
                }
                Vector3 dismount = transform.position + transform.right * 3.0f;
                dismount.y = 0.20f;
                dir.player.TeleportTo(dismount);
                dir.player.ControlsActive = true;
                AirportAudio.Instance?.PlayDoorOpen();
            }
        }

        private void SnapChaseCamera()
        {
            if (camTr == null) return;
            bool isCamel = vehicleKind == GizaVehicleKind.Camel;
            float dist = isCamel ? 7.2f : 7.8f;
            float height = isCamel ? 4.8f : 3.6f;
            Vector3 desired = transform.position - transform.forward * dist + Vector3.up * height;
            Vector3 lookAt = transform.position + Vector3.up * (isCamel ? 2.2f : 1.3f) + transform.forward * 2.5f;
            camTr.position = desired;
            camTr.LookAt(lookAt);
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
                    eKey.WasPressedThisFrame() && dir.TryConsumeInteract())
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

            if (honkKey != null && honkKey.WasPressedThisFrame())
            {
                AirportAudio.Instance?.PlayBonk();
                dir.ShowBanner(vehicleKind == GizaVehicleKind.Camel ? "CAMEL: GRRRAAAH!" : "BEEP BEEP! CAIRO HORN!", Palette.AccentGold);
                foreach (var h in FindObjectsByType<CairoHustlerAI>())
                    if (Vector3.Distance(h.transform.position, transform.position) <= 16f)
                        h.RepelFrom(transform.position, 4.0f);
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

            // Full 520m Giza exploration bounds (all the way from Star View Inn to the Great Pyramid!)
            Vector3 next = transform.position + transform.forward * (currentSpeed * Time.deltaTime);
            next.x = Mathf.Clamp(next.x, -140f, 140f);
            next.z = Mathf.Clamp(next.z, -24f, 232f);
            next.y = 0.04f;
            transform.position = next;

            // Ramming street hustlers triggers zero-stretch ragdoll tumbling!
            if (Mathf.Abs(currentSpeed) > 4.2f)
            {
                foreach (var rt in FindObjectsByType<RagdollTrigger>())
                {
                    if (rt == null || rt.IsRagdolled) continue;
                    Vector3 diff = rt.transform.position - transform.position;
                    diff.y = 0f;
                    if (diff.magnitude < 2.9f)
                    {
                        Vector3 launch = transform.forward * Mathf.Clamp(Mathf.Abs(currentSpeed) * 0.7f, 6f, 14f) + Vector3.up * 5.2f;
                        rt.LaunchRagdoll(launch, 6.0f);
                        FriendsPatienceHUD.Instance?.AddPatience(4f, "Road rage bonus lol");
                        dir.ShowBanner("RAGDOLL BONK!!", Palette.AccentGold);
                        dir.ShowChat("HUSTLER", "WHOA BRO WATCH THE ROAD!!", Palette.HazardOrange);
                    }
                }
            }

            float speedNorm = Mathf.Clamp01(Mathf.Abs(currentSpeed) / Mathf.Max(1f, maxSpeed));
            if (speedNorm > 0.05f) bobPhase += Time.deltaTime * (vehicleKind == GizaVehicleKind.Camel ? 9.5f : 14f) * speedNorm;
            float bobY = Mathf.Sin(bobPhase) * (vehicleKind == GizaVehicleKind.Camel ? 0.14f : 0.03f) * speedNorm;
            if (headOrBodyBob != null)
            {
                var lp = headOrBodyBob.localPosition;
                lp.y = baseBobY + bobY;
                headOrBodyBob.localPosition = lp;
            }

            // Keep player root synced at vehicle XZ so minimap, zones & checkpoints track cleanly!
            dir.player.TeleportTo(transform.position + Vector3.up * 0.25f);
            dir.player.transform.rotation = transform.rotation;
        }

        private void LateUpdate()
        {
            if (!IsRidden || camTr == null) return;
            bool isCamel = vehicleKind == GizaVehicleKind.Camel;
            float dist = isCamel ? 7.2f : 7.8f;
            float height = isCamel ? 4.8f : 3.6f;
            Vector3 desired = transform.position - transform.forward * dist + Vector3.up * height;
            Vector3 lookAt = transform.position + Vector3.up * (isCamel ? 2.2f : 1.3f) + transform.forward * 2.6f;
            camTr.position = Vector3.Lerp(camTr.position, desired, Time.deltaTime * 10f);
            camTr.rotation = Quaternion.Slerp(camTr.rotation, Quaternion.LookRotation(lookAt - camTr.position), Time.deltaTime * 10f);
        }
    }
}
