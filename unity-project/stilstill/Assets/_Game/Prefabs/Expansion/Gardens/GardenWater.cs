using UnityEngine;

namespace MistAndEcho.Gardens
{
    /// <summary>Local, short-lived wave sources on the flooded orchard's surface.</summary>
    [RequireComponent(typeof(MeshRenderer)), DisallowMultipleComponent]
    public sealed class GardenWater : MonoBehaviour
    {
        // Matches StillWater.shader. One entry per footfall, in world metres.
        const int Capacity = 6;
        const float Duration = 1.65f;
        static readonly int Sources = Shader.PropertyToID("_GardenImpacts");
        readonly Vector4[] waves = new Vector4[Capacity];

        MeshRenderer water;
        MaterialPropertyBlock block;
        CharacterController walker;
        Vector3 previous;
        float stride, foot = 1f, nextSearch, expires;
        int cursor;
        bool wet;

        void OnEnable()
        {
            water = GetComponent<MeshRenderer>();
            block = new MaterialPropertyBlock();
            nextSearch = 0f;
            ResetWaves();
        }

        void ResetWaves()
        {
            wet = false;
            expires = 0;
            stride = 0;
            System.Array.Clear(waves, 0, Capacity);
            Upload();
        }

        void Upload()
        {
            water.GetPropertyBlock(block);
            block.SetVectorArray(Sources, waves);
            water.SetPropertyBlock(block);
        }

        void LateUpdate()
        {
            if (Time.deltaTime <= 0f) return;
            if (!walker && Time.time >= nextSearch)
            {
                nextSearch = Time.time + 1f;
                foreach (var c in FindObjectsByType<CharacterController>())
                {
                    if (c.gameObject.scene != gameObject.scene || !c.CompareTag("Player")) continue;
                    walker = c;
                    previous = c.transform.position;
                    break;
                }
            }

            // Age on the simulation clock so pausing also freezes the wake.
            bool update = expires > 0;
            if (update)
            {
                expires -= Time.deltaTime;
                for (int i = 0; i < Capacity; i++)
                {
                    waves[i].z += Time.deltaTime / Duration;
                    if (waves[i].z >= 1f) waves[i].w = 0;
                }
            }
            if (walker && walker.enabled && walker.gameObject.activeInHierarchy)
            {
                Vector3 p = walker.transform.position;
                Vector3 travel = p - previous;
                previous = p;
                travel.y = 0f;
                float distance = travel.magnitude;
                Bounds area = water.bounds;
                float depth = area.center.y - walker.bounds.min.y;
                bool submerged = depth > .009f && depth < .42f &&
                    Mathf.Abs(p.x - area.center.x) < area.extents.x &&
                    Mathf.Abs(p.z - area.center.z) < area.extents.z;
                if (submerged && distance < 1.5f)
                {
                    stride += distance;
                    float speed = distance / Time.deltaTime;
                    if (!wet || stride >= Mathf.Lerp(.57f, .94f, speed / 5f))
                    {
                        foot = -foot;
                        p += walker.transform.right * (.105f * foot);
                        float energy = wet ? Mathf.Clamp(.44f + speed * .14f, .48f, 1.12f) : .93f;
                        waves[cursor] = new Vector4(p.x, p.z, 0f, energy);
                        cursor = (cursor + 1) % Capacity;
                        expires = Duration;
                        update = true;
                        stride = 0;
                    }
                }
                else stride = 0;
                wet = submerged;
            }
            else wet = false;
            if (update) Upload();
        }

        void OnDisable()
        {
            if (water) ResetWaves();
        }
    }
}
