using UnityEngine;

namespace MistAndEcho.Player
{
    // One continuous MeshCollider spans the road and verge. Its painted colour and
    // wet-rut alpha are the same inputs used by the trail's material (VeilLandscape).
    [RequireComponent(typeof(MeshCollider))]
    public sealed class TrailSurface : MonoBehaviour
    {
        public PhysicsMaterial gravel, puddle, verge;
        int[] triangles;
        Color32[] paint;

        void Awake()
        {
            var mesh = GetComponent<MeshCollider>().sharedMesh;
            if (!mesh || !mesh.isReadable) return;
            paint = mesh.colors32;
            if (paint.Length == mesh.vertexCount) triangles = mesh.triangles;
        }

        public string Sample(RaycastHit hit)
        {
            int i = hit.triangleIndex * 3;
            if (triangles == null || i < 0 || i + 2 >= triangles.Length || !puddle || !gravel || !verge)
                return hit.collider && hit.collider.sharedMaterial ? hit.collider.sharedMaterial.name : "Stone";
            var weights = hit.barycentricCoordinate;
            Color color = (Color)paint[triangles[i]] * weights.x + (Color)paint[triangles[i + 1]] * weights.y +
                          (Color)paint[triangles[i + 2]] * weights.z;
            if (color.a > .48f) return puddle.name;
            return color.g < color.r * .895f ? gravel.name : verge.name;
        }
    }
}
