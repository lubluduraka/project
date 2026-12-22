using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

public static partial class Chapter01Builder
{
    const float BusSignX=-1.52f;

    static void ForestApproach(Transform env)
    {
        var root=Group("SouthRoad",env,Vector3.zero);
        var sky=env.Find("SkyDome");
        sky.localPosition=new(0,0,-53);
        sky.localScale=Vector3.one*354;
        var forest=env.Find("Woodland");
        var trees=forest.Cast<Transform>().Where(t=>t.name.StartsWith("Tree_")).ToArray();
        var models=Enumerable.Range(0,6).Select(i=>trees.First(t=>t.name.StartsWith("Tree_"+i))).ToArray();
        // В старой версии за южным забором стояла декоративная полоса на холме.
        foreach(var tree in trees) if(tree.position.z<-34) tree.gameObject.SetActive(false);
        var rng=new System.Random(974);
        float Pick(float min,float max)=>Lerp(min,max,(float)rng.NextDouble());
        var grove=Group("SouthWoods",root,Vector3.zero);
        for(int i=0;i<340;i++)
        {
            float z=Pick(RoadStart-24,-34);
            float edge=i%2==0?1:-1;
            bool clearing=z>-93 && z<-67 && edge>0;
            float distance=Pick(clearing?15:edge>0?5.3f:7.3f,29);
            float x=Lane(z)+edge*distance;
            if(Abs(x)>38 || (z>-133 && z<-116 && edge>0 && distance<9))continue;
            int variant=rng.Next(0,6);
            if(z<-112 && i%3!=0)variant=4+i%2;
            var tree=Object.Instantiate(models[variant],grove);
            tree.gameObject.SetActive(true);
            tree.localPosition=new(x,Height(x,z)-.13f,z);
            tree.localRotation=Quaternion.Euler(0,Pick(0,360),0);
            tree.localScale=Vector3.one*Pick(.71f,1.42f);
            if(distance<18){
                var c=tree.gameObject.AddComponent<CapsuleCollider>();
                c.center=new(0,1.76f,0);c.height=3.85f;c.radius=.235f;
            }
        }
        // Три участка обочин: у остановки, на перевале и на спуске к полю.
        for(int section=0;section<3;section++)
        {
            var plants=new NatureMesh();var scree=new NatureMesh();
            for(int j=0;j<3100;j++)
            {
                float z=Pick(-175+section*47,-128+section*47);
                float d=(j%2==0?-1:1)*Pick(1.86f,j%3==0?4.7f:17);
                float x=Lane(z)+d;
                if(x< -1.17f && x> -4.18f && z>RoadStart-.65f && z<RoadStart+3.72f)continue;
                float patch=PerlinNoise(x*.45f+24,z*.46f+80);
                var p=new Vector3(x,Height(x,z),z);
                if(j%6==0){
                    float s=Pick(.042f,.185f);
                    scree.Pebble(p,new(s*.63f,s*.4f,s*.81f),Pick(0,PI),Color.Lerp(Hex("#997C50"),Hex("#746F62"),Pick(0,1)));
                }
                if(patch<.27f)continue;
                float width=Pick(.32f,.92f)*(.49f+patch), h=width*Pick(.39f,.8f);
                int type=j%8==0 && Abs(d)>3?2:j%2;
                var tint=Color.Lerp(Hex("#817749"),Hex("#D0BE8B"),patch);
                float a=Pick(0,PI);
                for(int k=0;k<2;k++,a+=1.51f)
                    plants.Leaf(p-Vector3.up*.053f,p+Vector3.up*h+Radial(a+1.57f)*h*.33f,Radial(a)*width*.5f,type,tint,h);
            }
            Surface("SouthGrass"+section,root,plants.Finish(),grass);
            Surface("SouthStone"+section,root,scree.Finish(),field);
        }
        var edges=Group("RoadEdges",root,Vector3.zero);
        // Ограничители края за деревьями, не перекрывающие путь к прежней карте.
        void Border(Vector2 a,Vector2 b)
        {
            var p=Group("ForestLimit",root,new((a.x+b.x)*.5f,0,(a.y+b.y)*.5f),Atan2(b.x-a.x,b.y-a.y)*Rad2Deg);
            var box=p.gameObject.AddComponent<BoxCollider>();box.center=Vector3.up*5;box.size=new(.28f,19,Vector2.Distance(a,b)+.5f);
        }
        foreach(float side in new[]{-1f,1f}){
            var prev=new Vector2(24*side,side<0?-34:-33);
            for(int z=-40;z>=RoadStart-12;z-=10){
                var next=new Vector2(Lane(z)+side*19,z);
                Border(prev,next);prev=next;
            }
        }
        Fence(edges,new(-19,RoadStart-12),new(-4.4f,RoadStart-12),5);
        Fence(edges,new(4.4f,RoadStart-12),new(19,RoadStart-12),5);
        Border(new(-19,RoadStart-12),new(19,RoadStart-12));
        void Rail(float z,int segments,float offset){
            Vector3 last=default;
            for(int j=0;j<=segments;j++,z+=2.53f){
                float x=Lane(z)+offset;
                Vector3 p=new(x,Height(x,z),z);
                Box("Pale",p+Vector3.up*.44f,new(.142f,1.22f,.13f),bark,edges,true,Quaternion.Euler(0,0,Pick(-6,6)));
                if(j>0)foreach(float y in new[]{.41f,.84f})Beam(edges,boards,last+Vector3.up*y,p+Vector3.up*y,.083f,y>.5f);
                last=p;
            }
        }
        Rail(RoadStart-4,9,3.98f);Rail(-108,6,-3.87f);Rail(-88,9,4.87f);Rail(-54,7,3.77f);
        // Штабель у лесозаготовки и старый указатель на последнем изгибе.
        for(int row=0;row<3;row++)for(int j=0;j<4-row;j++){
            float x=Lane(-122)+4.22f+j*.421f+row*.21f;
            Vector3 p=new(x,Height(Lane(-122)+4.68f,-122)+row*.349f+.155f,-122+Pick(-.14f,.14f));
            var rot=Quaternion.Euler(90,20,0);
            Cyl("Log",p,new(.419f,1.87f,.419f),bark,edges,true,rot);
            foreach(float s in new[]{-1f,1f})Cyl("End",p+rot*Vector3.up*1.873f*s,new(.374f,.008f,.374f),wood,edges,false,rot);
        }
        var signPost=Group("BendSign",root,new(Lane(-60)+2.64f,Height(Lane(-60)+2.64f,-60),-60),15);
        Box("Pole",new(0,.965f,0),new(.134f,2.1f,.137f),dark,signPost);
        Trim(signPost,wood,new(0,1.66f,-.109f),new(1.65f,.4f,.078f));
        ShopSign(signPost,"VillageName",1.66f,-.153f,1.6f,.37f);
        Batch(signPost);
        Batch(edges);
    }
}
