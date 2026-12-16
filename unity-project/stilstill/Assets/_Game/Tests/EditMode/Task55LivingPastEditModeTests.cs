using System.Linq;
using MistAndEcho.Puzzles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MistAndEcho.Tests.EditMode
{
    public sealed class Task55LivingPastEditModeTests
    {
        [Test]
        public void GardenHasNoSavedPreviewOrShaderDependency()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(LivingPastPreview.ShaderPath);
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
            Assert.IsFalse(EditorBuildSettings.scenes.Any(s => s.path == MemoryLookPreview.Garden));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Prefabs/Expansion/Gardens/PF_GardenTrial.prefab");
            Assert.IsNull(prefab.GetComponentInChildren<LivingPastPreview>(true));
            CollectionAssert.DoesNotContain(AssetDatabase.GetDependencies(MemoryLookPreview.Garden),
                LivingPastPreview.ShaderPath);
        }
    }
}
