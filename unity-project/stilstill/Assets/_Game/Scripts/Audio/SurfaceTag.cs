using MistAndEcho.Core;
using UnityEngine;

namespace MistAndEcho.Audio
{
    public enum Surface { Sand, Grass, Wood, Stone }
    public enum Ambience { Automatic, Surf, Field, House }

    [DisallowMultipleComponent]
    public sealed class SurfaceTag : MonoBehaviour
    {
        public Surface surface;
        public Ambience ambience;

        // Existing greyboxes have no tags. Resolve only on contact changes.
        internal static (Surface, Ambience) Resolve(Collider floor, Vector3 point)
        {
            var tag = floor.GetComponentInParent<SurfaceTag>();
            var scene = floor.gameObject.scene.name;
            bool inside = scene == SceneLoader.House &&
                ((Mathf.Abs(point.x) <= 7.3f && point.z >= 20 && point.z <= 33.5f) ||
                 (point.y < -.25f && point.x < -3 && point.z >= 12 && point.z < 24));

            Surface surface = tag ? tag.surface : floor.name switch
            {
                "Shore" or "Shingle" or "Low tide" or "Sand" or "Gravel" => Surface.Sand,
                "Pier deck" or "Board" or "Plank" or "Floorboard" or "Attic landing" or
                "Loft" or "Stair stringer" or "Tread" or "PF_WoodPlanks" or "Wood" => Surface.Wood,
                "Cellar floor" or "Hearth" or "Crown" or "Stone" or "SM_Rock_A" or "SM_Rock_B" => Surface.Stone,
                "Model" when floor.transform.parent && floor.transform.parent.name == "ShorePier" => Surface.Wood,
                _ => inside ? Surface.Wood : Surface.Grass
            };
            Ambience zone = tag ? tag.ambience : Ambience.Automatic;
            if (zone == Ambience.Automatic)
                zone = inside ? Ambience.House :
                    scene == SceneLoader.Tower || surface == Surface.Sand ||
                    (scene == SceneLoader.Shore && surface == Surface.Wood) ? Ambience.Surf : Ambience.Field;
            return (surface, zone);
        }
    }
}
