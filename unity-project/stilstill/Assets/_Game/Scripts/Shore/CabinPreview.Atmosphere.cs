using UnityEngine;
using UnityEngine.Rendering;
using static MistAndEcho.Core.Palette;

namespace MistAndEcho.Shore
{
    public sealed partial class CabinPreview
    {
        Material horizon, inlet, wetDeck;
        static readonly Color DayMist = new Color32(162,165,176,255);
        static readonly Color NightMist = new Color32(71,83,85,255);
        static readonly Color DaySky = new Color32(55,59,73,255);
        static readonly Color NightSky = new Color32(16,25,32,255);
        Light key, hearth, sun, lanternLight, fill, paperLight;
        Transform lamp, caustic, glowCore, wickGlow;
        GameObject shafts;
        ParticleSystem dust;

        Transform Board(string label, Vector3 pos, Vector3 size, Color tint, bool solid = false, Transform parent = null)
        {
            var tr = Shape(label, pos, size, tint, solid, parent:parent);
            tr.GetComponent<Renderer>().sharedMaterial = look.Wood(Color.Lerp(tint,HeroSecondary,.55f),
                Mathf.Max(.23f, size.x * .53f), Mathf.Max(.15f, Mathf.Max(size.z, size.y)*.45f));
            return tr;
        }

        Transform Plane(string label, Vector3 pos, Vector3 size, Vector3 angles, Material material, Transform parent = null)
        {
            var t = Shape(label,pos,size,ShadowCool,type:PrimitiveType.Quad,parent:parent);
            t.localEulerAngles = angles;
            var r = t.GetComponent<Renderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return t;
        }

        void BuildShell()
        {
            var wet = Load<Shader>("Art/Shaders/CoastalRain.shader");
            inlet = new Material(wet);
            wetDeck = new Material(wet);
            owned.Add(inlet);
            owned.Add(wetDeck);
            wetDeck.SetFloat("_Planks",1);
            wetDeck.SetTexture("_BaseMap",Load<Material>("Art/Materials/M_RyeOak.mat").GetTexture("_BaseMap"));
            Shape("Floor", new(0,-.1f,-.55f), new(6,.2f,7.1f), TimberDark, true);
            Board("Ceiling", new(0,3,-.55f), new(6,.1f,7.1f), FogMist);
            Board("Headboard wall", new(0,1.5f,-4.1f), new(6,3,.1f), TimberDark, true);
            for (int i = 0; i < 20; i++)
            {
                float x = i * .3f - 2.85f;
                Board("Floorboard", new(x,.002f,-.55f), new(7.1f,.006f,.295f), Color.Lerp(HeroSecondary,TimberDark,(i*7%11)*.08f))
                    .localEulerAngles = new(0,90,0);
                if (i % 5 == 0) Board("Beam", new(x,2.85f,-.55f), new(7.1f,.22f,.14f), TimberDark).localEulerAngles=new(0,90,0);
            }
            foreach (int side in new[]{-1,1})
            {
                Board("Wall",new(side*3,1.5f,-.55f),new(7.1f,3,.1f),FogMist,true).localEulerAngles=new(0,90,0);
                for (int i=0;i<4;i++) Board("Rib",new(side*2.88f,1.5f,-2.8f+i*1.8f),new(.15f,3,.11f),TimberDark);
                Board("Girt",new(side*2.87f,2.48f,-.55f),new(.14f,.18f,7.1f),TimberDark);
            }
            void Stop(string name,Vector3 centre,Vector3 size)
            {
                var boundary = Child(name,centre).AddComponent<BoxCollider>();
                boundary.size = size;
            }
            Stop("West jamb",new(-2.775f,1.5f,3),new(.45f,3,.14f));
            Stop("Window wall",new(.825f,1.5f,3),new(4.35f,3,.14f));
            Stop("Porch floor",new(0,-.071f,3.98f),new(6.4f,.14f,2));
            Stop("Front guard",new(0,.62f,4.72f),new(6.42f,1.4f,.09f));
            for(int side=-1;side<=1;side+=2)
            {
                Stop("Return rail",new(3.08f*side,.56f,3.88f),new(.125f,1.34f,1.84f));
                Board("Return",new(3.08f*side,.82f,3.88f),new(.13f,.095f,1.82f),FogMist);
                Board("Corner post",new(3.08f*side,.48f,4.71f),new(.13f,1.02f,.13f),TimberDark);
            }
            for (int i=0;i<12;i++)
            {
                float y = i*.25f+.125f;
                Color pine = Color.Lerp(FogMist,HeroSecondary,(i*3%7)*.09f);
                void Run(float a,float b) => Board("Cladding",new((a+b)*.5f,y,3),new(b-a,.25f,.14f),pine);
                Run(-3,-2.55f);
                if(i>=9) Run(-2.55f,-1.35f);
                Run(-1.35f,1.2f);
                if(i<5 || i>=10) Run(1.2f,2.7f);
                Run(2.7f,3);
            }
            Shape("Mattress",new(0,.27f,-2.86f),new(1.35f,.54f,2.2f),FogMist,true);
            foreach(float x in new[]{-2.6f,-1.3f,1.12f,2.8f})
                Board("Post",new(x,1.5f,2.91f),new(.16f,3,.21f),TimberDark);
            Board("Lintel",new(-1.95f,2.27f,2.8f),new(1.48f,.18f,.2f),ShadowCool);
            Board("Sill",new(1.95f,1.15f,2.91f),new(1.76f,.13f,.64f),HeroSecondary);
            Board("Skirting",new(.75f,.11f,2.82f),new(4.4f,.22f,.13f),TimberDark);
            door = Child("Door",new(-1.95f,1.1f,2.86f));
            for(int i=0;i<6;i++)
                Board("Door panel", new(i*.2f-.5f,0,0),new(.198f,2.23f,.1f),GroundMuted,parent:door.transform);
            foreach(float y in new[]{-.84f,.84f})
            {
                Board("Brace",new(0,y,-.09f),new(1.14f,.12f,.06f),TimberDark,parent:door.transform);
                Shape("Hinge",new(-.45f,y,-.126f),new(.33f,.06f,.022f),HeroPrimary,parent:door.transform);
            }
            Board("Brace",new(0,0,-.09f),new(.11f,1.85f,.06f),TimberDark,parent:door.transform).localEulerAngles = new(0,0,-32);
            Shape("Latch",new(.4f,-.1f,-.09f),new(.22f,.055f,.1f),AccentWarm,parent:door.transform);
            for(int i=-1;i<=1;i++)
            {
                Board("Casement",new(1.95f+i*.75f,1.85f,2.87f),new(.061f,1.36f,.15f),TimberDark);
                Board("Cross rail",new(1.95f,1.85f+i*.65f,2.87f),new(1.56f,.063f,.15f),TimberDark);
            }
            // A second frame, seen from the porch looking back.
            Board("Eaves",new(0,2.82f,3.54f),new(6.6f,.19f,1.27f),TimberDark).localEulerAngles=new(10,0,0);
            for (int i=0;i<9;i++)
                Board("Porch",new(0,-.06f,3.1f+i*.22f),new(6.4f,.12f,.216f),FogMist);
            foreach (float x in new[]{-2.86f,.77f,2.98f})
            {
                Board("Porch post",new(x,1.32f,3.97f),new(.12f,2.65f,.14f),TimberDark);
                Board("Brace",new(x,2.46f,3.7f),new(.085f,.73f,.11f),TimberDark).localEulerAngles = new(-42,0,0);
            }
            Coast();
            Plane("Inlet",new(0,-1.23f,19),new(102,86,1),new(90,0,0),inlet);
        }

        void SetCoastLight(float dusk)
        {
            var haze = Color.Lerp(DayMist,NightMist,dusk);
            RenderSettings.fogColor = haze;
            RenderSettings.fogDensity = Mathf.Lerp(.0405f,.033f,dusk);
            horizon.SetColor("_Sky",Color.Lerp(DaySky,NightSky,dusk));
            horizon.SetColor("_Mist",haze);
            inlet.SetColor("_BaseColor",Color.Lerp(new Color32(65,80,89,255),new Color32(16,32,40,255),dusk));
            wetDeck.SetColor("_BaseColor",Color.Lerp(new Color32(65,64,62,255),new Color32(25,36,43,255),dusk));
        }

        void SetRain(bool falling)
        {
            rain.SetActive(falling);
            inlet.SetFloat("_Rain",falling ? 1 : 0);
            wetDeck.SetFloat("_Rain",falling ? 1 : 0);
        }

        void Daylight()
        {
            var sky = Shape("Ashwick • horizon",Vector3.zero,Vector3.one*120,FogMist,type:PrimitiveType.Sphere);
            var mesh = sky.GetComponent<Renderer>();
            mesh.shadowCastingMode = ShadowCastingMode.Off;
            horizon = new Material(Load<Shader>("Art/Shaders/PrologueHorizon.shader"));
            owned.Add(horizon);
            mesh.sharedMaterial = horizon;
            SetCoastLight(0);
            sun = Lamp(new(3,5,7),HeroSecondary,15);
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.LookRotation(new(-.57f,-.55f,-1));
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .84f;
            sun.shadowBias = .018f;
            sun.shadowNormalBias = .09f;
            window = Lamp(new(1.68f,1.98f,2.49f),HeroSecondary,6);
            key = Lamp(new(-1.6f,1.82f,.16f),HeroSecondary,4.8f);
            fill = Lamp(new(-1.75f,1.84f,-1.84f),Color.Lerp(HeroSecondary,AccentMemory,.33f),4.3f);
            paperLight = Lamp(new(-.39f,1.78f,2.06f),Color.Lerp(HeroSecondary,AccentWarm,.37f),1.75f);
            // Centre the falloff on the round door, not on the polished latch.
            fire = Lamp(new(2.545f,.48f,.635f),new Color(1,.486f,.205f),3.2f);
            hearth = Lamp(new(.52f,1.92f,-.95f),AccentWarm,4.1f);
            glint = Lamp(Vector3.zero,AccentWarm,1.25f).transform;
            glint.GetComponent<Light>().intensity = 2.1f;
            caustic = Plane("Reflection",Vector3.zero,new(1.14f,.69f,1),new(-90,0,0),look.SoftLight(HeroSecondary,1.3f,2));
            shafts = Child("Window light",Vector3.zero);
            var scatter = look.SoftLight(Color.Lerp(HeroSecondary,AccentWarm,.3f),.16f,1);
            for(int i=0;i<3;i++)
                Plane("Raking light",new(1.47f+i*.48f,1.17f,1.52f),new(1.18f,3.38f,1),
                    new(59,0,-16),scatter,shafts.transform);
            CoastalRain();
            dust = Child("Dust",new(1,1.3f,1.21f)).AddComponent<ParticleSystem>();
            dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = dust.main;
            main.startSpeed = .05f;
            main.startSize = new ParticleSystem.MinMaxCurve(.003f,.012f);
            main.maxParticles = 68;
            main.startLifetime = 6;
            main.prewarm = true;
            var shape = dust.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new(3.2f,2.6f,2.1f);
            dust.GetComponent<ParticleSystemRenderer>().sharedMaterial = look.SoftLight(HeroSecondary,.6f,2);
            dust.Play();
        }

        void SkyAndFire(CabinPhase phase,float t)
        {
            bool morning = phase == CabinPhase.Morning, noon = phase == CabinPhase.Noon;
            bool dusk = !morning && !noon;
            float time = Time.time;
            SetCoastLight(dusk ? (watch == Watch.None ? .88f : 1) : morning ? .12f : 0);
            sun.intensity = morning ? 1.22f : noon ? 2.85f : .23f;
            sun.color = noon ? Color.Lerp(HeroSecondary,AccentWarm,.34f) : Color.Lerp(HeroSecondary,AccentMemory,.19f);
            window.intensity = morning ? 3.05f : noon ? 4.35f : 1.12f;
            window.color = dusk ? new Color(.54f,.67f,.75f) : HeroSecondary;
            key.intensity = dusk ? 2.12f : 3.66f;
            fill.intensity = dusk ? 1.12f : .97f;
            paperLight.intensity = dusk ? .72f : .45f;
            key.color = dusk ? Color.Lerp(FogMist,AccentMemory,.3f) : HeroSecondary;
            fire.intensity = dusk ? 2.5f + .2f*Mathf.Sin(time*7)+.09f*Mathf.Cos(time*11) : 0;
            hearth.intensity = dusk ? 2.74f : .55f;
            glowCore.gameObject.SetActive(dusk);
            glowCore.localScale = Vector3.one*(1.15f+.07f*Mathf.Cos(time*10));
            glint.gameObject.SetActive(noon);
            caustic.gameObject.SetActive(noon);
            glint.position = new Vector3(-1.64f+t*.71f,2.69f,1.53f+.29f*Mathf.Sin(t));
            caustic.position = glint.position + Vector3.up*.252f;
            shafts.SetActive(!dusk);
            dust.gameObject.SetActive(!dusk);
            SetRain(dusk && watch<Watch.Night);
            // Keep the window clear in the portraits; the drip insert still needs the laundry.
            clothes.SetActive(dusk && watch==Watch.None && (eveningShot<0 || eveningShot==8));
            drop.gameObject.SetActive(clothes.activeSelf);
            float drip=Mathf.Repeat(eveningShot==8 ? t+.72f : time,1.4f);
            float falling = Mathf.Clamp01((drip-.85f)/.55f);
            float swell = BeatAt(drip,.19f,.86f);
            drop.position = new(1.47f,1.557f-.012f*swell-1.477f*falling*falling,2.27f);
            drop.localScale = new Vector3(.016f,.026f+.009f*Mathf.Sin(Mathf.PI*falling),.016f)*swell;
            ripple.gameObject.SetActive(dusk && watch==Watch.None && drip<.48f);
            ripple.localScale=Vector3.one*Mathf.Lerp(.022f,.151f,drip/.48f);
        }
    }
}