using UnityEngine;
using UnityEngine.InputSystem;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// R.E.P.O. x Lethal Company physics loot carry & yeet mechanic!
    /// Walk near a Suitcase, Golden Urn, Perfume Crate, or Schweppes Pack and press [G] to grab/drop.
    /// While carrying, press [LMB] to YEET it — bonking hustlers straight into jointed ragdolls!
    /// Deliver to the Cairo Pawn & Luggage Drop pad for USD + Squad Patience!
    /// </summary>
    public class GrabbableLoot : MonoBehaviour
    {
        public string lootLabel = "LUGGAGE SUITCASE";
        public int sellValue = 12;
        public bool isFriendBag;
        public int bonusSchweppes;
        public int bonusLays;
        public int bonusCoins;
        public float grabDistance = 3.6f;
        public float carryDistance = 1.9f;
        public float throwForce = 15f;
        public bool Delivered { get; private set; }

        public static GrabbableLoot CurrentlyHeld { get; private set; }

        private Rigidbody rb;
        private Camera cam;
        private InputAction grabAction;
        private InputAction throwAction;
        private bool isHeld;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            if (rb == null)
            {
                rb = gameObject.AddComponent<Rigidbody>();
                rb.mass = 3.5f;
                rb.linearDamping = 0.4f;
                rb.angularDamping = 0.4f;
            }
            grabAction = new InputAction("GrabLoot", binding: "<Keyboard>/g");
            throwAction = new InputAction("ThrowLoot", binding: "<Mouse>/leftButton");
            grabAction.Enable();
            throwAction.Enable();
        }

        private void OnDestroy()
        {
            if (CurrentlyHeld == this) CurrentlyHeld = null;
            grabAction?.Disable(); grabAction?.Dispose();
            throwAction?.Disable(); throwAction?.Dispose();
        }

        private void Update()
        {
            if (Delivered) return;
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsModalOpen) return;
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            if (isHeld)
            {
                Vector3 target = cam.transform.position + cam.transform.forward * carryDistance - Vector3.up * 0.35f;
                transform.position = Vector3.Lerp(transform.position, target, Mathf.Clamp01(Time.deltaTime * 16f));
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(cam.transform.forward, Vector3.up), Mathf.Clamp01(Time.deltaTime * 10f));

                if (grabAction.WasPressedThisFrame())
                {
                    Release(Vector3.zero);
                }
                else if (throwAction.WasPressedThisFrame())
                {
                    Release(cam.transform.forward * throwForce + Vector3.up * 2.5f);
                    AirportAudio.Instance?.PlayBonk();
                }
                return;
            }

            if (CurrentlyHeld != null) return;
            float dist = Vector3.Distance(cam.transform.position, transform.position);
            if (dist <= grabDistance && grabAction.WasPressedThisFrame())
            {
                // Make sure player is looking roughly at this loot
                Vector3 to = (transform.position - cam.transform.position).normalized;
                if (Vector3.Dot(cam.transform.forward, to) > 0.55f)
                {
                    isHeld = true;
                    CurrentlyHeld = this;
                    rb.isKinematic = true;
                    string hint = isFriendBag
                        ? $"CARRYING: {lootLabel} — BRING TO HOTEL ROOM 304 TO OPEN!"
                        : $"CARRYING: {lootLabel} (${sellValue}) — [G] DROP • [LMB] YEET!";
                    dir.ShowBanner(hint, new Color(0.98f, 0.80f, 0.28f));
                }
            }
        }

        private void Release(Vector3 velocity)
        {
            isHeld = false;
            if (CurrentlyHeld == this) CurrentlyHeld = null;
            rb.isKinematic = false;
            rb.linearVelocity = velocity;
            rb.angularVelocity = velocity.sqrMagnitude > 1f ? Random.insideUnitSphere * 8f : Vector3.zero;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (isHeld || Delivered) return;
            if (rb.linearVelocity.magnitude < 4.5f) return;

            var rag = collision.collider.GetComponentInParent<RagdollTrigger>();
            if (rag != null && !rag.IsRagdolled)
            {
                rag.LaunchRagdoll(rb.linearVelocity.normalized * 12f + Vector3.up * 4.5f, 7.5f);
                FriendsPatienceHUD.Instance?.AddPatience(+6f, "NICE YEET LOL!");
                CairoDirector.Instance?.ShowBanner("HEADSHOT!! HUSTLER RAGDOLLED!", new Color(1f, 0.78f, 0.22f));
            }
        }

        public void MarkDelivered()
        {
            if (Delivered) return;
            Delivered = true;
            if (isHeld)
            {
                isHeld = false;
                if (CurrentlyHeld == this) CurrentlyHeld = null;
            }
            gameObject.SetActive(false);
        }
    }
}
