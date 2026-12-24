using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// Sweeping airport CCTV camera with real line-of-sight detection and volumetric cone.
    /// Triggers a room-wide alarm that swarms nearby guards toward your position unless
    /// you sneak past it or flip the CCTV Breaker inside the Server Room!
    /// </summary>
    public class SecurityCamera : MonoBehaviour
    {
        public Transform pivot;
        public Light coneLight;
        public GameObject volumetricCone;
        public Renderer indicatorRenderer;
        public Material offlineMat;

        public float sweepAngle = 38f;
        public float sweepSpeed = 1.05f;
        public float detectRange = 12.5f;
        public float detectHalfAngle = 24f;
        public float alarmRadius = 32f;

        public bool IsDisabled { get; private set; }

        private float baseYaw;
        private float alarmCooldown;
        private float phase;

        private void Awake()
        {
            if (pivot == null) pivot = transform;
            baseYaw = pivot.localEulerAngles.y;
            phase = Random.Range(0f, Mathf.PI * 2f);
        }

        public void DisableCamera()
        {
            IsDisabled = true;
            if (coneLight != null) coneLight.enabled = false;
            if (volumetricCone != null) volumetricCone.SetActive(false);
            if (indicatorRenderer != null && offlineMat != null) indicatorRenderer.sharedMaterial = offlineMat;
        }

        private void Update()
        {
            if (IsDisabled) return;

            phase += Time.deltaTime * sweepSpeed;
            float yaw = baseYaw + Mathf.Sin(phase) * sweepAngle;
            pivot.localRotation = Quaternion.Euler(22f, yaw, 0f);

            if (alarmCooldown > 0f) alarmCooldown -= Time.deltaTime;

            var dir = NightAirportDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsPlayerHidden || dir.player == null) return;

            Transform target = dir.player.transform;
            Vector3 eye = pivot.position;
            Vector3 dest = target.position + Vector3.up * (dir.player.IsCrouching ? 0.65f : 1.2f);
            Vector3 toTarget = dest - eye;
            float d = toTarget.magnitude;
            float effectiveRange = dir.player.IsCrouching ? detectRange * 0.72f : detectRange;

            if (d <= effectiveRange && Vector3.Angle(pivot.forward, toTarget.normalized) <= detectHalfAngle)
            {
                if (Physics.Raycast(eye, toTarget.normalized, out RaycastHit hit, d))
                {
                    if (hit.collider.transform != target && !hit.collider.transform.IsChildOf(target))
                        return;
                }

                if (alarmCooldown <= 0f)
                {
                    alarmCooldown = 6.5f;
                    dir.TriggerCameraAlarm(target.position, alarmRadius);
                }
            }
        }
    }
}
