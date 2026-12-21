using UnityEngine;
using static MistAndEcho.Core.Palette;

namespace MistAndEcho.Shore
{
    public sealed partial class CabinPreview
    {
        static readonly string[] supperLines =
        {
            "supper.peel", "supper.trade", "supper.pot", "supper.ankle", "supper.roof",
            "supper.stones", "supper.debt", "supper.price", "supper.button", "supper.deal",
            "supper.help", "supper.call", "supper.son", "supper.fog", "supper.path",
            "supper.fall", "supper.knock", "supper.book", "supper.log", "supper.chart"
        };

        Transform logbook, dullKnife, sharpKnife, potato, kettle, candleFlame, sleeves, peels;
        Light supperCandle;
        readonly Transform[] bootShade=new Transform[2];
        FishermanPose.Arm ryeRight, ryeLeft;
        int previousSupperLine = -1;

        void FurnishSupper()
        {
            for (int i=0;i<bootShade.Length;i++)
                bootShade[i]=Plane("Sole contact",Vector3.zero,new(.328f,.603f,1),new(90,0,0),
                    look.SoftLight(Color.white,.94f,3));
            // Table faces the window. Keep two clear lanes for the exchange.
            for (int i = 0; i < 5; i++)
                Board("Elm", new(.95f,.78f,.23f+i*.16f), new(1.43f,.08f,.159f), i%2 == 0 ? HeroSecondary : FogMist);
            for (int i = 0; i < 4; i++)
                Board("Leg", new(.395f+i%2*1.11f,.37f,.274f+i/2*.552f),new(.074f,.74f,.074f),TimberDark);
            var block=Board("Breadboard",new(.97f,.831f,.494f),new(.61f,.022f,.552f),HeroSecondary);
            block.GetComponent<Renderer>().sharedMaterial=look.Wood(new Color(.96f,.79f,.594f),.61f,.34f);
            cuttingBoard=block.GetComponent<Renderer>().bounds;
            // End-grain strips and two pairs of contrasting joinery pegs.
            foreach(int side in new[]{-1,1})
            {
                float x=.97f+side*.289f;
                Board("End grain",new(x,.832f,.494f),new(.031f,.021f,.553f),TimberDark);
                foreach(int end in new[]{-1,1})
                    Shape("Oak dowel",new(x,.843f,.494f+end*.236f),new(.009f,.0006f,.009f),
                        FoliageDry,type:PrimitiveType.Cylinder);
            }
            var bone = Color.Lerp(HeroSecondary,AccentWarm,.28f);
            var copper = Color.Lerp(AccentWarm,TimberDark,.41f);
            var navy = Color.Lerp(OvercastSky,AccentMemory,.33f);
            for (int i = 0; i < 2; i++)
            {
                float x = 1.30f+i*.281f;
                Shape("Tea towel stripe",new(x,.824f,.493f),new(.014f,.001f,.656f),navy);
                Shape("Tea towel hem",new(x+.018f,.824f,.493f),new(.004f,.001f,.656f),navy);
            }
            Shape("Tea towel",new(1.45f,.822f,.493f),new(.342f,.003f,.656f),bone)
                .GetComponent<Renderer>().sharedMaterial=look.Surface("Twill",bone,1,2);
            Transform Round(string label, Vector3 pos, float d, float h, Color color) =>
                Shape(label,pos,new(d,h*.5f,d),color,type:PrimitiveType.Cylinder);
            var dish=Child("Enamel bowl",new(1.456f,.824f,.57f)).transform;
            Vessel(dish,"Serving dish",look.Finish(HeroSecondary,.41f),true,
                (0,.092f),(.004f,.103f),(.014f,.12f),(.039f,.142f),(.067f,.153f),(.073f,.152f),
                (.074f,.146f),(.068f,.144f),(.055f,.134f),(.049f,.117f),(.047f,.092f));
            Vessel(Child("Enamel rim",dish.position).transform,"Indigo rim",look.Finish(navy,.49f),false,
                (.062f,.151f),(.068f,.155f),(.074f,.154f),(.076f,.15f),(.075f,.146f),(.072f,.144f));
            Plane("Dish contact",dish.position,new(.37f,.37f,1),new(90,0,0),look.SoftLight(Color.white,.76f,3));
            for (int i=0; i<7; i++)
            {
                float a=i*1.25664f;
                float r=i<5 ? .085f : .039f;
                Vector3 p = new(1.456f+r*Mathf.Sin(a), i<5 ? .914f : .967f,.57f+r*Mathf.Cos(a));
                var tuber=Tuber(i,p,false);
                tuber.localRotation=Quaternion.Euler(9-i*3,i*72+34,i*7-20);
            }
            potato=Tuber(0,Vector3.zero,true);
            PreparePeel(PeelColour,bone);
            peels=Peelings(PeelColour,bone);
            dullKnife = ParingKnife(HeroPrimary, .109f);
            dullKnife.name = "Peeling knife";
            sharpKnife = ParingKnife(copper, .079f);
            dullContact=Plane("Old knife contact",Vector3.zero,Vector3.one,Vector3.zero,look.SoftLight(Color.white,.72f,3));
            sharpContact=Plane("Offered knife contact",Vector3.zero,Vector3.one,Vector3.zero,look.SoftLight(Color.white,.72f,3));
            sleeves = Child("Rye • hands",Vector3.zero).transform;
            ryeRight = new FishermanPose.Arm(sleeves,1,look,true,atTable:true);
            ryeLeft = new FishermanPose.Arm(sleeves,-1,look,true,atTable:true);

            var foot=Child("Brass foot",new(.426f,.821f,.35f)).transform;
            Vessel(foot,"Drip tray",look.Finish(copper,.42f,.54f),true,(0,.043f),(.003f,.061f),
                (.014f,.073f),(.018f,.072f),(.019f,.068f),(.01f,.056f),(.009f,.039f),(.03f,.032f));
            Craft(foot,"DripPan",look.Finish(new Color(.88f,.54f,.25f),.42f,.43f));
            var wax=TurnedPart(foot,"Wax",look.Finish(bone,.24f),true,(.021f,.026f),(.03f,.027f),
                (.099f,.0273f),(.144f,.027f),(.157f,.027f),(.161f,.027f),(.162f,.029f),
                (.168f,.029f),(.175f,.028f),(.179f,.026f),(.179f,.023f),(.171f,.021f),(.169f,.014f));
            // Stretch the outer bead down the candle without detaching it from the lip.
            var waxMesh=wax.GetComponent<MeshFilter>().sharedMesh;
            var points=waxMesh.vertices;
            for(int i=0;i<points.Length;i++)
            {
                var p=points[i];
                float a=Mathf.Atan2(p.z,p.x);
                float run=Mathf.Pow(Mathf.Max(0,Mathf.Cos(7*a+.67f*Mathf.Sin(3*a))),9)*(.023f+.017f*Mathf.Sin(4*a));
                float rim=.004f*Mathf.Sin(3*a)+.002f*Mathf.Cos(5*a);
                points[i].y+=rim*Mathf.InverseLerp(.168f,.179f,p.y)-run*Mathf.InverseLerp(.099f,.161f,p.y)*Mathf.InverseLerp(.175f,.162f,p.y);
            }
            waxMesh.vertices=points;
            waxMesh.RecalculateNormals();
            TurnedPart(foot,"Wax pool",look.Lit(bone,.52f),true,(.169f,.016f),(.171f,.02f));
            Round("Wick",new(.426f,1.001f,.35f),.003f,.022f,HeroPrimary);
            candleFlame=Child("Flame",new(.426f,1.006f,.35f)).transform;
            Vessel(candleFlame,"Flame",look.Lit(AccentWarm,12),true,(0,.003f),(.009f,.008f),
                (.015f,.0082f),(.026f,.005f),(.047f,.0004f));
            look.Halo(transform,candleFlame.position+Vector3.up*.016f,.48f,AccentWarm,.93f);
            supperCandle=Lamp(new(.517f,1.122f,.32f),new Color(1,.705f,.438f),2.1f);
            supperCandle.shadows=LightShadows.Soft;
            supperCandle.shadowStrength=.64f;
            supperCandle.shadowBias=.027f;
            supperCandle.shadowNormalBias=.07f;
            supperCandle.shadowNearPlane=.04f;
            lamp.position=new(.094f,1.18f,2.61f);
            var glass=look.SoftLight(new Color(.54f,.78f,.94f),1,9);
            foreach(int x in new[]{-1,1}) foreach(int y in new[]{-1,1})
                Plane("Rain on glass",new(1.95f+x*.375f,1.85f+y*.325f,2.87f),new(.733f,.632f,1),Vector3.zero,glass);

            CookingPot();
            logbook = BuildWatchBook();
            chair.gameObject.SetActive(true);
            chair.SetPositionAndRotation(new(.95f,0,1.21f),Quaternion.identity);
            fisherman.gameObject.SetActive(true);
        }

        // Curled ribbons, with a pale cut side. Leave both grip tracks free.
        Transform Peelings(Color skin,Color flesh)
        {
            const int strips=5, steps=26;
            var vertices = new Vector3[strips * (steps+1) * 2];
            var indices = new int[strips * steps * 6];
            for(int i=0;i<strips;i++)
            for(int j=0;j<=steps;j++)
            {
                float t=j/(float)steps, a=(2.7f+.93f*i)*t+i*2.7f;
                float r=(.039f-.018f*t)*(1+.17f*Mathf.Sin(3*a+i));
                float taper=Mathf.Sin(Mathf.PI*t);
                float width=(.0011f+.006f*taper)*(1+.16f*Mathf.Sin(19*t+i));
                float roll=.45f*i+(.86f+.57f*i)*Mathf.PI*t;
                float lift=width*Mathf.Sin(roll);
                Vector3 p = new((i-2)*.046f+r*Mathf.Cos(a)+.022f*t,
                    .001f+Mathf.Abs(lift)+.011f*taper*taper,
                    .019f*Mathf.Sin(4*i)+r*Mathf.Sin(a)*.67f+.013f*t);
                float span=width*Mathf.Cos(roll);
                var q = new Vector3(span*Mathf.Cos(a),lift,span*Mathf.Sin(a));
                int k=(i*(steps+1)+j)*2;
                vertices[k]=p-q;
                vertices[k+1]=p+q;
                if(j==steps) continue;
                int n=(i*steps+j)*6;
                indices[n]=k; indices[n+1]=k+2; indices[n+2]=k+1;
                indices[n+3]=k+1; indices[n+4]=k+2; indices[n+5]=k+3;
            }
            var curls = Child("Potato peel",Vector3.zero);
            var mesh = new Mesh { name="Peelings", vertices=vertices, subMeshCount=2 };
            owned.Add(mesh);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            System.Array.Reverse(indices);
            mesh.SetTriangles(indices,1);
            curls.AddComponent<MeshFilter>().sharedMesh=mesh;
            curls.AddComponent<MeshRenderer>().sharedMaterials = new[] { look.Lit(skin),look.Lit(flesh,.06f) };
            return curls.transform;
        }

        Mesh GroundBlade(float length)
        {
            // Five points around each section: two flats, two bevels and the spine.
            // Duplicate face vertices so the bevel catches a separate highlight as the knife rolls.
            Vector3[] Section(float t,float edge,float halfThickness,float grind)
            {
                float x=.05f+length*t, back=-.013f+.004f*t;
                return new Vector3[] {
                    new(x,halfThickness,back), new(x,halfThickness,edge-grind), new(x,0,edge),
                    new(x,-halfThickness,edge-grind), new(x,-halfThickness,back)
                };
            }
            var rows=new[] {
                Section(0,.012f,.00122f,.0042f), Section(.633f,.010f,.00105f,.0039f),
                Section(.78f,.0067f,.0009f,.0034f), Section(.88f,.002f,.00072f,.0028f),
                Section(.96f,-.0046f,.00043f,.00145f)
            };
            var vertices=new System.Collections.Generic.List<Vector3>();
            void Face(Vector3 a,Vector3 b,Vector3 c)
            {
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
            }
            var heel=rows[0];
            for (int i=1;i<heel.Length-1;i++) Face(heel[0],heel[i+1],heel[i]);
            var tip=new Vector3(.05f+length,0,-.009f);
            for (int i=0;i<heel.Length;i++)
            {
                int next=(i+1)%heel.Length;
                for (int j=1;j<rows.Length;j++)
                {
                    var a=rows[j-1]; var b=rows[j];
                    Face(a[i],a[next],b[i]);
                    Face(a[next],b[next],b[i]);
                }
                var last=rows[rows.Length-1];
                Face(last[i],last[next],tip);
            }
            var mesh=look.Geometry("Ground blade");
            var indices=new int[vertices.Count];
            for (int i=0;i<indices.Length;i++) indices[i]=i;
            mesh.SetVertices(vertices);
            mesh.triangles=indices;
            var uv=new Vector2[vertices.Count];
            for(int i=0;i<vertices.Count;i++)
                uv[i]=new Vector2((vertices[i].x-.05f)/length,(vertices[i].z+.013f)/.025f);
            mesh.uv=uv;
            mesh.RecalculateNormals();
            return mesh;
        }

        Transform ParingKnife(Color grip,float length)
        {
            var handle=Child("Paring knife",Vector3.zero).transform;
            var horn=new GameObject("Horn grip").transform;
            horn.SetParent(handle,false);
            horn.localRotation=Quaternion.Euler(0,0,-90);
            horn.gameObject.AddComponent<MeshFilter>().sharedMesh=PrologueForms.Sections(look,"Carved handle",0,
                (-.061f,.006f,.008f,0,0),(-.058f,.01f,.014f,0,0),(-.052f,.012f,.016f,0,0),
                (-.041f,.011f,.015f,0,0),(-.012f,.010f,.013f,0,0),(.016f,.011f,.014f,0,0),
                (.031f,.0095f,.012f,0,0),(.043f,.01f,.014f,0,0));
            horn.gameObject.AddComponent<MeshRenderer>().sharedMaterial=look.Wood(Color.Lerp(grip,HeroSecondary,.23f),.39f,1.25f);
            var brass=look.Finish(Color.Lerp(AccentWarm,HeroSecondary,.42f),.49f,.54f);
            Fitting(handle,"Bolster",brass);
            Fitting(handle,"Binding",look.Finish(TimberDark,.35f));
            TurnedPart(horn,"Pommel",brass,false,(-.061f,.006f),(-.058f,.0105f),(-.056f,.0112f),(-.055f,.011f)).localScale=new(1,1,1.37f);
            for(int i=-1;i<=1;i++)
                Shape("Rivet",new(.028f*i,0,0),new(.005f,.024f,.005f),HeroSecondary,
                    type:PrimitiveType.Sphere,parent:handle).GetComponent<Renderer>().sharedMaterial=brass;
            var steel = new GameObject("Steel",typeof(MeshFilter),typeof(MeshRenderer));
            steel.transform.SetParent(handle,false);
            steel.GetComponent<MeshFilter>().sharedMesh=GroundBlade(length);
            var alloy=look.Finish(Color.white,.48f,.4f);
            alloy.SetTexture("_BaseMap",Load<Texture2D>("Art/Textures/Evidence/T_EveningHoned.png"));
            steel.GetComponent<MeshRenderer>().sharedMaterial=alloy;
            return handle;
        }

        Transform leatherCover, turningHand;
        FishermanPose.Arm turnPage;
        Transform BuildWatchBook()
        {
            var book = Child("Watch log",Vector3.zero).transform;
            var linen=Color.Lerp(AccentMemory,ShadowCool,.69f);
            var foil=Color.Lerp(AccentWarm,HeroSecondary,.45f);
            Craft(book,"Leaves",look.JournalPaper(Color.Lerp(HeroSecondary,AccentWarm,.27f)),"Salt-stained leaves");
            leatherCover = new GameObject("Front board").transform;
            leatherCover.SetParent(book,false);
            Shape("Back",new(0,-.015f,0),new(.235f,.004f,.30f),linen,parent:book);
            Shape("Linen cover",new(0,.015f,0),new(.235f,.004f,.30f),linen,parent:leatherCover);
            Craft(book,"Binding",look.Finish(new Color(.29f,.126f,.071f),.28f),"Watch binding");
            Craft(book,"Ribs",look.Finish(foil,.38f,.46f));
            Craft(leatherCover,"Corners",look.Finish(foil,.37f,.48f));
            Craft(leatherCover,"Pins",look.Finish(Brass,.46f,.5f));
            Plane("Gilt lighthouse",new(.005f,.01734f,0),new(.22f,.299f,1),new(90,0,0),
                Engraving("Binding"),leatherCover);
            // Hinge through the top of the left edge, keeping all stamps attached.
            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(book,false);
            hinge.localPosition = new(-.106f,.015f,0);
            leatherCover.SetParent(hinge,true);
            leatherCover = hinge;
            Plane("Lighthouse frontispiece",new(.106f,-.0026f,0),new(.215f,.28f,1),
                new(-90,180,0),Engraving("Frontispiece"),hinge);
            WeatheredPage(book);
            return book;
        }

        void WeatheredPage(Transform book)
        {
            var paper=Color.Lerp(HeroSecondary,AccentWarm,.26f);
            var sheet=Shape("Endpaper",new(0,.0127f,0),new(.202f,.001f,.273f),paper,parent:book);
            sheet.GetComponent<Renderer>().sharedMaterial=look.JournalPaper(paper);
            // Brass compass and three inked lanterns repeat the brass cover stamps.
            var dateInk=Color.Lerp(OvercastSky,TimberDark,.5f);
            var border=Color.Lerp(TimberDark,AccentWarm,.43f);
            void Mark(float x,float z,float w,float h,Color ink,float angle=0)
            {
                Shape("Printed line",new(x,.0138f,z),new(w,.0002f,h),ink,parent:book)
                    .localEulerAngles=new(0,angle,0);
            }
            Mark(-.084f,0,.0016f,.246f,border);
            Mark(-.0805f,0,.0007f,.246f,border);
            for (int i=0;i<3;i++)
            {
                float x=(i-1)*.047f+.005f;
                Mark(x,.079f,.026f,.003f,dateInk);
                Mark(x,.108f,.026f,.002f,dateInk);
                foreach (int side in new[]{-1,1})
                {
                    Mark(x+side*.009f,.093f,.0015f,.028f,dateInk,side*3);
                    Mark(x+side*.005f,.113f,.0017f,.014f,dateInk,-side*47);
                }
                Mark(x,.094f,.006f,.013f,border,-12);
            }
            Mark(.006f,.062f,.154f,.0016f,border);
            Mark(.006f,-.076f,.154f,.0016f,border);
            Mark(.006f,-.08f,.154f,.00065f,border);
            var entry=Printed(book,"The last legible entry","supper.log",new(.007f,.0142f,-.005f),
                new(148,119),ShadowCool,161);
            entry.transform.localRotation=Quaternion.Euler(90,0,0);
            entry.fontStyle=TMPro.FontStyles.Italic | TMPro.FontStyles.Bold;
            // Small ship's wheel below the entry. Keep the two lines either side free of text.
            for(int j=0;j<16;j++)
            {
                float a=j*Mathf.PI/8;
                Mark(.006f+Mathf.Sin(a)*.009f,-.103f+Mathf.Cos(a)*.009f,.0038f,.0014f,border,a*Mathf.Rad2Deg);
                if (j<4) Mark(.006f,-.103f,.025f,.0012f,border,j*45);
            }
            Mark(-.04f,-.103f,.045f,.0008f,dateInk);
            Mark(.052f,-.103f,.045f,.0008f,dateInk);
        }

        void CloseLogbook()
        {
            leatherCover.localRotation=Quaternion.identity;
            if (turningHand) turningHand.gameObject.SetActive(false);
        }

        void ReadWatchBook(float t)
        {
            if (!turningHand)
            {
                turningHand=Child("Rye • page turn",Vector3.zero).transform;
                turnPage=new FishermanPose.Arm(turningHand,-1,look,true);
            }
            float turn=BeatAt(t,.42f,1.63f);
            leatherCover.localEulerAngles=new(0,0,174*turn);
            Vector3 lip=leatherCover.TransformPoint(.191f,.003f,-.102f);
            // Approach from the bottom of frame, follow the free corner over the
            // hinge, then pull away on the left instead of crossing the open page.
            float reach=BeatAt(t,0,.42f), release=BeatAt(t,1.57f,2.26f);
            var palm=Vector3.Lerp(new(1.116f,.96f,.084f),lip+new Vector3(-.013f,.04f,-.081f),reach);
            palm=Vector3.Lerp(palm,new(.613f,.944f,.127f),release);
            turnPage.Reach(new(.745f,.961f,.01f),palm);
            turnPage.Turn(Quaternion.Euler(9,12-21*turn,-14+27*turn),.17f+.21f*reach*(1-release));
            turningHand.gameObject.SetActive(t<2.26f);
        }

        static float BeatAt(float time,float a,float b) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,time));

        Transform chartHand;
        FishermanPose.Arm chartArm;

        void TraceChart(float t)
        {
            if (!chartHand)
            {
                CloseLogbook();
                chartHand = Child("Fisherman • chart", Vector3.zero).transform;
                chartArm = new FishermanPose.Arm(chartHand,1,look);
            }
            float up = BeatAt(t,.69f,1.02f) + BeatAt(t,1.39f,1.72f);
            float reach = BeatAt(t,.04f,.46f) - BeatAt(t,2.38f,3.09f);
            var target = new Vector3(-2.828f,1.67f+.05f*up,-.187f);
            var point = Quaternion.LookRotation(new(-.61f,.10f,-1),Vector3.right);
            Vector3 palm = target - point*new Vector3(.034f,-.024f,.108f);
            palm += new Vector3(.162f,-.12f,.47f)*(1-reach);
            chartArm.Reach(new(-2.37f,1.297f,.356f),palm);
            chartArm.PointAt(point);
            chartHand.gameObject.SetActive(t<3.12f);
            float reveal=BeatAt(t,1.93f,3.9f);
            eye.fieldOfView=39+3*reveal;
            eye.transform.position=Vector3.Lerp(new(-2.075f,1.69f,-.255f),new(-1.83f,1.718f,-.194f),reveal);
            eye.transform.LookAt(new Vector3(-2.844f,1.638f+.018f*up,-.203f));
        }

        void DirectSupper(int shot, float t)
        {
            if (shot!=previousSupperLine)
            {
                if (shot==11) radio.Play();
                if (shot==17) radio.PlayOneShot(Load<AudioClip>("Art/Audio/SFX/Paper.ogg"),.33f);
                previousSupperLine=shot;
            }
            if (shot==11) needle.position = new(-2.374f,1.067f,-.176f-.056f*BeatAt(t,.1f,.45f)+.008f*BeatAt(t,.55f,.76f));
            float flicker = Mathf.Sin(Time.time*11) + Mathf.Sin(Time.time*7.7f);
            candleFlame.localEulerAngles=new(0,0,flicker*6);
            candleFlame.localScale=new(1,1+.08f*flicker,1);
            supperCandle.intensity=.69f+.046f*flicker;
            // Keep the side of the face towards the sea cool against the amber practicals.
            window.transform.position=new(1.71f,1.88f,1.87f);
            window.intensity=2.56f;
            window.color=new(.52f,.68f,.78f);
            hearth.intensity=.54f;
            float stove=shot==2 ? BeatAt(t,1.1f,2.4f) : shot is >=3 and <=5 ? 1 : 0;
            key.transform.position=Vector3.Lerp(new(-1.6f,1.82f,.16f),new(1.48f,1.89f,.52f),stove);
            key.color=Color.Lerp(HeroSecondary,new Color(1,.82f,.66f),stove);
            key.intensity=.45f+.56f*stove;
            fill.intensity=.19f;
            sun.intensity=.26f;
            lanternLight.intensity=.41f+.025f*flicker;
            if (supperLines[shot] == "supper.chart")
            {
                TraceChart(t);
                return;
            }
            TradeKnives(shot,t);

            // The limp is a shorter final step. Keep him at the stove during the story.
            float getUp = shot==2 ? BeatAt(t,.1f,1.15f) : shot is >=3 and <=5 ? 1 : 0;
            float cross = shot==2 ? BeatAt(t,.93f,2.52f) : getUp;
            float step = Mathf.Sin(cross*3*Mathf.PI)*Mathf.Sin(cross*Mathf.PI);
            float lift = KettleLift(shot,t);
            float pass=shot==17 ? BeatAt(t,.43f,2.29f) : shot>=18 ? 1 : 0;
            Vector3 seat = new(.95f,0,1.181f);
            Vector3 atStove = new(1.89f,0,1.248f);
            Vector3 actor = Vector3.Lerp(seat,atStove,cross);
            // He shifts his weight off the sore ankle before answering.
            float easeOff=shot==3 ? BeatAt(t,.24f,1.32f)-BeatAt(t,1.59f,2.81f) : 0;
            float turn = -72*getUp + lift*38;
            actor+=Quaternion.Euler(0,turn,0)*Vector3.left*(.023f*easeOff);
            fisherman.SetPositionAndRotation(actor,Quaternion.Euler(0,turn,0));
            for (int i=0;i<bootShade.Length;i++)
            {
                var shade=bootShade[i];
                shade.gameObject.SetActive(shot is >=2 and <=5);
                var offset=new Vector3(i==0?-.139f:.139f,.0062f,-.081f+step*(i==0?.163f:-.163f));
                shade.SetPositionAndRotation(fisherman.TransformPoint(offset),fisherman.rotation*Quaternion.Euler(90,0,0));
            }
            chair.position=new(.95f,0,1.31f+getUp*.161f);
            kettle.rotation=Quaternion.Euler(0,20+47*lift,0);
            kettle.position=Vector3.Lerp(OnStove,new(2.236f,.974f,.81f),lift)
                + Vector3.up*(.112f*Mathf.Sin(lift*Mathf.PI));
            logbook.position = Vector3.Lerp(new(.515f,.8375f,.712f),new(.967f,.861f,.524f),pass)
                + Vector3.up*(.17f*Mathf.Sin(pass*Mathf.PI));
            logbook.eulerAngles = new(-18*Mathf.Sin(pass*Mathf.PI),-10+16*pass,5*Mathf.Sin(pass*Mathf.PI));
            if (shot==18) ReadWatchBook(t);
            // Clear a place for the log before the insert.
            peels.position=shot>=17?new(1.448f,.825f,.251f):new(.734f,.844f,.475f);
            peels.localScale=shot>=17 ? Vector3.one : new Vector3(.57f,1,1);
            peels.localRotation=Quaternion.Euler(0,shot>=17 ? 0 : 76,0);
            if (shot>=17)
            {
                potato.position=new(1.423f,.846f,.302f);
                sharpKnife.SetPositionAndRotation(new(.806f,.855f,.259f),Quaternion.Euler(0,8,0));
                dullKnife.position=new(1.166f,.855f,.708f);
            }

            KnifeContact(dullKnife,dullContact);
            KnifeContact(sharpKnife,sharpContact);
            // Release early: the knife coasts the last stretch rather than stretching the arm.
            float slide=shot==1 ? BeatAt(t,1.01f,1.46f)-BeatAt(t,1.8f,2.28f) : 0;
            // Only punctuate a reply. Restarting the same nod every line looks mechanical.
            float nod = shot switch {
                4 => 4*BeatAt(t,.24f,.89f)-6*BeatAt(t,1.1f,2.4f),
                7 => -4*BeatAt(t,.21f,1.04f),
                10 => 5*BeatAt(t,.53f,1.8f),
                11 => -6*BeatAt(t,.32f,.92f),
                12 => -6+8*BeatAt(t,.12f,1.4f),
                15 => 5*BeatAt(t,.34f,1.6f),
                16 => 7*(BeatAt(t,0,.4f)-BeatAt(t,1.5f,2.34f)),
                _ => 0
            };
            float pitch = shot<=1 ? 17 : shot==2 ? 19 : shot==17 ? 16 : 1+nod;
            float yaw = shot switch
            {
                4 => 41*BeatAt(t,.06f,1.36f),
                5 => 41-28*BeatAt(t,.41f,1.74f),
                // Listen towards the set, acknowledge the player, then look towards the sea.
                12 => Mathf.Lerp(29,9,BeatAt(t,.23f,1.81f)),
                13 => Mathf.Lerp(9,-29,BeatAt(t,.18f,1.19f)),
                14 => Mathf.Lerp(-29,0,BeatAt(t,.04f,1.53f)),
                17 => 18-21*pass,
                0 => 8-15*BeatAt(t,.51f,1.46f),
                1 => -7,
                _ => -6
            };
            if (shot==1) pitch=17-14*BeatAt(t,2.1f,3.8f);
            if (shot==9) pitch+=8*(BeatAt(t,.15f,.47f)-BeatAt(t,.47f,.91f));
            Vector3? right = Vector3.Lerp(new(.749f,.862f,.829f),
                sharpKnife.position+new Vector3(.016f,.035f,.098f),slide);
            // Lift clear of the blade on the way back across the board.
            right+=new Vector3(-.027f,.094f,0)*Mathf.Sin(Mathf.PI*slide);
            Vector3? left = new Vector3(1.215f,.876f,.862f);
            if (shot is >=2 and <=5)
            {
                right = null;
                left=ReachForBail(shot,t);
            }
            float knock=shot==16 ? Mathf.Abs(Mathf.Sin(Mathf.PI*Mathf.Clamp(t*2,0,3))) : 0;
            right+=Vector3.up*(.098f*knock);
            if (shot>=17)
            {
                float release=shot==17 ? BeatAt(t,1.71f,2.54f) : 1;
                right=Vector3.Lerp(logbook.position+new Vector3(-.035f,.048f,.126f),
                    new(.726f,.913f,.823f),release);
            }
            PoseFisherman(1-getUp,pitch,yaw,right,left,step);
            if (shot==3) fishermanPose.FavourAnkle(easeOff);
            if (shot is >=2 and <=5)
            {
                GraspBail(shot,t);
            }
            else
            {
                var rest=Quaternion.LookRotation(Vector3.back,Vector3.up)*Quaternion.Euler(-10,0,0);
                fishermanPose.Left.Turn(rest,.16f);
                if (shot is >=6 and <=16) fishermanPose.Right.Turn(rest,.15f+.32f*knock);
            }
            if (shot<=1)
            {
                var palm=fishermanPose.Right;
                palm.Turn(Quaternion.Slerp(palm.Palm.rotation,Quaternion.LookRotation(Vector3.back),slide),.19f*(1-slide));
                palm.RestOn(cuttingBoard);
            }

            // Keep the speaker sharp and the far wall soft without blurring the overlay.
            // Same sightline for each stretch of dialogue. Move only at a change of attention.
            bool hold=shot is 5 or 7 or 10 or 13 or 15;
            float drift=hold ? 1 : BeatAt(t,0,3.8f);
            void Shot(Vector3 from,Vector3 to,float fov)
            {
                eye.fieldOfView=fov;
                if (shot is 0 or 1 or 4 or 5 or 6 or 7 or 9 or 10 or 12 or 13 or 14 or 15 or 16)
                {
                    float focusDistance=Vector3.Distance(from,to);
                    lens.gaussianStart.Override(focusDistance+.065f);
                    lens.gaussianEnd.Override(focusDistance+(shot<=1 ? .38f : .91f));
                    blur.weight=1;
                }
                from=Vector3.Lerp(from,to,.026f*drift)+Vector3.up*(.002f*Mathf.Sin(Time.time*1.78f));
                eye.transform.SetPositionAndRotation(from,Quaternion.LookRotation(to-from));
            }
            switch (shot)
            {
                case 0:
                    // Lead with the candle and a silhouette against the rain, then cut on the scrape.
                    if (t<1.6f)
                    {
                        float push=BeatAt(t,0,1.9f);
                        Shot(Vector3.Lerp(new(.307f,1.064f,-.174f),new(.424f,1.108f,-.108f),push),
                            new(.831f,1.126f,1.09f),41-3*push);
                        lens.gaussianStart.Override(.57f+.92f*BeatAt(t,.32f,1.23f));
                        lens.gaussianEnd.Override(1.23f+1.05f*BeatAt(t,.32f,1.23f));
                        break;
                    }
                    float lean=BeatAt(t,1.6f,3.37f);
                    Shot(Vector3.Lerp(new(.887f,1.264f,-.023f),new(.933f,1.226f,.034f),lean),
                        Vector3.Lerp(new(.994f,.885f,.381f),new(1.021f,.918f,.34f),lean),35);
                    break;
                case 1:
                    // Stay on the player's side. Lead the slide, hold on the handle,
                    // then rise with the new knife before cutting to the fisherman.
                    float follow=BeatAt(t,.97f,2.38f), rise=BeatAt(t,3.38f,4.35f);
                    var cameraStart=new Vector3(.945f,1.526f,-.072f);
                    var focus=new Vector3(1.018f,.866f,.464f);
                    Shot(cameraStart+new Vector3(.041f,-.102f,.035f)*follow+new Vector3(.031f,.02f,-.13f)*rise,
                        focus+new Vector3(-.064f,.012f,-.103f)*follow+new Vector3(.079f,.092f,-.122f)*rise,
                        44-5*follow+2*rise);
                    break;
                case 2:
                    Shot(new(1.552f,1.101f,-.715f),Vector3.Lerp(new(1.132f,1.058f,1.2f),new(2.016f,.966f,1.27f),cross),55);
                    break;
                case 3:
                    Shot(new(1.716f,.28f,-.089f),new(1.925f,.199f,1.288f),35);
                    break;
                case 4: case 5:
                    Shot(new(1.334f,1.409f,-.254f),new(2.062f,1.391f,1.155f),39);
                    break;
                case 8:
                    float ripplePush=BeatAt(t,.51f,2.35f);
                    Shot(Vector3.Lerp(new(1.113f,.445f,1.692f),new(1.291f,.395f,1.82f),ripplePush),
                        new(1.496f,.048f,2.244f),33-4*ripplePush);
                    break;
                case 11:
                    float tune=BeatAt(t,.09f,2.1f);
                    Shot(Vector3.Lerp(new(-1.711f,1.12f,-.741f),new(-1.953f,1.114f,-.471f),tune),
                        new(-2.407f,1.035f,-.319f),35);
                    break;
                case 12: case 13:
                    if (shot==13 && t>1.17f) AcrossTheSpit(t-1.17f);
                    else Shot(new(.397f,1.293f,.079f),new(1.033f,1.24f,1.154f),32);
                    break;
                case 9: case 10:
                    Shot(new(1.228f,1.28f,.082f),new(1.087f,1.209f,1.17f),36);
                    break;
                case 16:
                    Shot(new(.876f,1.24f,-.175f),new(.908f,1.061f,1.069f),51);
                    break;
                case 17:
                    Shot(Vector3.Lerp(new(1.218f,1.352f,-.329f),new(1.084f,1.563f,-.138f),pass),
                        Vector3.Lerp(new(.798f,1.12f,.648f),new(.919f,.885f,.426f),pass),47);
                    break;
                case 18:
                    float read=BeatAt(t,1.31f,2.7f);
                    Shot(Vector3.Lerp(new(.91f,1.424f,.311f),new(.907f,1.361f,.39f),read),
                        Vector3.Lerp(new(.914f,.865f,.485f),new(.91f,.866f,.479f),read),45);
                    break;
                default:
                    Shot(new(1.347f,1.21f,-.271f),new(.918f,1.099f,1.145f),36);
                    break;
            }
        }
    }
}