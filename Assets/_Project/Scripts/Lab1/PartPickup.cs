using UnityEngine;

namespace PCTrainer
{
    /// <summary>
    /// Беремо деталь «в руку» у ПК-режимі:
    /// F — підняти/опустити деталь, на яку дивиться камера, G — кинути.
    /// Утримувана деталь тягнеться до точки перед камерою через швидкість
    /// Rigidbody, тому фізика зіткнень лишається увімкненою.
    /// </summary>
    [DisallowMultipleComponent]
    public class PartPickup : MonoBehaviour
    {
        [SerializeField] float reach = 3.0f;
        [SerializeField] float holdDistance = 1.1f;
        [SerializeField] float followStrength = 14f;
        [SerializeField] float throwSpeed = 5.5f;

        Rigidbody held;
        bool heldHadGravity;

        public PCPart HeldPart => held != null ? held.GetComponent<PCPart>() : null;

        void Update()
        {
            if (InputShim.PickupPressed())
            {
                if (held == null) TryPick();
                else Drop(Vector3.zero);
            }

            if (held != null && InputShim.ThrowPressed())
                Drop(transform.forward * throwSpeed);
        }

        void FixedUpdate()
        {
            if (held == null) return;

            Vector3 target = transform.position + transform.forward * holdDistance;
            Vector3 velocity = (target - held.position) * followStrength;
            held.linearVelocity = Vector3.ClampMagnitude(velocity, 8f);
            held.angularVelocity *= 0.85f;
        }

        void TryPick()
        {
            if (!Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, reach, ~0, QueryTriggerInteraction.Ignore))
                return;

            var part = hit.collider.GetComponentInParent<PCPart>();
            if (part == null) return;

            var rb = part.GetComponent<Rigidbody>();
            if (rb == null) return;

            held = rb;
            heldHadGravity = rb.useGravity;
            rb.useGravity = false;
            part.IsInstalled = false;
        }

        void Drop(Vector3 releaseVelocity)
        {
            if (held == null) return;
            held.useGravity = heldHadGravity;
            held.linearVelocity = releaseVelocity;
            held = null;
        }
    }
}
