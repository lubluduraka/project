using UnityEngine;

namespace MistAndEcho.UI
{
    /// <summary>
    /// Tracks menu state across scene reloads (e.g. F9 quick-load, New Game confirm, Return to Main Menu).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class MainMenuSession
    {
        public static bool SkipMenuOnNextLoad { get; set; }
        public static bool IsMenuBlockingGameplay { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            SkipMenuOnNextLoad = false;
            IsMenuBlockingGameplay = false;
        }
    }
}
