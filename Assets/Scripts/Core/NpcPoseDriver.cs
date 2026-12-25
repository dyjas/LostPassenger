using UnityEngine;

namespace LostPassenger.FP
{
    /// <summary>
    /// Smoothly drives a rigged Quaternius GLB character's Animator between
    /// Idle, Walk, Run, and Wave states based on its real world movement speed.
    /// </summary>
    public class NpcPoseDriver : MonoBehaviour
    {
        public string defaultIdleState = "Idle";
        public bool periodicWave;
        public float walkThreshold = 0.25f;
        public float runThreshold = 4.6f;

        private Animator animator;
        private Vector3 lastPos;
        private string currentState = "";
        private float smoothSpeed;
        private float waveTimer;
        private float waveCooldown;

        private void Awake()
        {
            animator = GetComponentInChildren<Animator>();
            lastPos = transform.position;
            waveCooldown = Random.Range(4f, 10f);
        }

        private void Start()
        {
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                // Offset idle start phase randomly so a crowd never breathes in lockstep!
                animator.Play(defaultIdleState, 0, Random.value);
                currentState = defaultIdleState;
            }
        }

        private void Update()
        {
            if (animator == null || !animator.enabled || animator.runtimeAnimatorController == null)
                return;

            float dt = Time.deltaTime;
            if (dt <= 0.0001f) return;

            Vector3 delta = transform.position - lastPos;
            delta.y = 0f;
            float instSpeed = delta.magnitude / dt;
            lastPos = transform.position;

            smoothSpeed = Mathf.Lerp(smoothSpeed, instSpeed, Mathf.Clamp01(dt * 10f));

            string target = defaultIdleState;
            if (smoothSpeed >= runThreshold)
                target = "Run";
            else if (smoothSpeed >= walkThreshold)
                target = "Walk";
            else if (periodicWave)
            {
                if (waveTimer > 0f)
                {
                    waveTimer -= dt;
                    target = "Wave";
                }
                else
                {
                    waveCooldown -= dt;
                    if (waveCooldown <= 0f)
                    {
                        waveTimer = 2.0f;
                        waveCooldown = Random.Range(6f, 13f);
                        target = "Wave";
                    }
                }
            }

            if (target != currentState)
            {
                animator.CrossFadeInFixedTime(target, 0.20f, 0);
                currentState = target;
            }
        }
    }
}
