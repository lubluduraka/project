using MistAndEcho.Localization;
using TMPro;
using UnityEngine;
using static MistAndEcho.Core.Palette;
using static UnityEngine.Mathf;

namespace MistAndEcho.Shore
{
    public sealed partial class CabinPreview
    {
        Transform fragment;
        TMP_Text letterInk;
        static readonly Vector3 PaperCentre = new(-.18f,1.187f,2.573f);

        // Text uses the same localized fragment as the inventory and stays sharp at any Game View size.
        TMP_Text Printed(Transform parent,string label,string key,Vector3 position,Vector2 size,Color colour,float pt)
        {
            var ink = new GameObject(label).AddComponent<TextMeshPro>();
            ink.transform.SetParent(parent,false);
            ink.transform.localPosition=position;
            ink.transform.localScale=Vector3.one*.001f;
            ink.rectTransform.sizeDelta=size;
            ink.font=paperFont;
            ink.alignment=TextAlignmentOptions.MidlineLeft;
            ink.enableAutoSizing=true;
            ink.fontSizeMin=pt*.57f;
            ink.fontSizeMax=pt;
            ink.lineSpacing=3;
            ink.fontStyle=FontStyles.Italic;
            ink.color=colour;
            ink.gameObject.AddComponent<LocalizedTMPText>().SetKey(key);
            ink.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return ink;
        }

        Material Engraving(string illustration)
        {
            var paper=look.Finish(Color.white,.075f);
            var print=Load<Texture2D>("Art/Textures/Evidence/T_Evening"+illustration+".png");
            paper.SetTexture("_BaseMap",print);
            // Bounce from the lamp keeps the fine ink readable on the shaded wall.
            paper.EnableKeyword("_EMISSION");
            paper.SetTexture("_EmissionMap",print);
            paper.SetColor("_EmissionColor",new Color(.19f,.15f,.11f));
            return paper;
        }

        void BurnedPage()
        {
            fragment=Child("Burned fragment",PaperCentre).transform;
            fragment.localRotation=Quaternion.Euler(90,0,0);
            var paper=Color.Lerp(HeroSecondary,AccentWarm,.19f);
            var scorch=look.Lit(Color.Lerp(TimberDark,AccentWarm,.21f));
            var face=look.Lit(paper,.28f);
            var back=Child("Reverse",Vector3.zero).transform;
            back.SetParent(fragment,false);
            back.localRotation=Quaternion.Euler(0,180,0);
            reverse=back.gameObject;
            // Keep the irregular torn edge on both sides. The bottom corner has burned away.
            const int count=65;
            var pos=new Vector3[count*4];
            var triangles=new int[(count-1)*3*6];
            for(int j=0;j<count;j++)
            {
                float t=j/(count-1f), x=Lerp(-.194f,.194f,t);
                float y=-.123f+.035f*Exp(-14*t)+.004f*Sin(j*.46f)+.0018f*Sin(j*j*2.7f);
                int a=j*4;
                pos[a]=new(x,y,0);
                pos[a+1]=new(x,y+.002f+.005f*Exp(-5*t),0);
                pos[a+2]=new(x,y+.005f+.009f*Exp(-4*t),0);
                pos[a+3]=new(x,.119f+.0008f*Sin(13*j),0);
                if (j==0) continue;
                for(int m=0;m<3;m++)
                {
                    int k=((count-1)*m+j-1)*6, v=a+m;
                    triangles[k]=v-4; triangles[k+1]=v-3; triangles[k+2]=v;
                    triangles[k+3]=v; triangles[k+4]=v-3; triangles[k+5]=v+1;
                }
            }
            var page=look.Geometry("Salt and soot");
            page.vertices=pos;
            page.subMeshCount=3;
            for(int m=0;m<3;m++) page.SetTriangles(triangles,m*384,384,m);
            page.RecalculateNormals();
            var surfaces=new[]{Paint(ShadowCool),scorch,face};
            fragment.gameObject.AddComponent<MeshFilter>().sharedMesh=page;
            fragment.gameObject.AddComponent<MeshRenderer>().sharedMaterials=surfaces;
            back.localScale=new(-1,1,1);
            back.gameObject.AddComponent<MeshFilter>().sharedMesh=page;
            back.gameObject.AddComponent<MeshRenderer>().sharedMaterials=surfaces;
            // Uneven patches of ink soaked into the fibres, not a second legible copy.
            for (int j=0;j<38;j++)
            {
                float x=.144f*Sin(39*j), y=(j%6-2.5f)*.024f;
                var stain=Shape("Seeped ink",new(x,y+.002f*Cos(j*3),-.0006f),new(.011f+.023f*Abs(Sin(7*j)),.003f,.0002f),
                    Color.Lerp(paper,OvercastSky,.16f+.15f*Abs(Sin(4*j))),type:PrimitiveType.Sphere,parent:back);
                stain.localEulerAngles=new(0,0,6*Sin(j));
            }
            letterInk=Printed(fragment,"Letter ink","note.burned_letter_1.body",new(0,.002f,-.001f),
                new(336,165),ShadowCool,212);
            for (int j=0;j<12;j++)
                Shape("Char",new(-.179f+.033f*Abs(Sin(3*j)),-.092f+.007f*Cos(j),-.0005f),
                    new(.015f,.009f,.0007f),j%3==0?GroundMuted:TimberDark,type:PrimitiveType.Sphere,parent:fragment);
        }

        Transform pageHand;
        void FramePage(float t)
        {
            bool turned=sequence.Line is "back" or "piece" or "change";
            float lift=turned ? 1 : BeatAt(t,.19f,.73f);
            float flip=sequence.Line=="back" ? BeatAt(t,.06f,1.02f) : turned ? 1 : 0;
            // Draw the pinned edge clear of the two weights before tipping the sheet up.
            float free=turned ? 1 : BeatAt(t,0,.2f);
            fragment.position=Vector3.Lerp(PaperCentre-Vector3.forward*(.068f*free),new(-.18f,1.39f,2.31f),lift);
            fragment.rotation=Quaternion.Euler(90-56*lift,0,-1.7f*lift)*Quaternion.Euler(0,180*flip,0);
            if (!pageHand)
            {
                pageHand=Child("Rye • page grip",default).transform;
                InsertHand(pageHand,"PrintGrip");
                Shape("Soot",new(-.003f,.012f,-.012f),new(.011f,.006f,.002f),TimberDark,type:PrimitiveType.Sphere,parent:pageHand);
            }
            pageHand.gameObject.SetActive(free>.1f);
            pageHand.SetPositionAndRotation(fragment.TransformPoint(-.109f,-.092f-(1-free)*.054f,0),fragment.rotation);
            reverse.SetActive(flip>.42f);
            letterInk.gameObject.SetActive(flip<.5f);
            var direction=Quaternion.Euler(90-56*lift,0,0);
            eye.fieldOfView=38;
            float distance=Mathf.Max(.491f,.625f/Mathf.Max(.7f,eye.aspect));
            eye.transform.position=fragment.position+direction*(Vector3.back*(distance+.11f*(1-lift))-Vector3.up*.034f);
            eye.transform.rotation=direction;
        }
    }
}