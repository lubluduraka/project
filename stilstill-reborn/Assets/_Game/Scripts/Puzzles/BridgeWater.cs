using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MistAndEcho.Puzzles
{
    internal sealed class BridgeWater
    {
        public const float Landing = 5.6f;
        const float Surface = -.69f; // Stream_Water top at -.70 in VeilLandscape.
        readonly Transform root;
        readonly GameObject span, guards, pool;
        readonly Collider[] deck;
        readonly Renderer[] fences;
        readonly Material timber, reflection, spray;
        readonly AudioSource sound;
        readonly Mesh quad;
        readonly List<Renderer> abutments = new();
        readonly MaterialPropertyBlock warmth = new();
        static readonly int Tint = Shader.PropertyToID("_Color");
        static readonly int Emission = Shader.PropertyToID("_Glow");
        readonly List<Part> parts = new();
        readonly Mesh swarm;
        readonly Material glow, halo;
        readonly GameObject fireflies;
        float direction;
        sealed class Part
        {
            public Transform item, drops;
            public Vector3 rest, size;
            public Renderer render;
        }

        public BridgeWater(Transform root, GameObject span, GameObject guards)
        {
            this.root = root;
            this.span = span;
            this.guards = guards;
            deck = span.GetComponentsInChildren<Collider>(true);
            fences = guards.GetComponentsInChildren<Renderer>(true);
            // The six fixed meshes share materials with the village. Only override the bridge instances.
            foreach (Transform child in root)
                if (child.name.StartsWith("BrokenBridge_Veil_") && child.TryGetComponent<Renderer>(out var r)
                    && r.sharedMaterial && r.sharedMaterial.HasProperty(Emission))
                    abutments.Add(r);
            timber = new Material(Resources.Load<Shader>("Chapter01/BridgeWood"));
            halo = new Material(Resources.Load<Shader>("Chapter01/BridgeHalo"));
            var layers = new[] { timber, halo };
            reflection = new Material(Resources.Load<Shader>("Chapter01/BridgeWater"));
            var scale = root.lossyScale;
            reflection.SetVector("_InvScale", new Vector4(1f / scale.x, 1f / scale.z, 0, 0));
            spray = new Material(reflection);
            spray.SetFloat("_Spray", 1);
            quad = new Mesh { name = "Bridge water sheet" };
            quad.vertices = new[] { new Vector3(-.5f,0), new Vector3(.5f,0), new Vector3(-.5f,1), new Vector3(.5f,1) };
            quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
            quad.triangles = new[] { 0,2,1, 1,2,3 };
            pool = Sheet("Water memory", reflection).gameObject;
            pool.transform.localPosition = new Vector3(0,Surface,-5);
            pool.transform.localRotation = Quaternion.Euler(90,0,0);
            pool.transform.localScale = new Vector3(10,10,1);
            pool.SetActive(false);
            swarm = MakeSwarm();
            glow = new Material(reflection);
            glow.SetFloat("_Spray", 2);
            glow.SetFloat("_DestBlend", (float)UnityEngine.Rendering.BlendMode.One);
            glow.renderQueue = 3010;
            fireflies = Sheet("Bridge fireflies", glow).gameObject;
            fireflies.GetComponent<MeshFilter>().sharedMesh = swarm;
            fireflies.SetActive(false);
            foreach (Transform item in span.transform)
            {
                if (item.name != "Trim") continue;
                var part = new Part { item=item, rest=item.localPosition, size=item.localScale,
                    render=item.GetComponent<Renderer>() };
                // Draw the same single-submesh plank again after all opaque wood has written depth.
                part.render.sharedMaterials = layers;
                if (part.rest.y < 0)
                {
                    part.drops = Sheet("Runoff", spray);
                    part.drops.localRotation = Quaternion.Euler(0,90,0);
                    part.drops.gameObject.SetActive(false);
                }
                parts.Add(part);
            }
            sound = root.gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            MistAndEcho.Narrative.VeilAudio.Route(sound, "SFX");
            sound.clip = Resources.Load<AudioClip>("Chapter01/BridgeWaterCue");
            sound.volume = .7f * MistAndEcho.UI.SettingsManager.Current.sfxVolume;
        }

        Transform Sheet(string name, Material material)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(root,false);
            obj.AddComponent<MeshFilter>().sharedMesh = quad;
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return obj.transform;
        }

        public void Begin(bool east)
        {
            direction = east ? -1 : 1;
            fireflies.SetActive(true);
            SetFenceHeight(1);
            foreach (var collider in deck) collider.enabled = false;
            span.SetActive(true);
            pool.SetActive(true);
            sound.volume = .7f * MistAndEcho.UI.SettingsManager.Current.sfxVolume;
            sound.Play();
        }

        static float Ease(float value) => Mathf.SmoothStep(0,1,value);

        void WarmEnds(float strength)
        {
            foreach (var r in abutments)
            {
                if (!r) continue;
                r.GetPropertyBlock(warmth);
                var material = r.sharedMaterial;
                var tint = material.GetColor(Tint);
                warmth.SetColor(Tint, tint * new Color(1f+.48f*strength,1f+.06f*strength,1f-.21f*strength,1));
                warmth.SetFloat(Emission, material.GetFloat(Emission)+.23f*strength);
                r.SetPropertyBlock(warmth);
            }
        }

        // Only the two batched meshes move. The guard colliders stay at deck height.
        void SetFenceHeight(float height)
        {
            foreach (var fence in fences)
            {
                fence.enabled = height > .001f;
                fence.transform.localScale = new Vector3(1,Mathf.Max(.001f,height),1);
            }
        }

        public void ClosePassage()
        {
            foreach (var collider in deck) collider.enabled = false;
            guards.SetActive(true);
        }

        public void Tick(float age, float fade = -1, float exitSide = 0, float playerX = 0, float guideSeconds = 0)
        {
            // Freeze construction on an early departure. Keep ripples and motes moving.
            if (fade >= 0)
            {
                sound.volume = .7f * MistAndEcho.UI.SettingsManager.Current.sfxVolume * (1-Ease(fade/.58f));
                SetFenceHeight(Mathf.Max(1-Ease(age/.36f),Ease((fade-.68f)/.32f)));
            }
            else if (age >= Landing && guards.activeSelf)
            {
                foreach (var collider in deck) collider.enabled = true;
                guards.SetActive(false);
            }
            else if (age < Landing)
                SetFenceHeight(1-Ease(age/.36f));

            fade = Mathf.Max(0,fade);
            float clock = age + Mathf.Max(guideSeconds, fade * EchoBridge.FadeSeconds);
            float dissolveDirection = exitSide == 0 ? direction : -exitSide;
            float guide = Ease(guideSeconds/.4f)*(1-Ease((fade-.52f)/.35f));
            var trail = new Vector4(playerX, exitSide, guide, clock);
            glow.SetVector("_Trail",trail);
            timber.SetVector("_Trail",trail);
            reflection.SetFloat("_Age",clock);
            reflection.SetFloat("_Dissolve",fade);
            spray.SetFloat("_Dissolve",fade);
            timber.SetFloat("_Dissolve",fade);
            halo.SetFloat("_Dissolve",fade);
            glow.SetFloat("_Dissolve",fade);
            spray.SetFloat("_Age",age);
            timber.SetFloat("_Age",age);
            timber.SetFloat("_Dir",dissolveDirection / root.lossyScale.x); timber.SetFloat("_Origin",root.position.x);
            halo.SetFloat("_Age",age);
            halo.SetFloat("_Dir",dissolveDirection / root.lossyScale.x);
            halo.SetFloat("_Origin",root.position.x);
            glow.SetFloat("_Age",clock);
            float warning = Ease((age-Landing-EchoBridge.Duration+1.25f)/1.25f);
            float amount = Ease(age/.95f)*(1-.24f*warning)*(1-Ease((fade-.12f)/.88f));
            glow.SetFloat("_Fade", amount);
            WarmEnds(amount * Ease((age-1.6f)/2.3f));
            float railProgress = Mathf.Clamp01((age - Landing) / 1.53f);
            foreach (var part in parts)
            {
                var p = part.rest;
                if (part.drops)
                {
                    float order = Mathf.InverseLerp(-1.6875f,1.6875f,p.x*direction);
                    // Keep the original contact times in sync with the wooden impacts.
                    float t = (age - 2.37f - 2.44f*order)/.78f;
                    part.render.enabled = t > 0;
                    var target = span.transform.TransformPoint(p);
                    float height = target.y-root.position.y-Surface;
                    float lift = Ease(t/.68f);
                    float crest = Ease((t-.18f)/.5f)*(1-Ease((t-.68f)/.32f));
                    float retreat = Mathf.InverseLerp(1.6875f,-1.6875f,p.x*dissolveDirection);
                    float sink = Ease((fade-.16f-.42f*retreat)/.34f);
                    float offset = .30f*crest - (height+.06f)*(1-lift) - sink*height*.84f;
                    part.item.localRotation = Quaternion.Euler(0,0,18f*direction*crest);
                    part.item.position = target + Vector3.up*offset;
                    float length = (height+offset-.055f)*Ease((1.46f-t)/.46f);
                    bool show = length > .01f;
                    if (part.drops.gameObject.activeSelf != show) part.drops.gameObject.SetActive(show);
                    if (show)
                    {
                        part.drops.localPosition = new Vector3(root.InverseTransformPoint(target).x,Surface+height+offset-.055f-length,0);
                        part.drops.localScale = new Vector3(2.58f,length,1);
                    }
                }
                else
                {
                    float progress = railProgress;
                    if (part.size.x > 1)
                    {
                        part.item.localScale = new Vector3(part.size.x*progress,part.size.y,part.size.z);
                        part.item.localPosition = p - Vector3.right*(.5f*part.size.x*direction*(1-progress));
                    }
                    else
                    {
                        float rise = Ease((progress-.5f-p.x*direction/3.77f+.08f)*7);
                        part.item.localScale = new Vector3(part.size.x,part.size.y*rise,part.size.z);
                        part.item.localPosition = p-Vector3.up*(.5f*part.size.y*(1-rise));
                        progress = rise;
                    }
                    part.render.enabled = progress > .001f;
                }
            }
        }

        // A single mesh of camera-facing sprites. Animate in the shader without touching the camera.
        static Mesh MakeSwarm()
        {
            const int count = 84;
            var random = new System.Random(481);
            float Range(float min, float max) => Mathf.Lerp(min,max,(float)random.NextDouble());
            var vertices = new Vector3[count*4];
            var uv = new Vector2[count*4];
            var indices = new int[count*6];
            for (int i=0; i<count; i++)
            {
                var center = new Vector3(Range(-3.4f,3.4f),Range(.18f,2.1f),Range(-2.25f,2.25f));
                int v = 4*i, t = 6*i;
                for (int j=0; j<4; j++)
                {
                    vertices[v+j] = center;
                    uv[v+j] = new Vector2(j%2,j/2);
                }
                indices[t] = v; indices[t+1] = v+2; indices[t+2] = v+1;
                indices[t+3] = v+1; indices[t+4] = v+2; indices[t+5] = v+3;
            }
            return new Mesh { name="Fireflies", vertices=vertices, uv=uv, triangles=indices,
                bounds=new Bounds(Vector3.up, new Vector3(9,4,6)) };
        }

        public void End()
        {
            WarmEnds(0);
            fireflies.SetActive(false);
            sound.Stop();
            pool.SetActive(false);
            foreach (var part in parts) if (part.drops) part.drops.gameObject.SetActive(false);
            span.SetActive(false);
            guards.SetActive(true);
            SetFenceHeight(1);
        }

        public void Dispose()
        {
            Object.Destroy(swarm);
            Object.Destroy(glow);
            Object.Destroy(halo);
            Object.Destroy(quad);
            Object.Destroy(reflection);
            Object.Destroy(spray);
            Object.Destroy(timber);
        }
    }
}
