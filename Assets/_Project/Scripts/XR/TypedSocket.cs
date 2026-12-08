using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace PCTrainer
{
    public enum SlotVisual
    {
        Idle,
        Occupied,
        Rejected
    }

    /// <summary>
    /// Сокет (Snap Zone) для слота материнської плати: приймає лише деталь свого типу.
    /// Спадкує XRSocketInteractor з XR Interaction Toolkit і перевизначає CanSelect.
    /// </summary>
    public class TypedSocket : XRSocketInteractor
    {
        [SerializeField] PartType acceptedType = PartType.None;
        [SerializeField] Renderer marker;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color IdleColor = new Color(0.15f, 0.45f, 0.95f);
        static readonly Color OkColor = new Color(0.1f, 0.9f, 0.3f);
        static readonly Color BadColor = new Color(0.95f, 0.15f, 0.15f);

        MaterialPropertyBlock block;
        Coroutine rejectRoutine;
        SlotVisual current = SlotVisual.Idle;

        public PartType AcceptedType => acceptedType;
        public string SlotName => transform.parent != null ? transform.parent.name : name;

        public void Configure(PartType type, Renderer markerRenderer)
        {
            acceptedType = type;
            marker = markerRenderer;
        }

        /// <summary>Чи підходить деталь цьому слоту за типом.</summary>
        public bool Accepts(IXRInteractable interactable)
        {
            if (interactable == null) return false;
            var part = interactable.transform.GetComponentInParent<PCPart>();
            return part != null && part.type == acceptedType;
        }

        public override bool CanSelect(IXRSelectInteractable interactable)
        {
            return base.CanSelect(interactable) && Accepts(interactable);
        }

        public void ShowState(SlotVisual state)
        {
            current = state;
            if (marker == null) return;
            if (block == null) block = new MaterialPropertyBlock();

            Color color = state == SlotVisual.Occupied ? OkColor : state == SlotVisual.Rejected ? BadColor : IdleColor;
            block.SetColor(BaseColorId, color);
            marker.SetPropertyBlock(block);
        }

        /// <summary>Короткий червоний спалах, якщо у слот піднесли не ту деталь.</summary>
        public void FlashRejected()
        {
            if (rejectRoutine != null) StopCoroutine(rejectRoutine);
            rejectRoutine = StartCoroutine(RejectRoutine());
        }

        IEnumerator RejectRoutine()
        {
            var before = current;
            ShowState(SlotVisual.Rejected);
            yield return new WaitForSeconds(0.6f);
            rejectRoutine = null;
            ShowState(before);
        }
    }
}
