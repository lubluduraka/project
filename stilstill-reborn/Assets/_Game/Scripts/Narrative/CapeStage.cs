using System.Collections;
using MistAndEcho.Puzzles;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// Chapter VI. The quay that is no longer there, the shelter that never made it into the report, and a girl who can write but cannot leave.
    /// Same local origin as the station.
    /// </summary>
    public sealed partial class CapeStage : StoryStage
    {
        const int Stones = 12;
        [Header("The quay: X of every span runs toward the cape")]
        public Transform[] spans = new Transform[3];
        public float[] lengths = new float[3];
        public MemoryForm[] stone = new MemoryForm[3];
        public Transform[] blocks = new Transform[36];
        public Collider[] tread = new Collider[36];
        public BoxCollider[] ahead = new BoxCollider[3], behind = new BoxCollider[3];
        public Transform[] rings = new Transform[3];
        [Header("Those who walked first")]
        public Transform walkers;
        public MemoryForm[] walkerForms = new MemoryForm[0];
        public Light lantern;
        [Header("The shelter: X points inside")]
        public Transform shelter;
        public MemoryForm[] ghostNames = new MemoryForm[3];
        public Transform[] names = new Transform[3];
        public GameObject[] gifts = new GameObject[3];
        public GameObject birdNote, rope, flame;
        public MemoryForm aliceSit, aliceLead, aliceStand, mikkel, mara;
        public Light shelterLight;
        public Vector3[] trail = new Vector3[0];

        static readonly Vector3 QuayStart = new(25.5f, -.75f, -8.8f), Along = new(.2791f, 0, -.9602f);
        readonly float[] height = new float[36], start = new float[3];
        readonly AnchoredSpan carry = new();
        bool running, carrying;
        float age, slack, lead, walkT = 6.4f;
        AudioSource shore;

        bool Gate => Has("SouthServiceGateOpen");
        static readonly string[] SpanFlags = { "QuaySpan0", "QuaySpan1", "QuaySpan2" };
        bool Fixed(int span) => Has(SpanFlags[span]);
        int Next => Fixed(0) ? Fixed(1) ? Fixed(2) ? 3 : 2 : 1 : 0;
        Vector3 Room => shelter.InverseTransformPoint(P);
        bool InShelter { get { var p = Room; return p.x > -1.75f && p.x < 1.7f && Mathf.Abs(p.z) < 2.7f && Mathf.Abs(p.y) < 2; } }

        public override bool Here
        {
            get
            {
                if (!chapter || !chapter.state.HasStoryFlag("SouthServiceGateOpen") || chapter.state.HasStoryFlag("ReturnWalk")) return false;
                var p = Local;
                return p.z < .3f && p.z > -118 && p.x > 19.6f && p.x < 60 && p.y > -4;
            }
        }
        public override bool Sheltered => InShelter;
        public override bool Modal => writing;

        public override string Goal()
        {
            if (!Has("FinalAnchorsFixed"))
                return Next == 0 ? T("Набережной нет. Кольцо на тумбе осталось", "The quay is gone. The ring on the bollard is still here") :
                    Next == 1 ? T("Идти за фонарём", "Follow the lantern") : T("Дальше — своим шагом", "The rest at my own pace");
            if (!Has("ShelterSeen")) return T("Там навес. Три места на скамье", "A shelter ahead. Three places on the bench");
            if (!Has("NamesSeen")) return T("На доске пусто. Вслушаться", "The board is empty. Listen");
            if (!Has("NamesWritten")) return T("Вписать их. Наяву, карандашом", "Write them in. Awake, in pencil");
            if (!Has("AliceMet")) return T("Она здесь. Вслушаться", "She is here. Listen");
            if (!Has("AliceFaded")) return T("Увести её отсюда", "Take her out of here");
            if (!Has("AliceRead")) return T("Она осталась под навесом", "She stayed under the roof");
            if (!Has("NoteTied")) return T("Приколоть её рисунок рядом с именем", "Pin her drawing next to her name");
            if (!Has("NamesPreserved") && !heldOn)
                return InShelter ? T("Вслушаться · Q", "Listen · Q") : T("Вернуться под навес и вслушаться · Q", "Go back under the roof and listen · Q");
            if (!Has("NamesPreserved")) return T("Отпустить. Когда буду готов", "Let go. When I'm ready");
            return T("Тропа наверх, к посёлку", "The path up, toward the village");
        }

        public override string Checkpoint()
        {
            if (Has("ShelterSeen")) return "shelter";
            return Next switch { 3 => "cape", 2 => "stones2", 1 => "stones1", _ => "quay" };
        }
        public override bool Restore(string key, out Vector3 point, out float yaw)
        {
            (point, yaw) = key switch
            {
                "shelter" => (transform.TransformPoint(43.6f, .1f, -80.6f), 100f),
                "cape" => (Way(64, 0), 164f),
                "stones2" => (Way(41.5f, 0), 164f),
                "stones1" => (Way(18.2f, 0), 164f),
                _ => (Vector3.zero, 0f)
            };
            return key is "shelter" or "cape" or "stones2" or "stones1";
        }
        Vector3 Way(float t, float side) => transform.TransformPoint(QuayStart + Along * t + new Vector3(-.9602f, 0, -.2791f) * side + Vector3.up * .06f);

        protected override void Start()
        {
            base.Start();
            for (int i = 0; i < 3; i++) start[i] = Vector3.Dot(spans[i].localPosition - QuayStart, Along) - lengths[i] * .5f;
            shore = Loop("Stage/Shore", transform.TransformPoint(31, -1.4f, -34), .5f, 8, 70);
            for (int s = 0; s < 3; s++)
            {
                if (!Fixed(s)) continue;
                stone[s].Anchor(true);
                for (int i = 0; i < Stones; i++) height[s * Stones + i] = 1;
            }
            PlaceStones();
            PrepareNames();
            SyncShelter();
        }

        protected override bool Open(StoryPoint point)
        {
            switch (point.id)
            {
                case "ring0": case "ring1": case "ring2": return Next == point.id[4] - '0' && !running && !carrying;
                case "names": return Has("NamesSeen") && !Has("NamesWritten") && !Busy;
                case "hand": return Has("AliceMet") && !Has("AliceFaded") && !leading && !Busy;
                case "pin": return Has("AliceRead") && !Has("NoteTied") && !Busy;
                case "rope": return Has("NamesPreserved") && !Has("CapeRope");
            }
            if ((point.id is "L34" or "L35") && Has("NamesWritten") && !Has("NamesPreserved")) return false;
            return point.id[0] == 'L' && !Busy && !S.HasLoreFlag("Lore_" + point.id);
        }

        protected override void Begin(StoryPoint point)
        {
            if (point.id.StartsWith("ring")) FxAt("Gear3", point.Contact, .5f, .7f);
            if (point.id == "rope") FxAt("Gear", point.Contact, .5f, .9f);
        }
        protected override void Hold(StoryPoint point, float progress)
        {
            if (point.id.StartsWith("ring")) rings[point.id[4] - '0'].localRotation = Quaternion.AngleAxis(-78 * Mathf.SmoothStep(0, 1, progress), new Vector3(-.9602f, 0, -.2791f));
        }
        protected override void Released(StoryPoint point, float progress) => Hold(point, progress);

        protected override void Done(StoryPoint point)
        {
            switch (point.id)
            {
                case "ring0": case "ring1": case "ring2":
                    running = true;
                    age = slack = 0;
                    lead = 1.5f;
                    FxAt("Stage/Stone", point.Contact, .9f, .62f, 60);
                    if (point.id == "ring0")
                        Thought("Каменный уступ. Пока держу отголосок — можно пройти над водой.", "Stone footing. As long as I hold the echo, I can cross over the water.");
                    break;
                case "names":
                    if (Echo) { Hint(T("Здесь карандаш не оставляет следа. Отпустить [Q]", "The pencil leaves no mark in here. Let go of [Q]")); break; }
                    BeginWriting();
                    break;
                case "hand": leading = true; Fx("Gear", .4f); break;
                case "pin":
                    birdNote.SetActive(true);
                    Fx("Notebook/Paper", .7f);
                    Set("NoteTied");
                    Save(NotebookSpread.Cape);
                    break;
                case "rope":
                    Set("CapeRope");
                    rope.SetActive(false);
                    Save();
                    break;
                default: Finding(point.id); break;
            }
        }

        void Finding(string id)
        {
            S.SetLoreFlag("Lore_" + id);
            if (id == "L33") FxAt("BridgeWaterCue", transform.TransformPoint(27, -1.5f, -14), .5f); else Fx("Notebook/Paper", .4f);
            var (ru, en) = id switch
            {
                "L31" => ("Камень с выцарапанной ласточкой. Та же птица, что у нас на кружке и на школьной калитке.", "A stone scratched with a swallow. Same bird as on our mug and the school gate."),
                "L32" => ("Верёвка обрезана в спешке — кто-то переходил здесь в темноте по высокой воде.", "Rope cut in a hurry — someone crossed here in the dark with the water rising."),
                "L33" => ("След на воде тянется к берегу… хотя здесь уже давно никого не было.", "A wake ripples toward the shore… even though nobody's been here in years."),
                "L34" => ("На скамье вырезаны инициалы семьи Линд. Мы ведь сидели здесь летом.", "The Lind family initials carved into the bench. We used to sit here every summer."),
                _ => ("Рисунок птицы под сиденьем. Почерк Элис — она правда ждала, что за ней придут.", "A bird drawing tucked under the seat. Alice's hand — she really waited for someone to come.")
            };
            Thought(ru, en);
            Save(NotebookSpread.Cape);
        }

        // ---- Frame -----------------------------------------------------------------------------
        protected override void Update()
        {
            base.Update();
            if (!chapter || !chapter.mover) return;
            if (writing) TickWriting();
        }

        float airWeight, light = -1;
        protected override void Tick()
        {
            bool near = Gate && !Has("ReturnWalk") && Local.x > 18 && Local.z < 1;
            airWeight = Mathf.MoveTowards(airWeight, near ? 1 : 0, Time.deltaTime * .5f);
            shore.volume = airWeight * .5f * UI.SettingsManager.Current.sfxVolume;
            Sky();
            if (!Here)
            {
                foreach (var form in walkerForms) form.wanted = false;
                if (lantern.enabled)
                {
                    lantern.enabled = false;
                    Shader.SetGlobalVector("_VeilLantern", Vector4.zero);
                }
                return;
            }
            if (Set("CapeSeen"))
            {
                chapter.ShowTitle("Глава VI · Помни меня", "Chapter VI · Remember me");
                Save(NotebookSpread.Cape);
            }
            Quay();
            Shelter();
            if (Has("NamesPreserved")) Leave();
        }

        /// <summary>Light is time: each span that holds by itself moves the sky one step toward morning.</summary>
        void Sky()
        {
            float wanted = Has("NamesPreserved") ? 3 : Has("NamesWritten") ? 1.45f : Has("FinalAnchorsFixed") ? 1.15f : Next * .36f;
            light = airWeight <= 0 || light < 0 ? wanted : Mathf.MoveTowards(light, wanted, Time.deltaTime * (wanted > 2 ? .11f : .16f));
            if (airWeight <= 0) return;
            var mood = light < 1 ? VeilMood.Blend(VeilMood.Shore, VeilMood.FirstLight, light) :
                light < 2 ? VeilMood.Blend(VeilMood.FirstLight, VeilMood.Dawn, light - 1) : VeilMood.Blend(VeilMood.Dawn, VeilMood.Morning, light - 2);
            chapter.Air.Ask(VeilMood.Blend(mood, VeilMood.White, whiteness), airWeight);
        }

        // ---- Q10 -------------------------------------------------------------------------------
        void Quay()
        {
            int now = Next;
            float t = Vector3.Dot(Local - QuayStart, Along);
            if (now < 3) Cross(now, t - start[now]);
            for (int s = 0; s < 3; s++)
                if (Fixed(s))
                    for (int i = 0; i < Stones; i++) Raise(s * Stones + i, 1);
            PlaceStones();
            Barriers(now, now < 3 ? t - start[now] : 0);
            Lead(now, t);
            if (now < 3 && !running && EchoResonance.Current) EchoResonance.Current.Focus = rings[now].position;
        }

        /// <summary>
        /// First the whole way comes up at once. Then only where the lantern is. Then only under one's own unhurried feet.
        /// </summary>
        void Cross(int s, float at)
        {
            float length = lengths[s], step = length / Stones;
            stone[s].insist = running || carrying;
            if (running)
            {
                age += Time.deltaTime;
                slack = Echo ? 0 : slack + Time.deltaTime;
                if (at > length + .35f) { Keep(s); return; }
                if (slack > 1.1f)
                {
                    running = false;
                    if (at > .1f)
                    {
                        carrying = true;
                        carry.Begin();
                        carry.Rescue(chapter.mover, at - length * .5f, false, .05f);
                        Hint(T("Отголосок уходит из-под ног", "The echo slips from underfoot"));
                    }
                }
            }
            bool east = carrying && carry.Side > 0;
            for (int i = 0; i < Stones; i++)
            {
                float here = (i + .5f) * step;
                bool up = false;
                if (carrying) up = east ? here > at - 1.6f : here < at + 1.6f;
                else if (running)
                    up = s == 0 ? age > i * .17f :
                        s == 1 ? here < lead + 2.2f && here > Mathf.Min(lead, at) - 3.6f :
                        here > at - 1.9f && here < at + (chapter.mover.IsSprinting ? .9f : 3.5f);
                Raise(s * Stones + i, up ? 1 : 0);
            }
            if (carrying && carry.Step(spans[s], at - length * .5f, length * .5f + .25f, length * .5f + .8f, .06f))
            {
                carrying = false;
                if (east) Keep(s);
            }
            if (!running) rings[s].localRotation = Quaternion.RotateTowards(rings[s].localRotation, Quaternion.identity, Time.deltaTime * 60);
        }

        void Keep(int s)
        {
            running = false;
            Set(SpanFlags[s]);
            stone[s].insist = false;
            stone[s].Anchor();
            FxAt("Stage/Stone", spans[s].position, 1, .8f, 70);
            if (s == 1) Thought("Половина пути. Вода совсем тихая перед рассветом.", "Halfway there. The water's completely still before dawn.");
            if (s == 2)
            {
                Set("FinalAnchorsFixed");
                S.Solve("Q10_Quay");
                chapter.Score("Discovery");
            }
            Save(NotebookSpread.Cape);
        }

        void Raise(int index, float goal)
        {
            float before = height[index];
            if (Mathf.Approximately(before, goal)) return;
            height[index] = Mathf.MoveTowards(before, goal, Time.deltaTime * (goal > before ? 2.1f : 1.25f));
            if (goal > before && before < .55f && height[index] >= .55f)
            {
                var at = blocks[index].position;
                FxAt("Stage/Stone", at, .34f, 1.05f + (index * 7 % 5) * .06f, 34);
                Shader.SetGlobalVector("_QuayWake", new Vector4(at.x, at.z, Time.time, 1));
            }
        }

        void PlaceStones()
        {
            for (int i = 0; i < blocks.Length; i++)
            {
                float h = height[i], k = 1 - Mathf.Pow(1 - h, 3);
                var p = blocks[i].localPosition;
                // It breaks the surface, sways once and settles.
                p.y = -.75f - 1.9f * (1 - k) + .05f * Mathf.Sin(h * Mathf.PI) * Mathf.Sin(Time.time * 2 + i);
                blocks[i].localPosition = p;
                bool solid = h > .82f;
                if (tread[i].enabled != solid) tread[i].enabled = solid;
            }
        }

        /// <summary>Nobody ends up in this water: the edge of the risen stones is the edge of the walk.</summary>
        void Barriers(int now, float at)
        {
            for (int s = 0; s < 3; s++)
            {
                bool wall = s == now;
                float step = lengths[s] / Stones;
                int from = 0, to = 0;
                if (wall)
                {
                    int foot = at < 0 ? 0 : Mathf.Clamp((int)(at / step), 0, Stones - 1);
                    to = foot;
                    while (to < Stones && tread[s * Stones + to].enabled) to++;
                    from = foot;
                    while (from > 0 && tread[s * Stones + from - 1].enabled) from--;
                }
                ahead[s].enabled = wall && to < Stones;
                behind[s].enabled = wall && from > 0 && at > .2f;
                ahead[s].center = new Vector3(to * step - lengths[s] * .5f + .1f, .9f, 0);
                behind[s].center = new Vector3(from * step - lengths[s] * .5f - .1f, .9f, 0);
            }
        }

        void Lead(int now, float t)
        {
            float goal = now switch { 0 => running || carrying ? 19.4f : 6.4f, 1 => 21.6f, 2 => 63.4f, _ => 63.4f };
            if (now == 1 && running)
            {
                float at = t - start[1];
                // They wait. They always waited for the one who fell behind.
                if (Echo && lead - at < 4.1f) lead = Mathf.Min(lengths[1] + 1.6f, lead + Time.deltaTime * 1.62f);
                goal = start[1] + lead + .4f;
            }
            else if (now == 1) lead = 1.5f;
            bool far = Mathf.Abs(goal - walkT) > 16;
            walkT = far ? goal : Mathf.MoveTowards(walkT, goal, Time.deltaTime * 1.85f);
            walkers.localPosition = QuayStart + Along * walkT;
            float shown = 0;
            foreach (var form in walkerForms) { form.wanted = now < 3; shown = Mathf.Max(shown, form.Shown); }
            var field = EchoResonance.Current;
            if (field) shown *= Mathf.Clamp01(field.Front(lantern.transform.position) * .8f);
            lantern.intensity = 1.5f * shown * (.9f + .1f * Mathf.PerlinNoise(Time.time * 5, 2));
            Shader.SetGlobalVector("_VeilLantern", new Vector4(lantern.transform.position.x, lantern.transform.position.y,
                lantern.transform.position.z, lantern.intensity));
            lantern.enabled = shown > .02f;
        }

        // ---- The way back ----------------------------------------------------------------------
        float whiteness;
        bool leaving;
        void Leave()
        {
            if (trail.Length < 2 || leaving) return;
            int nearest = 0;
            float best = 1e9f;
            for (int i = 0; i < trail.Length; i++)
            {
                float d = (trail[i] - Local).sqrMagnitude;
                if (d < best) { best = d; nearest = i; }
            }
            whiteness = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(trail.Length * .56f, trail.Length * .86f, nearest));
            if (nearest < trail.Length * .87f) return;
            leaving = true;
            chapter.Whiteout(1, 1.1f);
            StartCoroutine(Walk());
        }
        IEnumerator Walk()
        {
            yield return Wait(1.3f);
            Set("ReturnWalk");
            whiteness = 0;
            var home = chapter.Find<ReturnStage>();
            home.Arrive();
        }
    }
}
