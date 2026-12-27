using System.Collections.Generic;
using MistAndEcho.Evidence;
using MistAndEcho.UI;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    // Chapter III is part of the same world as the bridge. All saves use the existing slot.
    public sealed partial class SchoolChapter : MonoBehaviour
    {
        public ChapterOneController chapter;
        public EvidenceItemSO token, register;
        public GameObject desk, metalTag, classNumber, signature, line, route, bolt, windowChild;
        public GameObject reflection, children, adult;
        public Transform drawer, gate, swing;
        public Light deskLight;
        public AudioClip gateSound, radioNoise, pickup, squeak;

        readonly Queue<(string speaker, string text, float duration, int step, string cue, string done)> speech = new();
        AudioSource effects, chains;
        float windowTime, shimmer, echoTime, gateTime;
        bool heardAlice, held, pendingNora, pendingClarity, whisperPending;
        string completing;
        Vector3 Position => chapter.mover.transform.position;
        bool Has(string key) => chapter.state.HasStoryFlag(key);
        bool Set(string key) => chapter.state.SetStoryFlag(key);
        bool Echo => chapter.echoController.IsEchoActive;
        bool Open => Has("SchoolGateOpen");
        bool Confirmed => Has("AliceConfirmed");
        bool CanRestore => Has("SchoolTokenRecovered") && chapter.inventory.HasItem(token) &&
            Has("SchoolSurname") && Has("SchoolClass") && Has("SchoolSignature");
        bool CanOpen => Confirmed && Has("CampDestinationKnown") && Has("SchoolSwallow");

        public static bool Inside(Vector3 p) => p.x is > 57 and < 85 && p.z is > 39 and < 57;
        public static bool Sheltered(Vector3 p) =>
            (p.x is > 68.3f and < 73.7f && (p.z is > 36.6f and < 39 or > 57 and < 59.4f)) ||
            (p.x is > 66.3f and < 73.7f or > 76 and < 82 && p.z is > 17 and < 21);

        public string Checkpoint()
        {
            if (!Has("BridgeCrossed")) return null;
            var p = Position;
            if (p.x < 31.4f)
            {
                if (!Has("Chapter1Complete") && p.x < 23) return null;
                return p.x > 23 && Mathf.Abs(p.z - 29) < 2 ? "west" : "square";
            }
            if (p.x < 55) return "bank";
            if (Has("Chapter4Active") && p.x > 120 && p.z > 80) return "camp";
            if (p.z > 57) return !Open ? "porch" : p.z > 65.6f ? "trail" : "gate";
            if (Inside(p) && p.x < 68 && p.z > 44) return "classroom";
            if (Inside(p)) return p.x > 73 && p.z > 48 ? "staff" : "hall";
            return "yard";
        }

        public static (Vector3 point, float yaw) Restore(string place) => place switch
        {
            "west" => (new(25.71f, .22f, 29), 90),
            "bank" => (new(34.15f, .23f, 29), 90),
            "yard" => (new(57, 4.52f, 29), 56),
            "hall" => (new(71, 4.76f, 42), 0),
            "staff" => (new(77.18f, 4.76f, 51.47f), 0),
            "porch" => (new(70.9f, 4.53f, 61), 185),
            "classroom" => (new(64.16f, 4.76f, 49.75f), -90),
            "gate" => (new(71, 4.53f, 62.3f), 0),
            "trail" => (new(71, 4.53f, 67), 0),
            "camp" => (new(134, 1.83f, 91), 90),
            _ => (new(4, .14f, 38), 135)
        };

        void Start()
        {
            effects = gameObject.AddComponent<AudioSource>();
            chains = swing.gameObject.AddComponent<AudioSource>();
            VeilAudio.Route(effects, "SFX");
            VeilAudio.Route(chains, "Ambience");
            chains.spatialBlend = 1;
            chains.rolloffMode = AudioRolloffMode.Linear;
            chains.minDistance = 2;
            chains.maxDistance = 19;
            chains.clip = squeak;
            chains.loop = true;
            chains.volume = 0;
            if (!Application.isBatchMode) chains.Play();
            if (Open) gate.localRotation = Quaternion.Euler(0, -94, 0);
            PrepareSchoolSound();
            SetupActions();
            if (Confirmed && !Has("CampDestinationKnown")) Nora();

            UpdateEcho(false);
        }

        void Sound(AudioClip clip)
        {
            if (clip && !Application.isBatchMode) effects.PlayOneShot(clip, .57f * SettingsManager.Current.sfxVolume);
        }

        void Say(string speaker, string text, float duration = 3.6f, int step = -1, string cue = null, string done = null) =>
            speech.Enqueue((speaker, text, duration, step, cue, done));

        void Bark(string speaker, string text, float duration = 3.6f)
        {
            if (pendingNora || pendingClarity || chapter.IsCalling || (chapter.camp && chapter.camp.Speaking)) return;
            if (speech.Count > 0 || Speaking || chapter.dialogueManager.IsDialogueActive) return;
            chapter.dialogueManager.ShowTransientSubtitle(text, speaker, duration);
        }

        void Nora()
        {
            pendingNora = true;
            int step = Mathf.Clamp(chapter.state.schoolRadioStep, 0, 3);
            if (step <= 0) Say("Нора  ·  рация", "Пятнадцать лет назад вода поднялась за ночь. Вывезли весь посёлок. В списках Элис нет.", 5f, 0, "NoraFlood");
            if (step <= 1) Say("Нора  ·  рация", "Но я помню девочку. Она дала мне карандаш. У меня вечно ломался грифель.", 4.4f, 1, "NoraPencil");
            if (step <= 2) Say("Даниэль", "Нора, куда она ушла? Скажи мне, куда!", 2.8f, 2);
            if (step <= 3) Say("Нора  ·  рация", "Я была ребёнком. Я не знаю. Но лагерь был нашим пунктом сбора.", 4.3f, 3, "NoraMeeting", "CampDestinationKnown");
        }

        void Clarity()
        {
            pendingClarity = true;
            Say("Даниэль", "У меня была сестра.", 3.4f);
            Say("Нора  ·  рация", "Да.", 2.1f, cue: "NoraYes", done: "SchoolClarity");
        }

        void CompleteSpeechFlag(string flag)
        {
            if (flag == "CampDestinationKnown")
            {
                pendingNora = false;
                chapter.ClearBanner("Нора ещё на связи…");
            }
            else if (flag == "SchoolClarity")
            {
                pendingClarity = false;
            }
            Set(flag);
            Record();
        }

        void Dialogue()
        {
            if (Speaking || chapter.dialogueManager.IsDialogueActive || chapter.IsCalling || (chapter.camp && chapter.camp.Speaking)) return;
            if (!string.IsNullOrEmpty(completing))
            {
                string flag = completing;
                completing = null;
                CompleteSpeechFlag(flag);
            }
            // The desk memory takes precedence over queued observations, never over a live call.
            if (whisperPending)
            {
                whisperPending = false;
                if (Vector3.Distance(Position,desk.transform.position) < 4)
                {
                    float time = SpeakSchool("AliceWhisper",3.6f);
                    studentUntil = Time.time + time;
                    heardAlice = true;
                    chapter.dialogueManager.ShowTransientSubtitle("Дан, обещай, что не забудешь.", "Элис", time, true);
                    if (Set("SchoolDeskWhisperHeard")) chapter.SaveCheckpoint();
                    return;
                }
            }
            if (speech.Count > 0)
            {
                var next = speech.Dequeue();
                completing = next.done;
                if (next.step >= 0) chapter.state.schoolRadioStep = next.step;
                float seconds = SpeakSchool(next.cue, next.duration);
                chapter.dialogueManager.ShowTransientSubtitle(next.text, next.speaker, seconds);
                return;
            }
            if (pendingNora) CompleteSpeechFlag("CampDestinationKnown");
            if (pendingClarity) CompleteSpeechFlag("SchoolClarity");
        }

        void Record(NotebookSpread spread = NotebookSpread.School)
        {
            chapter.Mark(spread);
            chapter.SaveCheckpoint();
        }

        public bool Available(SchoolPoint point)
        {
            if (acting || UIOverlayGate.IsLocked(chapter.overlay) || !Has("BridgeCrossed") || !Has("Chapter1Complete") || chapter.IsCalling || (point.echoOnly && !Echo)) return false;
            if (!string.IsNullOrEmpty(point.loreId) && chapter.state.HasLoreFlag("Lore_" + point.loreId)) return false;
            return point.clue switch
            {
                SchoolClue.Bolt => !Open && Position.z < 65,
                SchoolClue.Notice => !Has("SchoolSwallow"),
                SchoolClue.Reflection => Mathf.Abs(Position.x - reflection.transform.position.x) > .27f && shimmer <= 0,
                SchoolClue.Board => !Has("SchoolClass"),
                SchoolClue.Drawing => !Has("SchoolSignature"),
                SchoolClue.Desk => !Dropped && !PreferBook,
                SchoolClue.Copybook => !Has("SchoolSurname") && PreferBook,
                SchoolClue.FallenToken => Dropped && !Has("SchoolTokenRecovered"),

                SchoolClue.Register => !Confirmed,
                _ => true
            };
        }

        // The echo drawer sits below the desktop. Reveal the real token at its nearest clear edge
        // only after the drawer opens, so a side approach never reaches through the desk.
        Vector3 tokenInDrawer, tokenOnDesk;
        float revealStarted;
        bool revealing;

        internal Vector3 TokenPosition(Vector3 contact)
        {
            var table = desk.transform;
            var edge = table.InverseTransformPoint(contact);
            // Keep the disc clear of the textbook, the ink well and the wooden pencil groove.
            if (Mathf.Abs(edge.x) > .36f)
            {
                edge.x = Mathf.Sign(edge.x) * .42f;
                edge.z = Mathf.Clamp(edge.z, -.20f, .075f);
            }
            else
            {
                edge.x = Mathf.Clamp(edge.x, -.32f, .32f);
                edge.z = edge.z > 0 ? .208f : -.21f;
            }
            edge.y = .734f;
            return table.TransformPoint(edge);
        }

        internal Vector3 RevealToken(Vector3 contact)
        {
            tokenInDrawer = metalTag.transform.localPosition;
            tokenOnDesk = contact;
            revealStarted = Time.time;
            revealing = true;
            return tokenOnDesk + Vector3.up * .015f;
        }

        void UpdateToken()
        {
            bool taken = Has("SchoolTokenRecovered");
            if (revealing && (!chapter.sensor.IsApproaching || !Echo || taken))
            {
                revealing = false;
                if (!taken) metalTag.transform.localPosition = tokenInDrawer;
                metalTag.transform.localScale = Vector3.one;
            }
            var end = taken || revealing ? Vector3.back * .24f : Vector3.zero;
            drawer.localPosition = Vector3.MoveTowards(drawer.localPosition, end, Time.deltaTime * .82f);
            if (!revealing) return;

            float phase = Mathf.InverseLerp(.25f, .49f, Time.time - revealStarted);
            if (phase >= .5f) metalTag.transform.position = tokenOnDesk;
            metalTag.transform.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, Mathf.Abs(phase * 2f - 1f));
        }

        // Desk and Register are hold-E gestures owned by SchoolChapter.Actions.cs; only FallenToken is an instant pickup.
        internal bool IsPickup(SchoolClue clue) => false;

        public string Prompt(SchoolPoint p) => p.clue switch
        {
            SchoolClue.Desk => "Держать E · вытянуть ящик",
            SchoolClue.Copybook => "Держать E · разгладить угол тетради",
            SchoolClue.FallenToken => "Поднять жетон",
            SchoolClue.Drawing => "Шаг вбок · совместить берега  /  держать E",
            SchoolClue.Board => "Держать E · провести губкой",
            SchoolClue.Register => CanRestore ? "Держать E · совместить строку" : "Осмотреть пустую строку",
            SchoolClue.Notice => "Держать E · приподнять лист",
            SchoolClue.Bolt => !Echo ? "Потянуть калитку" : CanOpen ? "Держать E · сдвинуть засов" : "Осмотреть крепление",
            _ => p.prompt
        };

        public void Inspect(SchoolPoint p)
        {
            if (!p || p.school != this || !p.isActiveAndEnabled || !Available(p) || !chapter.mover.IsGrounded ||
                !chapter.sensor.WithinReach(p.GetComponent<Collider>(), p.transform)) return;
            if (!string.IsNullOrEmpty(p.loreId))
            {
                if (p.clue == SchoolClue.Reflection) shimmer = 1.6f;
                else Local(p.transform, p.clue switch
                {
                    SchoolClue.Bike => pickup, SchoolClue.Pencil => pencil,
                    SchoolClue.Mitten => VeilAudio.Gear, _ => paper
                }, .33f);
                if (p.clue != SchoolClue.Reflection) StartCoroutine(ExamineProp(p));
                Say(p.caption, p.observation, 4.2f);
                chapter.state.SetLoreFlag("Lore_" + p.loreId);
                Record(NotebookSpread.SchoolNotes);
                return;
            }
            switch (p.clue)
            {
                case SchoolClue.Graduates:
                    Bark("Даниэль", "С краю — мы с Норой. А я и забыл, как она коротко стриглась.");
                    return;
                case SchoolClue.FallenToken:
                    if (!chapter.inventory.HasItem(token)) chapter.inventory.AddItem(token);
                    Set("SchoolTokenRecovered");
                    Sound(pickup);
                    Say("Даниэль", "Лагерь… Элис. Почему он здесь?");
                    break;
                case SchoolClue.Register when !CanRestore:
                    Bark("Даниэль", Missing(), 4);
                    return;
                case SchoolClue.Bolt when !CanOpen || !Echo:
                    rattle = .38f;
                    Local(p.transform, wood, .65f);
                    if (Confirmed && !Has("CampDestinationKnown"))
                    {
                        chapter.ShowBanner("Нора ещё на связи…");
                        return;
                    }
                    Bark("Даниэль", !Confirmed ? "Я ещё не понял, чьё место пустует." :
                        !Has("SchoolSwallow") ? "Такая птица есть на доске у заднего крыльца." :
                        "Здесь что-то держит створку. Взгляну через отголосок.");
                    return;
                default:
                    BeginAction(p);
                    return;
            }
            Record();
            UpdateEcho(Echo);
        }

        void UpdateEcho(bool active)
        {
            held = active;
            metalTag.SetActive(!Has("SchoolTokenRecovered"));
            line.SetActive(Confirmed);
            reflection.SetActive(active && shimmer <= 0);
            children.SetActive(active && Open);
            adult.SetActive(!active && Open);
        }

        internal string Goal()
        {
            if (Has("Chapter4Active") && Position.x > 130) return "Глава IV · Лагерь у озера";
            if (Position.x < 31.4f) return Open ? "Тропа к лагерю — за школой" : Has("BridgeCrossed") ? "Школа — за ручьём" : "Школа за ручьём. Мост я помню целым · Q";
            if (Position.x < 55) return "Вверх по склону. Школа там";
            if (Open) return Position.z < 65 ? "Калитка открыта. Дальше — лес" : "По тропе, следом за ними";
            if (Confirmed)
            {
                if (!Has("CampDestinationKnown")) return "Выслушать Нору по рации";
                return Has("SchoolSwallow") ? "Ласточка на северной калитке · Q + E" : "Ласточка у заднего крыльца. Так мы метили дорогу · Q";
            }
            if (!Has("SchoolEntered")) return "Дверь школы не заперта";
            if (Dropped && !Has("SchoolTokenRecovered")) return "Что-то выпало у последней парты";
            if (!CanRestore) return "Её следы — в классе. Сверить с журналом · Tab";
            return "Пятнадцатая строка в журнале пуста · Q + E";
        }

        void Update()
        {
            MixSchoolSound();
            if (Time.timeScale <= 0 || MainMenuSession.IsMenuBlockingGameplay)
            {
                acting = null;
                progress = aligned = 0;
                return;
            }
            var p = Position;
            if (!Has("BridgeCrossed"))
            {

                return;
            }
            if (held != Echo && Has("Chapter1Complete")) UpdateEcho(Echo);
            if (gateTime > 0)
            {
                gateTime = Mathf.Max(0, gateTime - Time.deltaTime / 1.23f);
                gate.localRotation = Quaternion.Euler(0, Mathf.SmoothStep(-94, 0, gateTime), 0);
            }
            if (!Has("Chapter1Complete"))
            {

                return;
            }
            chains.volume = (Inside(p) ? .035f : .21f) * SettingsManager.Current.sfxVolume * (Speaking ? .34f : 1);
            TickActions();
            if (UIOverlayGate.IsLocked(chapter.overlay) || chapter.IsNoteOpen || chapter.IsNotebookOpen) return;
            if (p.x > 55 && Set("SchoolYard"))
            {
                Local(swing, squeak, .35f);
                Say("Нора  ·  рация", "Вот здесь ты мне разбил нос мячом. Прости, я почему-то только сейчас вспомнила.", 5f, cue: "NoraYard");
                Say("Даниэль", "А ты потом неделю со мной не разговаривала.");
                Record();
            }
            if (p.x is > 56 and < 69 && p.z is > 26 and < 38 && !Has("SchoolWindow") && WindowVisible() && Set("SchoolWindow")) windowTime = 1.45f;
            if (windowTime > 0)
            {
                windowTime -= Time.deltaTime;
                windowChild.SetActive(windowTime > 0);
                windowChild.transform.position = windowOrigin + Vector3.right * Mathf.SmoothStep(0,.82f,1-windowTime);
            }
            if (Inside(p) && Set("SchoolEntered")) Record();
            if (Echo && reveal >= 1 && !heardAlice && Vector3.Distance(p, desk.transform.position) < 3.4f)
            {
                whisperPending = true;
            }
            echoTime = Mathf.MoveTowards(echoTime, Echo ? 1 : 0, Time.deltaTime * 3);
            deskLight.intensity = 1.17f + echoTime * (.36f + .1f * Mathf.Sin(Time.time * 4));
            if (shimmer > 0)
            {
                shimmer = Mathf.Max(0, shimmer - Time.deltaTime);
                var young = reflection.transform.GetChild(1);
                young.localRotation = Quaternion.Euler(0, 49 * Mathf.Clamp01((1.6f - shimmer) * 3), 0);
                reflection.transform.localScale = new Vector3(1, Mathf.Clamp01((shimmer - .8f) * 2), 1);
                if (shimmer == 0)
                {
                    young.localRotation = Quaternion.identity;
                    reflection.transform.localScale = Vector3.one;
                }
                reflection.SetActive(Echo && (shimmer > .8f || shimmer == 0));
            }
            Dialogue();
            if (Open && !pendingClarity && !Has("SchoolClarity") &&
                ((p.z > 65.5f && p.z < 73 && Mathf.Abs(p.x-71)<5) || sawPair && !Echo)) Clarity();
            if (Open && p.z > 66 && p.z < 73 && Mathf.Abs(p.x-71)<4 && Set("SchoolTrail")) chapter.SaveCheckpoint();
            if (Open && Has("SchoolTrail") && p.x > 131 && p.z is > 85 and < 96 && Set("Chapter4Active"))
            {
                Set("Chapter3Complete");
                chapter.Score("Transition");
                Record();
                Say("Глава IV  ·  День исчезновения", "Лагерь у северного озера.");
            }

        }
    }
}
