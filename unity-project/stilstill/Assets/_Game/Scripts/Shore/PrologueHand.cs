using System.Collections.Generic;
using UnityEngine;
using static MistAndEcho.Core.Palette;
using static UnityEngine.Mathf;

namespace MistAndEcho.Shore
{
    // Palm space: +Z along the fingers, +Y the back of the hand. Dimensions below are mm.
    // The same loops run through each joint in both poses, including the cut edges of the mitt.
    internal sealed class PrologueHand
    {
        internal enum Fit { Bare, Wool, Cup }
        const int Skin = 0, Nail = 1, Knit = 2, Hem = 3, Stitch = 4;
        readonly Mesh mesh;
        readonly Vector3[] relaxed, closed, points;
        Vector3[] pointing, cradle, carrying;
        readonly Fit fit;
        float last = -1;

        public PrologueHand(Transform parent, PrologueLook look, int thumbSign, bool rye, Fit fit)
        {
            this.fit = fit;
            bool glove = fit == Fit.Wool;
            var tone = Color.Lerp(Color.Lerp(AccentWarm, HeroSecondary, rye ? .58f : .45f),
                TimberDark, rye ? .14f : .31f);
            var wool = Color.Lerp(HeroPrimary, OvercastSky, .37f);
            var skin = look.Finish(tone,rye ? .19f : .12f);
            skin.SetTexture("_BaseMap",look.HandTones(rye));
            var nail = Color.Lerp(tone, new Color(.96f,.75f,.66f),rye ? .53f : .32f);
            var materials = new List<Material> { skin, look.Finish(nail,.33f) };
            if (glove)
            {
                materials.Add(look.Lit(wool));
                materials.Add(look.Lit(Color.Lerp(wool,OvercastSky,.57f)));
                materials.Add(look.Lit(Color.Lerp(FoliageDry,HeroSecondary,.28f)));
            }
            var shape = new Sculpt(thumbSign, fit, false);
            relaxed = shape.vertices.ToArray();
            closed = new Sculpt(thumbSign, fit, true).vertices.ToArray();
            points = new Vector3[closed.Length];
            mesh = look.Geometry(glove ? "Wool • open fingers" : "Hand • phalanges");
            mesh.MarkDynamic();
            mesh.vertices = relaxed;
            mesh.SetUVs(0,shape.tones);
            mesh.subMeshCount = materials.Count;
            for (int i = 0; i < materials.Count; i++)
                mesh.SetTriangles(shape.faces[i], i, false);
            mesh.bounds = new Bounds(Vector3.zero, new(.34f,.34f,.36f));
            parent.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            parent.gameObject.AddComponent<MeshRenderer>().sharedMaterials = materials.ToArray();
            Bend(0);
        }

        internal void Cradle(float weight)
        {
            cradle ??= new Sculpt(1,Fit.Bare,true,cradle:true).vertices.ToArray();
            for(int i=0;i<points.Length;i++) points[i]=Vector3.Lerp(relaxed[i],cradle[i],weight);
            mesh.SetVertices(points);
            mesh.RecalculateNormals();
            last=-1;
        }

        // In palm coordinates the cylindrical handle is parallel to X. The pads
        // compress against its surface, including during the transition into a fist.
        internal void WrapBail(float radius,float amount)
        {
            carrying ??= new Sculpt(1,Fit.Bare,true,bail:true).vertices.ToArray();
            for(int i=0;i<points.Length;i++)
            {
                Vector3 p=points[i]=Vector3.Lerp(relaxed[i],carrying[i],amount);
                Vector2 v=new(p.y+.030f,p.z-.028f);
                if (v.sqrMagnitude>=radius*radius) continue;
                v=v.normalized*(radius+.0001f);
                points[i]=new(p.x,v.x-.030f,v.y+.028f);
            }
            mesh.SetVertices(points);
            mesh.RecalculateNormals();
            last=-1;
        }

        internal float Clearance(Matrix4x4 toWorld, Bounds surface)
        {
            float lift=0;
            var min=surface.min;
            var max=surface.max;
            foreach (var vertex in points)
            {
                var p=toWorld.MultiplyPoint3x4(vertex);
                if (p.x>=min.x && p.x<=max.x && p.z>=min.z && p.z<=max.z)
                    lift=Max(lift,max.y-p.y);
            }
            return lift;
        }

        public void Point(int sign)
        {
            pointing ??= new Sculpt(sign,fit,true,true).vertices.ToArray();
            mesh.SetVertices(pointing);
            mesh.RecalculateNormals();
            last = -1;
        }

        public void Bend(float value)
        {
            value = Clamp01(value);
            if (Abs(last-value)<.0001f) return;
            last = value;
            for (int i = 0; i < points.Length; i++)
                points[i] = Vector3.LerpUnclamped(relaxed[i], closed[i], value);
            mesh.SetVertices(points);
            mesh.RecalculateNormals();
        }

        // At the cup the wrist runs tangent to the enamel instead of aiming through the centre.
        public Vector3 Wrist => fit == Fit.Cup ? new(0,.019f,-.099f) : new(0,0,-.064f);

        sealed class Sculpt
        {
            public readonly List<Vector3> vertices = new(1800);
            public readonly List<Vector2> tones = new(1800);
            public readonly List<int>[] faces = { new(), new(), new(), new(), new() };
            readonly int mirror;
            readonly bool mitt, cup, grip, holding, bailGrip;
            const int Sides = 20;

            public Sculpt(int thumbSign, Fit fit, bool close, bool point = false, bool cradle = false, bool bail = false)
            {
                mirror = thumbSign;
                holding = cradle;
                bailGrip = bail;
                mitt = fit == Fit.Wool;
                cup = fit == Fit.Cup;
                grip = close && !cup;
                Palm();
                if (point) grip = false;
                Digit(29, 34, 79, 10.1f, 4, 0);
                if (point) grip = true;
                Digit(9, 37, 84, 10.3f, 1, 1);
                Digit(-11, 33, 78, 9.7f, -2, 2);
                Digit(-29, 25, 65, 8.6f, -6, 3);
                Thumb();
                if (holding)
                {
                    // Curl around the lower cheeks, keeping the pads beneath the cut.
                    for (int i=0;i<vertices.Count;i++)
                    {
                        var p=vertices[i];
                        p.y=Max(-.025f,p.y)+Min(0,p.y+.025f)*.38f;
                        vertices[i]=p;
                    }
                }
                if (cup)
                {
                    for (int i=0; i<vertices.Count; i++)
                    {
                        Vector3 p = vertices[i];
                        // Cylinder radius varies 69–78 mm from the foot to the rim. Keep more
                        // clearance under the thick thenar pad than at the fingertips.
                        float lift = SmoothStep(0,1,InverseLerp(.025f,.061f,p.z));
                        float support = .092f + p.y - .0076f*lift;
                        float r = Max(support,.0706f+.0053f*InverseLerp(-.065f,.065f,p.x*mirror));
                        float a = -.46f + Max(0,p.z)/.089f;
                        float wrist = Min(0,p.z);
                        if (!close && p.z>0) a *= .84f;
                        vertices[i] = new(p.x, r*Cos(a)-.092f - wrist*.38f, r*Sin(a)+wrist*Cos(a));
                    }
                }
            }

            void Triangle(int slot, int a, int b, int c)
            {
                var indices = faces[slot];
                indices.Add(a);
                indices.Add(mirror>0 ? b : c);
                indices.Add(mirror>0 ? c : b);
            }

            // Rings with chamfered flats give the knuckles a different profile from the pads.
            void Ring(int slot, Vector3 center, Vector3 across, Vector3 up, bool begin = false,
                float warmth = .1f, float light = 1, bool palm = false)
            {
                int start = vertices.Count;
                float baseWarmth=warmth, baseLight=light;
                for (int j=0; j<Sides; j++)
                {
                    warmth=baseWarmth;
                    light=baseLight;
                    float a = j*(2*PI/Sides);
                    float u = Cos(a), v = Sin(a);
                    float flat = slot==Skin && !palm ? .105f : .22f;
                    Vector3 p = center + across*(u*(1+flat*(1-u*u))) + up*(v*(1+flat*(1-v*v)));
                    if (palm && slot==Skin)
                    {
                        // Raised metacarpals on the back, hollow between the two heel pads.
                        float arch = SmoothStep(0,1,InverseLerp(-45,20,center.z));
                        float ridge = .5f+.5f*Cos((p.x-9)*PI/10);
                        float knuckle=Exp(-Pow((center.z-23)/9,2));
                        p.y += arch*Max(v,0)*ridge*(1.9f+knuckle*1.45f);
                        warmth+=Max(v,0)*(.23f*knuckle*ridge+.09f*arch);
                        light-=.12f*arch*Max(v,0)*(1-ridge);
                        p.y += Max(-v,0)*(3.1f-6.2f*u*u)*Clamp01(1-Abs(center.z)/53);
                        if(holding)
                        {
                            // Shape the thenar pad out of the palm itself, with no overlapping shell.
                            float pad=Exp(-Pow((center.z+17)/20,2))*SmoothStep(0,1,InverseLerp(-.25f,.76f,u));
                            p.y-=Max(0,-v)*pad*19;
                            p.x+=pad*4;
                        }
                    }
                    p.x *= mirror;
                    vertices.Add(p*.001f);
                    tones.Add(new(light-.18f*u*u,Clamp01(warmth+.13f*Max(-v,0))));
                    if (begin) continue;
                    int k = start+j, n = start+(j+1)%Sides;
                    Triangle(slot,k-Sides,n-Sides,k);
                    Triangle(slot,k,n-Sides,n);
                }
            }

            void Palm()
            {
                int slot = mitt ? Knit : Skin;
                float cloth = mitt ? 2 : 0;
                void Row(float z, float x, float y, float w, float h, bool first=false) =>
                    Ring(slot, new(x,y,z), Vector3.right*(w+cloth), Vector3.up*(h+cloth), first,
                        warmth:.12f+.45f*InverseLerp(6,35,z),palm:true);
                Row(-96,0,0,.1f,.1f,true);
                Row(-91,0,0,26,18);
                Row(-88,0,0,27,19);
                Row(-63,0,0,29,20);
                Row(-49,0,0,29,18);
                Row(-40,0,0,30,17.8f);
                Row(-33,0,0,32,18);
                Row(-24,.5f,0,35,18.6f);
                Row(-14,1,0,38,19);
                Row(-5,1,0,40,18.3f);
                Row(6,0,0,41,17);
                Row(13,.3f,0,41,16.3f);
                Row(19,1,0,40,15);
                Row(24,1.5f,0,39.6f,14);
                Row(28,2,0,38,13);
                Row(36,8,1,28,10);
                Row(39,9,1,15,3);
                Row(40,9,1,.1f,.1f);
                if (!mitt) return;
                void Cuff(float z,float w,float h,int material,bool first=false) =>
                    Ring(material,new(0,0,z),Vector3.right*w,Vector3.up*h,first);
                Cuff(-71,33,23,Hem,true);
                Cuff(-69,36,26,Hem);
                Cuff(-64,36,26,Hem);
                Cuff(-62,35,25,Knit);
                Cuff(-44,35,25,Knit);
                Cuff(-42,36,26,Hem);
                Cuff(-39,36,26,Hem);
                Cuff(-37,33,22,Knit);
                // Three hand-sewn bars along the back of the mitt.
                for (int i=-1; i<=1; i++)
                {
                    float x = i*13;
                    Ring(Hem,new(x*.72f,19.5f,-28),Vector3.right*.3f,Vector3.up*.4f,true);
                    Ring(Hem,new(x*.84f,20.8f,-14),Vector3.right*1.35f,Vector3.up*1.15f);
                    Ring(Hem,new(x,18.3f,8),Vector3.right*1.15f,Vector3.up*1.15f);
                    Ring(Hem,new(x*1.12f,15.7f,19),Vector3.right*.45f,Vector3.up*.5f);
                }
                for (int i=0;i<5;i++)
                {
                    float x = -9+3.9f*i;
                    Ring(Stitch,new(x,24.8f,-54),Vector3.right*.64f,Vector3.up*.6f,true);
                    Ring(Stitch,new(x+2,25.1f,-50),Vector3.right*.64f,Vector3.up*.6f);
                }
            }

            void Digit(float x, float z, float length, float radius, float splay, int i)
            {
                // Three phalanges. Most of the flexion happens in the middle joint.
                float spread = grip ? -splay*.24f : cup ? splay*.18f : splay;
                float bend = cup ? 0 : grip ? 50 : 8+3*i;
                float middle = cup ? 0 : grip ? 129 : 22+5*i;
                float end = cup ? 0 : grip ? 180 : 32+6*i;
                if (holding)
                {
                    bend = i==0 ? 56 : 49;
                    middle = i==0 ? 121 : 117;
                    end = 195;
                }
                if(bailGrip)
                {
                    bend=56-i*1.6f;
                    middle=136-i*3;
                    end=198;
                }
                Vector3 Dir(float angle) => Quaternion.Euler(angle,spread,0)*Vector3.forward;
                var side = Quaternion.Euler(0,spread,0)*Vector3.right;
                Vector3 start = new(x,0,z);
                Vector3 joint = start + Dir(bend)*(.425f*length);
                Vector3 dip = joint + Dir(middle)*(.318f*length);
                Vector3 tip = dip + Dir(end)*(.257f*length);
                void Loop(Vector3 at,float angle,float width,float height,int slot=Skin,bool first=false,
                    float warmth=.24f,float light=1) =>
                    Ring(slot,at,side*(width*radius), Vector3.Cross(Dir(angle),side)*(height*radius),first,warmth,light);
                int root = mitt ? Knit : Skin;
                Loop(start-Vector3.forward*18,0,1.08f,1.12f,root,true);
                Loop(start, bend*.56f,1.03f,1.09f,root);
                if (mitt)
                {
                    Loop(start+Dir(bend)*10,bend,1.08f,1.08f,Knit);
                    Loop(start+Dir(bend)*12,bend,1.12f,1.14f,Hem);
                    Loop(start+Dir(bend)*16,bend,1.12f,1.14f,Hem);
                    Loop(start+Dir(bend)*17,bend,.92f,.89f,Knit);
                }
                if (!mitt) Loop(Vector3.Lerp(start,joint,.24f),bend,.98f,1.04f,warmth:.57f);
                Loop(Vector3.Lerp(start,joint,.68f),bend,.85f,.85f);
                Loop(Vector3.Lerp(start,joint,.81f),Lerp(bend,middle,.18f),.88f,.86f,warmth:.52f);
                Loop(joint,(bend+middle)*.5f,.95f,.97f,warmth:.86f,light:.84f);
                Loop(Vector3.Lerp(joint,dip,.25f),Lerp(bend,middle,.85f),.85f,.86f,warmth:.53f);
                Loop(Vector3.Lerp(joint,dip,.53f),middle,.79f,.79f);
                Loop(Vector3.Lerp(joint,dip,.77f),middle,.75f,.75f);
                Loop(dip,(middle+end)*.5f,.82f,.83f,warmth:.73f,light:.81f);
                Loop(Vector3.Lerp(dip,tip,.32f),end,.74f,.74f,warmth:.5f);
                Loop(tip-Dir(end)*7,end,.75f,.77f,warmth:.69f);
                Loop(tip-Dir(end)*4,end,.69f,.68f,warmth:.78f);
                Loop(tip-Dir(end)*1.6f,end,.53f,.48f,warmth:.74f);
                Loop(tip,end,.24f,.2f,warmth:.58f);
                Loop(tip+Dir(end)*.35f,end,.018f,.018f);
                Plate(tip,Dir(end),side,radius);
            }

            void Plate(Vector3 tip,Vector3 forward,Vector3 across,float r)
            {
                var up = Vector3.Cross(forward,across);
                // A shallow domed plate; tuck both ends and the sides beneath the skin.
                void Edge(float z,float h,float w,bool start=false)
                {
                    Ring(Nail,tip+up*(r*h)-forward*(r*z),across*(r*w),up*(r*.058f),start);
                    for (int j=0;j<Sides;j++)
                    {
                        float lateral=Cos(j*2*PI/Sides)*w;
                        var slope=up*(r*.00058f*lateral*lateral);
                        slope.x*=mirror;
                        vertices[vertices.Count-Sides+j]-=slope;
                    }
                }
                Edge(1.38f,.68f,.19f,true);
                Edge(1.26f,.754f,.38f);
                Edge(1.08f,.77f,.48f);
                Edge(.72f,.78f,.51f);
                Edge(.43f,.73f,.48f);
                Edge(.28f,.64f,.4f);
                Edge(.18f,.545f,.25f);
                Edge(.15f,.41f,.13f);
            }

            void Thumb()
            {
                Vector3 root = new(22,-6,-26);
                Vector3 baseJoint = cup ? new(43,1,-11) : grip ? new(40,-18,-10) : new(43,-12,-12);
                Vector3 centre = cup ? new(53,1,14) : grip ? new(34,-39,-4) : new(57,-19,7);
                Vector3 end = cup ? new(50,0,42) : grip ? new(15,-60,11) : new(61,-27,32);
                if (holding)
                {
                    baseJoint=new(36,-18,-18);
                    centre=new(31,-35,-13);
                    end=new(13,-46,-17);
                }
                if(bailGrip)
                {
                    baseJoint=new(42,-15,-9);
                    centre=new(44,-35,3);
                    end=new(32,-51,20);
                }
                Vector3 normal = grip ? new(.4f,-.89f,-.3f) : new(.94f,.31f,-.24f);
                Vector3 forward = (end-centre).normalized;
                Vector3 across = Vector3.Cross(normal,forward).normalized;
                Vector3 up = Vector3.Cross(forward,across);
                void Loop(Vector3 p,float w,float h,int slot=Skin,bool first=false) =>
                    Ring(slot,p,across*w,up*h,first);
                int rootSlot = mitt ? Knit : Skin;
                // Bury the first loop in the palm; taper the heel instead of leaving an open rim.
                void Heel(Vector3 p,float w,float h,float turn,bool first=false)
                {
                    var axis=Vector3.Slerp((baseJoint-root).normalized,forward,turn);
                    var lateral=Vector3.ProjectOnPlane(across,axis).normalized;
                    Ring(rootSlot,p,lateral*w,Vector3.Cross(axis,lateral)*h,first,.37f,.91f);
                }
                Heel(new(13,-3,-39),3,3,0,true);
                Heel(new(16,-4,-34),10,9,0);
                Heel(new(19,-5,-30),14,12,0);
                Heel(root,17,15,.07f);
                Heel(Vector3.Lerp(root,baseJoint,.32f),17,15.5f,.14f);
                Heel(Vector3.Lerp(root,baseJoint,.6f),16,15,.29f);
                Heel(baseJoint,13,12,.54f);
                Heel(Vector3.Lerp(baseJoint,centre,.27f),12.2f,11.4f,.78f);
                if (mitt)
                {
                    Loop(Vector3.Lerp(baseJoint,centre,.51f),13,12,Hem);
                    Loop(Vector3.Lerp(baseJoint,centre,.59f),11,10,Hem);
                }
                Loop(centre,11.2f,10.6f);
                Loop(Vector3.Lerp(centre,end,.54f),10,9);
                Loop(end-forward*4,9,8);
                Loop(end-forward,6,5);
                Loop(end,.15f,.15f);
                Plate(end,forward,across,12);
            }
        }
    }
}