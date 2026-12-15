using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MistAndEcho.Evidence
{
    /// <summary>
    /// Pointer drag, scroll, and hover target over the 3D evidence inspection viewport.
    /// </summary>
    public sealed class EvidenceInspectViewport : MonoBehaviour,
        IBeginDragHandler,
        IDragHandler,
        IEndDragHandler,
        IScrollHandler,
        IPointerEnterHandler,
        IPointerExitHandler
    {
        public RectTransform renderOutput;
        public event Action<Vector2> Dragged;
        public event Action<float> Scrolled;
        public event Action<Vector2> Panned;
        public event Action<bool> HoverChanged;

        public bool IsDragging { get; private set; }
        public bool IsHovered { get; private set; }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData != null && eventData.button != PointerEventData.InputButton.Middle)
                IsDragging = true;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData == null)
                return;

            if (eventData.button == PointerEventData.InputButton.Left)
                Dragged?.Invoke(eventData.delta);
            else if (renderOutput && eventData.button == PointerEventData.InputButton.Right &&
                     RectTransformUtility.ScreenPointToLocalPointInRectangle(
                         (RectTransform)transform, eventData.position, eventData.pressEventCamera, out var now) &&
                     RectTransformUtility.ScreenPointToLocalPointInRectangle(
                         (RectTransform)transform, eventData.position - eventData.delta, eventData.pressEventCamera, out var before))
            {
                Panned?.Invoke((now - before) / Mathf.Max(1f, renderOutput.rect.height));
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            IsDragging = false;
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (eventData == null || Mathf.Approximately(eventData.scrollDelta.y, 0f))
                return;

            Scrolled?.Invoke(eventData.scrollDelta.y);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            IsHovered = true;
            HoverChanged?.Invoke(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            IsHovered = false;
            HoverChanged?.Invoke(false);
        }

        private void OnDisable()
        {
            IsDragging = false;
            IsHovered = false;
        }
    }
}
