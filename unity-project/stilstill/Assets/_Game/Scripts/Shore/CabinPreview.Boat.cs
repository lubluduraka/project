using MistAndEcho.Localization;
using TMPro;
using UnityEngine;
using static MistAndEcho.Core.Palette;
using static UnityEngine.Mathf;

namespace MistAndEcho.Shore
{
    public sealed partial class CabinPreview
    {
        Vector3 Beach => inStory ? Hull : new Vector3(40,0,0);
        static readonly Vector3 PrintRest = new(-.226f,.2616f,-.441f);
        Transform portrait, grip, wetCase, steel, bead, paperShadow;
        Light rake;

        void HullScratch(Transform plank,int mark,Material wood,Material shadow)
        {
            // Two tapered splinter edges on the face of the plank, not raised rods.
            const int steps=18;
            var points=new Vector3[(steps+1)*3];
            var strips=new[]{new int[steps*6],new int[steps*6]};
            for(int i=0;i<=steps;i++)
            {
                float t=i/(float)steps;
                float x=.0012f*Sin(7*i+mark)+.0008f*Cos(15*i+mark);
                float y=(t-.5f)*(.113f+.007f*mark);
                float w=.00012f+.006f*Pow(Max(0,Sin(PI*t)),.69f)*(.84f+.18f*Sin(i*13+mark));
                int k=i*3;
                points[k]=new(x-w,y,-.0532f);
                points[k+1]=new(x+.25f*w,y,-.05294f);
                points[k+2]=new(x+w,y,-.05314f);
                if (i==steps) continue;
                for(int s=0;s<2;s++)
                {
                    var face=strips[s]; int n=i*6, a=k+s;
                    face[n]=a; face[n+1]=a+3; face[n+2]=a+1;
                    face[n+3]=a+1; face[n+4]=a+3; face[n+5]=a+4;
                }
            }
            var mesh=look.Geometry("Split grain");
            mesh.vertices=points;
            var grain=new Vector2[points.Length];
            for(int i=0;i<points.Length;i++)
                grain[i]=new Vector2(i%3*.45f,(i/3)/(float)steps+.31f*mark);
            mesh.uv=grain;
            mesh.subMeshCount=2;
            mesh.SetTriangles(strips[0],0);mesh.SetTriangles(strips[1],1);
            mesh.RecalculateNormals();
            var scar=Child("Bare wood",Vector3.zero);
            scar.transform.SetParent(plank,false);
            scar.transform.localPosition=new(-.23f+mark*.052f,.006f*mark,0);
            scar.transform.localRotation=Quaternion.Euler(0,0,-27+mark*3);
            scar.AddComponent<MeshFilter>().sharedMesh=mesh;
            scar.AddComponent<MeshRenderer>().sharedMaterials=new[]{wood,shadow};
        }

        void PrepareBoat()
        {
            // The five close-up strakes replace the distant wreck; its keel would show above the rail.
            Shape("Beach",Beach+new Vector3(0,-.055f,0),new(6,.1f,5),GroundMuted)
                .GetComponent<Renderer>().sharedMaterial=Load<Material>("Art/Materials/M_ShoreGround.mat");
            var rivetMetal=look.Finish(new Color(.35f,.285f,.23f),.4f,.42f);
            for(int j=0;j<5;j++)
            {
                float y=.086f+.132f*j;
                var strake = Child("Clinker",Beach+new Vector3(.47f,y,.014f*j*j)).transform;
                strake.localEulerAngles=new(6+8*j,0,0);
                Board("Strake",Vector3.zero,new(2.62f,.148f,.105f),j==4?HeroSecondary:FogMist,parent:strake);
                for(int n=-1;n<=1;n++)
                {
                    var seat=new Vector3(.32f+n*.75f,0,-.053f);
                    var washer=Shape("Clench washer",seat,new(.032f,.0011f,.032f),TimberDark,
                        type:PrimitiveType.Cylinder,parent:strake);
                    washer.localRotation=Quaternion.Euler(90,0,0);
                    Shape("Rivet",seat-Vector3.forward*.001f,new(.022f,.022f,.007f),HeroPrimary,
                        type:PrimitiveType.Sphere,parent:strake).GetComponent<Renderer>().sharedMaterial=rivetMetal;
                }
                if (j!=4) continue;
                Board("Gunwale",new(0,.086f,-.006f),new(2.64f,.042f,.138f),TimberDark,parent:strake);
                // The exposed fibres are paler than the weathered face even in blue light.
                var chip=look.Finish(new Color(.97f,.74f,.46f),.16f);
                chip.SetTexture("_BaseMap",look.Wood(HeroSecondary).GetTexture("_BaseMap"));
                chip.EnableKeyword("_EMISSION");
                chip.SetColor("_EmissionColor",new Color(.31f,.166f,.057f));
                var split=look.Lit(Color.Lerp(ShadowCool,TimberDark,.5f));
                if (!inStory || state.Solved(MistAndEcho.Core.StoryFactIds.KnockMarks))
                    for(int i=-1;i<=1;i++) HullScratch(strake,i,chip,split);
            }
            Board("Rubbing strip",Beach+new Vector3(.47f,.081f,-.098f),new(2.64f,.092f,.103f),GroundMuted);
            for (int i=0;i<34;i++)
            {
                var stone=Shape("Flint",Beach+new Vector3(.59f+.52f*Sin(i*13),.006f,-.43f+.2f*Cos(i*7)),
                    new(.11f+.045f*Sin(i),.04f+.013f*Cos(i),.07f),i%2==0?OvercastSky:TimberDark,type:PrimitiveType.Sphere);
                stone.localEulerAngles=new(7,i*37,11);
            }
            int boxStart=transform.childCount;
            Prop("Art/Models/Props/AshwickProps/SM_OrchardCrate.fbx",Beach+new Vector3(-.25f,0,-.354f),.59f,new(-90,0,0));
            var chest=Child("Chest fittings",Beach).transform;
            Craft(chest,"ChestBrass",look.Finish(Brass,.39f,.48f));
            Craft(chest,"ChestPins",look.Finish(GroundMuted,.38f,.42f));
            Craft(chest,"Twine",look.Lit(TimberDark));
            var cloth=Board("Oilcloth",Beach+new Vector3(-.25f,.235f,-.314f),new(.47f,.05f,.32f),FoliageDry);
            cloth.GetComponent<Renderer>().sharedMaterial=look.Surface("Twill",new Color(.18f,.31f,.373f),2,1.34f);
            for (int j=0;j<3;j++)
                Shape("Selvedge",Beach+new Vector3(-.097f+j*.006f,.2603f,-.314f),new(.003f,.0004f,.318f),j==1 ? AccentWarm:GroundMuted);
            var box=Child("Dry matches",Beach+new Vector3(-.368f,.272f,-.305f)).transform;
            box.localEulerAngles=new(0,-21,0);
            Shape("Tray",default,new(.086f,.021f,.06f),HeroSecondary,parent:box);
            Shape("Sleeve",new(-.018f,0,0),new(.065f,.025f,.063f),TimberDark,parent:box);
            Plane("Label",new(-.018f,.0129f,0),new(.059f,.055f,1),new(90,0,0),Engraving("Matches"),box);
            var pine=look.Wood(Color.Lerp(HeroSecondary,AccentWarm,.29f),.2f,1.3f);
            var sulphur=look.Finish(Color.Lerp(AccentWarm,TimberDark,.5f),.08f);
            for(int i=0;i<6;i++)
            {
                float x=.016f+.00465f*i, z=.0013f*Sin(i*4);
                var stem=Shape("Match",new(x,.012f,z),new(.0028f,.0028f,.043f),HeroSecondary,parent:box);
                stem.localRotation=Quaternion.Euler(0,0,7*Sin(i));
                stem.GetComponent<Renderer>().sharedMaterial=pine;
                Shape("Sulphur",new(x,.0125f,z+.0208f),new(.0045f,.0047f,.007f),AccentWarm,
                    type:PrimitiveType.Sphere,parent:box).GetComponent<Renderer>().sharedMaterial=sulphur;
            }
            var glass = look.SoftLight(Color.Lerp(AccentMemory,HeroSecondary,.64f),1.25f,4);
            for (int i=0;i<3;i++)
            {
                var tile = Plane("Spare pane",Beach+new Vector3(-.081f+i*.006f,.263f+i*.003f,-.314f),
                    new(.079f,.115f,1), new(90,-7+6*i,0), glass);
                Shape("Bevel",new(0,.492f,0),new(.99f,.016f,.0016f),HeroSecondary,parent:tile);
            }
            Shape("Paper band",Beach+new Vector3(-.075f,.272f,-.326f),new(.101f,.002f,.025f),HeroSecondary);
            Shape("Twine",Beach+new Vector3(-.075f,.274f,-.33f),new(.104f,.002f,.003f),TimberDark);
            if (inStory)
            {
                crate=Child("Dry stores",Beach).transform;
                while(transform.GetChild(boxStart)!=crate) transform.GetChild(boxStart).SetParent(crate,true);
            }
            rake=Lamp(Beach+new Vector3(.85f,.81f,-.47f),Color.Lerp(AccentWarm,HeroSecondary,.26f),2.3f);
            rake.shadows=LightShadows.Soft;
            rake.shadowStrength=.52f;
            rake.shadowBias=.02f;
            rake.shadowNormalBias=.05f;
            rake.shadowNearPlane=.035f;
            Lamp(Beach+new Vector3(-.26f,.64f,-.22f),new Color(.39f,.66f,1),.87f).intensity=.19f;
            Lamp(Beach+new Vector3(-.47f,1.4f,-.78f),Color.Lerp(AccentMemory,HeroSecondary,.59f),2.8f).intensity=1.85f;
            Lamp(Beach+new Vector3(-.08f,1,.46f),HeroSecondary,2).intensity=1.1f;
            MakePrint();
            MakeStriker();
            if(inStory)
            {
                rake.intensity=.23f;
                foreach(var prop in new[]{portrait, grip, paperShadow, wetCase}) prop.gameObject.SetActive(false);
            }
        }

        void MakePrint()
        {
            portrait = Child("The portrait",Beach+PrintRest).transform;
            Shape("Fibre paper",default,new(.174f,.132f,.0016f),Color.Lerp(HeroSecondary,AccentWarm,.18f),parent:portrait);
            paperShadow=Plane("Portrait shadow",Beach+new Vector3(0,.2605f,0),new(.245f,.18f,1),
                new(90,0,-7),look.SoftLight(HeroSecondary,.93f,3));
            Plane("Salt print back",new(0,0,.00089f),new(.1738f,.1318f,1),new(0,180,0),
                look.JournalPaper(new Color(.96f,.887f,.745f)),portrait);
            SilverPrint(portrait);
            for(int i=0;i<2;i++)
            {
                var ink=Child("Ink",Vector3.zero).AddComponent<TextMeshPro>();
                ink.transform.SetParent(portrait,false);
                ink.transform.localPosition=new(i==0?.006f:-.006f,i==0?.021f:-.018f,.0011f);
                ink.transform.localRotation=Quaternion.Euler(0,180,i==0?-4:3);
                ink.transform.localScale=Vector3.one*.001f;
                ink.rectTransform.sizeDelta=new(143,31);
                ink.font=paperFont;
                ink.gameObject.AddComponent<LocalizedTMPText>().SetKey(i==0?"supper.portrait":"supper.half");
                ink.fontStyle=i==0?FontStyles.Italic:FontStyles.Bold;
                ink.alignment=TextAlignmentOptions.Center;
                ink.fontSizeMin=28;
                ink.fontSizeMax=i==0?125:137;
                ink.enableAutoSizing=true;
                ink.textWrappingMode=TextWrappingModes.NoWrap;
                ink.color=i==0?TimberDark:Color.Lerp(ShadowCool,AccentMemory,.19f);
            }
            grip=Child("Pinch",Beach).transform;
            HoldPrint();
        }

        Mesh FlintRoller()
        {
            // Closed section around the Z axle. Teeth taper into smooth bevels at both ends.
            const int count=40;
            var profile=new (float z,float radius,float tooth)[] {
                (-.006f,.00178f,0),(-.006f,.00445f,0),(-.00545f,.00494f,.00069f),
                (.00545f,.00494f,.00069f),(.006f,.00445f,0),(.006f,.00178f,0)
            };
            var vertices=new Vector3[count*profile.Length];
            var indices=new int[vertices.Length*6];
            int k=0;
            for (int j=0;j<profile.Length;j++)
            for (int i=0;i<count;i++)
            {
                var row=profile[j];
                float angle=2*PI*i/count;
                float radius=row.radius+(i%2)*row.tooth;
                int a=j*count+i, b=j*count+(i+1)%count;
                int c=(a+count)%vertices.Length, d=(b+count)%vertices.Length;
                vertices[a]=new(radius*Cos(angle),radius*Sin(angle),row.z);
                indices[k++]=a; indices[k++]=b; indices[k++]=c;
                indices[k++]=b; indices[k++]=d; indices[k++]=c;
            }
            var mesh=look.Geometry("Knurled steel roller");
            mesh.vertices=vertices;
            mesh.triangles=indices;
            mesh.RecalculateNormals();
            return mesh;
        }

        Transform metalwork;
        Transform Fitting(Transform parent,string part,Material finish)
        {
            if(!metalwork) metalwork=Load<GameObject>("Art/Prologue/Props/SM_EveningMetalwork.obj").transform;
            var item=Child(part,Vector3.zero);
            item.transform.SetParent(parent,false);
            item.AddComponent<MeshFilter>().sharedMesh=metalwork.Find(part).GetComponent<MeshFilter>().sharedMesh;
            item.AddComponent<MeshRenderer>().sharedMaterial=finish;
            return item.transform;
        }

        Transform lidPivot;
        float lastStrikeTime;

        // The original prop has a permanently open, solid top. Turn a hollow shell
        // around the hinge instead, so the guard fits inside when the lighter is shut.
        void CaseShell(Transform parent,string label,Material surface,Material trim,bool lid)
        {
            const int sides=40;
            var rows=new (float height,float inset)[] {
                (0,0),(.9f,0),(1,.12f),(1.6f,.12f),(1.7f,0),(lid?16:37,0),
                (lid?18:39,.63f),(lid?19:40,2.1f),(lid?19:40,6.9f),
                (lid?18:39,6.9f),(lid?18:39,2.3f),(lid?16:37,.78f),(0,.78f),(0,0)
            };
            var points=new Vector3[sides*rows.Length];
            var shell=new System.Collections.Generic.List<int>();
            var piping=new System.Collections.Generic.List<int>();
            for(int j=0;j<rows.Length;j++)
            for(int i=0;i<sides;i++)
            {
                int k=j*sides+i;
                float a=i*2*PI/sides;
                float Curve(float n)=>Sign(n)*Pow(Abs(n),.34f);
                float x=(18.5f-rows[j].inset)*Curve(Cos(a));
                float z=(7.5f-rows[j].inset)*Curve(Sin(a));
                points[k]=new Vector3(x-(lid?18:16),lid?rows[j].height:40-rows[j].height,lid?z:-z)*.001f;
                if(j==0) continue;
                int next=j*sides+(i+1)%sides;
                var faces=j is 1 or 3 or 13?piping:shell;
                faces.AddRange(new[]{k-sides,k,next,next,next-sides,k-sides});
                if((j==8 || j==9) && i>0 && i<sides-1)
                {
                    int start=j*sides;
                    if(j==8) shell.AddRange(new[]{start,next,k});
                    else shell.AddRange(new[]{start,k,next});
                }
            }
            var mesh=look.Geometry(label);
            mesh.vertices=points;
            mesh.subMeshCount=2;
            mesh.SetTriangles(shell,0);
            mesh.SetTriangles(piping,1);
            mesh.RecalculateNormals();
            var part=Child(label,Vector3.zero);
            part.transform.SetParent(parent,false);
            part.AddComponent<MeshFilter>().sharedMesh=mesh;
            part.AddComponent<MeshRenderer>().sharedMaterials=new[]{surface,trim};
        }

        void MakeStriker()
        {
            wetCase=Child("Marine lighter",Beach+new Vector3(-.24f,.45f,-.46f)).transform;
            wetCase.localScale=new(-1,1,1);
            var nickel=look.Finish(new Color(.65f,.71f,.76f),.46f,.43f);
            // Reverse the insert about the case centre, leaving the hinge on the left.
            var bracket=Fitting(wetCase,"Steel",nickel);
            bracket.localScale=new(-1,1,1);
            bracket.localPosition=Vector3.left*.032f;
            Fitting(wetCase,"Windshield",nickel).localPosition=Vector3.right*.014f;
            Fitting(wetCase,"Wick",look.Lit(TimberDark)).localPosition=Vector3.right*.014f;
            var enamel=look.Finish(new Color(.09f,.285f,.31f),.42f,.18f);
            var gold=look.Finish(new Color(.96f,.66f,.31f),.45f,.34f);
            CaseShell(wetCase,"Enamel",enamel,gold,false);
            lidPivot=Child("Lid pivot",Vector3.zero).transform;
            lidPivot.SetParent(wetCase,false);
            lidPivot.localPosition=new(.002f,.041f,0);
            CaseShell(lidPivot,"Hinged cover",enamel,gold,true);
            var pin=Shape("Hinge",new(.002f,.041f,0),new(.0046f,.0074f,.0046f),Brass,
                type:PrimitiveType.Cylinder,parent:wetCase);
            pin.localRotation=Quaternion.Euler(90,0,0);
            pin.GetComponent<Renderer>().sharedMaterial=gold;
            var drops=Craft(lidPivot,"Drops",look.Finish(new Color(.365f,.57f,.62f),.89f,.26f));
            drops.localRotation=Quaternion.Euler(0,0,90+.61f*Rad2Deg);
            drops.localPosition=Vector3.up*.0095f-drops.localRotation*new Vector3(.002f,.042f,0);
            // Keep the brass compass on the moving enamel face.
            var badge=Shape("Compass rim",new(-.018f,.0095f,-.00752f),new(.014f,.0002f,.014f),Brass,
                type:PrimitiveType.Cylinder,parent:lidPivot);
            badge.localRotation=Quaternion.Euler(90,0,0);
            badge.GetComponent<Renderer>().sharedMaterial=gold;
            var disc=Shape("Compass field",new(-.018f,.0095f,-.00777f),new(.0128f,.00011f,.0128f),ShadowCool,
                type:PrimitiveType.Cylinder,parent:lidPivot);
            disc.localRotation=badge.localRotation;
            for(int i=0;i<8;i++)
            {
                var ray=Shape("Compass point",new(-.018f,.0095f,-.00793f),new(.00086f,.0029f,.00047f),Brass,
                    type:PrimitiveType.Sphere,parent:lidPivot);
                ray.localRotation=Quaternion.Euler(0,0,45*i);
                ray.localPosition+=ray.localRotation*Vector3.up*(i%2==0?.00245f:.0016f);
                ray.GetComponent<Renderer>().sharedMaterial=gold;
            }
            lastStrikeTime=-1;
            var silver=Load<Material>("Art/Materials/M_RyeSilver.mat");
            steel=Child("Flint wheel",Vector3.zero).transform;
            steel.SetParent(wetCase,false);
            steel.localPosition=new(-.0245f,.052f,0);
            steel.gameObject.AddComponent<MeshFilter>().sharedMesh=FlintRoller();
            steel.gameObject.AddComponent<MeshRenderer>().sharedMaterial=look.Finish(FogMist,.49f,.64f);
            var axle=Shape("Axle",Vector3.zero,new(.0036f,.00645f,.0036f),GroundMuted,
                type:PrimitiveType.Cylinder,parent:steel);
            axle.localRotation=Quaternion.Euler(90,0,0);
            axle.GetComponent<Renderer>().sharedMaterial=silver;
            HoldCase();
            bead=Shape("Sea water",default,new(.0029f,.0042f,.0029f),FogMist,type:PrimitiveType.Sphere,parent:wetCase);
            bead.GetComponent<Renderer>().sharedMaterial=look.SoftLight(AccentMemory,1.14f,5);
        }

        void DirectBoat(int shot, float t)
        {
            float S(float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
            void Frame(Vector3 pos,Vector3 aim,float fov)
            {
                eye.fieldOfView=fov;
                eye.transform.position=Beach+pos;
                eye.transform.LookAt(Beach+aim);
            }
            portrait.gameObject.SetActive(shot==1 || shot==2);
            grip.gameObject.SetActive(shot==2);
            paperShadow.gameObject.SetActive(shot==1 || shot==2 && t<.24f);
            wetCase.gameObject.SetActive(shot==3);
            logbook.gameObject.SetActive(shot==1);
            rake.intensity=shot==0?1.57f:shot==3?.48f:.64f;
            rake.color=shot==3 ? new Color(1,.66f,.4f) : Color.Lerp(AccentWarm,HeroSecondary,.26f);
            rake.transform.position=Beach+new Vector3(shot==0?1.05f-.53f*S(0,3):.31f,.81f,-.47f);
            blur.weight=shot==3?.76f:0;
            if(shot==0)
            {
                float closer=S(0,3.8f);
                Frame(Vector3.Lerp(new(-.58f,1.073f,-1.25f),new(-.09f,.864f,-.596f),closer),
                    Vector3.Lerp(new(.088f,.481f,.045f),new(.231f,.601f,.158f),closer),33-8*closer);
            }
            else if(shot==1)
            {
                // The print rides on the endpaper until its trailing edge has cleared the cover.
                float lean=S(0,1.96f), slip=Clamp01((t-.15f)/.77f), clear=S(.92f,1.56f);
                Frame(Vector3.Lerp(new(-.232f,.879f,-.79f),PrintRest+new Vector3(.005f,.244f,-.076f),lean),
                    Vector3.Lerp(new(-.327f,.391f,-.416f),PrintRest-Vector3.forward*.022f,lean),41+4*lean);
                leatherCover.localEulerAngles=new(0,0,9+6*S(0,.52f));
                var angle=Quaternion.Euler(0,0,-8-13*S(0,.69f));
                var bookOrigin=new Vector3(-.442f,.453f,-.43f);
                logbook.SetPositionAndRotation(Beach+bookOrigin+new Vector3(-.37f,.09f,0)*clear,angle);
                float slide=.046f+.17f*slip*slip;
                float fall=Clamp01((t-.92f)/.166f);
                var exit=bookOrigin+angle*new Vector3(slide,.0167f,-.011f);
                var p=Vector3.Lerp(exit,PrintRest,fall*fall);
                var tilt=Quaternion.Slerp(angle*Quaternion.Euler(90,0,0),Quaternion.Euler(90,0,-7),fall);
                portrait.SetPositionAndRotation(Beach+p,tilt);
                paperShadow.position=Beach+new Vector3(p.x,.2605f,p.z);
                paperShadow.localScale=new Vector3(.247f,.18f,1)*S(.7f,1.1f);
            }
            else if(shot==2)
            {
                float raise=S(0,.83f), turn=S(.52f,1.43f);
                var p=PrintRest+new Vector3(0,.261f,-.031f)*raise;
                var q=Quaternion.Euler(90-45*raise,0,-7+10*raise);
                portrait.SetPositionAndRotation(Beach+p,q*Quaternion.Euler(0,180*turn,0));
                // The fingers straddle the lower border through the whole turn, including edge-on.
                grip.SetPositionAndRotation(portrait.TransformPoint(-.046f,-.066f,0),portrait.rotation);
                paperShadow.position=Beach+new Vector3(p.x,.2605f,p.z);
                paperShadow.localScale=new Vector3(.247f,.18f,1)*(1-S(0,.24f));
                Frame(p+Vector3.Lerp(new(.005f,.244f,-.076f),new(.009f,.204f,-.21f),raise),
                    p-q*Vector3.up*.022f,45+2*Sin(PI*raise));
            }
            else
            {
                float flick=S(.13f,.29f)-S(.29f,.45f);
                float open=S(.18f,.34f);
                float snap=S(.33f,.365f)-S(.365f,.44f);
                lidPivot.localRotation=Quaternion.Euler(0,0,-125*open-6*snap);
                float strike=S(.57f,.735f), pull=S(.39f,.56f)-S(.735f,.825f);
                float recoil=S(.69f,.78f)-S(.78f,1.04f);
                float tuck=1-S(.12f,.31f);
                wetCase.localRotation=Quaternion.Euler(5-8*flick+5*recoil,-3-8*pull,
                    5-12*flick+4*recoil+.7f*Sin(3*t));
                wetCase.position=Beach+new Vector3(-.24f+.006f*flick,.45f+.009f*flick-.006f*recoil,-.46f);
                steel.localRotation=Quaternion.Euler(0,0,169*strike);
                Strike(pull,strike,tuck);
                if(lastStrikeTime<.33f && t>=.33f) radio.PlayOneShot(Load<AudioClip>("Art/Audio/SFX/Click.ogg"),.17f);
                if(lastStrikeTime<.65f && t>=.65f) radio.PlayOneShot(Load<AudioClip>("Art/Audio/SFX/Fold.ogg"),.18f);
                lastStrikeTime=t;
                float slide=S(.56f,2.09f);
                bead.localPosition=new(-.005f,.039f-.018f*slide,-.0085f);
                float rest=S(.97f,3.8f);
                Frame(new(-.215f+.019f*rest,.507f,-.70f-.027f*rest),
                    new(-.223f,.474f,-.46f),39+2*rest);
            }
        }
    }
}