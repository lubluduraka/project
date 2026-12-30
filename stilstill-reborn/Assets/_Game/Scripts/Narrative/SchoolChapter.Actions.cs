using UnityEngine;
using MistAndEcho.UI;
using static MistAndEcho.Narrative.SchoolClue;

namespace MistAndEcho.Narrative
{
    // One interaction owns the moving props. Only completed gestures enter the save.
    public sealed partial class SchoolChapter
    {
        SchoolPoint acting, drawingPoint, registerPoint;
        Transform bookName, student, handle, latch, sponge, flap, cover, lake, journalTag;
        Vector3 windowOrigin, tagRest, latchHome, handleHome, lakeHome, tagHome;
        AudioClip paper, pencil, wood, slide, clock;
        float reveal, progress, duration, aligned, rattle, nextHint, pageBlend, lastCue;
        bool sawPair, sawDesk, foundMark;
        Vector3 startPosition;
        bool Dropped => Has("SchoolDrawerOpened");
        bool PreferBook => !Has("SchoolSurname") && (Dropped || Position.z > desk.transform.position.z + .42f);
        public float Focus => pageBlend;
        public float ActionProgress
        {
            get
            {
                var point = acting ? acting : chapter.sensor.CurrentTarget as SchoolPoint;
                if (!point) return 0f;
                float progress = acting ? this.progress : chapter.sensor.ContactProgress;
                // On first use the desk can take longer to appear than the gesture itself.
                return point.clue is Desk or Copybook ? Mathf.Min(progress, reveal) : progress;
            }
        }
        public int TraceCount => (Has("SchoolSurname") ? 1 : 0) + (Has("SchoolClass") ? 1 : 0) + (Has("SchoolSignature") ? 1 : 0);

        string Missing()
        {
            var missing = new System.Collections.Generic.List<string>();
            bool en = SettingsManager.Current.languageCode == "en";
            if (!Has("SchoolSurname")) missing.Add(en ? "surname in the notebook" : "фамилия с тетради");
            if (!Has("SchoolClass")) missing.Add(en ? "class on the board" : "класс с доски");
            if (!Has("SchoolSignature")) missing.Add(en ? "signature on the drawing" : "подпись на рисунке");
            if (!Has("SchoolTokenRecovered")) missing.Add(en ? (Dropped ? "tag on the floor" : "tag in the drawer") : Dropped ? "жетон на полу" : "жетон из ящика");
            return (en ? "I still need to check: " : "Надо проверить ещё кое-что. ") + string.Join(" · ", missing);
        }

        void Local(Transform place, AudioClip clip, float gain, float pitch = 1)
        {
            if (!clip || Application.isBatchMode) return;
            var source = new GameObject("School · " + clip.name).AddComponent<AudioSource>();
            VeilAudio.Route(source, "SFX");
            source.transform.position = place.position;
            source.spatialBlend = 1;
            source.minDistance = 3;
            source.maxDistance = 12;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.pitch = pitch;
            source.volume = gain * SettingsManager.Current.sfxVolume * (Speaking ? .52f : 1);
            source.clip = clip;
            source.Play();
            Destroy(source.gameObject, clip == clock ? Mathf.Min(2f, clip.length / pitch) : clip.length / pitch + .1f);
        }

        void SetupActions()
        {
            if (Has("SchoolTokenRecovered") || chapter.inventory.HasItem(token))
            {
                Set("SchoolDrawerOpened");
                Set("SchoolTokenRecovered");
                if (!chapter.inventory.HasItem(token)) chapter.inventory.AddItem(token);
            }
            if (Confirmed && !chapter.inventory.HasItem(register)) chapter.inventory.AddItem(register);
            heardAlice = sawDesk = Has("SchoolDeskWhisperHeard");
            windowOrigin = windowChild.transform.position;
            bookName = desk.transform.Find("Name");
            student = desk.transform.Find("DrawingChild");
            latch = bolt.transform.GetChild(0);
            handle = bolt.transform.GetChild(3);
            latchHome = latch.localPosition;
            handleHome = handle.localPosition;
            tagRest = desk.transform.position + new Vector3(.68f,.045f,-.41f);
            tagHome = metalTag.transform.localPosition;
            paper = Resources.Load<AudioClip>("Notebook/Paper");
            pencil = Resources.Load<AudioClip>("Notebook/Pencil");
            wood = Resources.Load<AudioClip>("Chapter01/Wood");
            slide = Resources.Load<AudioClip>("Chapter01/Drawer");
            clock = Resources.Load<AudioClip>("Chapter01/ClockTap");
            nextHint = Time.time + 90;

            foreach (var point in GetComponentsInChildren<SchoolPoint>(true))
            {
                switch (point.clue)
                {
                    case Desk:
                        var book = Instantiate(point, point.transform.parent);
                        book.name = "Copybook contact";
                        book.clue = Copybook;
                        book.prompt = Prompt(book);
                        book.transform.position += new Vector3(.12f,.09f,.12f);
                        var floor = Instantiate(point, point.transform.parent);
                        floor.name = "Dropped tag contact";
                        floor.clue = FallenToken;
                        floor.prompt = Prompt(floor);
                        floor.echoOnly = false;
                        floor.transform.position = tagRest + Vector3.up * .19f;
                        floor.GetComponent<BoxCollider>().size = new Vector3(.4f,.42f,.4f);
                        break;
                    case Bolt: point.echoOnly = false; break;
                    case Drawing: drawingPoint = point; break;
                    case SchoolClue.Register: registerPoint = point; break;
                }
            }

            // Reuse authored artwork and material variants in the loaded scene.
            lake = Instantiate(desk.transform.Find("Drawing"), signature.transform.parent);
            lakeHome = signature.transform.position + new Vector3(-.16f,.394f,-.015f);
            lake.rotation = Quaternion.identity;
            lake.localScale = new Vector3(.856f,1.02f,1);
            journalTag = Instantiate(metalTag.transform, line.transform.parent);
            journalTag.position = line.transform.position + new Vector3(-.24f,.018f,.12f);
            journalTag.gameObject.SetActive(false);
            Transform Prop(string key, Transform parent, Vector3 size)
            {
                var model = Resources.Load<GameObject>("Props/" + key);
                var instance = Instantiate(model, parent, false).transform;
                instance.name = key;
                instance.localScale = size;
                return instance;
            }
            sponge = Prop("Eraser",classNumber.transform.parent,new(.23f,.088f,.063f));
            flap = Prop("PaperCurl",desk.transform,new(.14f,.041f,.10f));
            cover = Prop("NoticeSheet",route.transform.parent,new(1.09f,.71f,.018f));
            PrepareVisuals();
            if (Dropped) RestTag();
            Present();
        }

        void RestTag()
        {
            metalTag.transform.SetParent(desk.transform.parent,true);
            metalTag.transform.position = tagRest;
            metalTag.transform.rotation = Quaternion.Euler(0,23,0);
        }

        bool WindowVisible()
        {
            var cam = Camera.main;
            if (!cam) return false;
            var target = windowOrigin + Vector3.up;
            var p = cam.WorldToViewportPoint(target);
            if (p.z <= 0 || p.x is < .08f or > .92f || p.y is < .06f or > .94f) return false;
            return !Physics.Linecast(cam.transform.position, target + Vector3.back * 1.15f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        internal float HoldDuration(SchoolPoint point) => point.clue switch
        {
            Desk => 1.3f, Board => 1.5f, Drawing => 1.6f,
            SchoolClue.Register when CanRestore => 1.75f,
            Notice => .9f, Copybook => 1.1f, Bolt when CanOpen && Echo => 1.1f,
            _ => 0f
        };

        void BeginAction(SchoolPoint point)
        {
            if (acting || !Echo || !chapter.mover.InteractHeld || UIOverlayGate.IsLocked(chapter.overlay)) return;
            duration = HoldDuration(point);
            if (duration <= 0f) return;
            acting = point;
            startPosition = Position;
            progress = chapter.sensor.ContactProgress;
            chapter.sensor.SuppressInteractionMove();
            lastCue = 0;
            Local(point.transform, point.clue switch
            {
                Desk => slide, Board => pencil, Bolt => gateSound, _ => paper
            }, .52f, point.clue == Board ? .75f : 1);
        }

        void CommitAction(SchoolPoint point)
        {
            switch (point.clue)
            {
                case Desk:
                    Set("SchoolDrawerOpened");
                    RestTag();
                    Local(metalTag.transform, pickup, .85f);
                    Say("Даниэль","Что-то упало на пол.");
                    break;
                case Copybook:
                    Set("SchoolSurname");
                    Say("Даниэль","Линд. Наша фамилия.");
                    break;
                case Board:
                    Set("SchoolClass");
                    Say("Даниэль","Четвёртый «Б». Четырнадцать мест. А в задаче — пятнадцать.");
                    break;
                case Drawing:
                    Set("SchoolSignature");
                    Say("Даниэль","Элис. Та же буква «Э», что на рисунке из дома.");
                    break;
                case SchoolClue.Register:
                    if (!CanRestore || Confirmed) return;
                    if (!chapter.inventory.HasItem(register)) chapter.inventory.AddItem(register);
                    Set("AliceConfirmed");
                    chapter.state.Solve("Q4_SchoolRegister");
                    Say("Классный журнал","Элис Линд, 10 лет, эвакуация — не подтверждена.",4.6f);
                    Nora();
                    break;
                case Notice:
                    Set("SchoolSwallow");
                    Say("Сбор у озера","Через северную калитку. Идите по меткам ласточки.");
                    break;
                case Bolt:
                    if (!CanOpen || Open) return;
                    Set("SchoolGateOpen");
                    chapter.state.Solve("Q5_SchoolGate");
                    gateTime = 1;
                    Local(gate,gateSound,.8f);
                    break;
                default: return;
            }
            if (point.clue is Copybook or Drawing or Board or Notice) Local(point.transform,pencil,.4f);
            Record();
            nextHint = Time.time + 90;
            UpdateEcho(Echo);
        }

        void TickActions()
        {
            bool blocked = UIOverlayGate.IsLocked(chapter.overlay) || chapter.IsNotebookOpen || chapter.IsNoteOpen;
            bool q = Echo && !blocked;
            var pos = Position;
            float dt = Time.deltaTime;
            bool near = Vector3.Distance(pos,desk.transform.position) < 3.6f;
            if (!blocked && near && !foundMark && !Dropped)
            {
                foundMark = true;
                Local(drawer, pencil, .45f, .8f);
                if (!q) Say("Даниэль","Здесь что-то стояло.", 2.4f);
            }
            float old = reveal;
            reveal = Mathf.MoveTowards(reveal, q && near ? 1 : 0,dt / (q ? sawDesk ? .4f : 1.6f : .28f));
            if (old == 0 && reveal > 0) Local(drawer,wood,.37f,.74f);
            if (old < .55f && reveal >= .55f) Local(drawer,paper,.4f);
            if (reveal >= 1) sawDesk = true;
            if (rattle > 0)
            {
                rattle = Mathf.Max(0,rattle-dt);
                if (!Open) gate.localRotation = Quaternion.Euler(0,Mathf.Sin(rattle*52)*rattle*4,0);
            }
            bool page = !blocked && (q || Confirmed) && Vector3.Distance(pos,registerPoint.transform.position)<2.05f &&
                pos.z < registerPoint.transform.position.z && (acting == registerPoint || chapter.mover.transform.forward.z > .38f);
            pageBlend = Mathf.MoveTowards(pageBlend,page?1:0,dt*2.7f);
            if (acting)
            {
                if (!q || !chapter.mover.InteractHeld || (pos-startPosition).sqrMagnitude > .09f ||
                    !chapter.sensor.CanContinueAction(acting))
                {
                    acting = null;
                    progress = 0;
                }
                else if (chapter.sensor.CanAdvanceAction)
                {
                    progress = Mathf.Min(1,progress+dt/duration);
                    if (acting.clue == Desk && lastCue < .3f && progress >= .3f) Local(drawer,wood,.48f);
                    if (acting.clue == Board && (int)(progress*3) > (int)(lastCue*3)) Local(acting.transform,pencil,.24f,1.3f);
                    lastCue = progress;
                    if (ActionProgress >= 1f)
                    {
                        var done = acting;
                        acting = null;
                        progress = 0;
                        CommitAction(done);
                    }
                }
            }
            if (acting) chapter.sensor.SuppressInteractionMove();
            bool match = q && chapter.mover.IsGrounded && !acting && !chapter.sensor.IsApproaching && !Has("SchoolSignature") &&
                ReferenceEquals(chapter.sensor.CurrentTarget,drawingPoint) && Mathf.Abs(pos.x-lakeHome.x)<.4f &&
                pos.z > 41.55f && pos.z < 43.76f;
            aligned = match ? aligned+dt : 0;
            if (aligned >= .65f) { aligned = 0; CommitAction(drawingPoint); }
            if (q && Open && pos.z > 57 && Vector3.Distance(pos,children.transform.position)<4 &&
                Vector3.Dot(chapter.mover.transform.forward,(children.transform.position-pos).normalized)>.55f) sawPair=true;

            if (!blocked && !q && Inside(pos) && Time.time > nextHint && !Confirmed)
            {
                var target = !Dropped || !Has("SchoolSurname") ? drawer :
                    !Has("SchoolClass") ? classNumber.transform : !Has("SchoolSignature") ? drawingPoint.transform : registerPoint.transform;
                Local(target, target == drawer ? wood : target == registerPoint.transform ? clock : pencil,.54f);
                nextHint = Time.time+90;
            }
            Present();
        }

        float Phase(SchoolClue clue) => acting && acting.clue == clue ? progress : 0;
        static float Ramp(float v,float start,float end) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,v));

        void Present()
        {
            desk.SetActive(reveal > 0);
            Visuals();
            student.gameObject.SetActive(reveal>.65f && (!heardAlice || Time.time<studentUntil));
            bookName.gameObject.SetActive(Has("SchoolSurname") || Phase(Copybook) > .72f);
            float fold = Has("SchoolSurname") ? 1 : Phase(Copybook);
            flap.localRotation = Quaternion.Euler(0,0,(1-fold)*48);
            flap.localPosition = new Vector3(.17f,.815f+(1-fold)*.046f,.008f);
            flap.gameObject.SetActive(reveal>.56f && fold<.96f);
            float pull = Phase(Desk);
            float depth = Dropped ? .24f : .05f*Ramp(pull,0,.27f)+.19f*Ramp(pull,.46f,.81f);
            if (pull is > .27f and < .46f) depth += .004f*Mathf.Sin(Time.time*80);
            drawer.localPosition = Vector3.back * depth;
            if (!Dropped)
            {
                metalTag.SetActive(pull>.48f);
                float t = Mathf.InverseLerp(.81f,1,pull);
                metalTag.transform.localPosition = tagHome;
                if (t>0)
                {
                    Vector3 a = metalTag.transform.position;
                    metalTag.transform.position = Vector3.Lerp(a,tagRest,t) + Vector3.up * (.6f*t*(1-t));
                }
            }
            float wipe = Phase(Board);
            classNumber.SetActive(Echo && (Has("SchoolClass") || wipe>.66f));
            sponge.gameObject.SetActive(wipe>0);
            sponge.position = classNumber.transform.position + new Vector3(-.34f*Mathf.Cos(wipe*3*Mathf.PI),.17f-.34f*wipe,-.055f);
            float fit = Has("SchoolSignature") ? 1 : Mathf.Max(Phase(Drawing),Mathf.Clamp01(aligned/.65f));
            lake.gameObject.SetActive(Echo && fit<.99f);
            lake.position = lakeHome + Vector3.right * (1-fit)*Mathf.Clamp((Position.x-lakeHome.x)*.34f,-.25f,.25f);
            signature.SetActive(Echo && fit>.85f);
            journalTag.gameObject.SetActive(Phase(SchoolClue.Register)>.06f);
            float lift = Has("SchoolSwallow") ? 1 : Phase(Notice);
            route.SetActive(Echo);
            cover.gameObject.SetActive(Echo && lift<.99f);
            float rad = lift*1.52f;
            cover.position = route.transform.position + new Vector3(0,.22f-.355f*Mathf.Cos(rad),.02f+.355f*Mathf.Sin(rad));
            cover.rotation = Quaternion.Euler(-lift*87,0,0);
            bolt.SetActive(Echo && !Open && Has("SchoolSwallow"));
            float slideBy = .36f*Ramp(Phase(Bolt),.22f,1);
            latch.localPosition = latchHome - Vector3.right*slideBy;
            handle.localPosition = handleHome - Vector3.right*slideBy + Vector3.up*(.06f*Ramp(Phase(Bolt),0,.22f));
        }

        // A magnified transcription, drawn by the existing HUD. No interactive UI or input capture.
        public void DrawPage(Font hand)
        {
            if (pageBlend <= .01f || UIOverlayGate.IsLocked(chapter.overlay)) return;
            Color previous = GUI.color;
            var matrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 820f, Screen.height / 590f, 1.6f);
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width*.5f-338*scale,
                Screen.height*.2f+16*(1-pageBlend),0),Quaternion.identity,Vector3.one*scale);
            void Rule(float x,float y,float width,float height,Color tint)
            {
                tint.a *= pageBlend;
                GUI.color = tint;
                GUI.DrawTexture(new Rect(x,y,width,height),Texture2D.whiteTexture);
            }
            var ink = new Color(.15f,.19f,.17f);
            var sepia = new Color(.43f,.23f,.16f);
            var hair = new Color(.32f,.35f,.31f,.42f);
            var type = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, wordWrap=false };
            type.normal.textColor = Color.white;
            void Write(float x,float y,string value,int size,Color tint,float alpha=1, bool script=false)
            {
                type.font = script ? hand : InterfaceFonts.Regular;
                type.fontSize = size;
                tint.a = alpha*pageBlend;
                GUI.color = tint;
                if (SettingsManager.Current.languageCode == "en") value = ChapterOneController.EnglishHudText(value);
                GUI.Label(new Rect(x,y,650-x,38),value,type);
            }
            Rule(4,5,676,184,new Color(.06f,.06f,.04f,.4f));
            Rule(0,0,676,184,new Color(.84f,.81f,.69f,.98f));
            Rule(16,47,644,1,hair);
            Rule(16,78,644,1,hair);
            Rule(16,127,644,1,hair);
            foreach (int x in new[]{65,205,340,425}) Rule(x,47,1,80,hair);
            Write(22,5,"КЛАССНЫЙ ЖУРНАЛ",17,ink);
            Write(478,5,"Класс",16,ink);
            Write(24,44,"№",14,ink);
            Write(78,44,"Фамилия",14,ink);
            Write(219,44,"Имя",14,ink);
            Write(350,44,"Возраст",14,ink);
            Write(440,44,"Эвакуация",14,ink);
            Write(24,83,"15",20,sepia);
            float time = Confirmed ? 1.75f : Phase(SchoolClue.Register)*1.75f;
            void PrintTrace(string flag,string value,string hint,float x,float y,float start)
            {
                if (!Has(flag)) { Write(x,y,hint,15,sepia,.8f); return; }
                float t = Ramp(time,start,start+.3f);
                Write(x+9*(1-t),y-6*(1-t),value,24,ink,.55f+.45f*t,true);
            }
            PrintTrace("SchoolClass","4-Б","доска",550,6,.25f);
            PrintTrace("SchoolSurname","Линд","тетрадь",78,83,.55f);
            PrintTrace("SchoolSignature","Элис","рисунок",219,83,.9f);
            Write(359,83,"10 лет",19,ink,Ramp(time,1.2f,1.5f));
            Write(440,83,"не подтверждена",20,sepia,Ramp(time,1.5f,1.75f));
            Write(22,134,Confirmed ? "Элис Линд, 10 лет, эвакуация — не подтверждена." :
                !Has("SchoolTokenRecovered") ? "Нет жетона с последней парты" :
                TraceCount<3 ? "Жетон · «Лагерь. Элис»" : "Совместите следы с пустой строкой",17,sepia);
            GUI.matrix = matrix;
            GUI.color = previous;
        }

        float studentUntil;
    }
}
