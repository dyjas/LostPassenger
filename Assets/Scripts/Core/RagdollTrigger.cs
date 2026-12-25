using System.Collections.Generic;
using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// Comedy-physics ragdoll component for Giza hustlers & NPCs!
    /// When hit by a speeding Cairo Taxi or shoved on foot ([F]), breaks the character's
    /// visual parts into tumbling physics Rigidbodies with colliders + spin impulse,
    /// then smoothly resets them upright a few seconds later so the town stays alive!
    /// </summary>
    public class RagdollTrigger : MonoBehaviour
    {
        public bool IsRagdolled { get; private set; }

        private struct PartState
        {
            public Transform tr;
            public Vector3 localPos;
            public Quaternion localRot;
            public Rigidbody rb;
            public Collider col;
            public bool hadCollider;
        }

        private readonly List<PartState> parts = new();
        private Vector3 startWorldPos;
        private Quaternion startWorldRot;
        private float recoverTimer;
        private MonoBehaviour aiScript;

        private void Awake()
        {
            startWorldPos = transform.position;
            startWorldRot = transform.rotation;
            aiScript = GetComponent<CairoHustlerAI>();

            foreach (Transform child in transform)
            {
                if (child.GetComponent<Renderer>() == null) continue;
                var col = child.GetComponent<Collider>();
                parts.Add(new PartState
                {
                    tr = child,
                    localPos = child.localPosition,
                    localRot = child.localRotation,
                    col = col,
                    hadCollider = col != null
                });
            }
        }

        public void LaunchRagdoll(Vector3 impulse, float recoverSeconds = 6.5f)
        {
            if (IsRagdolled) return;
            IsRagdolled = true;
            recoverTimer = recoverSeconds;
            if (aiScript != null) aiScript.enabled = false;
            AirportAudio.Instance?.PlayBonk();

            for (int i = 0; i < parts.Count; i++)
            {
                var ps = parts[i];
                if (ps.tr == null) continue;

                if (ps.col == null)
                {
                    var bc = ps.tr.gameObject.AddComponent<BoxCollider>();
                    ps.col = bc;
                }
                ps.col.enabled = true;

                var rb = ps.tr.gameObject.GetComponent<Rigidbody>();
                if (rb == null) rb = ps.tr.gameObject.AddComponent<Rigidbody>();
                rb.mass = 1.6f;
                rb.linearDamping = 0.25f;
                rb.angularDamping = 0.2f;
                rb.isKinematic = false;
                rb.useGravity = true;

                Vector3 jitter = new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(2.2f, 5.0f), Random.Range(-2.5f, 2.5f));
                rb.linearVelocity = Vector3.zero;
                rb.AddForce(impulse + jitter, ForceMode.Impulse);
                rb.AddTorque(Random.insideUnitSphere * 12f, ForceMode.Impulse);
                ps.rb = rb;
                parts[i] = ps;
            }
        }

        private void Restore()
        {
            IsRagdolled = false;
            for (int i = 0; i < parts.Count; i++)
            {
                var ps = parts[i];
                if (ps.tr == null) continue;
                if (ps.rb != null)
                {
                    ps.rb.isKinematic = true;
                    Destroy(ps.rb);
                    ps.rb = null;
                }
                if (ps.col != null && !ps.hadCollider)
                {
                    Destroy(ps.col);
                    ps.col = null;
                }
                ps.tr.localPosition = ps.localPos;
                ps.tr.localRotation = ps.localRot;
                parts[i] = ps;
            }
            transform.position = startWorldPos;
            transform.rotation = startWorldRot;
            if (aiScript != null) aiScript.enabled = true;
        }

        private void Update()
        {
            if (!IsRagdolled) return;
            recoverTimer -= Time.deltaTime;
            if (recoverTimer <= 0f) Restore();
        }
    }
}
