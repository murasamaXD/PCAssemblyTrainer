using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PCTrainer
{
    /// <summary>
    /// Спливаюче інформаційне вікно (картка деталі). З'являється над деталлю, коли на неї
    /// наводять промінь/руку (hover) або беруть у руку, і ховається, коли виділення зникає.
    /// </summary>
    [RequireComponent(typeof(PCPart))]
    [RequireComponent(typeof(XRBaseInteractable))]
    public class PartInfoCard : MonoBehaviour
    {
        const float CardWidth = 440f;
        const float CardHeight = 250f;

        [SerializeField] float heightAbovePart = 0.16f;

        XRBaseInteractable interactable;
        PCPart part;
        Canvas card;
        int hoverCount;

        void Awake()
        {
            interactable = GetComponent<XRBaseInteractable>();
            part = GetComponent<PCPart>();
            BuildCard();
        }

        void OnEnable()
        {
            interactable.hoverEntered.AddListener(OnHoverEntered);
            interactable.hoverExited.AddListener(OnHoverExited);
        }

        void OnDisable()
        {
            interactable.hoverEntered.RemoveListener(OnHoverEntered);
            interactable.hoverExited.RemoveListener(OnHoverExited);
        }

        void OnHoverEntered(HoverEnterEventArgs args)
        {
            hoverCount++;
            SetVisible(true);
        }

        void OnHoverExited(HoverExitEventArgs args)
        {
            hoverCount = Mathf.Max(0, hoverCount - 1);
            if (hoverCount == 0) SetVisible(false);
        }

        void SetVisible(bool visible)
        {
            if (card != null && TrainerSettings.Current.showHints) card.gameObject.SetActive(visible);
            else if (card != null) card.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (card == null || !card.gameObject.activeSelf) return;

            var cam = Camera.main;
            card.transform.position = transform.position + Vector3.up * heightAbovePart;
            if (cam != null)
                card.transform.rotation = Quaternion.LookRotation(card.transform.position - cam.transform.position, Vector3.up);
        }

        void BuildCard()
        {
            var go = new GameObject("InfoCard", typeof(RectTransform));
            go.transform.SetParent(transform, false);

            card = go.AddComponent<Canvas>();
            card.renderMode = RenderMode.WorldSpace;
            go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 4f;

            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(CardWidth, CardHeight);
            rt.localScale = Vector3.one * 0.00055f;

            var bg = UiKit.Panel(rt, "Background", new Color(0.07f, 0.09f, 0.13f, 0.95f));
            UiKit.Stretch(bg.rectTransform);

            var stack = UiKit.VStack(rt, "Content", 6, 16);
            UiKit.Stretch((RectTransform)stack.transform);

            UiKit.Label(stack.transform, part.Title, 32, UiKit.TextColor, TextAnchor.UpperLeft, FontStyle.Bold);
            UiKit.Label(stack.transform, part.type.ToUa(), 24, UiKit.Accent, TextAnchor.UpperLeft);
            UiKit.Label(stack.transform, part.specs, 24, UiKit.Muted, TextAnchor.UpperLeft);
            UiKit.Label(stack.transform, $"Орієнтовна ціна: {part.priceEur:F0} EUR", 26, UiKit.Warn, TextAnchor.UpperLeft);

            go.SetActive(false);
        }
    }
}
