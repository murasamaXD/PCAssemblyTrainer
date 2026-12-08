using UnityEngine;

namespace PCTrainer
{
    /// <summary>
    /// Лог і звук зіткнень для тестових об'єктів фізики (ящики, куля).
    /// Демонструє OnCollisionEnter на об'єктах без PCPart.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PropCollisionFeedback : MonoBehaviour
    {
        [SerializeField] float minImpactSpeed = 0.8f;

        void OnCollisionEnter(Collision collision)
        {
            float impact = collision.relativeVelocity.magnitude;
            if (impact < minImpactSpeed) return;

            Debug.Log($"[Collision] {name} -> {collision.gameObject.name}: {impact:F2} м/с", this);
            ProceduralAudio.PlayAt(ProceduralAudio.Click, collision.GetContact(0).point, impact / 6f);
        }
    }
}
