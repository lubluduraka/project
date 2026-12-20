using UnityEngine;
using static MistAndEcho.Core.Palette;
using static UnityEngine.Mathf;

namespace MistAndEcho.Shore
{
    public sealed partial class CabinPreview
    {
        Transform ribbon;
        float lastExchange=-1;
        Transform dullContact, sharpContact;

        void KnifeContact(Transform knife,Transform shade)
        {
            float gap=knife.position.y-.855f;
            shade.gameObject.SetActive(knife.gameObject.activeSelf && gap<.055f);
            if (!shade.gameObject.activeSelf) return;
            var centre=knife.position+knife.right*.033f;
            centre.y=cuttingBoard.max.y+.0006f;
            shade.SetPositionAndRotation(centre,Quaternion.Euler(90,knife.eulerAngles.y,0));
            shade.localScale=new(.285f,.06f+Max(0,gap),1);
            shade.GetComponent<Renderer>().sharedMaterial.SetColor("_Tint",Color.white*(.72f*(1-InverseLerp(0,.055f,gap))));
        }
        Bounds cuttingBoard;
        static Color PeelColour => Color.Lerp(AccentWarm,TimberDark,.41f);
        readonly GameObject[] peelBands=new GameObject[10];
        readonly Vector3[] crown = new Vector3[17];
        static readonly Vector3 ParingCentre = new(1.007f,.923f,.34f);

        Transform Tuber(int seed, Vector3 at, bool peeled)
        {
            // Different shoulders at the two ends, with flat spots, dimples and corky skin.
            var tr = Child(peeled ? "Rye’s first potato" : "Russet",at).transform;
            const int around=40, rings=16;
            var mesh=look.Geometry("Field potato");
            var v=new Vector3[(rings+1)*around];
            var tex=new Vector2[v.Length];
            var indices=new int[rings*around*6];
            var earth = Color.Lerp(AccentWarm,TimberDark,.41f+.16f*(seed%4)/3);
            var flesh = Color.Lerp(HeroSecondary,AccentWarm,.39f);
            int k=0;
            for (int j=0;j<=rings;j++)
            for (int i=0;i<around;i++)
            {
                float a=i*2*PI/around,b=PI*j/rings;
                float z=Cos(b);
                float r=Pow(Max(0,Sin(b)),.68f);
                float dent=.054f*Sin(3*a+seed+5*z)+.039f*Sin(5*a+3*z)+.026f*Cos(13*a+5*b+seed);
                float f=1-.133f*z+.049f*Cos(6*z+seed);
                int l=j*around+i, next=j*around+(i+1)%around;
                v[l]=new(.042f*(r*Sin(a)*(f+dent)+.13f*z*z),.036f*(r*Cos(a)*(f+dent)+.09f*z),.066f*z);
                tex[l]=new(.5f+r*(.46f*Sin(a)+.11f*Cos(a)),.5f+.49f*z);
                if (j==rings) continue;
                indices[k++]=l;indices[k++]=next;indices[k++]=l+around;
                indices[k++]=next;indices[k++]=next+around;indices[k++]=l+around;
            }
            mesh.vertices=v;
            mesh.uv=tex;
            mesh.triangles=indices;
            mesh.RecalculateNormals();
            tr.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            tr.gameObject.AddComponent<MeshRenderer>().sharedMaterial=peeled ? look.Lit(flesh) : look.Surface("Russet",Color.Lerp(earth,Color.white,.45f));
            if (peeled)
            {
                // The bare strip is revealed one row at a time behind the edge.
                var skin=new System.Collections.Generic.List<int>();
                for(int row=0;row<rings;row++)
                {
                    var band=new System.Collections.Generic.List<int>();
                    for(int column=0;column<around;column++)
                    {
                        var dest=(column<3 || column>=around-3) && row>=4 && row<14 ? band : skin;
                        for(int f=0;f<6;f++) dest.Add(indices[(row*around+column)*6+f]);
                    }
                    if (band.Count>0) peelBands[row-4]=Layer("Peel",band);
                }
                Layer("Russet skin",skin);
                GameObject Layer(string label,System.Collections.Generic.List<int> faces)
                {
                    var g=Child(label,Vector3.zero);
                    g.transform.SetParent(tr,false);
                    g.transform.localScale=Vector3.one*1.012f;
                    var patch=look.Geometry(label);
                    patch.vertices=v;
                    patch.uv=tex;
                    patch.normals=mesh.normals;
                    patch.SetTriangles(faces,0);
                    g.AddComponent<MeshFilter>().sharedMesh=patch;
                    g.AddComponent<MeshRenderer>().sharedMaterial=look.Surface("Russet",Color.Lerp(PeelColour,Color.white,.44f));
                    return g;
                }
                tr.localScale=Vector3.one*.552f;
                for(int j=0;j<=rings;j++) crown[j]=v[j*around]*tr.localScale.x;
                return tr;
            }
            return tr;
        }

        void PreparePeel(Color brown,Color cream)
        {
            // One continuous strip. The tip travels down past the near side of the potato.
            ribbon=Child("Fresh peel",Vector3.zero).transform;
            for(int i=0;i<2;i++)
            {
                var strip=Child("Curl",Vector3.zero).AddComponent<LineRenderer>();
                strip.transform.SetParent(ribbon,false);
                strip.useWorldSpace=false;
                strip.generateLightingData=true;
                strip.sharedMaterial=look.Lit(i==0?brown:cream);
                strip.widthMultiplier=i==0?.009f:.0025f;
                strip.positionCount=20;
                for(int j=0;j<20;j++)
                {
                    float t=j/19f;
                    strip.SetPosition(j,new(.021f*t+.004f*i,.012f*Sin(6.7f*t)-.067f*t*t,
                        -.014f*(1-Cos(6.7f*t))-.036f*t));
                }
            }
        }

        void TradeKnives(int shot, float t)
        {
            float exchange=shot==0 ? 0 : shot==1 ? t : 5;
            if (shot==1)
            {
                if (lastExchange<.8f && exchange>=.8f) radio.PlayOneShot(Load<AudioClip>("Art/Audio/SFX/Wood1.ogg"),.14f);
                if (lastExchange<2.16f && exchange>=2.16f) radio.PlayOneShot(Load<AudioClip>("Art/Audio/SFX/Click.ogg"),.12f);
                if (lastExchange<3.46f && exchange>=3.46f) radio.PlayOneShot(Load<AudioClip>("Art/Audio/SFX/Fold.ogg"),.08f);
            }
            lastExchange=exchange;
            float lay=BeatAt(exchange,0,.81f);
            float push=BeatAt(exchange,.98f,1.72f);
            float swap=BeatAt(exchange,1.48f,2.18f);
            // A beat of empty space after the fisherman lets go, then one clean pickup.
            float reach=BeatAt(exchange,2.86f,3.39f);
            float take=BeatAt(exchange,3.31f,3.74f);
            float lift=BeatAt(exchange,3.43f,3.88f);
            float away=BeatAt(exchange,3.91f,4.38f);
            // The cutting edge follows an arc across the skin, never through the centre.
            float scrape=shot==0?BeatAt(t,1.48f,3.05f):1;
            float settle=BeatAt(exchange,.76f,1.08f);
            potato.SetPositionAndRotation(Vector3.Lerp(ParingCentre,new(.766f,.879f,.302f),lay)
                -Vector3.up*(.016f*settle), Quaternion.Euler(24*scrape*(1-lay),0,-13*lay));
            // Follow the actual longitudinal profile, including the potato's rotation in the hand.
            float row=Lerp(4.4f,13.79f,scrape);
            for(int j=0;j<peelBands.Length;j++) peelBands[j].SetActive(row<4.75f+j);
            int i=FloorToInt(row);
            var edge=ParingCentre+potato.rotation*Vector3.Lerp(crown[i],crown[i+1],row-i);
            var tangent=potato.rotation*Vector3.Lerp(crown[i-1]-crown[i+1],crown[i]-crown[i+2],row-i);
            var blade=Quaternion.AngleAxis(-Atan2(tangent.y,tangent.z)*Rad2Deg-21,Vector3.right)*Quaternion.Euler(0,180,0);
            Vector3 grip=edge-blade*new Vector3(.119f,0,.010f);
            ribbon.gameObject.SetActive(shot==0 && scrape>.01f);
            ribbon.position=edge;
            ribbon.localScale=new(1,Max(.01f,scrape),Max(.01f,scrape));
            dullKnife.position=Vector3.Lerp(grip,new(1.189f,.855f,.341f),lay) + Vector3.up*(.031f*Sin(PI*lay))
                + new Vector3(-.003f,0,.309f)*push;
            dullKnife.rotation=Quaternion.Slerp(blade,Quaternion.Euler(0,182+5*push,0),lay);
            // The edge stays on the left of the board. The right hand approaches
            // across the handle, never along the blade or through the other wrist.
            var offered=Vector3.Lerp(new(.868f,.855f,.683f),new(.976f,.855f,.321f),swap);
            float carry=14*away;
            var grasp=Quaternion.Euler(0,-24+carry,0);
            sharpKnife.position=offered+new Vector3(.014f,.112f,-.018f)*lift
                +new Vector3(.09f,-.012f,-.109f)*away;
            sharpKnife.rotation=grasp*Quaternion.Euler(0,180,0);
            sharpKnife.gameObject.SetActive(shot<=1 || shot>=17);
            sleeves.gameObject.SetActive(shot<=1);
            if (shot>1) return;
            // The palm opens during set-down and the pads keep pushing the horn grip.
            float unclasp=BeatAt(exchange,.35f,.83f);
            var right=Vector3.Lerp(dullKnife.position+new Vector3(.005f,.025f,-.026f),
                dullKnife.position+new Vector3(.009f,.048f,-.097f),unclasp);
            float retract=BeatAt(exchange,1.72f,2.04f);
            right=Vector3.Lerp(right,new(1.115f,.991f,.183f),retract);
            var accept=sharpKnife.position+grasp*new Vector3(.017f,.029f,-.034f);
            right=Vector3.Lerp(right,accept,reach)+Vector3.up*(.028f*Sin(PI*reach));
            ryeRight.Reach(new(1.226f,1.069f,-.18f),right);
            ryeRight.Turn(Quaternion.Slerp(Quaternion.identity,grasp,BeatAt(exchange,1.72f,3.29f)),
                1-unclasp+.18f*retract+.12f*reach+.65f*take);
            // Keep the palm facing up as the potato is set down. Retreat towards
            // the lap instead of flipping the wrist 180 degrees to catch the knife.
            float withdraw=BeatAt(exchange,.62f,1.31f);
            var cradle=potato.position+new Vector3(-.002f,-.038f,-.014f);
            var palm=Vector3.Lerp(cradle,new(.665f,.904f,-.112f),withdraw);
            ryeLeft.Reach(new(.71f,1.059f,-.18f),palm);
            var palmUp=Quaternion.LookRotation(Vector3.forward,Vector3.down);
            ryeLeft.Turn(Quaternion.Euler(0,9*withdraw,-32*withdraw)*palmUp,0);
            ryeLeft.Cradle(1-.72f*withdraw);
            ryeLeft.RestOn(cuttingBoard);
            ryeRight.RestOn(cuttingBoard);
        }
    }
}