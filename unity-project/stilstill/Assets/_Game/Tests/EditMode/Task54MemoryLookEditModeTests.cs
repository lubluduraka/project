using System.Linq;
using MistAndEcho.Puzzles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MistAndEcho.Tests.EditMode
{
    public sealed class Task54MemoryLookEditModeTests
    {
        [Test]
        public void ComparisonIsOptInAndHasItsOwnShader()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(MemoryLookPreview.ShaderPath);
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
            Assert.IsFalse(EditorBuildSettings.scenes.Any(s => s.path == MemoryLookPreview.Garden));
            var garden = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Prefabs/Expansion/Gardens/PF_GardenTrial.prefab");
            Assert.IsNull(garden.GetComponentInChildren<MemoryLookPreview>(true));
            var layers = garden.GetComponentsInChildren<MemoryPastLayer>(true);
            Assert.AreEqual(2, layers.Length);
            foreach (var layer in layers)
            {
                Assert.IsNotNull(layer.soundBeaconLight);
                Assert.IsNotNull(layer.soundBeaconVisual);
                Assert.IsNotNull(layer.soundSourcePoint);
                Assert.IsNotNull(layer.anchor.glow.GetComponent<MeshRenderer>());
                Assert.IsNotNull(layer.soundBeaconVisual.GetComponent<MeshRenderer>());
                foreach (var group in layer.pastObjects)
                foreach (var slat in group.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Assert.AreEqual(1, slat.sharedMaterials.Length);
                    Assert.AreNotEqual(shader, slat.sharedMaterial.shader);
                }
            }
        }
    }
}
