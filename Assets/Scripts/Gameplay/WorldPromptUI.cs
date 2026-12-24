using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LostPassenger.FP
{
    /// <summary>
    /// Unified crosshair [E] interaction prompt for doors, clue notes, keypad safes,
    /// fuse/voltage power panels, and hiding lockers! Pure InputSystem action for E.
    /// </summary>
    public class WorldPromptUI : MonoBehaviour
    {
        public Camera playerCamera;
        public GameObject promptRoot;
        public TextMeshProUGUI promptText;
        public float interactDistance = 4.6f;

        private InputAction interactKey;
        private Action activeInteract;

        private void Awake()
        {
            interactKey = new InputAction("InteractE", InputActionType.Button, "<Keyboard>/e");
        }

        private void OnEnable() => interactKey?.Enable();
        private void OnDisable() => interactKey?.Disable();
        private void OnDestroy() => interactKey?.Dispose();

        private void Update()
        {
            var dir = NightAirportDirector.Instance;
            if (dir == null || !dir.IsRunning || playerCamera == null)
            {
                if (promptRoot != null) promptRoot.SetActive(false);
                return;
            }

            // While reading a note / keypad / power board, hide the world prompt!
            if (dir.IsModalOpen)
            {
                if (promptRoot != null) promptRoot.SetActive(false);
                return;
            }

            // While hidden inside a locker, [E] exits cleanly!
            if (dir.IsPlayerHidden && dir.CurrentLocker != null)
            {
                if (promptRoot != null) promptRoot.SetActive(true);
                if (promptText != null) promptText.text = "[E] EXIT LOCKER";
                if (interactKey.WasPressedThisFrame()) dir.CurrentLocker.Interact();
                return;
            }

            activeInteract = null;
            string label = null;

            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, interactDistance))
            {
                TryBindTarget(hit.collider.gameObject, ref label, ref activeInteract);
            }

            if (activeInteract == null)
            {
                float best = 3.5f;
                Vector3 pos = playerCamera.transform.position;

                foreach (var n in FindObjectsByType<ClueNote>())
                {
                    float d = Vector3.Distance(pos, n.transform.position);
                    if (d < best) { best = d; label = n.PromptText; activeInteract = n.Interact; }
                }
                foreach (var s in FindObjectsByType<KeypadSafe>())
                {
                    float d = Vector3.Distance(pos, s.transform.position);
                    if (d < best) { best = d; label = s.PromptText; activeInteract = s.Interact; }
                }
                foreach (var pp in FindObjectsByType<PowerPanel>())
                {
                    float d = Vector3.Distance(pos, pp.transform.position);
                    if (d < best) { best = d; label = pp.PromptText; activeInteract = pp.Interact; }
                }
                foreach (var l in FindObjectsByType<HidingLocker>())
                {
                    float d = Vector3.Distance(pos, l.transform.position);
                    if (d < best) { best = d; label = l.PromptText; activeInteract = l.Interact; }
                }
                foreach (var dr in FindObjectsByType<InteractiveDoor>())
                {
                    float d = Vector3.Distance(pos, dr.transform.position);
                    if (d < best) { best = d; label = dr.PromptText; activeInteract = dr.Interact; }
                }
            }

            if (activeInteract != null && !string.IsNullOrEmpty(label))
            {
                if (promptRoot != null) promptRoot.SetActive(true);
                if (promptText != null) promptText.text = label;
                if (interactKey.WasPressedThisFrame()) activeInteract.Invoke();
            }
            else if (promptRoot != null)
            {
                promptRoot.SetActive(false);
            }
        }

        private static void TryBindTarget(GameObject go, ref string label, ref Action action)
        {
            var note = go.GetComponentInParent<ClueNote>();
            if (note != null) { label = note.PromptText; action = note.Interact; return; }

            var safe = go.GetComponentInParent<KeypadSafe>();
            if (safe != null) { label = safe.PromptText; action = safe.Interact; return; }

            var pp = go.GetComponentInParent<PowerPanel>();
            if (pp != null) { label = pp.PromptText; action = pp.Interact; return; }

            var locker = go.GetComponentInParent<HidingLocker>();
            if (locker != null) { label = locker.PromptText; action = locker.Interact; return; }

            var door = go.GetComponentInParent<InteractiveDoor>();
            if (door != null) { label = door.PromptText; action = door.Interact; }
        }
    }
}
