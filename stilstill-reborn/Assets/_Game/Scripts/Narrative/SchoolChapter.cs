using System.Collections.Generic;
using MistAndEcho.Evidence;
using MistAndEcho.UI;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    // Chapter III is part of the same world as the bridge. All saves use the existing slot.
    public sealed class SchoolChapter : MonoBehaviour
    {
        public ChapterOneController chapter;
        public EvidenceItemSO token, register;
        public GameObject desk, metalTag, classNumber, signature, line, route, bolt, windowChild;
        public GameObject reflection, children, adult;
        public Transform drawer, gate, swing;
        public Light deskLight;
        public AudioClip gateSound, radioNoise, pickup, squeak;

        readonly Queue<(string speaker, string text, float duration)> speech = new();
        AudioSource effects, chains;
        float windowTime, shimmer, echoTime, gateTime;
        bool heardAlice, held, pendingNora, pendingClarity;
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
            if (p.z > 57) return Open ? "trail" : "porch";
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
            "trail" => (new(71, 4.53f, 62.3f), 0),
            "camp" => (new(134, 1.83f, 91), 90),
            _ => (new(4, .14f, 38), 135)
        };

        void Start()
        {
            effects = gameObject.AddComponent<AudioSource>();
            chains = swing.gameObject.AddComponent<AudioSource>();
            chains.spatialBlend = 1;
            chains.rolloffMode = AudioRolloffMode.Linear;
            chains.minDistance = 2;
            chains.maxDistance = 19;
            chains.clip = squeak;
            chains.loop = true;
            chains.volume = 0;
            if (!Application.isBatchMode) chains.Play();
            if (Open) gate.localRotation = Quaternion.Euler(0, -94, 0);
            if (Has("SchoolTokenRecovered")) drawer.localPosition = Vector3.back * .24f;
            if (Confirmed && !Has("CampDestinationKnown")) Nora();
            if (Open && !Has("SchoolClarity")) Clarity();
            UpdateEcho(false);
        }

        void Sound(AudioClip clip)
        {
            if (clip && !Application.isBatchMode) effects.PlayOneShot(clip, .57f * SettingsManager.Current.sfxVolume);
        }

        void Say(string speaker, string text, float duration = 3.6f) => speech.Enqueue((speaker, text, duration));

        void Nora()
        {
            pendingNora = true;
            Say("Нора  ·  рация", "Пятнадцать лет назад вода поднялась за ночь. Вывезли весь посёлок. В списках Элис нет.", 5f);
            Say("Нора  ·  рация", "Но я помню девочку. Она дала мне карандаш. У меня вечно ломался грифель.", 4.4f);
            Say("Даниэль", "Нора, куда она ушла? Скажи мне, куда!", 2.8f);
            Say("Нора  ·  рация", "Я была ребёнком. Я не знаю. Но лагерь был нашим пунктом сбора.", 4.3f);
        }

        void Clarity()
        {
            pendingClarity = true;
            Say("Даниэль", "У меня была сестра.", 3.4f);
            Say("Нора  ·  рация", "Да.", 2.1f);
        }

        void Dialogue()
        {
            if (chapter.dialogueManager.IsDialogueActive || chapter.IsCalling) return;
            if (speech.Count > 0)
            {
                var next = speech.Dequeue();
                if (next.speaker.StartsWith("Нора")) Sound(radioNoise);
                chapter.dialogueManager.ShowTransientSubtitle(next.text, next.speaker, next.duration);
                return;
            }
            if (pendingNora)
            {
                pendingNora = false;
                Set("CampDestinationKnown");
                Record();
            }
            if (pendingClarity)
            {
                pendingClarity = false;
                Set("SchoolClarity");
                Record();
            }
        }

        void Record(NotebookSpread spread = NotebookSpread.School)
        {
            chapter.Mark(spread);
            chapter.SaveCheckpoint();
        }

        public bool Available(SchoolPoint point)
        {
            if (!Has("BridgeCrossed") || !Has("Chapter1Complete") || chapter.IsCalling || (point.echoOnly && !Echo)) return false;
            if (!string.IsNullOrEmpty(point.loreId) && chapter.state.HasLoreFlag("Lore_" + point.loreId)) return false;
            return point.clue switch
            {
                SchoolClue.Bolt => !Open && Position.z < 65,
                SchoolClue.Notice => !Has("SchoolSwallow"),
                SchoolClue.Reflection => Mathf.Abs(Position.x - reflection.transform.position.x) > .27f && shimmer <= 0,
                SchoolClue.Board => !Has("SchoolClass"),
                SchoolClue.Drawing => !Has("SchoolSignature"),
                SchoolClue.Desk => !Has("SchoolSurname") || !Has("SchoolTokenRecovered"),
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

        internal bool IsPickup(SchoolClue clue) => clue switch
        {
            SchoolClue.Desk => !Has("SchoolTokenRecovered"),
            SchoolClue.Register => CanRestore && !Confirmed,
            _ => false
        };

        public string Prompt(SchoolPoint p) => p.clue switch
        {
            SchoolClue.Desk when Has("SchoolTokenRecovered") => "Прочитать фамилию на тетради",
            SchoolClue.Register when !CanRestore => "Осмотреть пустую строку",
            SchoolClue.Bolt when !CanOpen => "Осмотреть засов",
            _ => p.prompt
        };

        public void Inspect(SchoolPoint p)
        {
            if (!Available(p)) return;
            if (!string.IsNullOrEmpty(p.loreId))
            {
                if (p.clue == SchoolClue.Reflection) shimmer = 1.6f;
                Say(p.caption, p.observation, 4.2f);
                chapter.state.SetLoreFlag("Lore_" + p.loreId);
                Record(NotebookSpread.SchoolNotes);
                return;
            }
            switch (p.clue)
            {
                case SchoolClue.Graduates:
                    Say("Даниэль", "С краю — мы с Норой. А я и забыл, как она коротко стриглась.");
                    return;
                case SchoolClue.Desk:
                    if (!Has("SchoolTokenRecovered"))
                    {
                        chapter.inventory.AddItem(token);
                        Set("SchoolTokenRecovered");
                        Sound(pickup);
                        Say("Даниэль", "Металлический жетон. На обороте выбито: «Лагерь. Элис». А на парте — тетрадь…");
                    }
                    else
                    {
                        Set("SchoolSurname");
                        Say("Даниэль", "На тетради наша фамилия. Линд.");
                    }
                    break;
                case SchoolClue.Board:
                    Set("SchoolClass");
                    Say("Даниэль", "Четвёртый «Б». Четырнадцать мест. А в задаче — пятнадцать.");
                    break;
                case SchoolClue.Drawing:
                    Set("SchoolSignature");
                    Say("Даниэль", "Рисунок озера подписан: «Элис». Почерк как на письме.");
                    break;
                case SchoolClue.Register:
                    if (!CanRestore)
                    {
                        Say("Даниэль", "Пятнадцатая строка стёрта. Нужны жетон, фамилия с тетради, класс с доски и подпись с рисунка.", 5f);
                        return;
                    }
                    chapter.inventory.AddItem(register);
                    Set("AliceConfirmed");
                    chapter.state.Solve("Q4_SchoolRegister");
                    Say("Классный журнал", "Элис Линд, 10 лет, эвакуация — не подтверждена.", 4.6f);
                    Nora();
                    break;
                case SchoolClue.Notice:
                    Set("SchoolSwallow");
                    Say("Сбор у озера", "К лагерю — через северную калитку. Идите по меткам ласточки.");
                    break;
                case SchoolClue.Bolt:
                    if (!CanOpen)
                    {
                        Say("Даниэль", !Confirmed ? "Сначала нужно выяснить, чьё место пустует." : !Has("CampDestinationKnown") ? "Нора ещё на связи…" : "Ласточка. У заднего крыльца есть доска объявлений.");
                        return;
                    }
                    Set("SchoolGateOpen");
                    chapter.state.Solve("Q5_SchoolGate");
                    gateTime = 1;
                    Sound(gateSound);
                    Clarity();
                    break;
            }
            Record();
            UpdateEcho(Echo);
        }

        void UpdateEcho(bool active)
        {
            held = active;
            desk.SetActive(active);
            metalTag.SetActive(!Has("SchoolTokenRecovered"));
            classNumber.SetActive(active);
            signature.SetActive(active);
            line.SetActive(Confirmed || (active && CanRestore));
            route.SetActive(active);
            bolt.SetActive(active && !Open);
            reflection.SetActive(active && shimmer <= 0);
            children.SetActive(active && Confirmed);
            adult.SetActive(!active && Confirmed);
        }

        string Goal()
        {
            if (Has("Chapter4Active") && Position.x > 130) return "Глава IV · Лагерь у озера";
            if (Position.x < 55) return "За мостом — вверх по тропе к школе";
            if (Open) return "За калиткой — по лесной тропе к лагерю";
            if (Confirmed)
            {
                if (!Has("CampDestinationKnown")) return "Выслушать Нору по рации";
                return Has("SchoolSwallow") ? "Ласточка на северной калитке · Q + E" : "У заднего крыльца — доска с ласточкой · Q";
            }
            if (!Has("SchoolEntered")) return "Глава III · Пустое место — войти в школу";
            if (!Has("SchoolTokenRecovered")) return "В классе четырнадцать парт. Найти след пятнадцатой · Q";
            if (!Has("SchoolSurname")) return "Прочитать фамилию на тетради у парты · Q";
            if (!Has("SchoolClass")) return "Найти номер класса на доске · Q";
            if (!Has("SchoolSignature")) return "Найти подпись на рисунке в южном коридоре · Q";
            return "Восстановить строку журнала в учительской · Q + E";
        }

        void Update()
        {
            if (Time.timeScale <= 0 || MainMenuSession.IsMenuBlockingGameplay) return;
            var p = Position;
            if (!Has("BridgeCrossed"))
            {
                if (Has("Chapter1Complete") && p.x > 9 && p.z is > 24 and < 39)
                    chapter.currentObjective = "Перейти ручей по мосту к школе · Q";
                return;
            }
            if (held != Echo && Has("Chapter1Complete")) UpdateEcho(Echo);
            if (gateTime > 0)
            {
                gateTime = Mathf.Max(0, gateTime - Time.deltaTime / 1.23f);
                gate.localRotation = Quaternion.Euler(0, Mathf.SmoothStep(-94, 0, gateTime), 0);
            }
            if (revealing || (!Has("SchoolTokenRecovered") && drawer.localPosition != Vector3.zero)) UpdateToken();
            if (!Has("Chapter1Complete"))
            {
                if (!chapter.IsCalling && !Has("RadioPowered"))
                    chapter.currentObjective = p.x > 32 ? "Вернуться через мост и связаться с Норой дома" : "Вернуться в дом к рации";
                return;
            }
            chains.volume = (Inside(p) ? .035f : .27f) * SettingsManager.Current.sfxVolume;
            if (chapter.IsNoteOpen || chapter.IsNotebookOpen) return;
            if (p.x > 55 && Set("SchoolYard"))
            {
                Sound(gateSound);
                Say("Нора  ·  рация", "Вот здесь ты мне разбил нос мячом. Прости, я почему-то только сейчас вспомнила.", 5f);
                Record();
            }
            if (p.x is > 59 and < 68 && p.z is > 28 and < 38 && Set("SchoolWindow")) windowTime = .91f;
            if (windowTime > 0)
            {
                windowTime -= Time.deltaTime;
                windowChild.SetActive(windowTime > 0);
            }
            if (Inside(p) && Set("SchoolEntered")) Record();
            if (Echo && !heardAlice && Vector3.Distance(p, desk.transform.position) < 3.4f)
            {
                heardAlice = true;
                Say("Элис", "Дан, обещай, что не забудешь.");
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
            if (Open && p.z > 70 && Set("SchoolTrail")) chapter.SaveCheckpoint();
            if (Open && Has("SchoolTrail") && p.x > 131 && p.z is > 85 and < 96 && Set("Chapter4Active"))
            {
                Set("Chapter3Complete");
                Record();
                Say("Глава IV  ·  День исчезновения", "Лагерь у северного озера.");
            }
            chapter.currentObjective = Goal();
        }
    }
}
