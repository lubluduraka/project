using System.Collections.Generic;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    public sealed partial class MemoryForm
    {
        // Static tableaux use the same models. Only moving instances get a private mesh.
        Vector3 lastPosition;
        bool sampled, strideChecked;
        Mesh strideMesh;
        Vector3[] source, normals, pose, directions;
        readonly struct Leg
        {
            public readonly Vector3 knee, ankle;
            public readonly float pitch;
            public Leg(float z, float y, float footZ, float footY, float pitch)
            {
                knee = new(0, y, z);
                ankle = new(0, footY, footZ);
                this.pitch = pitch;
            }
        }
        Leg positive, negative;
        float hip, cycle, travel, motion, blend;
        int[] legs, arms;
        float[] sleeve;
        bool running;

        void PrepareStride()
        {
            strideChecked = true;
            // Rest joints in metres, from People/people.py + Fig.pose (forward, height).
            switch (name)
            {
                case "MaraWalk": hip=.853f; positive=new(.152f,.471f,.250f,.089f,-10); negative=new(-.054f,.446f,-.286f,.126f,30); break;
                case "AliceLead": hip=.697f; positive=new(.136f,.387f,.228f,.076f,-14); negative=new(-.051f,.363f,-.262f,.117f,34); break;
                case "MikkelWalk": hip=.620f; positive=new(.013f,.317f,-.174f,.093f,26); negative=new(.130f,.345f,.186f,.060f,-8); break;
                case "DanRun": hip=.790f; positive=new(.251f,.516f,.357f,.175f,-18); negative=new(-.085f,.429f,-.433f,.357f,72); running=true; break;
                case "NoraRun": hip=.784f; positive=new(-.071f,.430f,-.400f,.318f,66); negative=new(.183f,.471f,.320f,.152f,-16); running=true; break;
                default: return;
            }
            var filter = GetComponentInChildren<MeshFilter>();
            if (!filter || filter.name != name || !filter.sharedMesh || !filter.sharedMesh.isReadable) return;
            var mesh = filter.sharedMesh;
            source = mesh.vertices;
            normals = mesh.normals;
            if (normals.Length != source.Length) return;
            // Weld split normals for connectivity only. Boots and trouser legs are separate
            // islands; selecting by vertex height alone would also pull the coat and hands.
            var parent = new int[source.Length];
            var weld = new Dictionary<Vector3,int>();
            int Root(int i) { while (parent[i] != i) i = parent[i]; return i; }
            for (int i=0; i<source.Length; i++)
            {
                if (!weld.TryGetValue(source[i], out int id)) weld[source[i]] = id = i;
                parent[i] = id;
            }
            var triangles = mesh.triangles;
            for (int i=0; i<triangles.Length; i+=3)
            {
                int root = Root(triangles[i]);
                parent[Root(triangles[i+1])] = root;
                parent[Root(triangles[i+2])] = root;
            }
            var bottom = new float[source.Length];
            System.Array.Fill(bottom, hip);
            for (int i=0; i<source.Length; i++)
            {
                int root = Root(i);
                bottom[root] = Mathf.Min(bottom[root], source[i].y);
            }
            var indices = new List<int>();
            for (int i=0; i<source.Length; i++)
                if (bottom[Root(i)] < hip * (running ? .45f : .26f)) indices.Add(i);
            legs = indices.ToArray();
            // The runners have bent elbows. Feather shoulder motion into the coat,
            // leaving the collar and centre of the torso fixed.
            if (running)
            {
                indices.Clear();
                sleeve = new float[source.Length];
                for (int i=0; i<source.Length; i++)
                {
                    Vector3 p = source[i];
                    if (p.y < hip || p.y > 1.24f) continue;
                    // Each fist is a separate island. Rotate it rigidly with the cuff.
                    bool fist = bottom[Root(i)] >= hip && Mathf.Abs(p.x) > .08f;
                    float radius = new Vector2(p.x, p.z - (p.y - hip) * .28f).magnitude;
                    float weight = Mathf.InverseLerp(.15f, .226f, radius);
                    weight *= Mathf.InverseLerp(1.24f, 1.12f, p.y) * Mathf.InverseLerp(hip, .87f, p.y);
                    if (fist) weight = 1;
                    if (weight <= 0) continue;
                    sleeve[i] = Mathf.SmoothStep(0, 1, weight);
                    indices.Add(i);
                }
                arms = indices.ToArray();
            }
            pose = mesh.vertices;
            directions = mesh.normals;
            filter.sharedMesh = strideMesh = Instantiate(mesh);
            cycle = hip * (running ? 2.1f : 1.36f);
            travel = positive.ankle.z < 0 ? .5f : 0;
        }

        void Stride(bool visible)
        {
            Vector3 delta = transform.position - lastPosition;
            lastPosition = transform.position;
            delta.y = 0;
            bool continuous = sampled && delta.sqrMagnitude < .64f;
            sampled = visible;
            if (!continuous || !visible || Time.deltaTime <= 0) return;
            float distance = delta.magnitude;
            if (!strideChecked && distance > .0001f) PrepareStride();
            if (!strideMesh || distance < .0001f && motion == 0) return;
            travel = Mathf.Repeat(travel + (Vector3.Dot(delta, transform.forward) < 0 ? -distance : distance) / cycle, 1);
            blend = Mathf.MoveTowards(blend, 1, Time.deltaTime * 6);
            motion = Mathf.MoveTowards(motion, Mathf.Clamp01(distance / (Time.deltaTime * .55f)), Time.deltaTime * 5);
            Step(positive, travel, true);
            Step(negative, Mathf.Repeat(travel + .5f, 1), false);
            if (running) SwingArms();
            strideMesh.vertices = pose;
            strideMesh.normals = directions;
        }

        void SwingArms()
        {
            float swing = Mathf.Cos((travel + .07f) * 2 * Mathf.PI) * motion;
            // Rotate back from each sculpted extreme before swinging the opposite arm.
            float sign = positive.ankle.z > 0 ? 1 : -1;
            Quaternion front = Quaternion.Euler(15 * (swing - sign), 0, 0);
            Quaternion back = Quaternion.Inverse(front);
            foreach (int i in arms)
            {
                Vector3 p = source[i];
                Vector3 pivot = new(0, 1.15f, p.x * sign > 0 ? .14f : .05f);
                Quaternion turn = p.x > 0 ? front : back;
                pose[i] = Vector3.Lerp(p, pivot + turn * (p - pivot), sleeve[i] * blend);
                directions[i] = Vector3.Lerp(normals[i], turn * normals[i], sleeve[i] * blend).normalized;
            }
        }

        void Step(Leg leg, float phase, bool right)
        {
            // A planted boot moves back exactly as far as the body advances.
            float stance = running ? .36f : .5f;
            float swing = Mathf.Clamp01((phase - stance) / (1 - stance));
            float lift = Mathf.Sin(swing * Mathf.PI);
            float z = cycle * (stance * .5f - phase + Mathf.SmoothStep(0, 1, swing));
            float height = hip * (.08f + (running ? .25f : .105f) * lift * lift);
            Vector3 ankle = new(0, Mathf.Lerp(hip * .08f, height, motion), Mathf.Lerp(right ? .046f : -.046f, z, motion));
            Vector3 top = Vector3.up * hip;
            Vector3 axis = ankle - top;
            float thigh = (top - leg.knee).magnitude, shin = (leg.ankle - leg.knee).magnitude;
            float along = (axis.sqrMagnitude + thigh * thigh - shin * shin) / (2 * axis.magnitude);
            Vector3 knee = top + axis.normalized * along + Vector3.Cross(axis.normalized, Vector3.right) * Mathf.Sqrt(Mathf.Max(0, thigh * thigh - along * along));
            Quaternion upper = Quaternion.FromToRotation(leg.knee - top, knee - top);
            Quaternion lower = Quaternion.FromToRotation(leg.ankle - leg.knee, ankle - knee);
            Quaternion boot = Quaternion.Euler((running ? 42 : 18) * lift * lift * motion - leg.pitch, 0, 0);
            Vector3 shinAxis = (leg.knee - leg.ankle).normalized;
            foreach (int i in legs)
            {
                Vector3 p = source[i];
                if ((p.x > 0) != right) continue;
                float calf = Vector3.Dot(p - leg.ankle, shinAxis);
                float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(shin + .07f, shin - .07f, calf));
                float f = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.15f, .045f, calf));
                Vector3 legPoint = Vector3.Lerp(top + upper * (p - top), ankle + lower * (p - leg.ankle), k);
                float skin = blend * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(hip - .03f, hip - .21f, p.y));
                pose[i] = Vector3.Lerp(p, Vector3.Lerp(legPoint, ankle + boot * (p - leg.ankle), f), skin);
                Vector3 n = Vector3.Lerp(upper * normals[i], lower * normals[i], k);
                directions[i] = Vector3.Lerp(normals[i], Vector3.Lerp(n, boot * normals[i], f), skin).normalized;
            }
        }

        void OnDestroy() { if (strideMesh) Destroy(strideMesh); }
    }
}
