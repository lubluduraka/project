#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using static MistAndEcho.Core.Palette;

namespace MistAndEcho.Shore
{
    public sealed partial class CabinPreview
    {
        readonly Dictionary<Color, Material> palette = new();
        readonly List<Transform> streaks = new();
        Transform fisherman, spoon, mug, chair, slippers, drop, net, glint;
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

        Material Paint(Color color)
        {
            if (palette.TryGetValue(color, out var paint)) return paint;
            paint = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
            paint.SetFloat("_Smoothness", .12f);
            palette.Add(color, paint);
            owned.Add(paint);
            return paint;
        }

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

        void Furnish()
        {
            var oak = Color.Lerp(TimberDark, AccentWarm, .23f);
            var ash = Color.Lerp(FogMist, TimberDark, .48f);
            Shape("Floor", new(0,-.1f,0), new(6,.2f,6), TimberDark, true);
            Shape("Ceiling", new(0,3,0), new(6,.1f,6), ash);
            Shape("Headboard wall", new(0,1.5f,-3), new(6,3,.1f), TimberDark, true);
            for (int i = 0; i < 20; i++)
            {
                float x = i * .3f - 2.85f;
                Shape("Pine", new(x,.002f,0), new(.292f,.006f,6), Color.Lerp(oak, TimberDark, (i*7%11)*.055f));
                if (i % 5 == 0) Shape("Beam", new(x,2.85f,0), new(.14f,.22f,6), TimberDark);
            }
            foreach (int side in new[]{-1,1})
                Shape("Wall", new(side*3,1.5f,0), new(.1f,3,6), oak, true);
            for (int i = 0; i < 12; i++)
                Shape("Plank", new(0,i*.25f+.125f,3), new(6,.246f,.12f), i%3==0 ? ash : GroundMuted, true);
            Shape("Mattress", new(0,.27f,-2.36f), new(1.35f,.54f,1.2f), FogMist, true);
            Shape("Blanket", new(0,.55f,-1.98f), new(1.4f,.12f,.58f), GroundMuted);
            Shape("Daylight", new(-1.95f,1.1f,2.86f), new(1.18f,2.2f,.1f), HeroSecondary);
            foreach (float x in new[] {-2.6f,-1.3f,1.1f,2.8f})
                Shape("Post", new(x,1.5f,2.79f), new(.15f,3,.18f), oak);
            Shape("Lintel", new(-1.95f,2.25f,2.8f), new(1.4f,.16f,.2f), TimberDark);
            Shape("Sill", new(1.95f,1.15f,2.72f), new(1.66f,.11f,.36f), oak);
            Shape("Skirting", new(.75f,.11f,2.82f), new(4.4f,.22f,.13f), TimberDark);
            door = Shape("Door", new(-1.95f,1.1f,2.74f), new(1.2f,2.2f,.12f), TimberDark).gameObject;
            foreach (float y in new[] {-.84f,.84f})
                Shape("Brace", new(0,y,-.09f), new(1.12f,.12f,.05f), oak, parent:door.transform);
            Shape("Latch", new(.4f,-.1f,-.09f), new(.22f,.055f,.1f), AccentWarm,parent:door.transform);
            Shape("Glass", new(1.95f,1.85f,2.88f), new(1.5f,1.3f,.04f), FogMist);
            rain = Child("Rain", Vector3.zero);
            for (int i = 0; i < 38; i++)
                streaks.Add(Shape("Rain", new(1.25f+i*.037f,2,2.84f), new(.016f,.085f+i%4*.043f,.01f),
                    HeroSecondary, parent: rain.transform));
            for (int i = -1; i <= 1; i++)
            {
                Shape("Frame", new(1.95f+i*.75f,1.85f,2.78f), new(.06f,1.36f,.1f), TimberDark);
                Shape("Frame", new(1.95f,1.85f+i*.65f,2.78f), new(1.56f,.06f,.1f), TimberDark);
            }
            window = Lamp(new(1.65f,2,1.9f), HeroSecondary, 7);
            fire = Lamp(new(1.6f,1,.65f), AccentWarm, 5);
            Lamp(new(-1.6f,1.9f,.4f), FogMist, 5).intensity = 2;
            Lamp(new(0,1.8f,2), AccentWarm, 2).intensity = 1.5f;
            glint = Lamp(new(0,2.65f,1.85f), AccentWarm, 1).transform;

            Shape("Table", new(-2.39f,.79f,-.2f), new(1,.1f,1.45f), oak, true);
            foreach (int side in new[]{-1,1})
                Shape("Trestle", new(-2.39f,.38f,side*.54f-.2f), new(.8f,.76f,.09f), TimberDark, true);
            Shape("Bowl", new(-2.3f,.89f,0), new(.37f,.14f,.37f), HeroSecondary, type:PrimitiveType.Sphere);
            Shape("Water", new(-2.3f,.945f,0), new(.27f,.012f,.27f), FogMist, type:PrimitiveType.Cylinder);
            spoon = Child("Spoon", Vector3.zero).transform;
            Shape("Handle", Vector3.zero, new(.03f,.25f,.022f), oak, parent:spoon);
            Shape("Scoop", new(0,.15f,0), new(.085f,.115f,.028f), oak, type:PrimitiveType.Sphere, parent:spoon);
            fisherman = Prop("Prefabs/Props/PF_Fisherman.prefab", new(-1.95f,0,2.32f), .71f, new(0,180,0));
            Shape("Boot", new(-1.68f,.12f,2.02f), new(.18f,.24f,.32f), HeroPrimary);
            net = Child("Net", new(-.46f,1,.75f)).transform;
            for (int i=-5; i<=5; i++)
                foreach (int side in new[]{-1,1})
                    Shape("Twine",new(i*.08f,0,0),new(.008f,.57f,.008f),FoliageDry,parent:net).localRotation = Quaternion.Euler(0,0,side*27);
            chair = Child("Chair", Vector3.zero).transform;
            Shape("Seat", new(0,.5f,0), new(.54f,.07f,.54f), oak, parent:chair);
            foreach (int side in new[]{-1,1})
            {
                Shape("Leg", new(side*.2f,.25f,-.2f), new(.05f,.5f,.05f), TimberDark, parent:chair);
                Shape("Back", new(side*.2f,.5f,.2f), new(.05f,1,.05f), TimberDark, parent:chair);
            }
            Shape("Rail", new(0,.91f,.2f),new(.5f,.12f,.05f), oak, parent:chair);
            mug = Prop("Art/Models/Props/AshwickProps/SM_EnamelMug.fbx", Vector3.zero, .22f, new(-90,0,0));
            foreach (var part in mug.GetComponentsInChildren<Renderer>()) part.sharedMaterial = Paint(HeroSecondary);
            // Rim offset accounts for the handle in the bounding box of the Ashwick mug.
            var blue = Color.Lerp(OvercastSky, AccentMemory, .4f);
            blue.r *= .4f;
            Shape("Enamel stripe",new(.035f,.142f,0),new(.156f,.008f,.156f),blue,type:PrimitiveType.Cylinder,parent:mug);
            Shape("Tea",new(.035f,.151f,0),new(.135f,.002f,.135f),TimberDark,type:PrimitiveType.Cylinder,parent:mug);
            slippers = Child("Slippers", Vector3.zero).transform;
            foreach (int side in new[]{-1,1})
                Shape("Felt",new(side*.135f,.055f,0),new(.2f,.1f,.4f),FogMist,type:PrimitiveType.Sphere,parent:slippers);
            ShelfAndStove();
            Keepsakes();
            radio = gameObject.AddComponent<AudioSource>();
            weather = gameObject.AddComponent<AudioSource>();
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
            Shape("Shelf", new(.05f,1.14f,2.65f), new(1.95f,.075f,.57f), TimberDark, true);
            Prop("Prefabs/Props/PF_BurnedLetter_Part1.prefab", new(-.18f,1.18f,2.58f), .38f, new(0,180,0));
            foreach (int side in new[]{-1,1})
                Shape("Stone",new(-.18f+side*.155f,1.211f,2.68f),new(.084f,.05f,.09f),GroundMuted,type:PrimitiveType.Sphere);
            Shape("Soot",new(-.32f,1.203f,2.53f),new(.045f,.009f,.04f),GroundMuted,type:PrimitiveType.Sphere);
            // On turning the page, only the first fragment shows through the paper.
            reverse = Child("Reverse",new(-.18f,1.27f,2.53f));
            reverse.transform.rotation = Quaternion.Euler(61,0,0);
            Shape("Paper",Vector3.zero,new(.5f,.29f,.005f),HeroSecondary,parent:reverse.transform);
            var ghost = Child("Ink showing through",Vector3.zero).AddComponent<TMPro.TextMeshPro>();
            ghost.transform.SetParent(reverse.transform,false);
            ghost.transform.localPosition = new Vector3(0,0,-.004f);
            ghost.transform.localScale = new Vector3(-.01f,.01f,.01f);
            ghost.rectTransform.sizeDelta = new Vector2(44,24);
            ghost.font = reader.BodyText.font;
            ghost.fontSize = 23;
            ghost.alignment = TMPro.TextAlignmentOptions.MidlineLeft;
            ghost.text = Localization.LocalizationService.GetText("note.burned_letter_1.body");
            ghost.color = OvercastSky;
            reverse.SetActive(false);
            foreach (float x in new[] {-.68f,.78f})
                Shape("Bracket",new(x,.99f,2.72f),new(.06f,.46f,.07f),TimberDark).rotation=Quaternion.Euler(45,0,0);
            Prop("Prefabs/Props/PF_ColdLighter.prefab",new(.52f,1.18f,2.58f),.16f,new(90,0,0));
            Point(CabinObject.Letter,new(-.18f,1.2f,2.58f),new(0,1,-.55f));
            Point(CabinObject.Lighter,new(.52f,1.2f,2.58f),new(0,1,-.55f));

            Shape("Stove",new(2.57f,.44f,1.36f),new(.71f,.88f,.76f),HeroPrimary,true);
            Shape("Pipe",new(2.59f,1.9f,1.5f),new(.19f,1.08f,.19f),ShadowCool,type:PrimitiveType.Cylinder);
            Shape("Grate",new(2.57f,.42f,.97f),new(.48f,.23f,.025f),AccentWarm);
            clothes = Child("Clothes", Vector3.zero);
            foreach (int side in new[]{-1,1})
                Shape("Trouser leg",new(2.3f+side*.1f,1.78f,2.38f),new(.18f,.84f,.12f),HeroPrimary,parent:clothes.transform);
            Shape("Sock",new(1.57f,1.52f,2.27f),new(.12f,.4f,.1f),GroundMuted,parent:clothes.transform);
            Shape("Toe",new(1.51f,1.34f,2.27f),new(.24f,.1f,.1f),GroundMuted,parent:clothes.transform);
            drop = Shape("Drop",Vector3.zero,new(.023f,.05f,.023f),HeroSecondary,type:PrimitiveType.Sphere,parent:clothes.transform);
            Shape("Saucer",new(1.47f,.04f,2.27f),new(.42f,.035f,.42f),HeroSecondary,type:PrimitiveType.Cylinder);
            Shape("Water",new(1.47f,.073f,2.27f),new(.36f,.005f,.36f),FogMist,type:PrimitiveType.Cylinder);
            Shape("Button",new(1.48f,.08f,2.25f),new(.075f,.005f,.075f),TimberDark,type:PrimitiveType.Cylinder);
            for (int i=0;i<4;i++)
                Shape("Hole",new(1.47f+i%2*.02f,.086f,2.24f+i/2*.02f),new(.01f,.002f,.01f),FogMist);
            Point(CabinObject.Saucer,new(1.47f,.08f,2.27f),new(0,1,-.65f));
        }

        void Keepsakes()
        {
            Shape("Chart",new(-2.87f,1.72f,-.2f),new(.03f,.66f,.92f),HeroSecondary);
            void Ink(Color color, params Vector2[] path)
            {
                for (int i=1;i<path.Length;i++)
                {
                    Vector2 mid = (path[i-1]+path[i])*.5f, d = path[i]-path[i-1];
                    Shape("Ink",new(-2.845f,1.72f+mid.y,-.2f+mid.x),new(.006f,.009f,d.magnitude),color)
                        .rotation = Quaternion.Euler(-Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,0,0);
                }
            }
            Ink(OvercastSky,new(-.33f,.32f),new(-.22f,.13f),new(-.36f,.06f),new(-.25f,-.14f),new(0,-.1f),new(.36f,-.32f));
            Ink(TimberDark,new(0,0),new(.18f,.09f),new(.18f,.16f),new(.26f,.16f),new(.26f,.09f),new(.18f,.09f));
            Ink(TimberDark,new(.16f,.16f),new(.22f,.21f),new(.28f,.16f));
            Ink(FoliageDry,new(.28f,.11f),new(.37f,.16f),new(.32f,.22f),new(.39f,.32f));
            Ink(HeroPrimary,new(-.18f,-.21f),new(-.16f,-.17f),new(-.12f,-.15f),new(-.07f,-.15f),
                new(.02f,-.21f),new(.05f,-.2f),new(.045f,-.16f),new(.09f,-.18f),new(.14f,-.15f),new(.12f,-.21f),
                new(.08f,-.22f),new(.05f,-.25f),new(-.04f,-.28f),new(-.13f,-.27f),new(-.18f,-.24f),new(-.18f,-.21f));
            Ink(HeroPrimary,new(-.18f,-.22f),new(-.14f,-.23f),new(-.11f,-.22f));
            Ink(OvercastSky,new(-.1f,-.15f),new(-.11f,-.1f),new(-.14f,-.085f),new(-.16f,-.1f));
            Ink(OvercastSky,new(-.1f,-.15f),new(-.08f,-.095f),new(-.05f,-.1f));
            Shape("Eye",new(-2.844f,1.52f,-.32f),new(.012f,.016f,.016f),HeroPrimary,type:PrimitiveType.Sphere);
            for(int i=-1;i<=1;i++) Shape("Pinhole",new(-2.84f,1.72f+i*.05f,-.2f),new(.01f,.02f,.02f),ShadowCool);
            Point(CabinObject.Map,new(-2.84f,1.62f,-.2f),Vector3.right);
            Shape("Radio",new(-2.55f,1,-.38f),new(.28f,.32f,.56f),TimberDark);
            for(int i=0;i<8;i++) Shape("Slat",new(-2.4f,1,-.6f+i*.035f),new(.02f,.2f,.012f),GroundMuted);
            Shape("Dial",new(-2.39f,1,-.21f),new(.05f,.11f,.11f),AccentWarm,type:PrimitiveType.Sphere);
            Point(CabinObject.Radio,new(-2.4f,1,-.38f),new(1,.32f,0));

            Shape("Armchair",new(2.47f,.29f,-.52f),new(.89f,.58f,.95f),FoliageDry,true);
            Shape("Back",new(2.82f,.83f,-.52f),new(.19f,.6f,.95f),GroundMuted);
            Shape("Pocket",new(2.44f,.67f,-.16f),new(.55f,.26f,.17f),GroundMuted);
            Shape("Calendar",new(2.88f,1.52f,-.38f),new(.06f,.54f,.41f),HeroSecondary);
            var date = Child("April",new(2.84f,1.52f,-.38f)).AddComponent<TMPro.TextMeshPro>();
            date.transform.rotation = Quaternion.Euler(0,90,0);
            date.font = reader.BodyText.font;
            date.text = "17 / IV";
            date.alignment = TMPro.TextAlignmentOptions.Center;
            date.fontSize = 1;
            date.color = TimberDark;
            void Ring(Vector3 center, float radius, Color tint)
            {
                for(int i=0;i<24;i++)
                {
                    var q = Quaternion.Euler(i*15,0,0);
                    Shape("Ring",center+q*Vector3.up*radius,new(.008f,.008f,.27f*radius),tint).rotation=q;
                }
            }
            Ring(new(2.83f,1.52f,-.38f),.17f,AccentWarm);
            foreach(int side in new[]{-1,1}) Ring(new(2.15f,.8f,-.16f+side*.065f),.063f,HeroPrimary);
            Shape("Single arm",new(2.24f,.8f,-.03f),new(.2f,.012f,.012f),HeroPrimary);
            Point(CabinObject.Glasses,new(2.49f,1.04f,-.29f),Vector3.left);
        }

        void Stage(CabinPhase phase, float t)
        {
            bool morning = phase == CabinPhase.Morning, noon = phase == CabinPhase.Noon;
            bool evening = !morning && !noon;
            if (evening && !weather.isPlaying) weather.Play();
            reverse.SetActive(sequence.Line == "back");
            door.SetActive(!morning);
            window.intensity = morning ? 5 : noon ? 8 : .85f;
            fire.intensity = evening ? 3.2f + .16f*Mathf.Sin(Time.time*7) : 0;
            glint.gameObject.SetActive(noon);
            glint.position = new Vector3(-1.6f+t*.75f,2.7f,2);
            rain.SetActive(evening);
            clothes.SetActive(evening);
            for (int i=0;i<streaks.Count;i++)
            {
                var pos = streaks[i].position;
                pos.y = 2.45f - Mathf.Repeat(Time.time*(.35f+i%5*.28f)+(i*i*17%53)*.022f,1.19f);
                streaks[i].position = pos;
            }
            drop.position = new(1.47f,1.28f-Mathf.Pow(Mathf.Repeat(Time.time,1.4f)/1.4f,3)*1.2f,2.27f);
            spoon.SetPositionAndRotation(morning ? new(-1.67f,.96f,2.05f) : new(-1.99f,.87f,.1f),
                Quaternion.Euler(morning ? 0 : 90,0,15));
            bool mending = phase == CabinPhase.Rain || sequence.Line is "warn" or "water" or "where" or "bed";
            bool talking = phase is CabinPhase.Conversation or CabinPhase.Choice;
            net.gameObject.SetActive(mending);
            fisherman.gameObject.SetActive(!noon);
            fisherman.SetPositionAndRotation(morning ? new(-1.95f,0,2.32f) : mending ? new(-1,0,.8f) :
                talking ? new(-.83f,0,-.27f) : new(2.47f,0,.55f),Quaternion.Euler(0,mending ? 180 : 0,0));
            float slide = sequence.Line == "ship" ? Mathf.SmoothStep(0,1,t*1.5f) : 1;
            chair.gameObject.SetActive(evening);
            chair.position = mending ? new(-1,0,.8f) : talking ?
                Vector3.Lerp(new(-1,0,.8f),new(-.34f,0,-1.14f),slide) : new(-1.45f,0,-.35f);
            mug.position = talking && !mending ? chair.position + new Vector3(.1f,.54f+.003f*Mathf.Sin(38*Time.time),-.06f)
                : new(-2.29f,.85f,-.79f);
            slippers.gameObject.SetActive(!talking && phase >= CabinPhase.Sitting);
            slippers.position = new(0,0,phase == CabinPhase.Sitting ? -.95f*Mathf.Min(1,t) : -.95f);
            if (sequence.Line == "dial" && lastLine != "dial") radio.PlayOneShot(Load<AudioClip>("Art/Audio/SFX/Dial.ogg"));
            if (sequence.Line == "signal" && lastLine != "signal") radio.Play();
            if (lastLine == "signal" && sequence.Line != "signal") radio.Stop();
            lastLine = sequence.Line;
        }
    }
}
#endif
