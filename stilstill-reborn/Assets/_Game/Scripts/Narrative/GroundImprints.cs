using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MistAndEcho.Narrative
{
    // The impressions are deliberately not evidence. Rain washes them away; loading
    // a save never recreates footsteps from a different walk.
    internal sealed class GroundImprints : System.IDisposable
    {
        struct Print
        {
            public Matrix4x4 pose;
            public float start, life, pressure;
            public int kind;
        }
        readonly Print[] prints = new Print[18];
        readonly MaterialPropertyBlock block = new();
        readonly Material ink = new(Resources.Load<Shader>("Chapter01/Imprint"));
        readonly Mesh patch = new()
        {
            name = "Wet impression",
            vertices = new[] { new Vector3(-.5f,0,-.5f), new Vector3(-.5f,0,.5f), new Vector3(.5f,0,.5f), new Vector3(.5f,0,-.5f) },
            uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
            triangles = new[] { 0,1,2, 0,2,3 }
        };
        Texture2D fish;
        float wet, lastSwing, lastChalk;
        int cursor;

        public void Dispose()
        {
            Object.Destroy(ink);
            Object.Destroy(patch);
            if (fish) Object.Destroy(fish);
        }

        public void Step(RaycastHit hit, Vector3 forward, string ground)
        {
            bool soaked = ground is "Water" or "Dirt" or "MudRun";
            wet = soaked ? 1 : Mathf.Max(0, wet - .21f);
            if (wet <= 0 || ground is "Grass" or "Water" || hit.normal.y < .8f || hit.rigidbody) return;
            Add(hit, forward, .15f, .32f, 0, wet, 0, 7);
        }

        void Add(RaycastHit hit, Vector3 dir, float width, float depth, int kind, float strength, float delay, float seconds)
        {
            prints[cursor] = new Print {
                pose = Matrix4x4.TRS(hit.point + hit.normal * (kind == 2 ? .014f : .006f),
                    Quaternion.LookRotation(Vector3.ProjectOnPlane(dir,hit.normal),hit.normal),new Vector3(width,1,depth)),
                start = Time.time + delay, life = seconds, kind = kind, pressure = strength
            };
            cursor = (cursor+1) % prints.Length;
        }

        public void LeaveSwing(Vector3 from)
        {
            if (Time.time < lastSwing) return;
            lastSwing = Time.time + 8;
            Vector3 dir = new Vector3(.38f, 0, -.92f);
            for (int i=0; i<6; i++)
            {
                Vector3 p = from + dir*(.55f + .35f*i) + Vector3.right*(i%2 == 0 ? -.095f : .095f);
                if (Physics.Raycast(p + Vector3.up*.47f, Vector3.down, out var hit, 2, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && hit.normal.y > .83f && !(hit.collider is CharacterController))
                    Add(hit, dir, .165f, .264f, 1, 1.27f, .16f*i, 17);
            }
        }

        public void DrawFish(Transform artist)
        {
            if (Time.time < lastChalk) return;
            Vector3 p = artist.position + artist.forward * .45f + artist.right * .12f;
            if (!Physics.Raycast(p+Vector3.up, Vector3.down, out var hit, 2, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || hit.collider is CharacterController) return;
            lastChalk = Time.time + 15;
            if (!fish) ink.mainTexture = fish = CampChapter.PrintFish('A');
            // Along the bank, not across the crease in the terrain mesh.
            Add(hit, Vector3.right, .80f, .37f, 2, 1, .36f, 27);
        }

        public void Draw(Vector3 player)
        {
            var rp = new RenderParams(ink) { matProps = block, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
            foreach (var mark in prints)
            {
                float age = Time.time - mark.start;
                if (age < 0 || age >= mark.life || ((Vector3)mark.pose.GetColumn(3) - player).sqrMagnitude > 18*18) continue;
                block.SetVector("_Mark", new Vector4(age, mark.life, mark.kind, mark.pressure));
                Graphics.RenderMesh(rp, patch, 0, mark.pose);
            }
        }
    }
}
