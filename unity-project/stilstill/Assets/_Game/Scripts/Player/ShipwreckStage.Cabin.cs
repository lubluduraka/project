using UnityEngine;
using static MistAndEcho.Core.Palette;
using static UnityEngine.Mathf;

namespace MistAndEcho.Shore
{
    public sealed partial class ShipwreckStage
    {
        private Transform appleShadow, oilLamp, latchArm;
        private FishermanPose.Arm latchHand;
        private Vector3[] appleVertices;
        private Light berthLight, bounce, storm;
        private readonly Transform[] shafts = new Transform[4];
        private readonly Transform[] dust = new Transform[28];

        private void DressCabin()
        {
            var room = cabin.transform;
            var port = room.Find("Porthole");
            if (pane)
            {
                foreach (Transform child in port)
                    if (child.name is "Sea beyond the glass" or "Whitecap" ||
                        child.name == "Bezel" && child.localPosition.z < -.07f)
                        child.gameObject.SetActive(false);
                Part(port, "Salt-streaked glass", quad, pane, new(0,0,-.106f), Vector3.one*.606f);
            }

            var brass = look.Lit(Color.Lerp(AccentWarm, TimberDark, .52f));
            var tar = look.Lit(HeroPrimary);
            var rope = look.Lit(Color.Lerp(FoliageDry, AccentWarm, .36f));
            var flax = look.Lit(Color.Lerp(HeroSecondary, AccentWarm, .34f));
            Part(port,"Drain",disc,brass,new(0,-.389f,-.062f),new(.074f,.048f,.074f));
            for (int i = 0; i < 12; i++)
            {
                float a = PI*i/6;
                Part(port, "Slot", block, tar, new(.359f*Sin(a),.359f*Cos(a),-.078f),
                    new(.026f,.004f,.003f), new(0,0,45 + 17*i));
            }
            // Bolts and metal hardware catch the first and last light of each swing.
            foreach (float y in new[] {.24f,1.61f})
            {
                Part(door, "Hinge", disc, brass, new(.025f,y,-.101f),new(.068f,.088f,.068f));
                for (int i = 0; i < 6; i++)
                    Part(door,"Bolt",oval,brass,new(.12f+.163f*i,y,-.079f),new(.032f,.032f,.025f));
            }
            // The lever points right. Keep the spindle, lock and escutcheon aligned,
            // leaving enough room between the porcelain end and the door jamb.
            const float spindle = .738f;
            door.Find("Back plate").localPosition = new(spindle,.93f,-.068f);
            handle.localPosition = new(spindle,.986f,-.151f);
            var grip = handle.Find("Grip");
            grip.localPosition = new(.078f,0,0);
            grip.localScale = new(.142f,.032f,.037f);
            grip.GetComponent<MeshRenderer>().sharedMaterial = brass;
            Part(door,"Keyhole",oval,tar,new(spindle,.867f,-.101f),new(.029f,.029f,.004f));
            Part(door,"Keyway",block,tar,new(spindle,.849f,-.101f),new(.016f,.031f,.005f));
            Part(door,"Rose",disc,brass,new(spindle,.986f,-.108f),new(.101f,.014f,.101f),new(90,0,0));
            Part(handle,"Porcelain",disc,flax,new(.161f,0,0),new(.048f,.072f,.048f),new(0,0,90));
            foreach (float x in new[]{.089f,.231f})
                Part(handle,"Ferrule",disc,brass,new(x,0,0),new(.054f,.006f,.054f),new(0,0,90));
            for (int side=-1; side<=1; side+=2)
            {
                float x = side*1.09f;
                foreach (float y in new[]{ .038f, 1.53f })
                    Part(room,"Socket",disc,brass,new(x,y,.54f),new(.1f,.041f,.1f));
                for (int j=0; j<9; j++)
                    Part(room, "Lashing", disc, rope, new(x,.27f+.016f*j,.54f),
                        new(.078f,.008f,.078f),new(3,0,j%2*4-2));
            }
            for (int i=0; i<6; i++)
            {
                var loop = new Vector3[26];
                for (int j=0; j<loop.Length; j++)
                {
                    float a = 2*PI*j/(loop.Length-1);
                    loop[j] = new Vector3(-.72f+(.204f+.013f*i)*Sin(a),.021f+.021f*i,
                        1.111f+(.225f-.007f*i)*Cos(a));
                }
                Stroke(room,"Coil",rope,.028f,loop);
            }
            Stroke(room,"Loose end",rope,.029f,new(-.89f,.103f,1.04f),new(-.843f,.016f,.826f),
                new(-.515f,.018f,.716f), new(-.24f,.015f,.799f),new(-.155f,.015f,.947f));

            // The caged oil lamp swings free of the brass post as the ship rolls.
            oilLamp = new GameObject("Bunk light").transform;
            oilLamp.SetParent(room,false);
            oilLamp.localPosition = new(1,1.56f,.695f);
            Stroke(oilLamp,"Chain",tar,.011f,Vector3.zero,new(0,-.5f,0));
            foreach (float y in new[]{-.51f,-.74f})
                Part(oilLamp,"Flange",disc,brass,new(0,y,0),new(.208f,.02f,.208f));
            Part(oilLamp,"Oil",disc,tar,new(0,-.777f,0),new(.172f,.035f,.172f));
            Part(oilLamp,"Flame",oval,look.Lit(AccentWarm,4),new(0,-.655f,0),new(.09f,.173f,.09f));
            for (int j=0; j<5; j++)
                Part(oilLamp,"Guard",disc,brass,new(.079f*Sin(j*1.257f),-.63f,.079f*Cos(j*1.257f)),
                    new(.012f,.114f,.012f));
            look.Halo(oilLamp,new(0,-.636f,-.086f),1.09f,AccentWarm,.67f);
            berthLight = room.Find("Berth lamp").GetComponent<Light>();
            bounce = room.Find("Deck bounce").GetComponent<Light>();
            bounce.transform.localPosition = new(.28f,.42f,-.11f);
            storm = room.Find("Skylight").GetComponent<Light>();
            storm.color = Skylight;
            storm.range = 3.8f;
            room.Find("Blue hour").GetComponent<Light>().intensity = .15f;
            beam.color = Skylight;
            beam.spotAngle = 39;
            beam.innerSpotAngle = 21;
            look.Halo(port,new(0,0,-.13f),1.64f,Skylight,.45f);
            for (int i=0; i<shafts.Length; i++)
                shafts[i] = Part(room,"Shaft",quad,look.SoftLight(Skylight,i==0 ? .14f : .07f,1),
                    default,Vector3.one);
            var mote = look.Lit(Skylight,.47f);
            for (int i=0; i<dust.Length; i++)
                dust[i] = Part(room,"Salt dust",oval,mote,default,Vector3.one*.005f);

            var shade = Own(new Material(glow.sharedMaterial));
            var shadow = ShadowCool;
            shadow.a = .93f;
            shade.SetColor("_BaseColor",shadow);
            appleShadow = Part(room,"Contact",quad,look.SoftLight(Color.white,.89f,3),default,
                new(.335f,.274f,1),new(90,0,0));
            Part(room,"Boot shadow",quad,shade,new(-.73f,.003f,.3f),new(.85f,.54f,1),new(90,0,0));
            // One continuous, dimpled skin with a five-lobed crown.
            foreach (Transform child in apple)
                if (child.name=="Russet") child.gameObject.SetActive(false);
            var skin = apple.Find("Russet").GetComponent<MeshRenderer>().sharedMaterial.color;
            Part(apple,"Bramley",AppleSkin(),look.Lit(skin),default,Vector3.one);
            var boot = room.Find("A foot on the return");
            if (boot) DeckBoots(boot);
            latchArm = new GameObject("Rye • hatch").transform;
            latchArm.SetParent(room,false);
            latchHand = new FishermanPose.Arm(latchArm,1,look,true);
            PrepareHatch(room);
            PencilWork();
            if (breaker) BuildSurge();
        }

        private void PressLatch(float t)
        {
            // A short, resisted push, then the latch yields and its spring returns it.
            float tryLatch = Ease(t,30,30.42f) - Ease(t,30.53f,30.78f);
            float press = Ease(t,30.79f,31) - Ease(t,31.68f,31.91f);
            float rebound = Ease(t,31.83f,31.93f) - Ease(t,31.93f,32.13f);
            float tug = Sin(42*t)*Ease(t,30.96f,31.12f)*(1-Ease(t,31.47f,31.64f));
            handle.localRotation = Quaternion.Euler(0,0,-13*tryLatch - 36*press + 2.4f*rebound + 1.7f*tug);
            latchArm.gameObject.SetActive(t>29.47f && t<32.28f);
            if (!latchArm.gameObject.activeSelf) return;
            float grip = Ease(t,29.52f,30.05f)*(1-Ease(t,31.55f,31.97f));
            var shoulder = eye.transform.localPosition+new Vector3(.186f,-.21f,-.04f);
            var palm = latchArm.InverseTransformPoint(handle.TransformPoint(.153f,.051f,-.049f));
            latchHand.Reach(shoulder,Vector3.Lerp(shoulder+new Vector3(.167f,-.43f,.27f),palm,grip));
            latchHand.Turn(handle.rotation*Quaternion.Euler(6,-6,8),.16f+.64f*grip);
        }

        private void RollApple(float t)
        {
            // The outward track clears the boot. On the return the toe stops the fruit.
            Vector3 start = new(-.898f,0,.61f);
            Vector3 post = new(.947f,0,.515f);
            Vector3 toe = new(-.357f,0,.385f);
            float outTime = Clamp01(t/3.2f);
            float backTime = Clamp01((t-3.2f)/3.4f);
            float settle = Clamp01((t-6.6f)/.77f);
            float rebound = .052f*Sin(PI*settle)*(1-settle)*(1-settle);
            var outward = (post-start)*(outTime*outTime);
            var back = (toe-post)*(backTime*(1.46f-.46f*backTime) - rebound);

            // Roll on the shoulder, not end over end. The stalk and leaf stay outside
            // the contact path on both legs, even as the apple changes direction.
            static Quaternion Roll(Vector3 travel) => travel == Vector3.zero ? Quaternion.identity :
                Quaternion.AngleAxis(travel.magnitude * Rad2Deg/.096f, Vector3.Cross(Vector3.up,travel));
            var rest = Quaternion.Euler(0,0,210) * Quaternion.Euler(-52,0,0) * Quaternion.Euler(0,53,0);
            var rotation = Roll(back) * Roll(outward) * rest;

            // A constant radius would lift or bury the lobes. Support the actual skin
            // on the plank tops (local y = 0), independent of frame rate and camera roll.
            Vector3 down = Quaternion.Inverse(rotation) * Vector3.down;
            float height = 0;
            foreach (var vertex in appleVertices)
                height = Max(height,Vector3.Dot(down,vertex));
            Vector3 track = start + outward + back;
            apple.SetLocalPositionAndRotation(track + Vector3.up*height, rotation);
            appleShadow.localPosition = track + Vector3.up*.001f;
            if (t < 7.4f) sound.Roll(track.x,t);
        }

        private Mesh AppleSkin()
        {
            const int rows = 15, turns = 30;
            var vertices = new Vector3[(rows+1)*turns];
            var triangles = new int[rows*turns*6];
            for (int row=0; row<=rows; row++)
            {
                float a = PI*row/rows;
                for (int ring=0; ring<turns; ring++)
                {
                    float b = 2*PI*ring/turns;
                    float r = .097f*Sin(a)*(1+.119f*Cos(a)+.031f*Cos(5*b));
                    int v = row*turns+ring;
                    vertices[v] = new(r*Sin(b), .105f*Cos(a)*(1-.3f*Exp(-21*Sin(a)*Sin(a))),r*Cos(b));
                    if (row==rows) continue;
                    int w = row*turns+(ring+1)%turns;
                    int index = v*6;
                    triangles[index] = v; triangles[index+1] = v+turns; triangles[index+2] = w;
                    triangles[index+3] = w; triangles[index+4] = v+turns; triangles[index+5] = w+turns;
                }
            }
            appleVertices = vertices;
            var mesh = Own(new Mesh {name="Russet skin",vertices=vertices,triangles=triangles});
            mesh.RecalculateNormals();
            return mesh;
        }

        private void PencilWork()
        {
            Color blue = OvercastSky;
            blue.r *= .24f;
            blue.g *= .64f;
            blue.b *= 1.58f;
            var pencil = look.Lit(blue, .047f);
            var scribble = look.Lit(Color.Lerp(blue, OvercastSky, .37f), .04f);
            foreach (Transform drawing in fish.transform)
            {
                // Seen from the pillow, screen-up points down local Z on the underside of the bunk.
                drawing.localScale = new(1,1,-1);
                var contour = drawing.Find("Contour").GetComponent<LineRenderer>();
                float length = Abs(contour.GetPosition(0).x/.59f);
                foreach (var line in drawing.GetComponentsInChildren<LineRenderer>(true))
                {
                    line.sharedMaterial = pencil;
                    line.widthMultiplier *= .77f;
                }
                Vector3 Point(float x, float y) => new(x*length,-.001f,y*length);
                Stroke(drawing,"Ventral fin",pencil,.005f,Point(.04f,-.13f),Point(-.12f,-.22f),Point(-.1f,-.11f));
                Stroke(drawing,"Mouth",pencil,.005f,Point(.4f,-.04f),Point(.33f,-.038f));
                for (int i=0; i<6; i++)
                {
                    float x = -.23f+i*.064f;
                    Stroke(drawing,"Crosshatch",scribble,.004f,
                        Point(x,.006f + .022f*Sin(i*13)),Point(x+.062f,.095f+i*.01f));
                }
                Stroke(drawing,"Fin ray",scribble,.004f,Point(-.57f,.093f),Point(-.32f,.026f),Point(-.57f,-.066f));
            }
            for (int i=0; i<8; i++)
            {
                var ring = new Vector3[13];
                float r = .008f+.007f*(i%3);
                for (int j=0;j<ring.Length;j++)
                {
                    float a = 2*PI*j/12;
                    ring[j] = new(.46f+i*.023f+r*Cos(a),1.57f,-.29f-i*.035f+.023f*Sin(i*3)+1.11f*r*Sin(a));
                }
                Stroke(fish.transform,"Bubble",pencil,.0045f,ring);
            }
        }

        readonly Transform[] spray=new Transform[68];

        private void BuildSurge()
        {
            wave.Find("Surge").gameObject.SetActive(false);
            // Droplets break away from the rising lip with different launch times and speeds.
            var spindrift=look.SoftLight(Skylight,1.42f,5);
            for (int i=0;i<spray.Length;i++)
                spray[i]=Part(wave,"Spindrift",oval,spindrift,default,Vector3.one);
            const int across=80, rows=22;
            var vertices = new Vector3[(across+1)*(rows+1)];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[across*rows*6];
            int k=0;
            for (int y=0;y<=rows;y++)
                for (int x=0;x<=across;x++)
                {
                    int i=y*(across+1)+x;
                    float u=(float)x/across, v=(float)y/rows;
                    vertices[i] = new((u-.5f)*1.84f,-.61f+v*1.24f,-1.34f+.74f*Sin(2.73f*v));
                    uv[i] = new(u,v);
                    if (x==across || y==rows) continue;
                    triangles[k++] = i; triangles[k++] = i+across+1; triangles[k++] = i+1;
                    triangles[k++] = i+1; triangles[k++] = i+across+1; triangles[k++] = i+across+2;
                }
            var mesh = Own(new Mesh { name="Crest",vertices=vertices,uv=uv,triangles=triangles });
            Part(wave,"Breaking wave",mesh,breaker,default,Vector3.one);
        }

        // The hull rolls before the chain catches up. The apple meets the far post at 3.2s.
        static float RollPhase(float t) => Cos((t-.18f)*PI/3.36f);

        private void LightCabin(float t)
        {
            float sweep = Ease(t,12,17) * (1-Ease(t,25,27.1f));
            float flash = Ease(t,26.96f,27.1f) * (1-Ease(t,27.1f,27.74f));
            float surge = Ease(t,33.6f,34.71f);
            if (pane)
            {
                pane.SetFloat("_Seconds",t);
                pane.SetFloat("_Sweep",sweep*.54f + flash*2 + surge);
                breaker.SetFloat("_Seconds",t);
                if (wave.gameObject.activeSelf)
                {
                    for (int i=0;i<spray.Length;i++)
                    {
                        float age=Repeat(t-34.18f+.36f*i*.618f,.36f);
                        float speed=1.2f+.94f*Sin(i*13);
                        float spin=Cos(i*19);
                        float radius=(.005f+.005f*Abs(spin))*Sin(PI*age/.36f);
                        var bead=spray[i];
                        bead.localPosition=new(.851f*Sin(7*i)+.17f*age*spin,.513f+speed*age-4.9f*age*age,
                            -1.02f-age*(1.14f+spin*.57f));
                        bead.localScale=new(radius,radius,3.4f*radius);
                        bead.localRotation=Quaternion.LookRotation(new(.17f*spin,speed-9.8f*age,-1.14f-spin*.57f));
                    }
                }
            }
            oilLamp.localRotation = Quaternion.Euler(Sin(t*1.28f)*3,0,RollPhase(t-.36f)*7 + Sin(t*3)*flash*13);
            berthLight.transform.position = oilLamp.TransformPoint(new(-.14f,-.638f,-.18f));
            float wick = .83f + .06f*Sin(t*12) - .56f*sweep - .47f*Ease(t,27,30);
            berthLight.intensity = wick;
            bounce.intensity = wick*.43f;
            storm.intensity = 1.12f + 2.28f*sweep + 17*flash + 1.95f*surge;
            for (int i=0;i<shafts.Length;i++)
            {
                var ray = shafts[i];
                float offset = i==0 ? 0 : (i-2)*.185f;
                Vector3 start = beam.transform.localPosition + new Vector3(offset,.086f*Sin(i*13),0);
                var dir = beam.transform.localRotation * Vector3.forward;
                var end = start + 2.35f*dir + Vector3.right*offset;
                var normal = Vector3.Cross(end-start,eye.transform.localPosition-start);
                ray.localRotation = Quaternion.LookRotation(Vector3.Cross(normal,dir),-dir);
                ray.localPosition = (start+end)*.5f;
                ray.localScale = new(i==0 ? 1.28f : .17f, 2.35f, 1);
            }
            for (int i=0;i<dust.Length;i++)
            {
                float s = t*.34f + i*18.31f;
                dust[i].localPosition = new(-.22f + .77f*Sin(s*.52f),.88f+.57f*Sin(s*.3f),.42f+.66f*Cos(s*.45f));
            }
        }
    }
}
