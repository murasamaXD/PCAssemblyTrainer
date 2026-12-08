using System.Collections;
using UnityEngine;

namespace PCTrainer
{
    /// <summary>
    /// Реакція деталі на зіткнення (OnCollisionEnter): лог, звук, коротка підсвітка.
    /// Висить на префабі деталі разом з Rigidbody і колайдером.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PartCollisionFeedback : MonoBehaviour
    {
        /// <summary>Останнє повідомлення про зіткнення (виводиться у HUD).</summary>
        public static string LastMessage { get; private set; } = "—";

        [SerializeField] float minImpactSpeed = 0.6f;
        [SerializeField] float flashSeconds = 0.12f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock block;
        Renderer[] renderers;
        Coroutine flashRoutine;

        void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
        }

        void OnCollisionEnter(Collision collision)
        {
            float impact = collision.relativeVelocity.magnitude;
            if (impact < minImpactSpeed) return;

            string other = collision.gameObject.name;
            LastMessage = $"{name} -> {other}: {impact:F2} м/с";
            Debug.Log($"[Collision] {LastMessage}", this);

            ProceduralAudio.PlayAt(ProceduralAudio.Click, collision.GetContact(0).point, impact / 5f);

            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(Flash());
        }

        IEnumerator Flash()
        {
            block.SetColor(BaseColorId, Color.white);
            foreach (var r in renderers) r.SetPropertyBlock(block);
            yield return new WaitForSeconds(flashSeconds);
            foreach (var r in renderers) r.SetPropertyBlock(null);
            flashRoutine = null;
        }
    }
}
