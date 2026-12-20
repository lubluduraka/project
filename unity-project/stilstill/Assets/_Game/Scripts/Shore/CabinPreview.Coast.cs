using UnityEngine;
using static MistAndEcho.Core.Palette;
using static UnityEngine.Mathf;

namespace MistAndEcho.Shore
{
    public sealed partial class CabinPreview
    {
        bool mistActive, previousFog;
        FogMode previousMode;
        float previousDensity;
        Color previousColour;

        void RestoreMist()
        {
            if (!mistActive || gameObject.scene != UnityEngine.SceneManagement.SceneManager.GetActiveScene()) return;
            RenderSettings.fog=previousFog;
            RenderSettings.fogMode=previousMode;
            RenderSettings.fogColor=previousColour;
            RenderSettings.fogDensity=previousDensity;
        }

        void Coast()
        {
            previousFog=RenderSettings.fog;
            previousMode=RenderSettings.fogMode;
            previousDensity=RenderSettings.fogDensity;
            previousColour=RenderSettings.fogColor;
            mistActive=true;
            RenderSettings.fog=true;
            RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogColor=FogMist;
            RenderSettings.fogDensity=.029f;

            // Match the opening in the porch rail to the first piles of PF_Pier.
            foreach (float x in new[]{-3.06f,-2.62f,-1.28f,0,1.53f,3.06f})
                Board("Piling",new(x,.41f,4.7f),new(.102f,.94f,.13f),TimberDark);
            Board("Handrail",new(0.91f,.82f,4.7f),new(4.39f,.095f,.14f),FogMist);
            Board("Handrail",new(-2.87f,.82f,4.7f),new(.51f,.095f,.14f),FogMist);
            foreach(float y in new[]{.22f,.73f})
            {
                Board("Gate",new(-1.95f,y,4.7f),new(1.25f,.095f,.078f),GroundMuted);
                Shape("Strap",new(-2.494f,y,4.652f),new(.32f,.048f,.025f),HeroPrimary);
            }
            Board("Gate brace",new(-1.95f,.48f,4.7f),new(1.27f,.068f,.047f),TimberDark).localEulerAngles=new(0,0,23);
            Shape("Bolt",new(-1.36f,.725f,4.645f),new(.28f,.036f,.027f),Brass);
            var land=transform.Find("Saltmarsh • Ashwick");
            if (!land) return;
            foreach (Transform obj in land)
            {
                if (!obj.name.Contains("GrassTuft") && !obj.name.Contains("Rock_")) continue;
                var b=obj.GetComponentInChildren<Renderer>().bounds;
                if (b.min.z>8.6f) continue;
                if (b.min.x<-.96f && b.max.x> -2.94f) obj.gameObject.SetActive(false);
                else if (obj.name.Contains("GrassTuft"))
                    obj.position+=new Vector3(0,-.17f,Max(0,5.25f-b.min.z));
            }
            const float fall=.516f, run=3.56f;
            for(int i=0;i<18;i++)
            {
                float t=(i+.5f)/18;
                Board("Gangway tread",new(-1.95f,-.044f-fall*t,4.75f+run*t),new(1.46f,.082f,.197f),
                    i%3==0?OvercastSky:GroundMuted).localEulerAngles=new(Atan(fall/run)*Rad2Deg,0,0);
            }
            foreach(int side in new[]{-1,1})
            {
                float x=-1.95f+side*.65f;
                Board("Stringer",new(x,-.396f,6.53f),new(.115f,.16f,3.62f),TimberDark)
                    .localEulerAngles=new(Atan(fall/run)*Rad2Deg,0,0);
                for(int i=1;i<=3;i++)
                    Board("Timber pile",new(x,-.54f-i*.106f,4.7f+i*1.12f),new(.12f,2.38f-i*.19f,.12f),TimberDark);
                var rope=Child("Gangway rope",Vector3.zero).AddComponent<LineRenderer>();
                rope.sharedMaterial=Paint(FoliageDry);
                rope.generateLightingData=true;
                rope.widthMultiplier=.035f;
                rope.positionCount=31;
                for(int j=0;j<=30;j++)
                    rope.SetPosition(j,new(x,.594f-.017f*j-.095f*Abs(Sin(PI*j/10)),4.7f+j*.112f));
            }
            // The distant rocks keep their silhouette through the banks of spray.
            foreach (Transform obj in land)
            {
                if (obj.position.z<15) continue;
                foreach(var renderer in obj.GetComponentsInChildren<MeshRenderer>())
                {
                    float haze=SmoothStep(.16f,.67f,InverseLerp(15,41,renderer.bounds.center.z));
                    var materials=renderer.sharedMaterials;
                    for(int i=0;i<materials.Length;i++)
                    {
                        var tint=materials[i].color;
                        materials[i]=look.Lit(Color.Lerp(tint,FogMist,haze),haze);
                    }
                    renderer.sharedMaterials=materials;
                }
            }
            // Rock shelf below the tower reaches beneath the tide line.
            for(int i=0;i<4;i++)
                Shape("Skerry",new(9.8f+1.31f*Sin(i*2),-1.42f,32+Cos(i*2)),
                    new(5-i*.36f,2.27f-i*.16f,4.5f),GroundMuted,type:PrimitiveType.Sphere)
                    .GetComponent<Renderer>().sharedMaterial=look.Lit(Color.Lerp(GroundMuted,FogMist,.54f),.5f);
        }

        void CoastalRain()
        {
            rain=Child("Rain",Vector3.zero);
            var drops=look.SoftLight(HeroSecondary,.94f,8);
            void Shower(float x,float z,float width,float depth,int rate)
            {
                var emitter=Child("Squall",new(x,7,z));
                emitter.transform.SetParent(rain.transform,true);
                emitter.transform.rotation=Quaternion.Euler(90,0,0);
                var system=emitter.AddComponent<ParticleSystem>();
                system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=system.main;
                main.simulationSpace=ParticleSystemSimulationSpace.World;
                main.startSize=new ParticleSystem.MinMaxCurve(.009f,.018f);
                main.startLifetime=1.4f;
                main.startSpeed=new ParticleSystem.MinMaxCurve(6.2f,8);
                main.maxParticles=rate*2;
                main.prewarm=true;
                var shape=system.shape;
                shape.shapeType=ParticleSystemShapeType.Box;
                shape.scale=new(width,depth,.08f);
                var wind=system.velocityOverLifetime;
                wind.enabled=true;
                wind.space=ParticleSystemSimulationSpace.World;
                wind.x=-.69f;
                var emission=system.emission;
                emission.rateOverTime=rate;
                var r=system.GetComponent<ParticleSystemRenderer>();
                r.renderMode=ParticleSystemRenderMode.Stretch;
                r.lengthScale=1;
                r.velocityScale=.025f;
                r.sharedMaterial=drops;
                system.Play();
            }
            Shower(0,10.22f,23,12,2170);
            Shower(-7,0,7,8,530);
            Shower(8,0,7,8,530);
        }
    }
}