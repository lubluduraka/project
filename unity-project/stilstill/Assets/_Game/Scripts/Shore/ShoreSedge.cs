using System.Collections.Generic;
using UnityEngine;

namespace MistAndEcho.Shore
{
    // Only dress the three sedge meshes on this coastline. The same straw and
    // timber materials also appear on props, which must not bend in the wind.
    public sealed class ShoreSedge : MonoBehaviour
    {
        [SerializeField] Mesh[] sedge;
        [SerializeField] Material straw;
        [SerializeField] Material winterStraw, winterGrass;

        void Awake()
        {
            var slots = new List<Material>(4);
            foreach (var filter in GetComponentsInChildren<MeshFilter>(true))
            {
                if (System.Array.IndexOf(sedge, filter.sharedMesh) < 0 || !filter.TryGetComponent<MeshRenderer>(out var renderer)) continue;
                renderer.GetSharedMaterials(slots);
                for (int i = 0; i < slots.Count; i++)
                    slots[i] = slots[i] == straw ? winterStraw : winterGrass;
                renderer.SetSharedMaterials(slots);
            }
        }
    }
}
