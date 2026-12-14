using UnityEngine;
using UnityEngine.InputSystem;

namespace MistAndEcho.Rendering
{
    /// <summary>
    /// Lightweight runtime shortcut for comparing retro pixelation modes live in Play Mode
    /// before TASK-10 SettingsMenuUI is wired:
    /// - F9: cycle Off -> 270p -> 360p
    /// - F10: toggle 4x4 Bayer ordered dithering
    /// </summary>
    public sealed class RetroVisualDebugToggle : MonoBehaviour
    {
        [SerializeField] private bool enableKeyboardShortcuts = true;

        private void Update()
        {
            if (!enableKeyboardShortcuts)
                return;

            Keyboard kb = Keyboard.current;
            if (kb == null)
                return;

            if (kb.f9Key.wasPressedThisFrame)
            {
                PixelationPreset next = PixelationRuntimeSettings.CyclePreset(saveToPrefs: false);
                Debug.Log($"[TASK-09] Pixelation preset -> {next}");
            }
            else if (kb.f10Key.wasPressedThisFrame)
            {
                bool nextDither = !PixelationRuntimeSettings.DitheringEnabled;
                PixelationRuntimeSettings.SetDithering(
                    nextDither,
                    PixelationRuntimeSettings.DitherIntensity,
                    PixelationRuntimeSettings.ColorSteps,
                    saveToPrefs: false);
                Debug.Log($"[TASK-09] Bayer 4x4 dithering -> {(nextDither ? "ON" : "OFF")}");
            }
        }
    }
}
