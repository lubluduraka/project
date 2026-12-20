using MistAndEcho.Shore;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;

namespace MistAndEcho.Editor
{
    // Only the copy Unity is packaging is modified. Play mode uses the same asset list.
    public sealed class CabinSceneProcessor : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (scene.name != "Prologue_Cabin") return;
            foreach (var root in scene.GetRootGameObjects())
                if (root.TryGetComponent(out CabinPreview cabin))
                {
                    cabin.LinkSceneAssets();
                    return;
                }
            throw new BuildFailedException("Prologue_Cabin has no cutscene controller.");
        }
    }
}
