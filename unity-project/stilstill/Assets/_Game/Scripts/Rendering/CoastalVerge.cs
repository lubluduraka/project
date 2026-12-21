using MistAndEcho.Puzzles;
using UnityEngine;

namespace MistAndEcho.Rendering
{
    // Keep the shared grass prefabs unchanged, including those in the garden trial.
    public sealed class CoastalVerge : MonoBehaviour
    {
        [SerializeField] Transform[] verges;
        [SerializeField] GardenPassage garden;
        [SerializeField] Material grass, winterGrass;

        void Start()
        {
            foreach (var verge in verges) Dress(verge);
            // QuestManager creates the orchard on scene load, before Start.
            if (garden && garden.Orchard) Dress(garden.Orchard);
        }

        void Dress(Transform root)
        {
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                if (renderer.sharedMaterial == grass) renderer.sharedMaterial = winterGrass;
        }
    }
}
