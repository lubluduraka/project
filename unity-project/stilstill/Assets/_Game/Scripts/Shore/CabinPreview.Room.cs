using System.Collections.Generic;
using UnityEngine;
using static MistAndEcho.Core.Palette;

namespace MistAndEcho.Shore
{
    public sealed partial class CabinPreview
    {
        PrologueLook look;
        Transform fisherman, spoon, mug, chair, drop, glint, net, boot;
        float doorProgress;
        BoxCollider chairStop, doorStop;
        CapsuleCollider fishermanStop;
        GameObject door, clothes, rain, reverse;
        Light window, fire;
        AudioSource radio, weather;
        string lastLine;

        GameObject Child(string label, Vector3 position)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(transform, false);
            obj.transform.position = position;
            return obj;
        }

        Transform craftSource;
        Transform Craft(Transform parent,string part,Material material,string label=null)
        {
            if(!craftSource) craftSource=Load<GameObject>("Art/Prologue/Props/SM_EveningCraft.obj").transform;
            var item=Child(label??part,Vector3.zero);
            item.transform.SetParent(parent,false);
            item.transform.localPosition=Vector3.zero;
            item.AddComponent<MeshFilter>().sharedMesh=craftSource.Find(part).GetComponent<MeshFilter>().sharedMesh;
            item.AddComponent<MeshRenderer>().sharedMaterial=material;
            return item.transform;
        }

        Material Paint(Color color) => look.Lit(color);

        Transform Shape(string label, Vector3 pos, Vector3 size, Color tint, bool solid = false,
            PrimitiveType type = PrimitiveType.Cube, Transform parent = null)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.name = label;
            obj.transform.SetParent(parent ? parent : transform, false);
            obj.transform.localPosition = pos;
            obj.transform.localScale = size;
            obj.GetComponent<Renderer>().sharedMaterial = Paint(tint);
            obj.GetComponent<Collider>().enabled = solid;
            return obj.transform;
        }

        Transform Prop(string path, Vector3 pos, float width, Vector3 rotation)
        {
            var obj = Instantiate(Load<GameObject>(path), transform);
            foreach (var hit in obj.GetComponentsInChildren<Collider>()) hit.enabled = false;
            obj.transform.rotation = Quaternion.Euler(rotation);
            var renderers = obj.GetComponentsInChildren<Renderer>();
            Bounds BoundsOf()
            {
                var bounds = renderers[0].bounds;
                foreach (var part in renderers) bounds.Encapsulate(part.bounds);
                return bounds;
            }
            obj.transform.localScale *= width / BoundsOf().size.x;
            var b = BoundsOf();
            obj.transform.position += pos - new Vector3(b.center.x, b.min.y, b.center.z);
            var pivot = Child(obj.name, pos).transform;
            obj.transform.SetParent(pivot, true);
            return pivot;
        }

        void Point(CabinObject target, Vector3 pos, Vector3 direction)
        {
            var point = Child(target.ToString(), pos).AddComponent<CabinPoint>();
            point.sequence = sequence;
            point.target = target;
            point.transform.forward = direction;
            point.gameObject.AddComponent<SphereCollider>().isTrigger = true;
            points.Add(point);
        }

        Light Lamp(Vector3 pos, Color tint, float radius)
        {
            var lamp = Child("Light", pos).AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = tint;
            lamp.range = radius;
            return lamp;
        }

        Transform TurnedPart(Transform parent,string label,Material finish,bool caps,params (float y,float radius)[] rings)
        {
            var part=Child(label,Vector3.zero).transform;
            part.SetParent(parent,false);
            Vessel(part,label,finish,caps,rings);
            return part;
        }

        void Vessel(Transform part,string label,Material glaze,bool caps,params (float y,float radius)[] rings)
        {
            part.gameObject.AddComponent<MeshFilter>().sharedMesh=PrologueForms.Pottery(look,label,caps,rings);
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=glaze;
        }

        void Liquid(Transform parent,float height,float radius,Color tint,string label)
        {
            var surface=new GameObject(label).transform;
            surface.SetParent(parent,false);
            surface.localPosition=Vector3.up*height;
            // Concave meniscus returns a fine highlight along the inside of the vessel.
            Vessel(surface,label,look.Finish(tint,.72f),true,(-.003f,radius),(.0018f,radius),
                (.002f,radius*.993f),(.0004f,radius*.966f),(0,radius*.91f),(0,radius*.6f));
            Plane("Window reflection",new(0,.0006f,0),new(radius*1.9f,radius*1.9f,1),
                new(90,0,0),look.SoftLight(HeroSecondary,.43f,7),surface);
        }

        void Furnish()
        {
            var oak = Color.Lerp(TimberDark, AccentWarm, .23f);
            BuildShell();
            Daylight();

            Board("Table", new(-2.39f,.79f,-.2f), new(1,.1f,1.45f), HeroSecondary, true);
            foreach (int side in new[]{-1,1})
                Board("Trestle", new(-2.39f,.38f,side*.54f-.2f), new(.8f,.76f,.09f), TimberDark, true);
            var bowl=Child("Bowl",new(-2.3f,.841f,.14f)).transform;
            Vessel(bowl,"Stoneware",look.Finish(HeroSecondary,.36f),true,
                (0,.081f),(.003f,.087f),(.011f,.088f),(.014f,.111f),(.023f,.136f),
                (.044f,.155f),(.077f,.166f),(.107f,.17f),(.114f,.168f),(.115f,.161f),
                (.111f,.157f),(.078f,.154f),(.051f,.144f),(.032f,.121f),(.025f,.091f));
            var cobalt=look.Finish(Color.Lerp(OvercastSky,AccentMemory,.42f),.47f);
            Vessel(Child("Painted lip",bowl.position).transform,"Cobalt lip",cobalt,false,
                (.101f,.169f),(.106f,.171f),(.112f,.171f),(.115f,.168f),(.116f,.165f),(.114f,.162f));
            Liquid(bowl,.104f,.157f,FogMist,"Water");
            Plane("Bowl contact",bowl.position,new(.32f,.32f,1),new(90,0,0),look.SoftLight(Color.white,.83f,3));
            spoon = Child("Spoon", Vector3.zero).transform;
            Shape("Handle", Vector3.zero, new(.03f,.25f,.022f), oak, parent:spoon);
            Shape("Scoop", new(0,.15f,0), new(.085f,.115f,.028f), oak, type:PrimitiveType.Sphere, parent:spoon);
            fisherman = Prop("Prefabs/Props/PF_Fisherman.prefab", new(-1.95f,0,2.32f), .71f, new(0,180,0));
            boot = Child("Boot",new(-1.38f,0,1.88f)).transform;
            boot.localEulerAngles=new(0,-36,0);
            Shape("Upper",new(0,.15f,0),new(.145f,.12f,.164f),HeroPrimary,type:PrimitiveType.Cylinder,parent:boot);
            Shape("Toe",new(0,.066f,-.076f),new(.16f,.127f,.31f),HeroPrimary,type:PrimitiveType.Sphere,parent:boot);
            Shape("Welt",new(0,.034f,-.07f),new(.174f,.064f,.32f),TimberDark,type:PrimitiveType.Sphere,parent:boot);
            Shape("Cuff",new(0,.26f,0),new(.16f,.02f,.18f),TimberDark,type:PrimitiveType.Cylinder,parent:boot);
            net = BuildNet();
            chair = Child("Chair", Vector3.zero).transform;
            Board("Seat", new(0,.5f,0), new(.54f,.07f,.54f), HeroSecondary, parent:chair);
            foreach (int side in new[]{-1,1})
            {
                Shape("Leg", new(side*.2f,.25f,-.2f), new(.05f,.5f,.05f), TimberDark, parent:chair);
                Shape("Back", new(side*.2f,.5f,.2f), new(.05f,1,.05f), TimberDark, parent:chair);
            }
            Board("Backrest",new(0,.847f,.2f),new(.444f,.113f,.048f),oak,parent:chair);
            // A slim upper rail leaves a gap for the knuckles above the broader backrest.
            Board("Rail",new(0,.991f,.2f),new(.4f,.014f,.014f),HeroSecondary,parent:chair);
            foreach (int side in new[] {-1,1})
                Shape("Tenon",new(side*.20f,.852f,.173f),new(.016f,.016f,.009f),Brass,
                    type:PrimitiveType.Sphere,parent:chair);
            mug=Child("Enamel mug",Vector3.zero).transform;
            var enamel=look.Finish(HeroSecondary,.43f);
            var body=Child("Enamel body",Vector3.zero).transform;
            body.SetParent(mug,false);
            body.localPosition=CupAxis;
            Vessel(body,"Thrown cup",enamel,true,(0,.059f),(.002f,.065f),(.007f,.068f),
                (.019f,.069f),(.095f,.073f),(.136f,.076f),(.149f,.076f),(.15f,.069f),
                (.144f,.068f),(.021f,.061f),(.011f,.057f));
            var handle=Child("Curved handle",Vector3.zero).transform;
            handle.SetParent(mug,false);
            handle.gameObject.AddComponent<MeshFilter>().sharedMesh=PrologueForms.MugHandle(look);
            handle.gameObject.AddComponent<MeshRenderer>().sharedMaterial=enamel;
            var blue = Color.Lerp(OvercastSky, AccentMemory, .4f);
            blue.r *= .4f;
            var rim = new GameObject("Enamel stripe");
            rim.transform.SetParent(mug,false);
            rim.transform.localPosition=CupAxis;
            Vessel(rim.transform,"Rolled enamel",look.Finish(blue,.51f),false,
                (.134f,.075f),(.135f,.078f),(.146f,.078f),(.151f,.079f),(.154f,.078f),
                (.156f,.075f),(.156f,.071f),(.154f,.068f),(.151f,.067f),(.146f,.067f));
            Liquid(body,.145f,.0682f,Color.Lerp(TimberDark,AccentWarm,.24f),"Tea");
            teaSurface=body.Find("Tea");
            cupShadow = Plane("Cup contact",Vector3.zero,new(.208f,.208f,1),new(90,0,0),
                look.SoftLight(Color.white,.83f,3));
            cupShadow.gameObject.SetActive(false);
            cupArms=Child("Rye • hold the cup",Vector3.zero).transform;
            cupLeft=new FishermanPose.Arm(cupArms,-1,look,true,PrologueHand.Fit.Cup);
            cupRight=new FishermanPose.Arm(cupArms,1,look,true,PrologueHand.Fit.Cup);

            chairStop=chair.gameObject.AddComponent<BoxCollider>();
            chairStop.center=new(0,.477f,0);
            chairStop.size=new(.54f,.954f,.54f);
            fishermanStop=fisherman.gameObject.AddComponent<CapsuleCollider>();
            fishermanStop.height=1.73f;
            fishermanStop.center=Vector3.up*.865f;
            fishermanStop.radius=.357f;
            doorStop=door.AddComponent<BoxCollider>();
            doorStop.size=new(1.2f,2.2f,.108f);
            FurnishBunk();
            ShelfAndStove();
            Keepsakes();
            radio = gameObject.AddComponent<AudioSource>();
            weather = gameObject.AddComponent<AudioSource>();
            if (Sounds)
            {
                radio.outputAudioMixerGroup = Sounds.sfx;
                weather.outputAudioMixerGroup = Sounds.ambience;
            }
            weather.loop = true;
            weather.clip = Load<AudioClip>("Art/Audio/Ambience/House.ogg");
            weather.volume = .35f;
            if (sequence.Phase == CabinPhase.Morning) radio.PlayOneShot(Load<AudioClip>("Art/Audio/SFX/Wood0.ogg"));
            // A short, band-limited burst under the radio subtitle.
            var noise = new float[44100];
            var rng = new System.Random(39);
            float previous = 0;
            for (int i=0; i<noise.Length; i++)
            {
                float raw = (float)rng.NextDouble() - .5f;
                noise[i] = (raw - previous) * .075f * Mathf.Sin(Mathf.PI * i / noise.Length);
                previous = raw;
            }
            radio.clip = AudioClip.Create("Tuning",noise.Length,1,22050,false);
            radio.clip.SetData(noise,0);
            owned.Add(radio.clip);
        }

        void ShelfAndStove()
        {
            Board("Shelf", new(.05f,1.14f,2.65f), new(1.95f,.075f,.57f), HeroSecondary, true);
            BurnedPage();
            foreach (int side in new[]{-1,1})
                Shape("Stone",new(-.18f+side*.155f,1.211f,2.68f),new(.091f,.048f,.077f),GroundMuted,type:PrimitiveType.Sphere).GetComponent<Renderer>().sharedMaterial=Load<Material>("Art/Materials/M_RyeCliff.mat");
            for (int i=0;i<13;i++)
                Shape("Soot",new(-.32f+.011f*Mathf.Cos(i*21),1.203f,2.53f+.013f*Mathf.Sin(3*i)),new(.022f-i*.0014f,.004f,.014f),GroundMuted,type:PrimitiveType.Sphere);
            reverse.SetActive(false);
            foreach (float x in new[] {-.68f,.78f})
                Shape("Bracket",new(x,.99f,2.72f),new(.06f,.46f,.07f),TimberDark).rotation=Quaternion.Euler(45,0,0);
            shelfKit=Child("Lighter and wick",Vector3.zero).transform;
            var lighter=Prop("Prefabs/Props/PF_ColdLighter.prefab",new(.52f,1.178f,2.58f),.16f,new(-90,180,0));
            lighter.SetParent(shelfKit,true);
            look.ColdMetal(lighter);
            Tube(shelfKit,"Cotton wick",new Vector3[]{new(.63f,1.186f,2.52f),new(.691f,1.186f,2.54f),new(.712f,1.186f,2.603f),new(.66f,1.186f,2.635f)},.007f,Paint(HeroSecondary));
            Lamp(new(.46f,1.51f,2.52f),Color.Lerp(FogMist,AccentMemory,.42f),.65f).intensity=.65f;
            // Recessed tower between the two chased borders on the reverse of the case.
            var enamel=look.Lit(new Color(1f,.653f,.025f),.09f);
            void Etch(float x,float z,float width,float height,float angle=0)
            {
                var stroke=Shape("Engraving",new(.5557f+x*.001f,1.21312f,2.540f+z*.001f),
                    new(width*.001f,.00053f,height*.001f),HeroSecondary);
                stroke.SetParent(shelfKit,true);
                stroke.localEulerAngles=new(0,angle,0);
                stroke.GetComponent<Renderer>().sharedMaterial=enamel;
                stroke.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Etch(0,-18,26,2.7f);
            Etch(0,-14,16,6);
            Etch(0,-5,9,16);
            Etch(0,5,16,3);
            Etch(0,12,12,2);
            Etch(0,14,7,2);
            Etch(0,16,4,3);
            foreach (int side in new[]{-1,1})
            {
                Etch(5*side,9,2,6);
                Etch(5.5f*side,-5,2,17,-6*side);
                Etch(10*side,9,7,2,-8*side);
            }
            Point(CabinObject.Letter,new(-.18f,1.2f,2.58f),new(0,1,-.55f));
            Point(CabinObject.Lighter,new(.52f,1.2f,2.58f),new(0,1,-.55f));

            BuildStove();
            clothes = Child("Clothes", Vector3.zero);
            DryingLine();
            drop = Shape("Drop",Vector3.zero,new(.023f,.05f,.023f),HeroSecondary,type:PrimitiveType.Sphere,parent:clothes.transform);
            drop.GetComponent<Renderer>().sharedMaterial=look.SoftLight(AccentMemory,1.2f,5);
            var porcelain=Color.Lerp(HeroSecondary,FogMist,.12f);
            var trim=Color.Lerp(OvercastSky,AccentMemory,.29f);
            var centre=new Vector3(1.47f,0,2.27f);
            // The profile returns to the centre along the inner bowl, leaving a hollow lip.
            Vessel(Child("Saucer",centre).transform,"Porcelain",look.Finish(porcelain,.4f),true,
                (.006f,.096f),(.016f,.105f),(.021f,.139f),(.046f,.178f),(.079f,.208f),(.093f,.212f),
                (.095f,.205f),(.082f,.197f),(.057f,.17f),(.041f,.138f),(.036f,.105f));
            Vessel(Child("Glazed rim",centre).transform,"Raised rim",look.Finish(trim,.51f),false,
                (.087f,.211f),(.092f,.214f),(.098f,.211f),(.098f,.204f),(.092f,.202f));
            Plane("Saucer contact",centre+Vector3.up*.0056f,new(.49f,.49f,1),new(90,0,0),look.SoftLight(Color.white,.94f,3));
            var water=Shape("Water",centre+Vector3.up*.067f,new(.365f,.365f,1),trim,type:PrimitiveType.Quad);
            water.localRotation=Quaternion.Euler(90,0,0);
            water.GetComponent<Renderer>().sharedMaterial=look.SoftLight(AccentMemory,.52f,7);
            var button=centre+new Vector3(.041f,.042f,-.04f);
            var sewing=Child("Lost button",button).transform;
            sewing.localRotation=Quaternion.Euler(0,23,0);
            Craft(sewing,"Horn",look.Finish(new Color(.225f,.116f,.055f),.41f),"Button");
            Craft(sewing,"HornTrim",look.Finish(new Color(.81f,.46f,.185f),.47f,.31f));
            Craft(sewing,"Thread",look.Lit(new Color(.9f,.65f,.4f)));
            Plane("Button shadow",button-Vector3.up*.0052f,new(.107f,.107f,1),new(90,0,0),look.SoftLight(Color.white,.78f,3));
            TurnedPart(transform,"Porcelain pinstripe",look.Lit(trim),false,(.071f,.182f),(.074f,.185f)).position=centre;
            Point(CabinObject.Saucer,new(1.47f,.08f,2.27f),new(0,1,-.65f));
        }

        void Keepsakes()
        {
            Shape("Chart",new(-2.87f,1.72f,-.2f),new(.03f,.66f,.92f),HeroSecondary);
            Plane("Pilot chart",new(-2.852f,1.72f,-.2f),new(.92f,.66f,1),new(0,-90,0),Engraving("Chart"));
            foreach (int side in new[]{-1,1})
                Shape("Tack", new(-2.848f,2.018f,-.2f+side*.419f), new(.022f,.033f,.033f), Brass, type:PrimitiveType.Sphere);
            for (int i = -1; i <= 1; i++)
            {
                var hole = new Vector3(-2.842f,1.72f+i*.05f,-.2f);
                Shape("Torn edge",hole,new(.009f,.023f,.021f),Color.Lerp(TimberDark,AccentWarm,.52f),
                    type:PrimitiveType.Sphere).localEulerAngles = new(25*i,0,0);
                Shape("Pinhole",hole+Vector3.right*.003f,new(.007f,.014f,.014f),ShadowCool,type:PrimitiveType.Sphere);
            }
            Point(CabinObject.Map,new(-2.84f,1.62f,-.2f),Vector3.right);
            Board("Radio",new(-2.55f,1,-.38f),new(.28f,.32f,.56f),HeroSecondary);
            RadioPanel();
            Point(CabinObject.Radio,new(-2.4f,1,-.38f),new(1,.32f,0));

            ReadingCorner();
            Bedside();
            Point(CabinObject.Glasses,new(2.49f,1.04f,-.29f),Vector3.left);
        }

        void Stage(CabinPhase phase, float t)
        {
            bool morning = phase == CabinPhase.Morning, noon = phase == CabinPhase.Noon;
            bool evening = !morning && !noon;
            if (evening && !weather.isPlaying) weather.Play();
            bool walkable=phase is CabinPhase.Walking or CabinPhase.Inspecting;
            chairStop.enabled=fishermanStop.enabled=doorStop.enabled=walkable;
            if (phase != CabinPhase.Inspecting || sequence.Focus!=CabinObject.Letter)
            {
                if(pageHand) pageHand.gameObject.SetActive(false);
                reverse.SetActive(false);
                fragment.SetPositionAndRotation(PaperCentre,Quaternion.Euler(90,0,0));
                letterInk.gameObject.SetActive(true);
            }
            door.SetActive(!morning);
            if (phase==CabinPhase.Walking)
                doorProgress=Mathf.MoveTowards(doorProgress,1,Time.deltaTime/.62f);
            else if (phase != CabinPhase.Inspecting) doorProgress=0;
            var pivot = Quaternion.Euler(0,-98*BeatAt(doorProgress,0,1),0);
            door.transform.SetPositionAndRotation(new Vector3(-2.55f,1.1f,2.86f) + pivot*Vector3.right*.60f,pivot);
            SkyAndFire(phase, t);
            PoseAtBed(phase, t);
            if (sequence.Line == "dial" && lastLine != "dial") radio.PlayOneShot(Load<AudioClip>("Art/Audio/SFX/Dial.ogg"));
            if (sequence.Line == "signal" && lastLine != "signal") radio.Play();
            if (lastLine == "signal" && sequence.Line != "signal") radio.Stop();
            lastLine = sequence.Line;
        }
    }
}