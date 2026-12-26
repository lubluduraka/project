using UnityEngine;

namespace MistAndEcho.UI
{
    // Use the same embedded Cyrillic faces as MainMenu.uss, including after re-entering Play Mode.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    internal static partial class InterfaceFonts
    {
        static Font regular;
        static Font bold;
        public static Font Regular => regular ? regular : regular = Resources.Load<Font>("Interface/LiberationSans-Regular");
        public static Font Bold => bold ? bold : bold = Resources.Load<Font>("Interface/LiberationSans-Bold");
    }
}