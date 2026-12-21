using UnityEngine;
using UnityEngine.Rendering;
using static MistAndEcho.Core.Palette;
using static UnityEngine.Mathf;

namespace MistAndEcho.Shore
{
    public sealed partial class CabinPreview
    {
        GameObject mastGlow;

        void HarbourLamp()
        {
            // Fixed on the outer rail, clear of the gangway and the launch's reply.
            var post = new Vector3(-3.59f,-.52f,8.29f);
            Board("Lamp post",post+Vector3.up*1.83f,new(.123f,3.8f,.123f),TimberDark);
            Board("Crossarm",post+new Vector3(.35f,3.57f,0),new(.99f,.09f,.11f),TimberDark);
            Board("Knee",post+new Vector3(.256f,3.29f,0),new(.068f,.72f,.08f),TimberDark).localEulerAngles=new(0,0,-45);
            var wick = post+new Vector3(.71f,3.14f,0);
            var housing = Prop("Prefabs/Props/PF_KeroseneLantern.prefab",wick-Vector3.up*.235f,.35f,new(0,180,0));
            housing.GetComponentInChildren<Light>().enabled=false;
            foreach(var r in housing.GetComponentsInChildren<MeshRenderer>())
            {
                var slots=r.sharedMaterials;
                for(int i=0;i<slots.Length;i++)
                    slots[i]=slots[i].name.Contains("Accent") || slots[i].name.Contains("Glass")
                        ? look.SoftLight(HeroSecondary,.36f,5) : Paint(HeroPrimary);
                r.sharedMaterials=slots;
            }
            mastGlow=Child("Harbour light",wick);
            Shape("Flame",default,new(.129f,.214f,.129f),AccentWarm,type:PrimitiveType.Sphere,parent:mastGlow.transform)
                .GetComponent<Renderer>().sharedMaterial=look.Lit(AccentWarm,5);
            look.Halo(mastGlow.transform,Vector3.back*.156f,1.22f,AccentWarm,.59f);
            look.Halo(mastGlow.transform,Vector3.back*.17f,3.5f,AccentWarm,.084f);
            var light=mastGlow.AddComponent<Light>();
            light.type=LightType.Point;
            light.color=AccentWarm;
            light.intensity=1.5f;
            light.range=4.5f;
            var cable=Child("Overhead cable",post).AddComponent<LineRenderer>();
            cable.sharedMaterial=Paint(HeroPrimary);
            cable.generateLightingData=true;
            cable.widthMultiplier=.022f;
            cable.positionCount=25;
            for(int i=0;i<25;i++)
            {
                float u=i/24f;
                var point=Vector3.Lerp(post+Vector3.up*3.71f,new(2.98f,2.77f,3.97f),u);
                cable.SetPosition(i,point-Vector3.up*(2.3f*u*(1-u)));
            }
        }

        void SetHarbourLamp(bool lit)
        {
            mastGlow.SetActive(lit);
            var p=mastGlow.transform.position;
            var source=new Vector4(p.x,p.y,p.z,lit ? .27f : 0);
            inlet.SetVector("_Lamp",source);
            wetDeck.SetVector("_Lamp",source);
        }

        void Headlands()
        {
            var trees=Child("Lee shore",Vector3.zero).transform;
            var bark=Load<Material>("Art/Woodland/M_Cedar.mat");
            var needles=Load<Material>("Art/Woodland/M_Spruce.mat");
            var meshes=new[]{Load<Mesh>("Art/Woodland/Spruce_0.asset"),Load<Mesh>("Art/Woodland/Spruce_1.asset"),
                Load<Mesh>("Art/Woodland/Spruce_2.asset")};
            // A stable fringe on the two skerries. Keep the centre channel empty.
            for(int i=0;i<38;i++)
            {
                float z=21+i*.49f+Cos(5*i);
                float x=i%2==0 ? -6.4f-(z-21)*.35f : 7.6f+(z-21)*.27f;
                var tree=Child("Spruce",new(x+1.6f*Sin(i*13),-1.6f,z));
                tree.transform.SetParent(trees,true);
                tree.transform.localScale=Vector3.one*(.47f+.19f*Cos(i*7.41f));
                tree.transform.localRotation=Quaternion.Euler(0,137*i,0);
                tree.AddComponent<MeshFilter>().sharedMesh=meshes[i%meshes.Length];
                var r=tree.AddComponent<MeshRenderer>();
                r.sharedMaterials=new[]{bark,needles};
                r.shadowCastingMode=ShadowCastingMode.Off;
            }
        }
    }
}
