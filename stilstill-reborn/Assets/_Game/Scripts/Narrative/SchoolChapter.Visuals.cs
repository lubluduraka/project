using UnityEngine;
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

        Transform upperArm, elbow, wrist;
        Vector3 lastContact;
        float reachWeight;

        // Generic Ashfall rig. Aim the existing two bones after Animator sampling.
        // Never stretch the skeleton, move the capsule or take control of locomotion.
        void LateUpdate()
        {
            if (!wrist || !upperArm || !elbow || Time.timeScale<=0) return;
            bool reaching = Working && !UIOverlayGate.IsLocked(chapter.overlay);
            if (reaching) lastContact = Contact;
            reachWeight = Mathf.MoveTowards(reachWeight, reaching ? 1 : 0, Time.deltaTime*5);
            if (reachWeight<=0) return;
            Vector3 origin=upperArm.position;
            Vector3 delta=lastContact-origin;
            float a=Vector3.Distance(origin,elbow.position);
            float b=Vector3.Distance(elbow.position,wrist.position);
            if (delta.sqrMagnitude<.01f || a<.02f || b<.02f) return;
            float d=Mathf.Clamp(delta.magnitude-.06f,Mathf.Abs(a-b)+.01f,a+b-.006f);
            Vector3 aim=delta.normalized;
            Vector3 bend=Vector3.ProjectOnPlane(chapter.mover.transform.right*.63f-Vector3.up,aim).normalized;
            float along=(a*a-b*b+d*d)/(2*d);
            Vector3 joint=origin+aim*along+bend*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            Quaternion shoulderPose=upperArm.rotation, elbowPose=elbow.localRotation;
            upperArm.rotation=Quaternion.FromToRotation(elbow.position-origin,joint-origin)*upperArm.rotation;
            elbow.rotation=Quaternion.FromToRotation(wrist.position-elbow.position,origin+aim*d-elbow.position)*elbow.rotation;
            float k=Mathf.SmoothStep(0,1,reachWeight);
            upperArm.rotation=Quaternion.Slerp(shoulderPose,upperArm.rotation,k);
            elbow.localRotation=Quaternion.Slerp(elbowPose,elbow.localRotation,k);
        }

        Mesh swingingSeat;
        Vector3[] sourceVertices, movingVertices;
        int[] movingIndices;
        void Sway()
        {
            if ((Position-swing.position).sqrMagnitude > 24*24) return;
            if (!swingingSeat)
            {
                if (!swing.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh.isReadable) return;
                swingingSeat=filter.mesh;
                swingingSeat.MarkDynamic();
                sourceVertices=swingingSeat.vertices;
                movingVertices=(Vector3[])sourceVertices.Clone();
                var indices=new System.Collections.Generic.List<int>();
                // The authored Swings mesh combines both seats, chains and the fixed frame.
                for (int i=0;i<sourceVertices.Length;i++)
                {
                    var p=sourceVertices[i];
                    if (p.x is > .25f and < 1.32f && p.y<2.64f) indices.Add(i);
                }
                movingIndices=indices.ToArray();
            }
            float t=Time.time;
            var pivot=new Vector3(.79f,2.64f,0);
            var arc=Quaternion.AngleAxis((3.6f+Mathf.Sin(t*.31f))*Mathf.Sin(t*2.15f),Vector3.right);
            foreach (int i in movingIndices) movingVertices[i]=pivot+arc*(sourceVertices[i]-pivot);
            swingingSeat.vertices=movingVertices;
        }

        void PrepareVisuals()
        {
            foreach (var bone in chapter.mover.GetComponentsInChildren<Transform>())
            {
                if (bone.name=="upper_arm.R") upperArm=bone;
                if (bone.name=="forearm.R") elbow=bone;
                if (bone.name=="hand.R") wrist=bone;
            }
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
                r.sharedMaterial=unstable;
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
            shoulder=Mathf.Lerp(shoulder, close ? atDesk ? -1.5f : 1.02f : 0,easing);
            tilt=Mathf.Lerp(tilt,close ? atDesk ? 30 : pageBlend>.1f ? 16 : 4 : 0,easing);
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

        // Static batching combines the yard/staff props. Animate only their
        // authored vertex islands on a private copy, then restore the original.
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
            foreach(var filter in GetComponentsInChildren<MeshFilter>())
            {
                var asset=filter.sharedMesh;
                if (!asset || !asset.isReadable) continue;
                bool selected=id switch
                {
                    Team => asset.name=="Courts @Team",
                    Bike => asset.name is "Courts School" or "Courts Veil_Wood" or "Courts @Bird",
                    Pencil => asset.name=="Schoolhouse Rain glass",
                    Duty => asset.name is "Schoolhouse @Register" or "Schoolhouse Veil_Paper",
                    _ => false
                };
                if (selected) StartCoroutine(Lift(filter,asset,pivot,id));
            }
        }

        System.Collections.IEnumerator Lift(MeshFilter filter, Mesh original, Vector3 pivot, SchoolClue id)
        {
            var vertices=original.vertices;
            var changed=(Vector3[])vertices.Clone();
            var parts=new System.Collections.Generic.List<int>();
            var tr=filter.transform;
            for (int i=0;i<vertices.Length;i++)
            {
                var d=tr.TransformPoint(vertices[i])-pivot;
                bool nearby=id switch
                {
                    Team => Mathf.Abs(d.x)<.85f && Mathf.Abs(d.z)<.02f && Mathf.Abs(d.y)<1.02f,
                    Bike => Mathf.Abs(d.x)<.45f && Mathf.Abs(d.z)<.06f && Mathf.Abs(d.y)<.25f,
                    Pencil => Mathf.Abs(d.x)<.29f && Mathf.Abs(d.z)<.31f && Mathf.Abs(d.y)<.11f,
                    _ => Mathf.Abs(d.x)<.18f && Mathf.Abs(d.z)<.45f && Mathf.Abs(d.y)<.02f
                };
                if (nearby) parts.Add(i);
            }
            if (parts.Count==0) yield break;
            var copy=Instantiate(original);
            filter.sharedMesh=copy;
            movingProps.Add(copy);
            float angle=id switch { Team => -21, Pencil => -62, Duty => 32, _ => 0 };
            for(float t=0;t<1;t+=Time.deltaTime/1.5f)
            {
                float amount=Ramp(t,0,.32f)*(1-Ramp(t,.66f,1));
                var rotation=Quaternion.AngleAxis(angle*amount,Vector3.right);
                foreach(int i in parts)
                {
                    var offset=tr.TransformPoint(vertices[i])-pivot;
                    changed[i]=tr.InverseTransformPoint(pivot+rotation*offset+
                        (id==Bike ? Vector3.right*(.055f*amount) : Vector3.zero));
                }
                copy.vertices=changed;
                yield return null;
            }
            filter.sharedMesh=original;
            movingProps.Remove(copy);
            Destroy(copy);
        }

        readonly System.Collections.Generic.List<Mesh> movingProps=new();

        void OnDestroy()
        {
            foreach(var mesh in movingProps) if(mesh) Destroy(mesh);
            if (swingingSeat) Destroy(swingingSeat);
            foreach(var material in temporary) if(material) Destroy(material);
        }
    }
}
