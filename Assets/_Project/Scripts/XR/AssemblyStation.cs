using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;

namespace PCTrainer
{
    /// <summary>
    /// Складальна станція: збирає події всіх сокетів плати в одне місце.
    /// Інші системи (UI, візард, мережа) підписуються на події станції і не знають про XRI.
    /// </summary>
    public class AssemblyStation : MonoBehaviour
    {
        [SerializeField] List<TypedSocket> sockets = new List<TypedSocket>();

        /// <summary>Деталь зафіксована: (тип деталі, назва слота).</summary>
        public event Action<PartType, string> PartInstalled;
        /// <summary>Деталь забрали зі слота.</summary>
        public event Action<PartType, string> PartRemoved;
        /// <summary>Спроба поставити не ту деталь: (очікувано, фактично, слот).</summary>
        public event Action<PartType, PartType, string> PartRejected;
        /// <summary>Усі слоти заповнені.</summary>
        public event Action Completed;

        sealed class Hook
        {
            public TypedSocket socket;
            public UnityAction<SelectEnterEventArgs> onEnter;
            public UnityAction<SelectExitEventArgs> onExit;
            public UnityAction<HoverEnterEventArgs> onHover;
        }

        readonly List<Hook> hooks = new List<Hook>();
        readonly HashSet<TypedSocket> occupied = new HashSet<TypedSocket>();

        public int TotalSlots => sockets.Count;
        public int InstalledCount => occupied.Count;
        public bool IsComplete => sockets.Count > 0 && occupied.Count == sockets.Count;
        public int RejectedCount { get; private set; }
        public IReadOnlyList<TypedSocket> Sockets => sockets;

        public void Configure(IEnumerable<TypedSocket> slotSockets)
        {
            sockets = new List<TypedSocket>(slotSockets);
        }

        void OnEnable()
        {
            foreach (var socket in sockets)
            {
                if (socket == null) continue;
                var hook = new Hook { socket = socket };
                hook.onEnter = args => HandleEnter(socket, args);
                hook.onExit = args => HandleExit(socket, args);
                hook.onHover = args => HandleHover(socket, args);
                socket.selectEntered.AddListener(hook.onEnter);
                socket.selectExited.AddListener(hook.onExit);
                socket.hoverEntered.AddListener(hook.onHover);
                hooks.Add(hook);
                socket.ShowState(SlotVisual.Idle);
            }
        }

        void OnDisable()
        {
            foreach (var hook in hooks)
            {
                if (hook.socket == null) continue;
                hook.socket.selectEntered.RemoveListener(hook.onEnter);
                hook.socket.selectExited.RemoveListener(hook.onExit);
                hook.socket.hoverEntered.RemoveListener(hook.onHover);
            }
            hooks.Clear();
        }

        void HandleEnter(TypedSocket socket, SelectEnterEventArgs args)
        {
            var part = args.interactableObject.transform.GetComponentInParent<PCPart>();
            if (part == null) return;

            part.IsInstalled = true;
            occupied.Add(socket);
            socket.ShowState(SlotVisual.Occupied);
            ProceduralAudio.PlayAt(ProceduralAudio.Success, socket.transform.position, 0.8f);
            Debug.Log($"[Station] Встановлено {part.Title} у {socket.SlotName} ({InstalledCount}/{TotalSlots})", this);
            PartInstalled?.Invoke(part.type, socket.SlotName);

            if (IsComplete)
            {
                Debug.Log("[Station] Усі слоти заповнені — збірку завершено.", this);
                Completed?.Invoke();
            }
        }

        void HandleExit(TypedSocket socket, SelectExitEventArgs args)
        {
            var part = args.interactableObject.transform.GetComponentInParent<PCPart>();
            if (part != null) part.IsInstalled = false;

            if (!occupied.Remove(socket)) return;
            socket.ShowState(SlotVisual.Idle);
            Debug.Log($"[Station] Деталь знято зі слота {socket.SlotName}", this);
            if (part != null) PartRemoved?.Invoke(part.type, socket.SlotName);
        }

        void HandleHover(TypedSocket socket, HoverEnterEventArgs args)
        {
            var part = args.interactableObject.transform.GetComponentInParent<PCPart>();
            if (part == null || socket.Accepts(args.interactableObject)) return;

            RejectedCount++;
            socket.FlashRejected();
            ProceduralAudio.PlayAt(ProceduralAudio.Error, socket.transform.position, 0.8f);
            Debug.LogWarning($"[Station] Слот {socket.SlotName} очікує {socket.AcceptedType.ToUa()}, а піднесено {part.type.ToUa()}", this);
            PartRejected?.Invoke(socket.AcceptedType, part.type, socket.SlotName);
        }
    }
}
