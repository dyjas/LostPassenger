using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LostPassenger.FP
{
    /// <summary>
    /// Clean floating crosshair [E] interaction prompt for doors, key items & stations!
    /// Uses pure InputSystem action for E (no legacy Input calls).
    /// </summary>
    public class WorldPromptUI : MonoBehaviour
    {
        public Camera playerCamera;
        public GameObject promptRoot;
        public TextMeshProUGUI promptText;
        public float interactDistance = 4.6f;

        private InputAction interactKey;
        private InteractiveDoor hoveredDoor;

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

            hoveredDoor = null;
            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, interactDistance))
            {
                var door = hit.collider.GetComponentInParent<InteractiveDoor>();
                if (door != null)
                {
                    hoveredDoor = door;
                    if (promptRoot != null) promptRoot.SetActive(true);
                    if (promptText != null) promptText.text = door.PromptText;
                }
            }

            // Fallback proximity check so doors open reliably even when looking slightly above/below
            if (hoveredDoor == null)
            {
                var doors = FindObjectsByType<InteractiveDoor>();
                float best = 3.4f;
                foreach (var d in doors)
                {
                    float dist = Vector3.Distance(playerCamera.transform.position, d.transform.position);
                    if (dist < best)
                    {
                        best = dist;
                        hoveredDoor = d;
                    }
                }
                if (hoveredDoor != null)
                {
                    if (promptRoot != null) promptRoot.SetActive(true);
                    if (promptText != null) promptText.text = hoveredDoor.PromptText;
                }
                else if (promptRoot != null)
                {
                    promptRoot.SetActive(false);
                }
            }

            if (hoveredDoor != null && interactKey.WasPressedThisFrame())
            {
                hoveredDoor.Interact();
            }
        }
    }
}
