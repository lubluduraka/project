#if UNITY_EDITOR
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MistAndEcho.Core
{
    public sealed class FrameRateOverlay : MonoBehaviour
    {
        private const float SampleSeconds = 0.25f;
        private GameObject panel;
        private TextMeshProUGUI label;
        private float elapsed;
        private int frames;

        public bool IsVisible => panel.activeSelf;

        private void Awake()
        {
            label = EditorCoordsOverlay.AddRow(transform, "Frame time", new Vector2(172f, 28f), 15f);
            panel = label.transform.parent.gameObject;
        }

        private void Update()
        {
            bool toggled = Keyboard.current?.f2Key.wasPressedThisFrame == true;
            if (toggled)
            {
                panel.SetActive(!IsVisible);
                elapsed = 0f;
                frames = 0;
            }

            if (!IsVisible || Time.unscaledDeltaTime <= 0f)
                return;

            elapsed += Time.unscaledDeltaTime;
            frames++;
            if (!toggled && elapsed < SampleSeconds)
                return;

            label.SetText("{0:0} FPS   {1:0.0} ms", frames / elapsed, 1000f * elapsed / frames);
            elapsed = 0f;
            frames = 0;
        }
    }
}
#endif
