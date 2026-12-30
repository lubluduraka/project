using UnityEngine;
using System.Collections.Generic;
using static MistAndEcho.Narrative.SchoolClue;

namespace MistAndEcho.Narrative
{
    public sealed partial class SchoolChapter
    {
        readonly System.Collections.Generic.List<Material> temporary = new();
        Material paperStock, chalkStock, doubleImage, tagMetal, figure, mark;
        readonly System.Collections.Generic.List<Material> furniture = new();
        Transform[] lateProps;
        Transform[] strokes;
        Transform silhouette;
        Light touch;
        float shoulder, tilt;
        public float Shoulder => shoulder;
        public float Tilt => tilt;
        public bool Working => acting;
        public Vector3 Contact => acting ? acting.clue switch
        {
            Board => sponge.position,
            Bolt => handle.position,
            Desk => drawer.position + new Vector3(.35f,.57f,-.2f),
            Copybook => flap.position,
            Notice => cover.position,
            _ => acting.transform.position
        } : Position;

        // AshfallAnimation owns both arms after sampling the torso. Supply the
        // moving chapter target, never a second LateUpdate on the same wrist.
        internal bool HandOnRadio => transmitting || pendingNora;

        internal bool TryGetHandContact(out Vector3 point)
        {
            point = default;
            if (UIOverlayGate.IsLocked(chapter.overlay)) return false;
            if (Working) point = Contact;
            else if (chapter.camp && chapter.camp.Reaching) point = chapter.camp.Contact;
            else return false;
            return true;
        }

        // A clue occupies a small island of a larger authored mesh. Only eight renderers
        // participate; their original vertices, UVs and shared material always stay intact.
        readonly Dictionary<SchoolClue,List<Renderer>> islands = new();
        MaterialPropertyBlock gesture;
        Renderer seat;
        bool swaying;

        void BindGestures()
        {
            gesture = new MaterialPropertyBlock();
            seat = swing.GetComponent<Renderer>();
            foreach (var filter in GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.sharedMesh) continue;
                SchoolClue? key = filter.sharedMesh.name switch
                {
                    "Courts @Team" => Team,
                    "Courts School" or "Courts Veil_Wood" or "Courts @Bird" => Bike,
                    "Schoolhouse Rain glass" => Pencil,
                    "Schoolhouse @Register" or "Schoolhouse Veil_Paper" => Duty,
                    _ => null
                };
                if (!key.HasValue || !filter.TryGetComponent<Renderer>(out var renderer)) continue;
                if (!islands.TryGetValue(key.Value,out var group)) islands[key.Value] = group = new();
                group.Add(renderer);
            }
        }

        void Pose(Renderer part, Vector3 pivot, Vector3 extent, float angle, float shift = 0)
        {
            part.GetPropertyBlock(gesture);
            gesture.SetVector("_IslandPivot", new Vector4(pivot.x,pivot.y,pivot.z,angle*Mathf.Deg2Rad));
            gesture.SetVector("_IslandMask", new Vector4(extent.x,extent.y,extent.z,shift));
            part.SetPropertyBlock(gesture);
        }

        void Sway()
        {
            if (!seat) return;
            if ((Position-swing.position).sqrMagnitude > 24*24)
            {
                if (swaying) Pose(seat,default,default,0);
                swaying=false;
                return;
            }
            swaying=true;
            float t=Time.time;
            Pose(seat,swing.TransformPoint(.785f,2.64f,0),new Vector3(.535f,-3,3),
                (3.6f+Mathf.Sin(t*.31f))*Mathf.Sin(t*2.15f));
        }

        void PrepareVisuals()
        {
            BindGestures();
            var shader = Resources.Load<Shader>("SchoolMemory");
            Material Stock(Color color,Texture art=null)
            {
                var m = new Material(shader) { color=color };
                if (art) m.mainTexture=art;
                temporary.Add(m);
                return m;
            }
            void Tint(Transform part,Material m) => part.GetComponent<Renderer>().sharedMaterial=m;
            paperStock=Stock(new Color(.65f,.58f,.44f), Resources.Load<Texture2D>("Notebook/Ivory"));
            Tint(cover,paperStock);
            Tint(flap,paperStock);
            Tint(sponge,Stock(new Color(.59f,.51f,.35f)));
            tagMetal=Stock(new Color(.58f,.48f,.31f));
            Tint(metalTag.transform,tagMetal);
            Tint(journalTag,tagMetal);
            doubleImage=Stock(new Color(.88f,.78f,.58f),lake.GetComponent<Renderer>().sharedMaterial.mainTexture);
            Tint(lake,doubleImage);
            foreach (string part in new[]{"Desk","Chair","Drawer"})
            {
                var renderer=desk.transform.Find(part).GetComponent<Renderer>();
                var mats=renderer.sharedMaterials;
                for(int i=0;i<mats.Length;i++)
                {
                    var m=Stock(part=="Drawer" ? new Color(.29f,.19f,.11f) : new Color(.36f,.29f,.20f),mats[i].mainTexture);
                    m.SetFloat("_Furniture",1);
                    furniture.Add(m);
                    mats[i]=m;
                }
                renderer.sharedMaterials=mats;
            }
            lateProps=new[]{desk.transform.Find("Textbook"),desk.transform.Find("Drawing"),desk.transform.Find("Detail")};
            figure=Stock(new Color(.63f,.58f,.48f));
            Tint(student,figure);
            var unstable = Stock(new Color(.37f,.49f,.57f));
            unstable.SetFloat("_Strength",.52f);
            foreach (var r in reflection.GetComponentsInChildren<MeshRenderer>(true))
                if (!r.GetComponentInParent<MemoryForm>(true)) r.sharedMaterial=unstable;
            // Keep the eraser inside the natural shoulder view, over the old chalk circle.
            classNumber.transform.position+=new Vector3(1.76f,-1.16f,-.045f);
            strokes=new Transform[15];
            chalkStock=Stock(new Color(.8f,.77f,.66f));
            for(int i=0;i<strokes.Length;i++)
            {
                var tick=Instantiate(sponge,classNumber.transform);
                tick.name="Attendance";
                tick.localScale=new Vector3(.009f,.082f,.005f);
                tick.localPosition=new Vector3((i-7)*.043f+(i/5-1)*.067f,-.24f,0);
                tick.localRotation=Quaternion.Euler(0,0,i%5==4 ? -56 : i%3*3);
                Tint(tick,chalkStock);
                strokes[i]=tick;
            }
            silhouette=Instantiate(latch,bolt.transform.parent);
            silhouette.name="Empty latch wear";
            silhouette.localPosition=bolt.transform.localPosition;
            silhouette.localScale=new Vector3(.54f,.045f,.021f);
            mark=Stock(new Color(.47f,.38f,.24f));
            mark.SetFloat("_Strength",.48f);
            Tint(silhouette,mark);
            var bird=route.transform.Find("Bird");
            var post=Instantiate(bird,route.transform.parent);
            post.position=route.transform.position+new Vector3(-.72f,-.42f,.035f);
            post.localScale=new Vector3(.18f,.134f,1);
            post.rotation=route.transform.rotation;
            var rail=Instantiate(bird,gate.parent);
            rail.position=gate.position+new Vector3(-.57f,1.31f,-.10f);
            rail.rotation=gate.rotation;
            rail.localScale=new Vector3(.26f,.19f,1);
            touch=new GameObject("Local amber · contact").AddComponent<Light>();
            touch.transform.SetParent(transform,false);
            touch.type=LightType.Point;
            touch.color=new Color(1,.71f,.38f);
            touch.range=1.5f;
            touch.intensity=0;
        }

        void Visuals()
        {
            Sway();
            float dt=Time.deltaTime;
            bool available=!UIOverlayGate.IsLocked(chapter.overlay);
            SchoolPoint point=acting ? acting : chapter.sensor.CurrentTarget as SchoolPoint;
            bool atDesk=Vector3.Distance(Position,desk.transform.position)<2.6f;
            bool focus=available && (Echo || atDesk && Dropped && !Has("SchoolTokenRecovered"));
            bool close=focus && (atDesk || point && string.IsNullOrEmpty(point.loreId) && point.clue!=Graduates || pageBlend>.1f);
            float easing=1-Mathf.Exp(-dt*5);
            // From the aisle the old offset cancelled the normal shoulder, putting
            // Daniel directly over the pupil's hands and the notebook.
            float still = 1 - Mathf.InverseLerp(.2f, 1.7f, chapter.mover.CurrentHorizontalSpeed);
            shoulder=Mathf.Lerp(shoulder, close ? atDesk ? -1.72f * still : 1.02f : 0,easing);
            tilt=Mathf.Lerp(tilt,close ? atDesk ? 11 : pageBlend>.1f ? 16 : 4 : 0,easing);
            if (reveal > 0) foreach(var m in furniture)
            {
                m.SetFloat("_Level",desk.transform.position.y+Mathf.Lerp(-.05f,1.1f,Ramp(reveal,0,.62f)));
                m.SetFloat("_Warmth",.06f+.05f*reveal);
            }
            foreach(var prop in lateProps) prop.gameObject.SetActive(reveal>.52f);
            figure.SetFloat("_Strength",Ramp(reveal,.64f,.91f)*Mathf.Clamp01(heardAlice ? (studentUntil-Time.time)*1.6f : 1)*.53f);
            tagMetal.SetFloat("_Warmth",.14f+Mathf.Sin(Time.time*3)*.07f);
            doubleImage.SetFloat("_Strength",.52f+.48f*Mathf.Max(Phase(Drawing),Mathf.Clamp01(aligned/.65f)));
            silhouette.gameObject.SetActive(!Open && Echo && !Has("SchoolSwallow"));
            if (Echo) for(int i=0;i<strokes.Length;i++)
                strokes[i].gameObject.SetActive(Has("SchoolClass") || Phase(Board)>.66f+.021f*i);
            if(close && point)
            {
                touch.transform.position=point.transform.position+(Position+Vector3.up-point.transform.position).normalized*.36f+Vector3.up*.21f;
                touch.intensity=Mathf.Lerp(touch.intensity,acting ? .86f : .42f,easing);
            }
            else touch.intensity=Mathf.Lerp(touch.intensity,0,easing);
            touch.enabled=touch.intensity>.01f;
        }

        System.Collections.IEnumerator ExamineProp(SchoolPoint point)
        {
            var id=point.clue;
            if (id==Mitten)
            {
                var mitten=swing.parent.Find("Mitten");
                if (!mitten) yield break;
                var home=mitten.localRotation;
                for(float t=0;t<1;t+=Time.deltaTime/1.35f)
                {
                    mitten.localRotation=home*Quaternion.Euler(0,125*Mathf.Sin(t*Mathf.PI),0);
                    yield return null;
                }
                mitten.localRotation=home;
                yield break;
            }
            Vector3 pivot=transform.TransformPoint(id switch
            {
                Team => new Vector3(79,1.97f,17.384f),
                Bike => new Vector3(70,1.065f,18.1f),
                Pencil => new Vector3(75.31f,.65f,39.66f),
                _ => new Vector3(78.12f,1.06f,53.40f)
            });
            if (!islands.TryGetValue(id,out var group)) yield break;
            Vector3 extent=id switch
            {
                Team => new(.85f,1.02f,.02f),
                Bike => new(.45f,.25f,.06f),
                Pencil => new(.29f,.11f,.31f),
                _ => new(.18f,.02f,.45f)
            };
            float angle=id switch { Team => -21, Pencil => -62, Duty => 32, _ => 0 };
            for(float t=0;t<1;t+=Time.deltaTime/1.5f)
            {
                float amount=Ramp(t,0,.32f)*(1-Ramp(t,.66f,1));
                foreach(var part in group) Pose(part,pivot,extent,angle*amount,id==Bike ? .055f*amount : 0);
                yield return null;
            }
            foreach(var part in group) Pose(part,default,default,0);
        }

        void OnDestroy()
        {
            foreach(var material in temporary) if(material) Destroy(material);
        }
    }
}
