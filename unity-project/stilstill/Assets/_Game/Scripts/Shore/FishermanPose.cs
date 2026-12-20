using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using static MistAndEcho.Core.Palette;

namespace MistAndEcho.Shore
{
    // The existing SM_Fisherman is a static, single-mesh prop. Give just the preview
    // instance a small skeleton, leaving its shared FBX, import settings and collider intact.
    internal sealed partial class FishermanPose : System.IDisposable
    {
        readonly Transform frame, hips, head, leftBoot, stocking;
        readonly Transform[] upper = new Transform[2], lower = new Transform[2];
        readonly Arm[] arms = new Arm[2];
        readonly MeshRenderer source;
        public Mesh Skin { get; }

        static Transform Joint(Transform parent, string name, Vector3 position)
        {
            var part = new GameObject(name).transform;
            part.SetParent(parent, false);
            part.localPosition = position;
            return part;
        }

        public FishermanPose(Transform actor, PrologueLook look, bool facePositiveZ = false)
        {
            var model = actor.GetComponentInChildren<MeshFilter>(true);
            source = model.GetComponent<MeshRenderer>();
            frame = Joint(actor, "Fisherman • pose", Vector3.zero);
            if (facePositiveZ) frame.localRotation = Quaternion.Euler(0, 180, 0);
            hips = Joint(frame, "Hips", new(0, .87f, 0));
            head = Joint(hips, "Neck", new(.02f, .58f, -.06f));
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                upper[i] = Joint(hips, "Thigh", new(.13f * side, 0, 0));
                lower[i] = Joint(upper[i], "Knee", new(0, -.415f, 0));
                arms[i] = new Arm(frame, side, look, fit: facePositiveZ ? PrologueHand.Fit.Wool : PrologueHand.Fit.Bare);
            }
            // The boot and sole are separate islands on the left shin. Fold them away
            // under the sock during the doorway shot without touching the imported mesh.
            leftBoot = Joint(lower[1], "Left boot", new(.021f,-.27f,0));
            stocking = Joint(lower[1], "Stocking", new(.021f,-.27f,0));
            void Wool(Vector3 at, Vector3 size, Color tint)
            {
                var part = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                part.GetComponent<Collider>().enabled = false;
                part.transform.SetParent(stocking,false);
                part.transform.localPosition = at;
                part.transform.localScale = size;
                part.GetComponent<Renderer>().sharedMaterial=look.Lit(tint);
            }
            Wool(new(0,.026f,0),new(.122f,.341f,.133f),FoliageDry);
            Wool(new(0,-.116f,-.071f),new(.129f,.115f,.259f),FoliageDry);
            Wool(new(0,-.118f,-.159f),new(.121f,.103f,.116f),GroundMuted);
            stocking.gameObject.SetActive(false);
            Transform[] bones = { hips, head, upper[0], lower[0], upper[1], lower[1], leftBoot };
            var bind = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++)
                bind[i] = bones[i].worldToLocalMatrix * frame.localToWorldMatrix;

            Skin = Rig(model, look);
            Skin.bindposes = bind;
            var renderer = frame.gameObject.AddComponent<SkinnedMeshRenderer>();
            var cloth = source.sharedMaterials;
            // Blend the silver and pale locks into a single salt-grey mass in close-ups.
            var grey = look.Lit(Color.Lerp(HeroSecondary,FoliageDry,.24f));
            for (int i=0;i<cloth.Length;i++)
                if (cloth[i].name is "M_RyeSilver" or "M_RyeFlax") cloth[i]=grey;
                else if (cloth[i].name=="M_GroundMuted") cloth[i]=look.Surface("Twill",GroundMuted*1.14f,6,3);
            renderer.sharedMaterials = cloth;
            renderer.bones = bones;
            renderer.rootBone = hips;
            renderer.sharedMesh = Skin;
            renderer.localBounds = new Bounds(Vector3.zero, new(2, 2.6f, 2.5f));
            source.enabled = false;
        }

        // Blender parts use the same metre-space bind pose as the original FBX.
        void Dress(PrologueLook look,Vector3 origin,float scale)
        {
            var asset=look.Art.Get<GameObject>("Art/Prologue/Props/SM_Seafarer.obj");
            var brass=look.Finish(new Color(.96f,.66f,.32f),.42f,.35f);
            foreach(var part in asset.GetComponentsInChildren<MeshFilter>())
            {
                var bone=part.name switch
                {
                    "Buttons" or "Scarf" or "ScarfFold" or "ScarfEdge" => hips,
                    "LeftBuckle" or "LeftStrap" => leftBoot,
                    "RightBuckle" or "RightStrap" => lower[0],
                    _ => head
                };
                var tr=Joint(bone,part.name,bone.InverseTransformPoint(frame.TransformPoint(origin)));
                tr.localScale=Vector3.one*scale;
                tr.gameObject.AddComponent<MeshFilter>().sharedMesh=part.sharedMesh;
                tr.gameObject.AddComponent<MeshRenderer>().sharedMaterial=part.name switch
                {
                    "WatchCap" => look.Surface("Knit",new Color(.68f,.235f,.15f)),
                    "Ribbing" => look.Surface("Knit",new Color(.75f,.305f,.174f)),
                    "Welt" => look.Lit(new Color(.86f,.42f,.185f)),
                    "Hide" => look.Finish(new Color(.28f,.135f,.082f),.25f),
                    "Badge" or "Buttons" or "LeftBuckle" or "RightBuckle" => brass,
                    "LeftStrap" or "RightStrap" => look.Lit(new Color(.29f,.16f,.095f)),
                    "SeaBeard" => look.Lit(new Color(.745f,.718f,.65f)),
                    "Glint" => look.Lit(new Color(.99f,.90f,.71f),1.25f),
                    "Ash" => look.Lit(new Color(.655f,.636f,.595f)),
                    "Salt" => look.Lit(new Color(.82f,.79f,.715f)),
                    "Whiskers" => look.Lit(new Color(.87f,.82f,.71f)),
                    "Frost" => look.Lit(new Color(.91f,.855f,.756f)),
                    "ScarfEdge" => look.Lit(new Color(.6f,.52f,.31f)),
                    "ScarfFold" => look.Surface("Knit",new Color(.091f,.213f,.235f)),
                    _ => look.Surface("Knit",new Color(.14f,.34f,.364f))
                };
            }
        }

        Mesh Rig(MeshFilter model, PrologueLook look)
        {
            using var snapshot = Mesh.AcquireReadOnlyMeshData(model.sharedMesh);
            var data = snapshot[0];
            int n = data.vertexCount;
            using var positions = new NativeArray<Vector3>(n, Allocator.Temp);
            using var directions = new NativeArray<Vector3>(n, Allocator.Temp);
            using var uv = new NativeArray<Vector2>(n, Allocator.Temp);
            data.GetVertices(positions);
            var vertices = positions.ToArray();
            data.GetNormals(directions);
            var normals = directions.ToArray();
            if (data.HasVertexAttribute(VertexAttribute.TexCoord0)) data.GetUVs(0, uv);
            var toFrame = frame.worldToLocalMatrix * model.transform.localToWorldMatrix;
            var bounds = new Bounds();
            for (int i = 0; i < n; i++)
            {
                vertices[i] = toFrame.MultiplyPoint3x4(vertices[i]);
                normals[i] = toFrame.MultiplyVector(normals[i]).normalized;
                if (i == 0) bounds.center = vertices[i];
                else bounds.Encapsulate(vertices[i]);
            }

            // The cabin prop is scaled and recentered. Classify both versions in
            // SM_Fisherman's original metres, with its face towards local -Z.
            float scale = bounds.size.y / 1.765f;
            Vector3 origin = toFrame.MultiplyPoint3x4(Vector3.zero);
            Vector3 Metres(int i) => (vertices[i] - origin) / scale;

            // Reconnect seams duplicated by the FBX importer for normals and UVs.
            // Keep the original render vertices distinct so their hard edges survive.
            var parent = new int[n];
            var seams = new Dictionary<Vector3, int>(n);
            for (int i = 0; i < n; i++)
            {
                if (!seams.TryGetValue(vertices[i], out int first)) seams.Add(vertices[i], first = i);
                parent[i] = first;
            }
            int Root(int i)
            {
                while (parent[i] != i) i = parent[i] = parent[parent[i]];
                return i;
            }
            var triangles = new int[data.subMeshCount][];
            for (int i = 0; i < triangles.Length; i++)
            {
                using var buffer = new NativeArray<int>(data.GetSubMesh(i).indexCount, Allocator.Temp);
                data.GetIndices(buffer, i);
                triangles[i] = buffer.ToArray();
                for (int k = 0; k < buffer.Length; k += 3)
                {
                    int root = Root(buffer[k]);
                    parent[Root(buffer[k + 1])] = root;
                    parent[Root(buffer[k + 2])] = root;
                }
            }

            var islands = new Dictionary<int, Bounds>();
            for (int i = 0; i < n; i++)
            {
                int root = Root(i);
                Vector3 p = Metres(i);
                if (!islands.TryGetValue(root, out var box)) box = new Bounds(p, Vector3.zero);
                else box.Encapsulate(p);
                islands[root] = box;
            }

            // The hands and cuffs are individual islands. Both sleeves, however,
            // are welded into a single wool shell. Retain all the separate trim.
            var hide = new HashSet<int>();
            int coat = -1;
            foreach (var part in islands)
            {
                var min = part.Value.min;
                var max = part.Value.max;
                if (part.Value.size.x > .63f && min.y > .70f && max.y < 1.48f) coat = part.Key;
                if (min.y > 1.18f && max.y < 1.39f && min.z < -.25f ||
                    min.y > .71f && max.y < .99f && min.x > .22f && max.z > .04f)
                    hide.Add(part.Key);
            }
            hide.Add(coat);
            Dress(look,origin,scale);
            // Replace only the brim, crown, old crest and facial locks. Keep the
            // original brows and the hair behind the ears, which share materials.
            var slots=source.sharedMaterials;
            for(int i=0;i<triangles.Length;i++)
            {
                string mat=slots[i].name;
                if (mat is not ("M_RyeScarf" or "M_RyeCord" or "M_RyeSilver" or "M_RyeFlax")) continue;
                for(int j=0;j<triangles[i].Length;j+=3)
                {
                    int vertex=triangles[i][j];
                    int root=Root(vertex);
                    var piece=islands[root];
                    if ((mat is "M_RyeScarf" or "M_RyeCord") && piece.min.y>1.61f ||
                        (mat is "M_RyeSilver" or "M_RyeFlax") && piece.min.y>1.33f &&
                        piece.min.y<1.53f && piece.max.z<-.08f && piece.min.z<-.155f)
                        hide.Add(root);
                }
            }

            var points = new List<Vector3>(n);
            var shading = new List<Vector3>(n);
            var coords = new List<Vector2>(n);
            var weights = new List<BoneWeight>(n);
            var remap = new int[n];
            for (int i = 0; i < n; i++)
            {
                int root = Root(i);
                if (hide.Contains(root)) continue;
                remap[i] = points.Count;
                Vector3 v = vertices[i];
                var piece = islands[root];
                if (piece.min.y>1.30f && piece.max.y<1.6f && piece.min.z>-.164f &&
                    piece.max.z<.026f && piece.size.y>.19f && Metres(i).y<1.485f)
                {
                    v.x = Mathf.Lerp(origin.x+.025f*scale,v.x,.69f);
                    v.z -= .016f*scale;
                }
                points.Add(v);
                shading.Add(normals[i]);
                coords.Add(uv[i]);
                var box = islands[root];
                Vector3 p = Metres(i);
                int first = 0;
                // Keep the beard attached to the chin and the entire boots on the shins.
                bool beard = box.min.y>1.327f && box.min.z<-.158f && box.max.z<-.083f;
                float mix = beard || box.min.y > 1.34f && box.max.y > 1.49f ? 1 :
                    Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.405f, 1.494f, p.y));
                if (box.min.y < .30f || (box.min.y > .36f && box.max.y < .46f))
                {
                    if (box.center.x>0 && box.max.y<.46f) { first=5; mix=1; }
                    else
                    {
                        first = box.center.x < 0 ? 2 : 4;
                        mix = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.54f, .43f, p.y));
                    }
                }
                weights.Add(new BoneWeight
                {
                    boneIndex0 = first, weight0 = 1 - mix,
                    boneIndex1 = first + 1, weight1 = mix
                });
            }

            var mesh = new Mesh { name = "Fisherman • articulated", indexFormat = model.sharedMesh.indexFormat };
            bool tailored = false;
            for (int i = 0; i < triangles.Length; i++)
            {
                var indices = new List<int>();
                var src = triangles[i];
                for (int j = 0; j < src.Length; j += 3)
                {
                    int root = Root(src[j]);
                    if (root == coat && !tailored)
                    {
                        AddCoat(points, shading, coords, weights, indices, origin, scale);
                        tailored = true;
                    }
                    if (hide.Contains(root)) continue;
                    indices.Add(remap[src[j]]);
                    indices.Add(remap[src[j+1]]);
                    indices.Add(remap[src[j+2]]);
                }
                triangles[i] = indices.ToArray();
            }
            mesh.SetVertices(points);
            mesh.SetNormals(shading);
            mesh.SetUVs(0, coords);
            mesh.subMeshCount = data.subMeshCount;
            for (int i = 0; i < triangles.Length; i++) mesh.SetIndices(triangles[i], MeshTopology.Triangles, i);
            mesh.boneWeights = weights.ToArray();
            return mesh;
        }

        // Cross-sections measured on the FBX at the hem, waist, chest and collar.
        // Leave room for the original piping, brass buttons, belt and satchel.
        static void AddCoat(List<Vector3> points, List<Vector3> normals, List<Vector2> uv,
            List<BoneWeight> weights, List<int> triangles, Vector3 origin, float scale)
        {
            const int count = 32;
            var rings = new (float y, float width, float front, float back)[]
            {
                (.738f,.253f,-.187f,.184f), (.757f,.267f,-.201f,.195f),
                (.86f,.25f,-.193f,.19f), (.98f,.229f,-.174f,.17f),
                (1.055f,.213f,-.169f,.164f), (1.18f,.222f,-.195f,.153f),
                (1.26f,.244f,-.204f,.144f), (1.34f,.248f,-.194f,.12f),
                (1.391f,.239f,-.164f,.088f), (1.422f,.197f,-.139f,.052f),
                (1.452f,.093f,-.099f,.012f)
            };
            for (int row = 0; row < rings.Length; row++)
            {
                var r = rings[row];
                Vector3 Section(int k, float x, float z)
                {
                    var q = rings[Mathf.Clamp(k, 0, rings.Length-1)];
                    return new Vector3(q.width*x, q.y, Mathf.Lerp(q.front, q.back, (z+1)*.5f));
                }
                int start = points.Count;
                for (int j = 0; j < count; j++)
                {
                    float angle = 2*Mathf.PI*j/count, x = Mathf.Sin(angle), z = Mathf.Cos(angle);
                    points.Add(origin + Section(row, x, z)*scale);
                    var vertical = Section(row+1,x,z) - Section(row-1,x,z);
                    var tangent = new Vector3(r.width*z,0,(r.front-r.back)*.5f*x);
                    normals.Add(Vector3.Cross(tangent,vertical).normalized);
                    uv.Add(new Vector2((float)j/count,(float)row/(rings.Length-1)));
                    weights.Add(new BoneWeight { boneIndex0 = 0, weight0 = 1 });
                    if (row == 0) continue;
                    int a = start + j, b = start + (j+1)%count;
                    triangles.Add(a-count); triangles.Add(b-count); triangles.Add(a);
                    triangles.Add(a); triangles.Add(b-count); triangles.Add(b);
                }
            }
        }

        public void Apply(float sitting, float pitch = 0, float yaw = 0,
            Vector3? right = null, Vector3? left = null, float stride = 0)
        {
            float breath = Mathf.Sin(Time.time * 2.13f);
            float drop = sitting * .31f;
            float knee = Mathf.Acos(1 - drop / .415f) * Mathf.Rad2Deg;
            hips.localPosition = new Vector3(.009f * stride, .87f - drop, 0);
            hips.localRotation = Quaternion.Euler(-sitting * 7 - breath * .6f, 0, stride * 2);
            head.localRotation = Quaternion.Euler(-Mathf.Clamp(pitch,-10,17)+breath,
                Mathf.Clamp(yaw,-29,29)+Mathf.Sin(Time.time*1.19f),-1.6f);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                float swing = side * stride * 17;
                upper[i].localRotation = Quaternion.Euler(knee + swing + 7 * sitting, -side * sitting * 8, 0);
                lower[i].localRotation = Quaternion.Euler(-knee - Mathf.Max(0, swing * .66f), 0, 0);
            }
            ReachArms(right,left,stride,sitting);
        }

        void ReachArms(Vector3? right, Vector3? left, float stride, float sitting)
        {
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                float swing = side * stride * 17;
                Vector3? aim = i == 0 ? right : left;
                Vector3 atRest = new(.287f * side, .791f, -.111f + swing * .006f);
                Vector3 lap = new(.16f * side, .745f, -.34f);
                Vector3 palm = aim.HasValue ? frame.InverseTransformPoint(aim.Value) : Vector3.Lerp(atRest, lap, sitting);
                arms[i].Reach(frame.InverseTransformPoint(hips.TransformPoint(new(.205f * side, .457f, -.03f))), palm);
            }
        }

        public void RescueGrip(float hold, float reach, Quaternion reachRotation)
        {
            var handle = Quaternion.LookRotation(-frame.forward, Vector3.up);
            arms[0].Turn(Quaternion.Slerp(arms[0].Palm.rotation,handle,hold), hold);
            arms[1].Turn(Quaternion.Slerp(arms[1].Palm.rotation,reachRotation,reach), .24f*(1-reach));
        }

        // Bend from the hip, leaving the planted boots and the wooden chair in world space.
        public void Serve(float lean, float step, Vector3 rail, Vector3 cup, float rightGrip, float leftGrip, float leaveRail, Quaternion wristTurn)
        {
            hips.localRotation *= Quaternion.Euler(-lean,0,0);
            for (int i=0; i<2; i++)
            {
                float foot = Mathf.SmoothStep(0,1,Mathf.InverseLerp(i==1 ? .02f : .52f,i==1 ? .48f : .98f,step));
                float separation = .33f*(foot-step);
                float swing = Mathf.Asin(separation/.79f)*Mathf.Rad2Deg;
                float bend = 12*Mathf.Sin(foot*Mathf.PI);
                upper[i].localRotation = Quaternion.Euler(lean,0,0)*Quaternion.Euler(bend,0,swing);
                lower[i].localRotation = Quaternion.Euler(-2*bend,0,0);
            }
            ReachArms(rail,cup,0,0);
            var overRail = Quaternion.LookRotation(Vector3.right,Vector3.up);
            arms[0].Turn(Quaternion.Slerp(overRail,arms[0].Palm.rotation,leaveRail),rightGrip);
            var aroundHandle = wristTurn*Quaternion.LookRotation(Vector3.back, Vector3.right);
            arms[1].Turn(Quaternion.Slerp(arms[1].Palm.rotation,aroundHandle,leftGrip),leftGrip);
        }

        public Arm Right => arms[0];
        public Arm Left => arms[1];

        public void FavourAnkle(float amount)
        {
            hips.localPosition+=new Vector3(-.037f,-.003f,0)*amount;
            for (int i=0;i<2;i++)
            {
                // Both feet stay planted laterally as the left knee folds forward.
                float bend=i==0 ? 0 : 7*amount;
                upper[i].localRotation=Quaternion.Inverse(hips.localRotation)*Quaternion.Euler(bend,0,4*amount);
                lower[i].localRotation=Quaternion.Euler(-bend,0,0);
            }
        }

        public void RemoveBoot(bool off)
        {
            if (stocking.gameObject.activeSelf == off) return;
            leftBoot.localScale = off ? Vector3.one*.001f : Vector3.one;
            stocking.gameObject.SetActive(off);
        }

        public void Dispose()
        {
            if (source) source.enabled = true;
            if (frame) Object.Destroy(frame.gameObject);
            if (Skin) Object.Destroy(Skin);
        }

        // Two-link reach with an outward pole so elbows stay clear of the coat.
        internal sealed class Arm
        {
            readonly int side;
            readonly Transform upper, fore, palm;
            readonly Transform elbow, cuff;
            readonly PrologueHand hand;
            readonly bool cup, player, atTable;
            Vector3 shoulderAt;
            public Transform Palm => palm;

            public Arm(Transform parent, int side, PrologueLook look, bool rye = false,
                PrologueHand.Fit fit = PrologueHand.Fit.Bare, bool atTable = false)
            {
                this.atTable = atTable;
                this.side = side;
                player = rye;
                cup = fit == PrologueHand.Fit.Cup;
                Color coat = rye ? HeroPrimary : GroundMuted;
                Transform Piece(Transform pivot, string label, Vector3 p, Vector3 size, Color tint,
                    PrimitiveType type = PrimitiveType.Sphere)
                {
                    var item = GameObject.CreatePrimitive(type);
                    item.GetComponent<Collider>().enabled = false;
                    item.name = label;
                    item.transform.SetParent(pivot, false);
                    item.transform.localPosition = p;
                    item.transform.localScale = size;
                    item.GetComponent<Renderer>().sharedMaterial = look.Lit(tint);
                    return item.transform;
                }

                upper = Joint(parent, "Shoulder", Vector3.zero);
                fore = Joint(parent, "Forearm", Vector3.zero);
                palm = Joint(parent, side<0 ? "Palm L" : "Palm R", Vector3.zero);
                if (!rye) palm.name = side<0 ? "Fisherman • right hand" : "Fisherman • left hand";
                if (rye) Piece(upper, "Sleeve", new(0, .5f, 0), new(.177f, 1.48f, .193f), coat)
                    .GetComponent<Renderer>().sharedMaterial=look.Surface("Twill",coat*1.13f,3,2);
                else
                {
                    var sleeve=Joint(upper,"Sleeve",Vector3.zero);
                    Cloth(sleeve,PrologueForms.Sections(look,"Oilskin shoulder",.033f,
                        (-.205f,.038f,.04f,0,0),(-.145f,.071f,.072f,0,0),(-.034f,.091f,.091f,0,0),
                        (.09f,.094f,.095f,0,0),(.17f,.092f,.094f,0,0),(.195f,.096f,.097f,0,0),
                        (.224f,.092f,.093f,0,0),(.56f,.085f,.087f,0,0),(.72f,.077f,.081f,0,0),
                        (.78f,.081f,.084f,0,0),(.83f,.075f,.076f,0,0),(.93f,.076f,.074f,0,0),
                        (1.05f,.06f,.06f,0,0)),coat);
                }
                elbow = Piece(parent, "Elbow", Vector3.zero, new(.144f, .154f, .152f), coat);
                void Cloth(Transform tr, Mesh mesh, Color tint)
                {
                    tr.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                    tr.gameObject.AddComponent<MeshRenderer>().sharedMaterial=tr==cuff
                        ? look.Surface("Knit",tint*1.22f,2,1)
                        : look.Surface("Twill",tint*1.13f,2,3);
                }
                Cloth(fore,PrologueForms.Sections(look,"Tapered sleeve",.036f,
                    (-.08f,.062f,.063f,0,0),(.04f,.074f,.075f,0,0),(.31f,.071f,.074f,0,0),
                    (.63f,.061f,.063f,0,0),(.75f,.063f,.064f,0,0),(.91f,.050f,.050f,0,0),
                    (1.01f,.038f,.037f,0,0)),coat);
                cuff=Joint(parent,"Ribbed cuff",Vector3.zero);
                if (atTable)
                {
                    var wool=Color.Lerp(coat,OvercastSky,.18f);
                    Cloth(cuff,PrologueForms.Sections(look,"Gathered wool",.055f,
                        (-.052f,.049f,.047f,0,0),(-.044f,.054f,.051f,.002f,0),
                        (-.031f,.048f,.047f,0,.002f),(-.025f,.05f,.047f,-.001f,0),
                        (-.013f,.043f,.043f,0,0),(.003f,.041f,.039f,0,0),
                        (.008f,.042f,.04f,0,0),(.012f,.04f,.038f,0,0),(.012f,.029f,.027f,0,0)),wool);
                }
                else
                {
                    Cloth(cuff,PrologueForms.Sections(look,"Turned edge",.028f,
                        (-.052f,.05f,.05f,0,0),(-.012f,.056f,.056f,0,0),(.004f,.054f,.054f,0,0),
                        (.015f,.048f,.047f,0,0),(.023f,.039f,.034f,0,0),(.024f,.027f,.021f,0,0)),HeroPrimary);
                    Piece(cuff,"Piping",new(0,-.008f,0),new(.113f,.002f,.113f),TimberDark,PrimitiveType.Cylinder);
                }
                hand = new PrologueHand(palm,look,rye ? -side : side,rye,fit);
            }

            static void Sleeve(Transform sleeve, Vector3 start, Vector3 end)
            {
                sleeve.localPosition = start;
                sleeve.localRotation = Quaternion.FromToRotation(Vector3.up, end - start);
                sleeve.localScale = new(1, (end - start).magnitude, 1);
            }

            public void Reach(Vector3 shoulder, Vector3 target)
            {
                shoulderAt = shoulder;
                palm.localPosition = target;
                if (cup) return; // HoldCup supplies the contact frame before solving the elbow.
                if (!player) hand.Bend(.19f);
                Vector3 forward = (target - JointFor(target)).normalized;
                Vector3 dorsal = player ? Vector3.up : Vector3.Lerp(Vector3.up, Vector3.right*side,
                    Mathf.InverseLerp(.6f,.96f,-forward.y));
                palm.localRotation = Quaternion.LookRotation(forward, dorsal);
                Solve();
            }

            Vector3 JointFor(Vector3 point, float carrying = 0)
            {
                Vector3 direction = point - shoulderAt;
                Vector3 rest = cup ? new(side*.71f,-.75f,-.69f) : new(side * .42f, -1, player ? -.46f : .56f);
                // Raise the elbow as the wrist turns over the bail, clear of the hot rim.
                var pole = Vector3.ProjectOnPlane(Vector3.Lerp(rest,new(side*.86f,-.54f,.45f),carrying),direction).normalized;
                float bend = Mathf.Sqrt(Mathf.Max(.0005f, .296f * .296f - .25f * direction.sqrMagnitude));
                return (shoulderAt + point) * .5f + pole * bend;
            }

            public void Turn(Quaternion rotation, float curl, float carrying = 0)
            {
                palm.rotation = rotation;
                hand.Bend(curl);
                Solve(carrying);
            }

            internal void WrapBail(float radius,float amount) => hand.WrapBail(radius,amount);

            internal void RestOn(Bounds surface)
            {
                float lift=hand.Clearance(palm.localToWorldMatrix,surface);
                if (lift<=0) return;
                palm.position+=Vector3.up*lift;
                Solve();
            }

            internal void Cradle(float weight) => hand.Cradle(weight);

            internal void PointAt(Quaternion angle)
            {
                palm.rotation = angle;
                hand.Point(player ? -side : side);
                Solve();
            }

            void Solve(float carrying = 0)
            {
                var wrist = palm.localPosition + palm.localRotation*hand.Wrist;
                var joint = JointFor(wrist,carrying);
                var toPalm = (palm.localPosition-wrist).normalized;
                if (atTable)
                {
                    // The hand is constrained by its prop. Move the elbow instead of
                    // kinking the wrist as the fingers close or the hand leaves frame.
                    var forearm=wrist-joint;
                    var direction=Vector3.RotateTowards(toPalm,forearm.normalized,24*Mathf.Deg2Rad,0);
                    joint=wrist-direction*forearm.magnitude;
                }
                elbow.localPosition = joint;
                cuff.localPosition = wrist;
                cuff.localRotation = Quaternion.FromToRotation(Vector3.up,
                    Vector3.Slerp((wrist-joint).normalized,toPalm,.72f));
                Sleeve(upper, shoulderAt, joint);
                Sleeve(fore, joint, wrist);
                if (atTable)
                {
                    // Carry the back-of-hand normal through the cuff instead of
                    // letting FromToRotation pick an unrelated roll for each piece.
                    var back=palm.localRotation*Vector3.up;
                    var axis=(wrist-joint).normalized;
                    fore.localRotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(back,axis),axis);
                    var seam=Vector3.Slerp(axis,toPalm,.58f);
                    cuff.localRotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(back,seam),seam);
                }
            }
        }
    }

    public sealed partial class CabinPreview
    {
        FishermanPose fishermanPose;

        void PoseFisherman(float sitting, float pitch = 0, float yaw = 0,
            Vector3? right = null, Vector3? left = null, float stride = 0)
        {
            if (fishermanPose == null)
            {
                fishermanPose = new FishermanPose(fisherman, look);
                owned.Add(fishermanPose.Skin);
            }
            fishermanPose.Apply(sitting, pitch, yaw, right, left, stride);
        }
    }
}