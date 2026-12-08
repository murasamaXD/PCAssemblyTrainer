using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PCTrainer
{
    /// <summary>
    /// Об'ємна кнопка або тумблер, що спрацьовують від натискання витягнутим пальцем (Poke Interaction).
    /// Працює разом з XRSimpleInteractable і XRPokeFilter на тому самому об'єкті
    /// (XRPokeFilter додає Editor-білдер). Вісь натискання — локальна +Z (углиб панелі).
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class PokeButton3D : MonoBehaviour
    {
        [SerializeField] Transform movable;
        [SerializeField] Renderer visual;
        [SerializeField] bool isToggle = true;
        [SerializeField] Color offColor = new Color(0.55f, 0.1f, 0.1f);
        [SerializeField] Color onColor = new Color(0.1f, 0.8f, 0.25f);
        [SerializeField] float travel = 0.012f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        XRSimpleInteractable interactable;
        MaterialPropertyBlock block;
        Vector3 restLocalPosition;
        Coroutine pressRoutine;

        public bool IsOn { get; private set; }

        /// <summary>Кнопку натиснуто: (кнопка, новий стан). Для не-тумблера стан завжди true.</summary>
        public event Action<PokeButton3D, bool> Pressed;

        public void Configure(Transform movablePart, Renderer visualRenderer, bool toggle, Color off, Color on)
        {
            movable = movablePart;
            visual = visualRenderer;
            isToggle = toggle;
            offColor = off;
            onColor = on;
        }

        void Awake()
        {
            interactable = GetComponent<XRSimpleInteractable>();
            block = new MaterialPropertyBlock();
            if (movable == null) movable = transform;
            restLocalPosition = movable.localPosition;
            Refresh();
        }

        void OnEnable() => interactable.selectEntered.AddListener(OnSelectEntered);
        void OnDisable() => interactable.selectEntered.RemoveListener(OnSelectEntered);

        void OnSelectEntered(SelectEnterEventArgs args)
        {
            if (isToggle) IsOn = !IsOn;
            else IsOn = true;

            ProceduralAudio.PlayAt(ProceduralAudio.Click, transform.position, 0.8f);
            Refresh();
            if (pressRoutine != null) StopCoroutine(pressRoutine);
            pressRoutine = StartCoroutine(PressAnimation());

            Pressed?.Invoke(this, IsOn);

            if (!isToggle) IsOn = false;   // імпульсна кнопка повертається у вихідний стан
            if (!isToggle) Invoke(nameof(Refresh), 0.2f);
        }

        /// <summary>Програмно змінює стан (наприклад, повернути тумблер у OFF після помилки).</summary>
        public void SetState(bool on)
        {
            IsOn = on;
            Refresh();
        }

        void Refresh()
        {
            if (visual == null) return;
            block.SetColor(BaseColorId, IsOn ? onColor : offColor);
            visual.SetPropertyBlock(block);
        }

        IEnumerator PressAnimation()
        {
            Vector3 pressed = restLocalPosition + Vector3.forward * travel;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.06f;
                movable.localPosition = Vector3.Lerp(restLocalPosition, pressed, Mathf.Clamp01(t));
                yield return null;
            }
            t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.12f;
                movable.localPosition = Vector3.Lerp(pressed, restLocalPosition, Mathf.Clamp01(t));
                yield return null;
            }
            pressRoutine = null;
        }
    }
}
