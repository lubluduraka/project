using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MistAndEcho.Puzzles
{
    public sealed class CipherDial : MonoBehaviour, IScrollHandler
    {
        public Button up, down;
        public TMP_Text digit;
        public Image border;
        private CipherBoxUI owner;
        private int index;

        public void Bind(CipherBoxUI panel, int position)
        {
            owner = panel;
            index = position;
            up.onClick.AddListener(() => owner.Turn(index, 1));
            down.onClick.AddListener(() => owner.Turn(index, -1));
        }

        public void OnScroll(PointerEventData data)
        {
            if (data.scrollDelta.y != 0)
                owner.Turn(index, data.scrollDelta.y > 0 ? 1 : -1);
        }
    }
}