using UnityEngine;
using static MistAndEcho.Core.Palette;
using static UnityEngine.Mathf;

namespace MistAndEcho.Shore
{
    public sealed partial class ShipwreckStage
    {
        Transform sailor, hood;
        Light corridor;
        FishermanPose.Arm bracing, helping;
        void DeckBoots(Transform original)
        {
            // A pair left under the bunk. Nothing above the opening of either boot.
            foreach (Transform piece in original) piece.gameObject.SetActive(false);
            Material hide=look.Lit(Color.Lerp(TimberDark,AccentWarm,.14f));
            var tar=look.Lit(HeroPrimary);
            var brass=look.Lit(Color.Lerp(AccentWarm,TimberDark,.41f));
            var sole=PrologueForms.Sections(look,"Resoled leather",.014f,
                (0,.081f,.192f,0,.079f),(.012f,.092f,.205f,0,.079f),(.033f,.092f,.205f,0,.079f));
            var upper=PrologueForms.Sections(look,"Boot last",.025f,
                (.028f,.086f,.201f,0,.079f),(.055f,.089f,.202f,0,.079f),(.087f,.083f,.183f,0,.07f),
                (.108f,.08f,.152f,0,.046f),(.137f,.076f,.113f,0,.016f),(.183f,.078f,.096f,0,0),
                (.199f,.075f,.096f,0,0),(.221f,.081f,.099f,0,0),(.261f,.083f,.104f,0,-.004f));
            for(int i=0;i<2;i++)
            {
                var shoe=i==0?original:new GameObject("Port boot").transform;
                if(i==1) shoe.SetParent(original.parent,false);
                shoe.SetLocalPositionAndRotation(i==0?new(-.725f,0,.278f):new(-.814f,0,.025f),
                    Quaternion.Euler(0,i==0?68:74,0));
                Part(shoe,"Sole",sole,tar,default,Vector3.one);
                Part(shoe,"Upper",upper,hide,default,Vector3.one);
                Part(shoe,"Opening",disc,tar,new(0,.262f,-.004f),new(.142f,.001f,.184f));
                Part(shoe,"Pull tab",block,hide,new(0,.26f,-.101f),new(.027f,.069f,.011f));
                for(int j=0;j<4;j++)
                {
                    float y=.146f+.029f*j, z=.094f+.028f*Exp(-j*2);
                    foreach(int side in new[]{-1,1})
                    {
                        Part(shoe,"Eyelet",disc,brass,new(side*.038f,y,z-.007f),new(.013f,.004f,.013f),new(90,0,0));
                        Stroke(shoe,"Lace",tar,.005f,new(side*.038f,y,z),new(0,y+.008f,z+.011f),
                            new(-side*.038f,y+.017f,z-.008f));
                    }
                }
            }
        }

        void PrepareHatch(Transform room)
        {
            sailor=new GameObject("Deckhand").transform;
            sailor.SetParent(room,false);
            var coat=look.Lit(Color.Lerp(OvercastSky,GroundMuted,.55f));
            var wax=look.Lit(Color.Lerp(AccentWarm,TimberDark,.53f));
            var oil=look.Lit(HeroPrimary);
            var face=look.Lit(Color.Lerp(AccentWarm,HeroSecondary,.38f));
            var body=PrologueForms.Sections(look,"Oilskin jacket",.027f,
                (.67f,.249f,.181f,0,0),(.75f,.263f,.179f,0,0),(1.05f,.221f,.164f,0,-.02f),
                (1.29f,.253f,.163f,0,-.087f),(1.36f,.225f,.139f,0,-.09f),(1.42f,.114f,.097f,0,-.09f));
            Part(sailor,"Jacket",body,coat,default,Vector3.one);
            foreach (int side in new[]{-1,1})
            {
                Part(sailor,"Trousers",disc,oil,new(side*.122f,.377f,side*.074f),new(.173f,.365f,.174f),new(8*side,0,0));
                Part(sailor,"Lapel",block,wax,new(.071f*side,1.307f,-.238f),new(.039f,.197f,.041f),new(2,0,side*-33));
            }
            Part(sailor,"Storm flap",block,oil,new(.007f,.9f,-.191f),new(.044f,.397f,.024f));
            Part(sailor,"Storm flap",block,oil,new(.007f,1.161f,-.216f),new(.044f,.156f,.026f),new(-16,0,0));
            for(int j=0;j<5;j++) Part(sailor,"Snap",oval,wax,new(.006f,.81f+j*.094f,j==4?-.237f:-.206f),Vector3.one*.019f);
            hood=new GameObject("Sou'wester").transform;
            hood.SetParent(sailor,false);
            hood.localPosition=new(0,1.483f,-.137f);
            Part(hood,"Face",oval,face,Vector3.zero,new(.201f,.276f,.215f));
            Part(hood,"Brim",disc,wax,new(0,.082f,0),new(.342f,.012f,.352f),new(-6,0,0));
            Part(hood,"Crown",oval,wax,new(0,.099f,0),new(.254f,.174f,.27f));
            Part(hood,"Scarf",oval,oil,new(0,-.09f,-.046f),new(.239f,.146f,.192f));
            Part(hood,"Nose",oval,face,new(0,-.005f,-.112f),new(.038f,.066f,.047f));
            foreach(int side in new[]{-1,1})
            {
                Part(hood,"Brow",oval,oil,new(.039f*side,.031f,-.101f),new(.057f,.014f,.017f),new(0,0,side*14));
                Part(hood,"Eye",oval,oil,new(.041f*side,.012f,-.101f),new(.022f,.015f,.012f));
                Part(hood,"Catchlight",oval,look.Lit(Skylight,1),new(.041f*side+.003f,.014f,-.108f),Vector3.one*.004f);
            }
            Part(room,"Companionway",block,look.Lit(HeroPrimary),new(.716f,1.56f,3.55f),new(2.56f,3.65f,.14f));
            foreach(float y in new[]{1.83f,1.991f,2.152f})
                Part(room,"Transom",block,look.Wood(GroundMuted),new(.716f,y,3.42f),new(2.41f,.151f,.08f));
            bracing=new FishermanPose.Arm(sailor,-1,look);
            helping=new FishermanPose.Arm(sailor,1,look);
            corridor=new GameObject("Corridor light").AddComponent<Light>();
            corridor.transform.SetParent(room,false);
            corridor.transform.localPosition=new(.56f,1.74f,2.52f);
            corridor.type=LightType.Point;
            corridor.range=2.58f;
            corridor.color=Skylight;
            corridor.intensity=0;
            sailor.gameObject.SetActive(false);
        }

        void OpenHatch(float t)
        {
            float open=Ease(t,31.61f,32.96f);
            float reach=Ease(t,32.74f,33.66f);
            float surge=Ease(t,33.99f,34.72f);
            door.localRotation = Quaternion.Euler(0,78*open,0);
            sailor.gameObject.SetActive(t>=30 && t<35.3f);
            if(!sailor.gameObject.activeSelf) { corridor.intensity=0; return; }
            corridor.intensity=7*open+surge*9;
            sailor.localPosition=new(.834f-.102f*open+.397f*surge,-.096f*reach-.23f*surge,1.89f-.171f*open-.15f*surge);
            sailor.localRotation=Quaternion.Euler(-10*reach+6*surge,0,-4*reach-31*surge);
            hood.localRotation=Quaternion.Euler(4,-38*Ease(t,33.62f,34.1f),0);
            var grip = door.TransformPoint(.786f,.977f,.106f);
            var hand = Vector3.Lerp(grip,transform.TransformPoint(.229f,1.247f,1.49f),Ease(t,31.62f,32.18f));
            var brace = Vector3.Lerp(sailor.InverseTransformPoint(hand),new(-.358f,1.19f,-.42f),surge);
            bracing.Reach(new(-.196f,1.30f,-.081f),brace);
            helping.Reach(new(.196f,1.30f,-.081f),Vector3.Lerp(new(.27f,.84f,0),new(.056f,1.092f,-.619f),reach));
            helping.Turn(Quaternion.Slerp(helping.Palm.rotation, Quaternion.Euler(17,193,142),reach),.26f);
        }
    }
}
