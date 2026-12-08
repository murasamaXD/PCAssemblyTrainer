using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PCTrainer
{
    /// <summary>
    /// Зона-тригер над слотом материнської плати (OnTriggerEnter / OnTriggerExit).
    /// Правильна деталь — слот світиться зеленим, неправильна — спалахує червоним.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class AssemblyZone : MonoBehaviour
    {
        [SerializeField] PartType accepts = PartType.None;
        [SerializeField] Renderer indicator;

        public PartType Accepts => accepts;
        public bool IsOccupied => inside.Count > 0;
        public string SlotName => name;

        public event Action<AssemblyZone, PCPart> PartEntered;
        public event Action<AssemblyZone, PCPart> PartExited;
        public event Action<AssemblyZone, PCPart> PartRejected;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color IdleColor = new Color(0.15f, 0.45f, 0.95f);
        static readonly Color OkColor = new Color(0.1f, 0.9f, 0.3f);
        static readonly Color BadColor = new Color(0.95f, 0.15f, 0.15f);

        readonly HashSet<PCPart> inside = new HashSet<PCPart>();
        MaterialPropertyBlock block;
        Coroutine badRoutine;

        public void Configure(PartType type, Renderer markerRenderer)
        {
            accepts = type;
            indicator = markerRenderer;
        }

        void Awake()
        {
            block = new MaterialPropertyBlock();
            GetComponent<BoxCollider>().isTrigger = true;
            Refresh();
        }

        void OnTriggerEnter(Collider other)
        {
            var part = other.GetComponentInParent<PCPart>();
            if (part == null) return;

            if (part.type == accepts)
            {
                inside.Add(part);
                Debug.Log($"[Zone {name}] прийнято: {part.Title}", this);
                ProceduralAudio.PlayAt(ProceduralAudio.Success, transform.position, 0.7f);
                PartEntered?.Invoke(this, part);
                Refresh();
            }
            else
            {
                Debug.LogWarning($"[Zone {name}] відхилено {part.Title}: очікується {accepts.ToUa()}", this);
                ProceduralAudio.PlayAt(ProceduralAudio.Error, transform.position, 0.7f);
                PartRejected?.Invoke(this, part);
                if (badRoutine != null) StopCoroutine(badRoutine);
                badRoutine = StartCoroutine(FlashBad());
            }
        }

        void OnTriggerExit(Collider other)
        {
            var part = other.GetComponentInParent<PCPart>();
            if (part == null || !inside.Remove(part)) return;

            Debug.Log($"[Zone {name}] деталь пішла: {part.Title}", this);
            PartExited?.Invoke(this, part);
            Refresh();
        }

        IEnumerator FlashBad()
        {
            SetColor(BadColor);
            yield return new WaitForSeconds(0.6f);
            badRoutine = null;
            Refresh();
        }

        void Refresh() => SetColor(IsOccupied ? OkColor : IdleColor);

        void SetColor(Color color)
        {
            if (indicator == null) return;
            block.SetColor(BaseColorId, color);
            indicator.SetPropertyBlock(block);
        }
    }
}
