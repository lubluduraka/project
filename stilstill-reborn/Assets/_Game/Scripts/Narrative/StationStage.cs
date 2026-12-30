using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// Chapter V. The water station: the night was written down twice, and only once truthfully.
    /// Local origin is the south-west corner of the floor, X east, Z north.
    /// </summary>
    public sealed partial class StationStage : StoryStage
    {
        [Header("Doors and iron")]
        public Transform doorMain, doorArchive, doorCanal, grate, counter;
        public Transform clockHour, clockMin, clockSec;
        [Tooltip("In the order they stand from the grate: two dots, one dot, three dots")]
        public Transform[] wheels = new Transform[3], needles = new Transform[3];
        public GameObject key, tornReport;
        [Header("Archive: bays 17, 9, 14")]
        public MemoryForm[] sections = new MemoryForm[3], owners = new MemoryForm[3];
        public GameObject[] gifts = new GameObject[3];
        [Header("People of the echo")]
        public MemoryForm clerk, attendant;
        public MemoryForm[] waiting = new MemoryForm[0];
        public ReportBoard reports;
        public int archiveLamp, corridorLamp;

        static readonly int[] Number = { 17, 9, 14 };
        static readonly string[] Item = { "journal", "school_token", "mikkel_whistle" };
        static readonly int[] Order = { 0, 1, 2 };
        static readonly int[] Turns = { 2, 1, 3 };

        AudioSource pumps, stream, gate;
        float pumpLevel;
        float mainOpen, archiveOpen, canalOpen, grateUp;
        float pressure, pressureGoal;
        float holdLeft { get => S.valveSeconds; set => S.valveSeconds = value; }
        int step { get => S.valveStep; set => S.valveStep = value; }
        bool solving, silence;
        internal bool PumpsStopped => silence;
        float ghostTime, arrival, seenWaiting;
        readonly float[] turned = new float[3];

        bool Ready => Has("Chapter5Ready");
        bool Journal => chapter.inventory.HasItem("mail_register") || chapter.inventory.HasItem("mail_register_copy") || Has("QMailRecovered");
        bool Owns(int bay) => bay == 0 ? Journal : chapter.inventory.HasItem(Item[bay]);
        public bool GateOpen => Has("SouthServiceGateOpen");

        public override bool Here
        {
            get
            {
                if (!chapter || !chapter.state.HasStoryFlag("Chapter5Ready") || chapter.state.HasStoryFlag("NamesPreserved")) return false;
                var p = Local;
                return p.y > -3 && p.x > -5.2f && p.x < 27.8f && p.z < 17 && (p.z > .5f || p.x < 19.7f && p.z > -44 || p.x >= 19.7f && p.z > (chapter.state.HasStoryFlag("SouthServiceGateOpen") ? .3f : -9.4f));
            }
        }
        public override bool Inside { get { var p = Local; return p.x > .1f && p.x < 24.1f && p.z > .7f && p.z < 15.9f && p.y > -.5f; } }
        public override bool Sheltered => Inside;
        public override bool Modal => reports && reports.Open;

        public override string Goal()
        {
            if (!Has("StationEntered")) return T("Водная станция. Свет горит", "The water station. The light is on");
            if (!Has("ArchiveSearchActive")) return T("За ту ночь должен быть отчёт", "There must be a report for that night");
            if (!Has("ArchiveOpen")) return T("Ключ от архива он прятал не для чужих", "He hid the archive key, though not from strangers");
            if (!Has("ArchiveRestored"))
                return Journal ? T("Девять, четырнадцать, семнадцать. У каждого осталась вещь", "Nine, fourteen, seventeen. Each of them left something") :
                    T("Третьего не с чем сравнить. Журнал почты — на столе у входа", "Nothing to match the third with. The mail register is on the table outside");
            if (!Has("StationTapeHeard")) return T("На столе в архиве кассета", "There is a tape on the archive desk");
            if (!Has("NoraRemembers")) return T("Отдать имена Норе, пока связь держится", "Give Nora the names while the line holds");
            if (!GateOpen) return T("Канал на юг. Дежурный открывал его каждую ночь", "The channel south. The attendant opened it every night");
            return T("Южный мыс", "The south cape");
        }

        public override string Checkpoint()
        {
            if (GateOpen) return "quay";
            if (Has("NoraRemembers")) return "corridor";
            if (Has("ArchiveOpen")) return "archive";
            return Has("StationEntered") ? "station" : null;
        }
        public override bool Restore(string key, out Vector3 point, out float yaw)
        {
            (point, yaw) = key switch
            {
                "quay" => (At(23.5f, -1.4f, .05f), 180f),
                "corridor" => (At(18.4f, 9.3f, .05f), 90f),
                "archive" => (At(12.3f, 12.6f, .05f), 90f),
                "station" => (At(4.9f, 2.6f, .05f), 0f),
                _ => (Vector3.zero, 0f)
            };
            return key is "quay" or "corridor" or "archive" or "station";
        }

        Vector3 At(float east, float north, float up) => transform.TransformPoint(east, up, north);

        protected override void Start()
        {
            base.Start();
            pumps = Loop("Stage/Pumps", At(15, 4, 1), 0, 3, 26);
            stream = Loop("Chapter01/Stream", At(24, 6, -1.5f), 0, 3, 24, .8f, 900);
            gate = Channel("Gate", "SFX", 1, grate.position, 4, 34);
            if (Has("StationEntered")) mainOpen = 1;
            if (Has("ArchiveOpen")) archiveOpen = 1;
            if (Has("CanalDoorOpen")) canalOpen = 1;
            // Older saves can have the final object in place but not the unlock after its line.
            CompleteArchive();
            if (GateOpen) { grateUp = 1; pressure = pressureGoal = 1; step = 3; }
            else if (Has("CanalDoorOpen") && step is >= 1 and <= 3 && holdLeft is > 0 and <= 26)
            {
                pressure = pressureGoal = step / 3f;
                if (step == 3) Play(OpenGate());
            }
            else step = 0;
            for (int i = 0; i < 3; i++) if (Has("Bay" + i)) sections[i].Anchor(true);
            SyncProps();
            MoveIron();
        }

        void SyncProps()
        {
            key.SetActive(!Has("ArchiveKey"));
            for (int i = 0; i < 3; i++) gifts[i].SetActive(Has("Bay" + i));
        }

        // ---- Points ----------------------------------------------------------------------------
        protected override bool Open(StoryPoint point)
        {
            if (solving) return false;
            if (Busy && (point.id is "tape" or "nora" || point.id.StartsWith("bay") || point.examine)) return false;
            switch (point.id)
            {
                case "main": return !Has("StationDoor");
                case "reports": return !Has("ArchiveSearchActive");
                case "archive": return !Has("ArchiveOpen");
                case "key": return Has("ArchiveSearchActive") && !Has("ArchiveKey");
                case "bay0": case "bay1": case "bay2": return Has("ArchiveOpen") && !Has("Bay" + point.id[3]);
                case "tape": return Has("ArchiveRestored") && !Has("StationTapeHeard");
                case "nora": return Has("StationTapeHeard") && !Has("NoraRemembers");
                case "canal": return Has("ArchiveRestored") && !Has("CanalDoorOpen");
                case "valve0": case "valve1": case "valve2": return Has("CanalDoorOpen") && !GateOpen && !solving && !Echo;
                case "map": return !Has("SawStationMap");
                case "L30": return !Found("L30");
            }
            return point.id[0] != 'L' || !Found(point.id);
        }
        bool Found(string id) => S.HasLoreFlag("Lore_" + id);

        protected override string Words(StoryPoint point) => point.id switch
        {
            "archive" when !Has("ArchiveKey") => T("Архив заперт", "The archive is locked"),
            "canal" when !Has("NoraRemembers") => T("Дверь к каналу", "The channel door"),
            _ => base.Words(point)
        };

        protected override void Begin(StoryPoint point)
        {
            if (point.id.StartsWith("valve")) FxAt("Gear2", point.Contact, .4f, .7f);
            if (point.id == "main") FxAt("Wood", point.Contact, .5f, .8f);
        }

        int teeth;
        protected override void Hold(StoryPoint point, float progress)
        {
            if (point.id == "main") mainOpen = progress * .35f;
            if (point.id == "canal") canalOpen = progress * .05f;
            if (!point.id.StartsWith("valve")) return;
            int valve = point.id[5] - '0';
            turned[valve] = progress * Turns[valve];
            int tooth = Mathf.FloorToInt(turned[valve] * 5);
            if (tooth != teeth && tooth > 0) FxAt(tooth % 5 == 0 ? "Gear" : "Gear3", point.Contact, tooth % 5 == 0 ? .75f : .28f, .62f + valve * .05f);
            teeth = tooth;
        }
        protected override void Released(StoryPoint point, float progress)
        {
            if (point.id == "main") mainOpen = progress * .35f;
            if (point.id == "canal") canalOpen = progress * .05f;
            if (point.id.StartsWith("valve")) turned[point.id[5] - '0'] = progress * Turns[point.id[5] - '0'];
        }

        protected override void Done(StoryPoint point)
        {
            switch (point.id)
            {
                case "main":
                    Set("StationDoor");
                    FxAt("Stage/Grate", point.Contact, .12f, 1.8f);
                    Save();
                    break;
                case "reports":
                    reports.Show(chapter);
                    break;
                case "key":
                    Set("ArchiveKey");
                    SyncProps();
                    Fx("Gear3", .5f);
                    if (!chapter.StageBusy) Thought("Шесть шагов от стола, за доской. Он сам себе не доверял.", "Six steps from the desk, behind the board. He didn't trust himself.");
                    Save();
                    break;
                case "archive":
                    if (!Has("ArchiveKey"))
                    {
                        Fx("Gear4", .45f);
                        Thought("Заперто. Дежурный не уходил с ключом: он уходил последним.", "Locked. The attendant never took the key with him. He was the last to leave.");
                        break;
                    }
                    Set("ArchiveOpen");
                    FxAt("Gear", point.Contact, .6f, .9f);
                    FxAt("Wood", point.Contact, .5f, .72f);
                    Save();
                    break;
                case "bay0": case "bay1": case "bay2": Play(Shelve(point.id[3] - '0')); break;
                case "tape": Play(Tape()); break;
                case "nora": Play(CallNora()); break;
                case "canal":
                    if (!Has("NoraRemembers"))
                    {
                        canalOpen = 0;
                        Fx("Gear4", .4f);
                        Thought("Не сейчас. Сначала пусть имена услышит кто-то ещё.", "Not yet. Someone else has to hear the names first.");
                        break;
                    }
                    Set("CanalDoorOpen");
                    FxAt("Stage/Grate", point.Contact, .22f, 1.5f);
                    Save();
                    break;
                case "valve0": case "valve1": case "valve2": Valve(point.id[5] - '0', point.Contact); break;
                case "map":
                    Set("SawStationMap");
                    Thought("«Дети пойдут третьим. Пешком, по камням». Он нарисовал им дорогу.", "“The children take the third route. On foot, over the stones.” He drew them a way.");
                    break;
                default: Finding(point.id); break;
            }
        }

        void Finding(string id)
        {
            S.SetLoreFlag("Lore_" + id);
            Fx("Notebook/Paper", .4f);
            var (ru, en) = id switch
            {
                "L25" => ("Вода дошла до отметки +2.5… кто-то считал часы мелом прямо на эмали.", "The water reached +2.5… someone tallied the hours in chalk right on the enamel."),
                "L26" => ("Ржавая цепочка без имени. В отголоске чувствуется, что она здесь не от этой двери.", "A rusted chain with no name. Inside the echo, it feels like it belongs to another door."),
                "L27" => ("Обрывок сводки: «Проверить южное укрытие — после рассвета». Никто не успел.", "Torn log: “Check south shelter — after dawn.” Nobody made it in time."),
                "L28" => ("Личный блокнот диспетчера. Последние три строчки обведены, будто он боялся их потерять.", "The dispatcher's personal notebook. The last three lines are circled, like he was afraid to lose them."),
                "L29" => ("На копирке проступают имена, которых в чистовом листе уже нет.", "The carbon sheet still shows names missing from the clean copy."),
                _ => ("Часы над дверью повторяют одну секунду — а потом уходят назад. Не по себе.", "The clock over the door repeats one second — then slips backward. Unsettling.")
            };
            Thought(ru, en);
            Save(NotebookSpread.Station);
        }

        // ---- Frame -----------------------------------------------------------------------------
        protected override void Update()
        {
            base.Update();
            if (!chapter || !chapter.mover) return;
            float sfx = UI.SettingsManager.Current.sfxVolume;
            pumps.volume = pumpLevel * sfx;
            stream.volume = Mathf.MoveTowards(stream.volume, silence ? 0 : .34f * sfx, Time.deltaTime);
            MoveIron();
        }

        float airWeight, indoors;
        protected override void Tick()
        {
            bool near = Ready && Local.x > -9 && Local.x < 29 && Local.z > -30 && Local.z < 20 && !Has("NamesPreserved");
            airWeight = Mathf.MoveTowards(airWeight, near && !(GateOpen && Local.z < .5f && Local.x > 19) ? 1 : 0, Time.deltaTime * .35f);
            indoors = Mathf.MoveTowards(indoors, Inside ? 1 : 0, Time.deltaTime * .8f);
            if (airWeight > 0) chapter.Air.Ask(VeilMood.Blend(VeilMood.Station, VeilMood.StationRooms, indoors), airWeight * Mathf.Lerp(.8f, 1, indoors));
            pumpLevel = Mathf.MoveTowards(pumpLevel, silence || Has("NamesPreserved") ? 0 : near ? Inside ? .75f : .32f : 0, Time.deltaTime * (silence ? 4 : .5f));
            if (!Here) { foreach (var form in waiting) form.wanted = false; attendant.wanted = clerk.wanted = false; return; }

            if (reports.Solved && Set("ArchiveSearchActive")) Play(Compared());
            if (Set("Chapter5Active"))
            {
                chapter.ShowTitle("Глава V · Те, кого не было", "Chapter V · Those who were never there");
                Save(NotebookSpread.Station);
            }
            if (!Has("StationArrival") && !Has("ArchiveSearchActive") && !chapter.StageBusy)
            {
                arrival += Time.deltaTime;
                if (arrival > 1.4f && Set("StationArrival"))
                    Play(Arrive());
            }
            if (Inside && Set("StationEntered")) Save(NotebookSpread.Station);
            bool atShelves = Has("ArchiveOpen") && Local.x > 10.3f && Local.x < 19 && Local.z > 8;
            if (atShelves && !Echo && !chapter.StageBusy && Set("ArchiveSeen"))
                Thought("На стеллажах три пустых пролёта. Ни табличек, ни папок — как будто здесь всегда была пустота.",
                    "Three empty bays in the shelves. No labels, no folders — like nothing was ever filed here.");
            if (atShelves && Echo && !chapter.StageBusy && Set("ArchiveRevealed"))
            {
                Set("ArchiveSeen");
                Thought("Вот они… Секции проступают в отголоске. Осталось привязать к каждой то, что реально сохранилось.",
                    "There they are… The sections surface inside the echo. Just have to pin each one to something real.");
            }
            clerk.wanted = !Has("ArchiveKey") && Local.x < 10;
            for (int i = 0; i < 3; i++) sections[i].wanted = Has("ArchiveOpen") && Local.x > 9.6f;
            if (EchoResonance.Current)
            {
                if (Has("ArchiveSearchActive") && !Has("ArchiveKey")) EchoResonance.Current.Focus = key.transform.position;
                else if (Has("ArchiveOpen") && !Has("ArchiveRestored"))
                    for (int i = 0; i < 3; i++) if (!sections[i].Anchored) { EchoResonance.Current.Focus = sections[i].transform.position + Vector3.up * 1.2f; break; }
            }
            Corridor();
            Drips();
        }

        IEnumerator Arrive()
        {
            yield return Say("Даниэль", "На том берегу — школа и крыши посёлка. Я ведь не ушёл далеко… просто обошёл озеро кругом.",
                "That's the school and the village roofs across the water. I never went far… just walked right around the lake.");
        }
        IEnumerator Compared()
        {
            Save(NotebookSpread.Station);
            yield return Say("Даниэль", "Два разных отчёта за одну и ту же ночь. В черновом — трое ушли к южному укрытию.", "Two different reports for the same night. The rough sheet says three people went to the south shelter.", pause: .8f);
            yield return Say("Даниэль", "А в итоговом… просто пропуски в нумерации. Будто их не вычёркивали — просто забыли переписать.", "And the final one… just gaps in the numbers. Like nobody crossed them out — just forgot to copy them over.", pause: .9f);
            yield return Say("Даниэль", "Дежурный не врал. В ту ночь все спешили… и память не выдержала первой.", "The duty officer wasn't lying. Everyone rushed that night… and memory gave out first.");
        }

        float clock = 3.4f, sync;
        void MoveIron()
        {
            float dt = Paused ? 0 : Time.deltaTime;
            float Ease(float value, bool open, float seconds) => Mathf.MoveTowards(value, open ? 1 : 0, open ? dt / seconds : 0);
            if (Has("StationDoor")) mainOpen = Ease(mainOpen, true, 1.7f);
            archiveOpen = Ease(archiveOpen, Has("ArchiveOpen"), 1.6f);
            canalOpen = Ease(canalOpen, Has("CanalDoorOpen"), 2.6f);
            float S1(float t) => Mathf.SmoothStep(0, 1, t);
            doorMain.localRotation = Quaternion.Euler(0, -104 * S1(mainOpen), 0);
            doorArchive.localRotation = Quaternion.Euler(0, 96 * S1(archiveOpen), 0);
            doorCanal.localRotation = Quaternion.Euler(0, 100 * S1(canalOpen), 0);
            var g = grate.localPosition; g.y = 2.42f * S1(grateUp); grate.localPosition = g;
            var c = counter.localPosition; c.y = 1.9f - 1.45f * S1(grateUp); counter.localPosition = c;
            // Seconds stick, repeat themselves, and in the echo walk back.
            sync += dt;
            if (sync > 1)
            {
                sync -= 1;
                clock += Echo ? -1 : Mathf.Repeat(Time.time, 9) > 7.6f ? 0 : 1 / 60f * 60;
            }
            float tick = Mathf.Round(clock);
            clockSec.localRotation = Quaternion.Euler(-tick * 6, 0, 0);
            clockMin.localRotation = Quaternion.Euler(-(228 + tick * .1f), 0, 0);
            clockHour.localRotation = Quaternion.Euler(-(79 + tick * .008f), 0, 0);
            for (int i = 0; i < 3; i++)
            {
                wheels[i].localRotation = Quaternion.Euler(turned[i] * 360, 0, 0);
                float shiver = pressure > .02f ? Mathf.PerlinNoise(Time.time * 7, i * 9) * 5 : 0;
                needles[i].localRotation = Quaternion.Euler(-Mathf.Lerp(-118, 112, pressure) - shiver, 0, 0);
            }
        }

        protected override float LampLevel(int index)
        {
            float n = Mathf.PerlinNoise(Time.time * 11, index * 7.3f);
            if (index == archiveLamp && !Has("ArchiveRestored"))
                return Choosing ? 1 : Mathf.Lerp(.57f, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.15f,.46f,n)));
            if (index == corridorLamp) return silence ? .3f : Mathf.Lerp(.65f, 1, Mathf.InverseLerp(.1f,.32f,n));
            return (silence ? .58f : 1) * (1 - .3f * chapter.echoController.EchoBlend);
        }

        float dripAt;
        void Drips()
        {
            if (!Inside || silence || Time.time < dripAt) return;
            dripAt = Time.time + Random.Range(1.7f, 6.5f);
            FxAt("Stage/Drip" + Random.Range(0, 3), At(Random.Range(20.3f, 23.6f), Random.Range(2, 15), 1), .55f, Random.Range(.85f, 1.15f), 22);
        }
    }
}
