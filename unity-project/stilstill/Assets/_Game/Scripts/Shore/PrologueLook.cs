using System.Collections.Generic;
using MistAndEcho.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MistAndEcho.Shore
{
    // One instance per stage. Never write into a project material or the game's volume profile.
    internal sealed class PrologueLook : System.IDisposable
    {
        readonly List<Object> owned = new();
        readonly Dictionary<(Color, float), Material> paints = new();
        readonly Dictionary<(Color, float, float), Material> timber = new();
        readonly Dictionary<(Color, float), Material> halos = new();
        readonly Material oak;
        readonly Shader effect;
        readonly Volume volume;
        Sprite curtain;
#if UNITY_EDITOR
        readonly Canvas debugCanvas;
        readonly bool hadDebug;
#endif

        internal CabinArt Art { get; }

        internal PrologueLook(Camera eye, CabinArt art = null)
        {
            Art = art ?? new CabinArt();
#if UNITY_EDITOR
            var debug = Object.FindAnyObjectByType<EditorCoordsOverlay>();
            if (debug)
            {
                debugCanvas = debug.GetComponent<Canvas>();
                hadDebug = debugCanvas && debugCanvas.enabled;
                if (debugCanvas) debugCanvas.enabled = false;
            }
#endif
            eye.allowHDR = true;
            eye.allowMSAA = false;
            var data = eye.GetUniversalAdditionalCameraData();
            data.antialiasing = AntialiasingMode.None;
            data.renderPostProcessing = true;
            volume = new GameObject("Prologue • light").AddComponent<Volume>();
            volume.transform.SetParent(eye.transform.parent, false);
            volume.isGlobal = true;
            volume.priority = 12;
            var profile = volume.sharedProfile = Keep(ScriptableObject.CreateInstance<VolumeProfile>());
            var tone = Keep(profile.Add<Tonemapping>());
            tone.mode.Override(TonemappingMode.Neutral);
            var vignette = Keep(profile.Add<Vignette>());
            vignette.color.Override(Palette.ShadowCool * .35f);
            vignette.intensity.Override(.238f);
            vignette.smoothness.Override(.58f);
            var bloom = Keep(profile.Add<Bloom>());
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(.31f);
            bloom.scatter.Override(.63f);
            var grade = Keep(profile.Add<ColorAdjustments>());
            grade.postExposure.Override(.28f);
            grade.contrast.Override(4);
            grade.saturation.Override(-5);

            effect = Resources.Load<Shader>("PrologueLight");
            // The wreck already references oak; the procedural cabin owns its own catalog.
            if (art != null) oak = art.Get<Material>("Art/Materials/M_RyeOak.mat");
            else foreach (var renderer in eye.transform.root.GetComponentsInChildren<Renderer>(true))
                if (renderer.sharedMaterial && renderer.sharedMaterial.name == "M_RyeOak")
                {
                    oak = renderer.sharedMaterial;
                    break;
                }
        }

        T Keep<T>(T obj) where T : Object
        {
            owned.Add(obj);
            return obj;
        }

        internal Mesh Geometry(string name) => Keep(new Mesh { name = name });

        internal Material Lit(Color tint, float glow = 0)
        {
            if (paints.TryGetValue((tint, glow), out var m)) return m;
            m = Keep(new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = tint });
            m.SetFloat("_Smoothness", .14f);
            if (glow > 0)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", tint.linear * glow);
            }
            return paints[(tint, glow)] = m;
        }

        // Keep close-up finishes separate from the shared matte paint of the same colour.
        internal Material Finish(Color tint, float smoothness, float metallic = 0)
        {
            var material = Keep(new Material(Lit(tint)));
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            return material;
        }

        // One finish for the recovered lighter, including the unlit wick in the shipwreck prefab.
        internal void ColdMetal(Transform root)
        {
            var casing = Finish(Color.Lerp(Palette.OvercastSky,Palette.FogMist,.31f), .46f, .52f);
            var trim = Finish(Palette.FogMist, .58f, .65f);
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var slots = renderer.sharedMaterials;
                for (int i=0;i<slots.Length;i++)
                {
                    if (!slots[i]) continue;
                    slots[i] = slots[i].name switch
                    {
                        "M_AccentWarm_Emissive" => Lit(Palette.HeroPrimary),
                        "M_GroundMuted" => casing,
                        "M_FoliageDry" => trim,
                        _ => slots[i]
                    };
                }
                renderer.sharedMaterials = slots;
            }
        }

        readonly Dictionary<(string,Color,float,float),Material> fabrics=new();
        internal Material Surface(string pattern,Color tint,float u=1,float v=1)
        {
            var key=(pattern,tint,u,v);
            if(fabrics.TryGetValue(key,out var existing)) return existing;
            var finish=Finish(tint,.105f);
            var map=Art.Get<Texture2D>("Art/Textures/Evidence/T_Evening"+pattern+".png");
            finish.SetTexture("_BaseMap",map);
            finish.SetTextureScale("_BaseMap",new Vector2(u,v));
            return fabrics[key]=finish;
        }

        internal void EveningGrade()
        {
            var profile=volume.sharedProfile;
            if (profile.TryGet<ColorAdjustments>(out var grade))
            {
                grade.contrast.Override(13);
                grade.saturation.Override(-2);
                grade.postExposure.Override(.12f);
            }
            var split=Keep(profile.Add<SplitToning>());
            split.shadows.Override(new Color(.37f,.46f,.55f));
            split.highlights.Override(new Color(.58f,.52f,.45f));
            split.balance.Override(-12);
        }

        internal Material JournalPaper(Color paper)
        {
            const int width=192,height=256;
            var map=Keep(new Texture2D(width,height,TextureFormat.RGBA32,true) { wrapMode=TextureWrapMode.Clamp });
            var pixels=new Color32[width*height];
            var grain=new System.Random(714);
            for(int y=0;y<height;y++)
            for(int x=0;x<width;x++)
            {
                float edge=Mathf.Min(Mathf.Min(x,width-1-x),Mathf.Min(y,height-1-y));
                float stain=Mathf.PerlinNoise(x*.046f,y*.046f);
                float wear=1-Mathf.SmoothStep(0,1,edge/(6+19*stain));
                float fibre=Mathf.PerlinNoise(x*.09f,y*.69f);
                float value=.94f+.04f*fibre+.045f*(float)grain.NextDouble();
                var tint=Color.Lerp(Color.white,new Color(.84f,.68f,.47f),wear*.74f+.14f*stain);
                pixels[y*width+x]=new Color(value*tint.r,value*tint.g,value*tint.b,1);
            }
            map.SetPixels32(pixels);
            map.Apply(true,true);
            var material=Finish(paper,.08f);
            material.SetTexture("_BaseMap",map);
            return material;
        }

        Texture2D ryeTones, fishermanTones;

        // The procedural hands encode occlusion across U and warm joints along V.
        internal Texture2D HandTones(bool rye)
        {
            var map=rye ? ryeTones : fishermanTones;
            if (map) return map;
            map=Keep(new Texture2D(32,32,TextureFormat.RGBA32,false) { wrapMode=TextureWrapMode.Clamp });
            var crease=rye ? new Color(.79f,.66f,.61f) : new Color(.65f,.52f,.45f);
            var flush=rye ? new Color(1,.84f,.78f) : new Color(.98f,.79f,.70f);
            for (int y=0;y<32;y++)
            for (int x=0;x<32;x++)
                map.SetPixel(x,y,Color.Lerp(crease,Color.Lerp(Color.white,flush,y/31f),x/31f));
            map.Apply(false,true);
            if (rye) ryeTones=map; else fishermanTones=map;
            return map;
        }

        internal Material Wood(Color tint, float u = 1, float v = 1)
        {
            if (!oak) return Lit(tint);
            if (timber.TryGetValue((tint, u, v), out var m)) return m;
            m = Keep(new Material(oak) { color = tint });
            m.SetTextureScale("_BaseMap", new Vector2(u, v));
            m.SetFloat("_BumpScale", .55f);
            return timber[(tint, u, v)] = m;
        }

        internal Material SoftLight(Color tint, float intensity, int shape)
        {
            var m = Keep(new Material(effect));
            m.SetColor("_Tint", tint.linear * intensity);
            m.SetFloat("_Shape", shape);
            return m;
        }

        internal Material Glow(Color tint, float intensity = 1f)
        {
            if (!halos.TryGetValue((tint, intensity), out var m))
                halos[(tint, intensity)] = m = SoftLight(tint, intensity, 0);
            return m;
        }

        internal Transform Halo(Transform parent, Vector3 localPosition, float size, Color tint, float intensity)
        {
            var tr = GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
            tr.name = "Diffusion";
            tr.SetParent(parent, false);
            tr.localPosition = localPosition;
            tr.localScale = Vector3.one * size;
            tr.GetComponent<Collider>().enabled = false;
            var mesh = tr.GetComponent<Renderer>();
            mesh.shadowCastingMode = ShadowCastingMode.Off;
            mesh.sharedMaterial = Glow(tint, intensity);
            return tr;
        }

        internal void Caption(Image panel)
        {
            if (!curtain)
            {
                const int height = 64;
                var texture = Keep(new Texture2D(1, height, TextureFormat.RGBA32, false));
                texture.wrapMode = TextureWrapMode.Clamp;
                for (int i = 0; i < height; i++)
                {
                    float a = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.21f, 1, i / (height - 1f)));
                    texture.SetPixel(0, i, new Color(1, 1, 1, a));
                }
                texture.Apply(false, true);
                curtain = Keep(Sprite.Create(texture, new Rect(0, 0, 1, height), Vector2.one * .5f));
            }
            panel.sprite = curtain;
            panel.color = Palette.ShadowCool * new Color(.36f, .43f, .49f, .92f);
            panel.raycastTarget = false;
        }

        public void Dispose()
        {
#if UNITY_EDITOR
            if (debugCanvas) debugCanvas.enabled = hadDebug;
#endif
            if (volume)
            {
                volume.enabled = false;
                Object.Destroy(volume.gameObject);
            }
            foreach (var asset in owned) if (asset) Object.Destroy(asset);
            owned.Clear();
        }
    }
}
