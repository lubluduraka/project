using System.Collections;
using MistAndEcho.Core;
using MistAndEcho.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// Chapter II: the square and the old post office. Origin: the middle of the Mail house, +Z leads inside.
    /// One sorting section is missing. The echo returns it together with the woman who used it,
    /// and only the tray her hand touched is worth opening.
    /// </summary>
    // Immutable bilingual contents of the seven decoy trays.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class PostStage : StoryStage
    {
        public Transform leafL, leafR;
        public MemoryForm section, maraWalks, maraFiles, addressMara, bikeNora;
        public Transform[] trays = new Transform[8];
        public GameObject letter, register;
        public Transform bike, bell;
        /// <summary>The lamp of that evening. It burns only while the echo holds.</summary>
        public Light evening;
        public MistAndEcho.Evidence.EvidenceItemSO journal;

        const int Right = 7;
        const float Pull = .27f;
        float lift, doors, indoors, gesture = -1, stay, bikeNear, ringing;
        bool picking, taken;
        int hand;
        float pulled, hint;
        readonly float[] open = new float[8];
        int wrong;

        bool Heard => Has("Chapter1Complete") || Has("NoraFinished");
        bool Solved => Has("QMailRecovered");
        /// <summary>Old saves went to school before the post office had a door. They may still come in, nothing is owed.</summary>
        bool Owed => !Solved && !Has("BridgeCrossed");
        public override bool Here
        {
            get
            {
                if (!chapter || !Heard || Has("ReturnWalk")) return false;
                var p = P;
                return p.x is > -10 and < 38 && p.z is > 14 and < 44 && p.y < 6;
            }
        }
        bool InRoom { get { var p = Local; return Mathf.Abs(p.x) < 3.35f && p.z is > -3.05f and < 3 && p.y is > -.4f and < 3; } }
        public override bool Inside => InRoom;
        public override bool Modal => picking;

        public override string Goal()
        {
            if (!Owed && Has("NoraConfessed") || Has("BridgeCrossed")) return null;
            if (!Has("PostEntered")) return T("Старая почта, за площадью", "The old post office, past the square");
            if (Solved) return T("Нора должна знать", "Nora has to know");
            return Has("PostGapSeen") ? T("Куда она положила письмо?", "Where did she put the letter?") :
                T("Письмо прошло через эту стену", "The letter went through this wall");
        }
        internal bool CallPending => Solved && Has("PostEntered") && !Has("NoraConfessed");
        public override string Checkpoint()
        {
            if (InRoom) return "post";
            if (Has("BridgeCrossed")) return null;
            if (P.x > 23 && Mathf.Abs(P.z - 29) < 2) return "bridgeWest";
            return Has("PostEntered") && !Has("NoraConfessed") ? "post" : null;
        }
        public override bool Restore(string key, out Vector3 point, out float yaw)
        {
            if (key == "bridgeWest")
            {
                (point, yaw) = SchoolChapter.Restore("west");
                return true;
            }
            point = transform.TransformPoint(.3f, .24f, -2.1f);
            yaw = transform.eulerAngles.y;
            return key == "post";
        }

        protected override void Start()
        {
            base.Start();
            doors = Has("PostEntered") ? 1 : 0;
            addressMara.light = _ => 1.1f;
            section.light = part =>
            {
                for (int i = 0; i < 8; i++) if (part.transform.IsChildOf(trays[i])) return .5f + lift + (picking && i == hand ? 1.1f : 0);
                return .35f + .5f * lift;
            };
            SetDoors();
            if (Solved) { section.Anchor(true); open[Right] = .6f; }
            Sync();
            if (CallPending && !Has("AliceConfirmed")) StartCoroutine(ResumeCall());
        }
        IEnumerator ResumeCall()
        {
            yield return Wait(2.5f);
            while (CallPending && (Busy || chapter.StageBusy || (chapter.school && chapter.school.Speaking))) yield return null;
            if (CallPending) Play(Confession());
        }
        void Sync()
        {
            letter.SetActive(!Solved);
            register.SetActive(!Solved && !taken);
        }
        void SetDoors()
        {
            float swing = Mathf.SmoothStep(0, 1, doors) * 96;
            leafL.localRotation = Quaternion.Euler(0, -swing, 0);
            leafR.localRotation = Quaternion.Euler(0, swing, 0);
        }

        // ---- Points --------------------------------------------------------------------------
        protected override bool Open(StoryPoint point) => point.id switch
        {
            "door" => !Has("PostEntered"),
            "stamp" => !Has("PostStampSeen") && InRoom,
            "trays" => !Solved && InRoom && !picking,
            "call" => Solved && !Has("NoraConfessed") && !Busy,
            "box" or "notice" or "rules" => InRoom && !Busy,
            _ => !S.HasLoreFlag("Lore_" + point.id) && !Busy
        };
        protected override void Begin(StoryPoint point) { if (point.id == "door") FxAt("Wood", leafL.position + Vector3.up, .6f, .8f); }
        protected override void Hold(StoryPoint point, float progress)
        {
            if (point.id != "door") return;
            doors = progress * .14f;
            SetDoors();
        }
        protected override void Released(StoryPoint point, float progress) => Hold(point, progress);

        protected override void Done(StoryPoint point)
        {
            switch (point.id)
            {
                case "door":
                    Set("PostEntered");
                    FxAt("Drawer", leafL.position + Vector3.up, .7f, .72f);
                    chapter.Score("Discovery");
                    Save(NotebookSpread.Post);
                    break;
                case "stamp":
                    Set("PostStampSeen");
                    FxAt("Wood", point.transform.position, .5f, 1.5f);
                    Thought("Тот же оттиск, что на моём конверте. Четырнадцатое октября.", "Same postmark as on my envelope. The fourteenth of October.");
                    Save(NotebookSpread.Post);
                    break;
                case "box":
                    Fx("Drawer", .35f);
                    Thought("Наш ящик. Пусто… и ни пылинки внутри.", "Our box. Empty… and not a speck of dust inside.");
                    break;
                case "notice":
                    Set("PostNoticeRead");
                    Fx("Notebook/Paper", .4f);
                    Thought("«Не возвращать. Держать до их возвращения». И подпись: М. Вест.", "“Do not send back. Hold until they return.” Signed: M. West.");
                    Save(NotebookSpread.Post);
                    break;
                case "rules":
                    Fx("Notebook/Paper", .4f);
                    Thought("«Элис, в очередь!» Чужой рукой. Её здесь знали.", "“Alice, wait your turn!” Not our handwriting. They knew her here.");
                    break;
                case "trays": BeginPicking(); break;
                case "call": Play(Confession()); break;
                default: Find(point.id); break;
            }
        }

        void Find(string id)
        {
            S.SetLoreFlag("Lore_" + id);
            if (id is "L10") { ringing = 2.6f; FxAt("Post/Bell", bell.position, .7f, 1, 24); }
            else Fx(id == "L11" ? "Pickup" : "Notebook/Paper", .45f);
            var (ru, en) = id switch
            {
                "L07" => ("Чек. Два детских сока, карандаш. Те же покупки, что на холодильнике.", "A receipt. Two kids' juices, a pencil. Same list as on the fridge."),
                "L08" => ("«Верните велосипед, он не ваш». Две подписи. Вторая выцвела до одной буквы.", "“Bring the bike back, it's not yours.” Two signatures. One has faded to a single letter."),
                "L09" => ("«Мара, не забудь забрать чай после смены». Её чашка так и стоит на столе.", "“Mara, don't forget to pick up tea after your shift.” Her cup is still on the desk."),
                "L10" => ("Колокольчик с нашей ленточкой. Мы вешали такие, чтобы не потеряться в тумане.", "A bell on our ribbon. We hung these so we wouldn't get lost in the fog."),
                "L11" => ("Дворовый жетон. Вместо номера выцарапана «Э».", "A backyard token. Someone scratched an “A” where the number should be."),
                _ => ("В пустой строке на миг проступило: «Вест, Мара».", "For a second the empty line read: “West, Mara.”")
            };
            Thought(ru, en);
            Save(NotebookSpread.Post);
        }

        // ---- Frame -----------------------------------------------------------------------------
        protected override void Update()
        {
            base.Update();
            if (!chapter || !chapter.mover) return;
            indoors = Mathf.MoveTowards(indoors, Here && InRoom ? 1 : 0, Time.deltaTime * 1.5f);
            if (indoors > 0) chapter.Air.Ask(VeilMood.PostRoom, indoors);
            if (picking && Paused) EndPicking();
        }
        protected override void OnDisable()
        {
            base.OnDisable();
            if (picking) EndPicking();
        }

        protected override void Tick()
        {
            if (doors < 1 && Has("PostEntered")) { doors = Mathf.Min(1, doors + Time.deltaTime * .75f); SetDoors(); }
            bool here = Here, room = here && InRoom;
            section.wanted = room && !Solved;
            addressMara.wanted = here && !S.HasLoreFlag("Lore_L12");
            bikeNora.wanted = here && (P - bike.position).sqrMagnitude < 90;
            lift = Mathf.MoveTowards(lift, picking ? .8f : 0, Time.deltaTime);
            // After the correct tray returns, the lamp keeps a little of that evening.
            float afterglow = Solved && room ? .46f : 0;
            evening.intensity = Mathf.MoveTowards(evening.intensity, room && !Solved && Echo ? (picking ? 1.55f : 1.05f) : afterglow, Time.deltaTime * 1.6f);
            evening.enabled = evening.intensity > .01f;
            if (ringing > 0)
            {
                ringing -= Time.deltaTime;
                bell.localRotation = Quaternion.Euler(Mathf.Sin(ringing * 11) * 9 * ringing, 0, 0);
            }
            if (!here) { gesture = -1; maraWalks.wanted = maraFiles.wanted = false; return; }
            Notice();
            if (room && !Has("PostGapSeen") && Echo && section.Shown > .5f)
            {
                Set("PostGapSeen");
                chapter.Score("Discovery");
            }
            if (picking) Picking();
            else Mara(room);
            for (int i = 0; i < 8; i++)
            {
                float push = open[i];
                trays[i].localPosition = new Vector3(trays[i].localPosition.x, trays[i].localPosition.y, homes[i] - Pull * push);
            }
        }
        readonly float[] homes = new float[8];
        void Awake() { for (int i = 0; i < 8; i++) homes[i] = trays[i].localPosition.z; }

        void Notice()
        {
            bikeNear = (P - bike.position).sqrMagnitude < 9 ? bikeNear + Time.deltaTime : 0;
            if (bikeNear > .8f && !Has("BlueBikeSeen") && !Busy && !chapter.StageBusy)
            {
                Set("BlueBikeSeen");
                Thought("Синий велосипед. Краска содрана — кто-то вечно бросал его у этого крыльца.", "A blue bike. The paint's scraped — someone was always dropping it by this porch.");
                Save(NotebookSpread.Post);
            }
            stay = InRoom && !Solved ? stay + Time.deltaTime : 0;
            if (stay > 7 && !Has("PostWallSeen") && !Busy && !chapter.StageBusy)
            {
                Set("PostWallSeen");
                Thought("Посередине ничего. Только обои светлее.", "Nothing in the middle. Just paler wallpaper.");
            }
        }

        // ---- What she did every evening ----------------------------------------------------------
        void Mara(bool room)
        {
            bool on = room && Echo && !Solved;
            if (!on)
            {
                gesture = -1;
                maraWalks.wanted = maraFiles.wanted = false;
                open[Right] = Mathf.MoveTowards(open[Right], Solved ? .6f : 0, Time.deltaTime * 2);
                return;
            }
            if (gesture < 0) { gesture = 0; maraWalks.transform.localPosition = From; }
            gesture += Time.deltaTime;
            const float walk = 3.1f;
            float t = Mathf.Clamp01((gesture - .5f) / (walk - .5f));
            Vector3 at = Vector3.Lerp(From, To, t), step = To - From;
            maraWalks.transform.localPosition = at + Vector3.up * Mathf.Abs(Mathf.Sin(t * 13)) * .022f;
            maraWalks.transform.localRotation = Quaternion.LookRotation(step);
            maraWalks.wanted = gesture < walk;
            maraFiles.wanted = gesture > walk - .15f && gesture < walk + 4.2f;
            float work = gesture - walk;
            float before = open[Right];
            open[Right] = work < .6f ? 0 : work < 3 ? Mathf.SmoothStep(0, .8f, (work - .6f) * 1.5f) : Mathf.SmoothStep(.8f, 0, (work - 3) * 2.2f);
            if (before <= 0 && open[Right] > 0) FxAt("Drawer", trays[Right].position, .5f, 1.15f);
            if (work > 3 && work - Time.deltaTime <= 3) FxAt("Wood", trays[Right].position, .45f, 1.35f);
            // She turns to the tray: the view turns with her, as long as he stands and watches.
            if (gesture > 1.9f && work < 4 && Local.z > 0 && chapter.mover.CurrentHorizontalSpeed < .3f)
                chapter.View.Frame(transform.TransformPoint(2.05f, 1.68f, .72f), transform.TransformPoint(.42f, 1.16f, 2.35f), 48);
            if (work > 1.7f && work - Time.deltaTime <= 1.7f) FxAt("Notebook/Paper", trays[Right].position, .4f);
        }
        static readonly Vector3 From = new(-1.95f, .2f, .75f), To = new(.60f, .2f, 1.92f);

        // ---- Eight labels, one hand --------------------------------------------------------------
        void BeginPicking()
        {
            picking = true;
            released = true; // Only a completed wrong tray requires releasing E before another pull.
            hint = pulled = 0;
            hand = 1;
            for (int i = 0; i < 8; i++) open[i] = 0;
            chapter.mover.SetSequenceLocked(true);
        }
        void EndPicking()
        {
            picking = false;
            if (chapter && chapter.mover) chapter.mover.SetSequenceLocked(false);
            for (int i = 0; i < 8; i++) open[i] = 0;
        }
        bool released;
        void Picking()
        {
            chapter.View.Frame(transform.TransformPoint(.62f, 1.62f, .98f), transform.TransformPoint(-.02f, 1.20f, 2.45f), 47);
            maraWalks.wanted = maraFiles.wanted = false;
            var keys = Keyboard.current;
            bool e = chapter.mover.InteractHeld;
            if (!Echo || keys == null) { EndPicking(); released = false; return; }
            if (!e) released = true;
            if (keys.escapeKey.wasPressedThisFrame) { EndPicking(); released = false; return; }
            hint += Time.deltaTime;
            bool drawn = open[hand] > .95f;
            if (pulled <= 0)
            {
                int column = hand % 4, row = hand / 4;
                if (keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame) column = Mathf.Max(0, column - 1);
                if (keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame) column = Mathf.Min(3, column + 1);
                if (keys.wKey.wasPressedThisFrame || keys.upArrowKey.wasPressedThisFrame) row = 1;
                if (keys.sKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame) row = 0;
                int next = row * 4 + column;
                if (next != hand) { hand = next; Fx("Wood", .13f); }
            }
            // The tray under the hand leans out a little; a held E draws it all the way.
            if (released && e)
            {
                if (pulled <= 0) FxAt("Drawer", trays[hand].position, .55f, 1.1f);
                pulled = Mathf.Min(1, pulled + Time.deltaTime / .75f);
            }
            else if (pulled is > 0 and < 1) pulled = Mathf.Max(0, pulled - Time.deltaTime * 2);
            for (int i = 0; i < 8; i++)
                open[i] = Mathf.MoveTowards(open[i], i == hand ? Mathf.Max(.09f, Mathf.SmoothStep(0, 1, pulled)) : 0, Time.deltaTime * 3);
            if (pulled < 1 || !drawn) return;
            if (hand == Right) { Take(); return; }
            wrong++;
            Thought(Inside_[hand].Item1, Inside_[hand].Item2);
            pulled = 0;
            released = false;
            if (wrong == 3) StartCoroutine(Nudge());
        }
        IEnumerator Nudge()
        {
            yield return Wait(4.5f);
            if (picking && !Solved && !chapter.StageBusy) Thought("Она же показывала. Отпустить — и посмотреть на её руку ещё раз.", "She already showed me. Let go, then watch her hand again.");
        }
        static readonly (string, string)[] Inside_ =
        {
            ("Лесная. Открытки, все за тот октябрь.", "Forest Street. Postcards, all from that October."),
            ("Причал. Накладные на лодки. Отсырели.", "The pier. Boat slips, gone damp."),
            ("Школа, учительская. Пусто. Скрепка.", "School, staff room. Empty. One paper clip."),
            ("Верхняя дорога. Газеты. Никто не забрал.", "Upper road. Newspapers nobody picked up."),
            ("До востребования. Чужие имена. Половину я знал.", "Held for pickup. Other people's names. I knew half of them."),
            ("Возврат отправителю. Нет… на листке у двери сказано наоборот.", "Return to sender. No… the notice by the door says the opposite."),
            ("Дом Линд. Наш лоток. Пусто.", "Lind house. Our tray. Empty."),
            ("", "")
        };

        void Take()
        {
            taken = true;
            EndPicking();
            released = false;
            Fx("Notebook/Paper", .8f);
            Fx("Pickup", .5f);
            chapter.inventory.AddItem(journal);
            Set("QMailRecovered");
            S.Solve("Q2_Post");
            section.Anchor();
            Sync();
            Save(NotebookSpread.Post);
            chapter.Score("Discovery");
            Play(Reading());
        }
        IEnumerator Reading()
        {
            yield return Wait(1);
            yield return Say("Даниэль", "«При возвращении». Журнал выдачи. Линд Даниэль, дом семнадцать.", "“On return.” The mail register. Daniel Lind, house seventeen.", pause: .5f);
            yield return Say("Даниэль", "Приняла М. Вест, пятнадцать лет назад. Отправитель… пустая графа.", "Taken in by M. West, fifteen years ago. Sender… left blank.", pause: 1);
            yield return Confession();
        }

        // ---- Nora admits it ------------------------------------------------------------------------
        IEnumerator Confession()
        {
            Radio(true);
            yield return Wait(.6f);
            yield return Say("Даниэль", "Нора. Письмо приняли здесь. Пятнадцать лет назад.", "Nora. They took the letter in here. Fifteen years ago.");
            yield return Say("Нора", "…Знаю. Переслала его я. Нашла неделю назад, в старом ящике связи.", "…I know. I'm the one who forwarded it. Found it a week ago, in an old relay box.", Tone.Radio, pause: .8f);
            yield return Choose(T("Почему ты молчала?", "Why didn't you say?"), T("Ты его читала?", "Did you read it?"));
            if (Picked == 0)
            {
                yield return Say("Даниэль", "Почему ты сразу не сказала?", "Why didn't you say so at once?");
                yield return Say("Нора", "Я думала, ты хотя бы вспомнишь, кому оно принадлежит.", "I thought you'd at least remember who it belongs to.", Tone.Radio, pause: 1.1f);
            }
            else
            {
                yield return Say("Даниэль", "Ты его читала?", "Did you read it?");
                yield return Say("Нора", "Одну строчку. И не узнала руку. Я думала, ты хотя бы вспомнишь, кому оно принадлежит.", "One line. I didn't know the hand. I thought you'd at least remember who it belongs to.", Tone.Radio, pause: 1.1f);
            }
            yield return Say("Даниэль", "Я не помню.", "I don't.", pause: .9f);
            yield return Say("Нора", "Помнишь нашу школу на холме? За ручьём.", "Remember our school on the hill? Across the creek.", Tone.Radio, "SchoolAudio/NoraHill", .7f);
            yield return Say("Даниэль", "Там были списки классов.", "They kept the class lists there.", pause: .5f);
            yield return Say("Нора", "Я… не уверена. Посмотри классные журналы. Они хранились в учительской.", "I'm… not sure. Look at the class registers. They kept them in the staff room.", Tone.Radio, "SchoolAudio/NoraRecords", .5f);
            Radio(false);
            Set("NoraConfessed");
            Save(NotebookSpread.Post);
        }

        void OnGUI()
        {
            if (!picking || Application.isBatchMode || MainMenuSession.IsMenuBlockingGameplay) return;
            float show = Mathf.Clamp01((hint - .5f) * 2);
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Clamp(Screen.width / 88, 13, 24) };
            var area = new Rect(0, Screen.height * .9f, Screen.width, style.fontSize * 2);
            string words = chapter.echoController.inputMode == MistAndEcho.Player.EchoInputMode.Toggle
                ? T("Q — отпустить отголосок     WASD — лоток     держать E — выдвинуть", "Q release Echo     WASD select     Hold E to pull")
                : T("Q — держать отголосок     WASD — лоток     держать E — выдвинуть", "Hold Q for Echo     WASD select     Hold E to pull");
            style.normal.textColor = style.hover.textColor = new Color(0, 0, 0, show * .8f);
            GUI.Label(new Rect(area.x + 1.5f, area.y + 1.5f, area.width, area.height), words, style);
            style.normal.textColor = style.hover.textColor = new Color(.94f, .91f, .84f, show * .9f);
            GUI.Label(area, words, style);
        }
    }
}
