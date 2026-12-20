using System.Collections.Generic;
using UnityEngine;
using static MistAndEcho.Core.Palette;
using static UnityEngine.Mathf;
using Beat = MistAndEcho.Shore.PrologueShipwreckSequence.Beat;

namespace MistAndEcho.Shore
{
    public sealed partial class ShipwreckStage
    {
        private Transform afterglow, bugShadow;
        private readonly Transform[] mist = new Transform[9];
        private readonly Transform[] scars = new Transform[3];
        private int strikes;
        private FishermanPose pose;
        Transform support;
        FishermanPose.Arm freeArm;
        readonly Transform[] drips = new Transform[7];

        void Brace(Beat beat,float t,Vector3 eyeAt,float stride,float crawl)
        {
            bool visible = beat == Beat.Lift && t>1.3f || beat is Beat.Approach or Beat.Call or Beat.Crawl;
            support.gameObject.SetActive(visible);
            if (!visible) return;
            float land = beat == Beat.Lift ? Ease(t,1.3f,2.4f) : 1;
            float stroke = crawl*2.5f;
            float phase = Repeat(stroke,1);
            float advance = Floor(stroke)+Ease(phase,.48f,.94f);
            var hand = new Vector3(.33f,.068f,.285f + advance*.916f);
            hand.y += .12f*Sin(PI*Ease(phase,.48f,.94f))+.18f*(1-land);
            freeArm.Reach(eyeAt+new Vector3(-.2f,-.135f,-.086f),hand);
            freeArm.Turn(Quaternion.Euler(9,-8+stride*9,0),.09f);
            for(int i=0;i<drips.Length;i++)
            {
                float age=Repeat(t*2.8f+.381f*i,1);
                drips[i].localPosition=hand+new Vector3(.038f*Cos(13*i),.041f-.128f*age*age,-.064f+.015f*Sin(i));
                drips[i].localScale=new Vector3(.005f,.016f,.005f)*(1-age)*land;
            }
        }

        private void DressShore()
        {
            var sand = beach.transform;
            if (sky)
                Part(sand,"Squall",oval,sky,Vector3.zero,Vector3.one*88)
                    .GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var overcast = sand.Find("Overcast").GetComponent<Light>();
            overcast.transform.localRotation = Quaternion.Euler(28,-125,0);
            overcast.color = Skylight;
            overcast.intensity = 1.43f;
            overcast.shadowStrength = .71f;
            var rim = sand.Find("Bounce off mist").GetComponent<Light>();
            rim.transform.localPosition = new(-1.65f,1.66f,1.65f);
            rim.color = Skylight;
            rim.intensity = 4.3f;
            var wood = sand.Find("Sky off wet wood").GetComponent<Light>();
            wood.color = SeaMist;
            wood.intensity = 2.5f;
            var surf = new MaterialPropertyBlock();
            surf.SetFloat("_Gain",.56f);
            sand.Find("Foreshore").GetComponent<MeshRenderer>().SetPropertyBlock(surf);
            // The rock bed runs under the woodlouse, with one clear strip for the loose thread.
            var pebbles = sand.Find("Pebbles");
            foreach (Transform item in pebbles)
                if (item.name != "Loose thread") item.gameObject.SetActive(false);
            pebbles.Find("Loose thread").GetComponent<LineRenderer>().sharedMaterial =
                look.Lit(Color.Lerp(HeroSecondary,AccentWarm,.48f),.21f);
            var thread=pebbles.Find("Loose thread").GetComponent<LineRenderer>();
            thread.numCornerVertices=5;
            thread.numCapVertices=4;
            thread.widthMultiplier*=.55f;
            RockBed(pebbles);
            bugShadow = Part(sand,"Woodlouse shadow",quad,appleShadow.GetComponent<Renderer>().sharedMaterial,
                default,new(.085f,.046f,1),new(90,0,0));
            for (int side=-1; side<=1; side+=2)
                Stroke(bug,"Antenna",look.Lit(HeroPrimary),.00084f,new(.013f,.003f,.003f*side),
                    new(.021f,.005f,.008f*side),new(.026f,.003f,.008f*side));
            foreach (Transform piece in bug)
                if (piece.name=="Plate")
                    piece.GetComponent<Renderer>().sharedMaterial = look.Lit(Color.Lerp(OvercastSky,HeroPrimary,
                        piece.GetSiblingIndex()%2==0?.33f:.71f));
            var lift = sand.Find("Torn cuff");
            foreach (Transform ring in lift)
                if (ring.name=="Rib")
                    ring.GetComponent<MeshRenderer>().sharedMaterial = look.Lit(FoliageDry);
            support = new GameObject("Rye • brace").transform;
            support.SetParent(sand,false);
            freeArm = new FishermanPose.Arm(support,-1,look,true);
            for (int i=0;i<drips.Length;i++)
                drips[i]=Part(support,"Runoff",oval,look.Lit(Skylight,.45f),default,Vector3.zero);
            Coast(sand);
            Gunwale(sand.Find("Near gunwale"));
            glow.sharedMaterial = look.Glow(AccentWarm,.58f);
            afterglow = look.Halo(glow.transform.parent,Vector3.zero,1,AccentWarm,1.56f);
            flame.range = 3.23f;
            // Retire the camera prop. The reaching hand now belongs to the fisherman's rig.
            glove.gameObject.SetActive(false);
            foreach (Transform piece in fist)
                if (piece.name is "Knuckle" or "Wrist" or "Thumb" or "Sleeve") piece.gameObject.SetActive(false);
            look.ColdMetal(fist);
            var bounce=new GameObject("Wet stone bounce").AddComponent<Light>();
            bounce.transform.SetParent(fist,false);
            bounce.transform.localPosition=new(-.122f,.16f,-.14f);
            bounce.range=.52f;
            bounce.color=Skylight;
            bounce.intensity=.12f;
            var grip = new GameObject("Rye • lighter grip").transform;
            grip.SetParent(fist,false);
            grip.SetLocalPositionAndRotation(new(.004f,.01f,-.008f),Quaternion.Euler(0,0,-90));
            new PrologueHand(grip,look,-1,true,PrologueHand.Fit.Bare).Bend(1);
            Part(fist,"Wool sleeve",PrologueForms.Sections(look,"Wet sleeve",.045f,
                (-.217f,.077f,.073f,.058f,-.05f),(-.083f,.067f,.065f,.021f,-.014f),
                (-.038f,.054f,.053f,.009f,0),(0,.045f,.042f,0,0),(.012f,.032f,.026f,0,0)),
                look.Lit(HeroPrimary),new(.004f,.009f,-.076f),Vector3.one,new(90,0,0));
            Part(fist,"Ribbed cuff",disc,look.Lit(TimberDark),new(.013f,.003f,-.108f),
                new(.114f,.005f,.113f),new(90,0,0));
            pose = new FishermanPose(fisherman,look,facePositiveZ:true);
            glove = pose.Left.Palm;
        }

        // Irregular, overlapping stones in a handful of meshes instead of a repeating tile.
        private void RockBed(Transform parent)
        {
            var random = new System.Random(3817);
            float Pick() => (float)random.NextDouble();
            foreach (var color in new[] {ShadowCool,GroundMuted,OvercastSky,TimberDark,FoliageDry})
            {
                var vertices = new List<Vector3>();
                var faces = new List<int>();
                const int edges=7;
                for (int i=0; i<435; i++)
                {
                    bool close = i < 105;
                    float x = .53f + (Pick()-.5f)*(close?.76f:9f);
                    float z = close ? -.045f + Pick()*.52f : .03f + Pick()*5.6f;
                    if (z<.145f && x>.383f && x<.665f) continue;
                    float r = close ? .006f+.026f*Pick() : .019f+.094f*Pick();
                    float height = r*(.19f+.49f*Pick());
                    float depth = .57f+Pick()*.42f;
                    float phase = Pick()*6;
                    int start = vertices.Count;
                    for (int j=0; j<edges; j++)
                    {
                        float a = phase+2*PI*j/edges;
                        float length = r*(.88f+.22f*Pick());
                        float dx = Sin(a)*length, dz=Cos(a)*length*depth;
                        vertices.Add(new(x+dx,-.01f,z+dz));
                        vertices.Add(new(x+.69f*dx,height*(.41f+.42f*Pick()),z+.72f*dz));
                        int v = start + j*2, w = start + (j+1)%edges*2;
                        faces.Add(v); faces.Add(w); faces.Add(v+1);
                        faces.Add(w); faces.Add(w+1); faces.Add(v+1);
                        faces.Add(v+1); faces.Add(w+1); faces.Add(start+edges*2);
                    }
                    vertices.Add(new(x+.12f*r,height,z-.08f*r));
                }
                var mesh = Own(new Mesh {name="Shingle"});
                mesh.SetVertices(vertices);
                mesh.SetTriangles(faces,0);
                mesh.RecalculateNormals();
                var wet = Own(new Material(look.Lit(Color.Lerp(color, ShadowCool,.17f))));
                wet.SetFloat("_Smoothness",.56f);
                Part(parent,"Wet flint",mesh,wet,default,Vector3.one);
            }
        }

        private void Coast(Transform sand)
        {
            var drift = sand.Find("Drift line");
            var tar = look.Wood(GroundMuted);
            var rope = look.Lit(TimberDark);
            // Broken jetty to the left, its hawsers falling away into the haze.
            Vector3 previous = default;
            for (int j=0; j<7; j++)
            {
                Vector3 p = new(-4.64f-.58f*j, .93f-.042f*j, 6.72f+j*1.41f);
                Part(drift,"Bollard",disc,tar,p,new(.265f,1.52f,.265f),new(0,0,2*Cos(j)));
                Part(drift,"Crossbeam",block,tar,p+Vector3.down*.14f,new(2.84f,.22f,.19f),new(0,0,1.2f*j));
                Vector3 end = p+Vector3.up*1.22f;
                if (j>0)
                    Stroke(drift,"Hawser",rope,.047f,previous,(previous+end)*.5f-Vector3.up*.29f,end);
                previous=end;
            }
            // An unlit seamark on the headland. Only the approaching lantern is amber.
            Vector3 point = new(7.84f,0,14.4f);
            var slate = look.Lit(OvercastSky);
            Part(drift,"Headland",oval,slate,point,new(10.3f,4.7f,6.45f));
            Part(drift,"Tower",disc,slate,point+Vector3.up*3.4f,new(1.19f,1.72f,1.19f));
            Part(drift,"Gallery",disc,tar,point+Vector3.up*5.01f,new(1.73f,.11f,1.73f));
            Part(drift,"Lantern room",disc,rope,point+Vector3.up*5.36f,new(.81f,.31f,.81f));
            Part(drift,"Roof",oval,tar,point+Vector3.up*5.73f,new(1.09f,.48f,1.09f));
            Part(drift,"Aerial",disc,rope,point+Vector3.up*6.14f,new(.072f,.46f,.072f));
            for (int i=0; i<mist.Length; i++)
            {
                mist[i]=look.Halo(sand,default,1,SeaMist,.29f);
                mist[i].localScale = new(17,2.43f+.59f*Sin(i*13),1);
            }
        }

        private void Gunwale(Transform hull)
        {
            var hemp = look.Lit(Color.Lerp(FoliageDry,AccentWarm,.23f));
            var edge = look.Wood(HeroSecondary, 1.1f, .22f);
            var body = look.Wood(FogMist, 1.1f, .22f);
            foreach (Transform section in hull)
            {
                foreach (Transform board in section)
                    if (board.name=="Strake")
                        board.GetComponent<Renderer>().sharedMaterial = board.localPosition.y>.55f ? edge : body;
                if (section.localPosition.x>1)
                {
                    var cut = look.Lit(Color.Lerp(AccentWarm, HeroSecondary, .42f),.18f);
                    for (int i=0; i<scars.Length; i++)
                    {
                        Vector3 p = new(-.284f+i*.044f,.598f,.135f);
                        scars[i] = Stroke(section,"Fresh scrape",cut,.011f,
                            p+new Vector3(.021f,.034f,.028f),p,p-new Vector3(.019f,.031f,.024f)).transform;
                        scars[i].gameObject.SetActive(false);
                    }
                }
            }
            for (int i=0; i<4;i++)
            {
                float x = .29f+.032f*i;
                Stroke(hull,"Painter",hemp,.032f,
                    new(x+.12f,.012f,-.47f),new(x,.044f,-.184f),new(x,.174f,-.154f),
                    new(x,.39f,-.03f),new(x,.656f,.143f),new(x,.791f,.362f),new(x,.903f,.77f),
                    new(x+.13f,.46f,1.52f));
            }
        }

        private void LightShore(float time, float head, float crawl, Beat beat, float t)
        {
            if (sky) sky.SetFloat("_Seconds",time);
            float lookUp = beat == Beat.Name ? 1 : beat == Beat.Found ? Ease(t,4,9) : 0;
            eye.fieldOfView = 47 + 7*head - crawl*2 - 8*lookUp;
            bugShadow.localPosition = new(bug.localPosition.x,.0002f,bug.localPosition.z);
            for (int i=0; i<mist.Length; i++)
                mist[i].localPosition = new(-12 + i*3.3f + 2.5f*Sin(time*.052f+i), .84f+.42f*Sin(i+time*.07f),7+i%3*3.1f);
            float distance = Vector3.Distance(lamp.localPosition,eye.transform.localPosition);
            float far = Ease(distance,1.58f,5.2f);
            float flicker = 1+.067f*Sin(11*time)+.037f*Sin(19*time);
            float near = Ease(distance,.52f,1.58f);
            flame.intensity = (Lerp(.48f,2.36f,near) + far*3.4f)*flicker;
            glow.transform.localScale = Vector3.one*(.51f+.38f*near+far*1.11f)*flicker;
            afterglow.gameObject.SetActive(lamp.gameObject.activeSelf);
            afterglow.localScale = Vector3.one*(.16f+.11f*near+far*.41f)*flicker;
            afterglow.position = flame.transform.position + (eye.transform.position-flame.transform.position).normalized*.135f;
        }
    }
}
