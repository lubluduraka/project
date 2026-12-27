using System;
using System.IO;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Veil.Darkroom
{
    [DefaultExecutionOrder(-80)]
    public sealed class DarkroomPuzzle : MonoBehaviour
    {
        public InteractionSensor sensor;
        public MemoryFlashController echo;
        public VeilFilm film;
        public AudioSource effects;
        public AudioClip click, paper, wood, tap;
        [Header("Room")]
        public GameObject studioDoors, whiteLight, lampOn, lens, lightStrip, loaded, exposed, wet, souvenir;
        public Transform dial;
        public GameObject[] selects, rejects;
        public Renderer projection, bath, hanging;
        public Material[] photos;
        public Material split;
        public bool Crossing { get; set; }
        public DarkroomRoll Roll { get; private set; } = new();
        public bool Echo => echo.IsEchoActive;
        public bool Book { get; private set; }
        public bool Paused { get; private set; }
        public bool Backlight { get; private set; }
        public string Caption => Time.time < captionUntil ? caption : "";
        public bool Exposing => shutterTime > 0;
        public int Layer => Roll.print == 2 && Echo ? 3 : Roll.print - 1;
        public static string FileName => Path.Combine(Application.persistentDataPath, "Prototypes",
            Application.isBatchMode ? "ZG03-playcheck.json" : "ZG03-Darkroom.json");
        public Action ReturnToCamp { get; set; }
        string SlotPath => ReturnToCamp == null ? FileName : Path.ChangeExtension(FileName, "camp.json");
        const float ShutterDelay = .55f;
        float shutterTime, captionUntil, priorScale;
        string caption;
        int hint;
        MaterialPropertyBlock density;
        void Awake() => density = new MaterialPropertyBlock();
        static readonly string[] Labels = { "А", "Б", "В" };
        public static int Number(Station s) => (int)s - (int)Station.FilmA + 1;
        public static string Label(int n) => n > 0 ? Labels[n-1] : "—";
        public bool Locked => Crossing || Paused || Book || UIOverlayGate.IsLocked(echo.overlay) || Time.timeScale <= 0;

        System.Collections.IEnumerator Start()
        {
            Refresh();
            if (ReturnToCamp != null) yield break;
            // Ignore the editor's initial mouse warp when the Game view gains focus.
            var follow = film.GetComponent<SimpleFollowCamera>();
            float sensitivity = follow.mouseSensitivity;
            follow.mouseSensitivity = 0;
            yield return new WaitForSecondsRealtime(.18f);
            follow.mouseSensitivity = sensitivity;
        }

        public bool Available(Station s)
        {
            if (!isActiveAndEnabled || Locked || Exposing) return false;
            if (s == Station.Exit) return ReturnToCamp != null;
            if (s == Station.Reference || s == Station.Lamp) return true;
            if (s == Station.Tray) return Roll.stage != PrintStage.Developing;
            return Roll.stage == PrintStage.Empty;
        }

        public string Prompt(Station s)
        {
            switch (s)
            {
                case Station.Exit: return "Выйти в лагерь";
                case Station.Reference: return Roll.closed ? "Включить белый свет" : "Изучить рисунок и погасить свет";
                case Station.Lamp: return Roll.safeLight ? "Выключить фонарь" : "Включить красный фонарь";
                case Station.Ring: return "Повернуть кольцо";
                case Station.Frame: return "Экспонировать бумагу";
                case Station.Tray:
                    if (Roll.stage == PrintStage.Empty) return "Осмотреть ванночку";
                    if (Roll.stage == PrintStage.Exposed) return "Опустить бумагу в раствор";
                    if (Roll.stage == PrintStage.Collected) return "Рассмотреть сохранённый снимок";
                    if (Roll.print != 2) return "Повесить на просушку и сменить кадр";
                    return Echo ? "Рассмотреть руку" : Roll.inspected ? "Забрать фотографию" : "Рассмотреть отпечаток";
                default: return "Вставить негатив  " + Label(Number(s));
            }
        }

        public void Use(Station s)
        {
            if (!Available(s)) return;
            switch (s)
            {
                case Station.Exit:
                    ReturnToCamp();
                    break;
                case Station.Reference:
                    Roll.remembered = true;
                    Roll.closed = !Roll.closed;
                    Say(Roll.closed ? "Две стойки. На левой скол. Рисунок в блокноте [Tab]." : "Белый свет засветит бумагу.", click);
                    break;
                case Station.Lamp:
                    Roll.safeLight = !Roll.safeLight;
                    Say(Roll.safeLight ? "[Щелчок] Горит безопасный фонарь." : "Фонарь погас.", click);
                    break;
                case Station.Ring:
                    if (Roll.negative == 0) Say("Сначала нужна плёнка со светового столика.");
                    else if (!Echo) Say("В оправе нет линзы. Попробую Отголосок.");
                    else
                    {
                        Roll.focus = Roll.focus % 5 + 1;
                        Say(Roll.focus == 4 ? "Два контура стали одним." : "Контуры расходятся.", tap, 1.6f);
                    }
                    break;
                case Station.Frame:
                    if (!Roll.closed) Say("Нужно погасить белую лампу у рисунка.");
                    else if (!Roll.safeLight) Say("Не вижу меток. Нужен красный фонарь.");
                    else if (Roll.negative == 0) Say("Держатель пуст. Нужен негатив.");
                    else if (!Echo) Say("Без линзы не получится. Нужен Отголосок.");
                    else if (Roll.focus != 4) Say("Двоится. Поверну кольцо слева от рамки.");
                    else { shutterTime = ShutterDelay; Say("Не терять линзу до щелчка…"); }
                    break;
                case Station.Tray:
                    if (Roll.StartBath()) Say("Бумага темнеет…", paper);
                    else if (Roll.stage == PrintStage.Empty) Say("Сначала надо засветить бумагу под увеличителем.");
                    else if (Roll.stage == PrintStage.Collected) OpenOverlay(true);
                    else if (Roll.print != 2)
                    {
                        rejects[Roll.print == 1 ? 0 : 1].SetActive(true);
                        Roll.Discard();
                        Say("Снимок на верёвке. Попробую другой негатив.", paper);
                    }
                    else if (Roll.Inspect(Echo)) Say("Рука Элис… Отпущу Отголосок и заберу снимок.", tap, 5);
                    else if (Roll.Take(Echo)) Say("Фотография в блокноте.  Tab  ·  Открыть", paper, 6);
                    else Say("В середине столько места. Посмотрю через Отголосок.");
                    break;
                default:
                    Roll.negative = Number(s);
                    Say("В держателе — негатив «" + Label(Roll.negative) + "».", paper);
                    break;
            }
            Refresh();
        }

        void Say(string text, AudioClip sound = null, float seconds = 3.6f)
        {
            caption = text;
            captionUntil = Time.time + seconds;
            if (sound) effects.PlayOneShot(sound, .52f);
        }

        void Hint()
        {
            if (Roll.stage == PrintStage.Collected) Say("Открою блокнот. На свету у снимка есть второй слой.");
            else if (Roll.stage == PrintStage.Exposed) Say("Бумагу — в ванночку справа.");
            else if (Roll.stage == PrintStage.Ready && Roll.print == 2)
                Say(Roll.inspected ? "Заберу его без Отголоска." : "На мокрой бумаге между ними осталось место. Попробую Q.");
            else if (!Roll.remembered) Say("На стене слева висит рисунок.");
            else if (Roll.negative != 2) Say(hint++ == 0 ? "Сравню плёнку с зарисовкой в блокноте." : "У навеса две стойки. На левой скол.");
            else Say(!Roll.closed ? "Над рисунком горит белая лампа." : !Roll.safeLight ? "Выключатель справа от рисунка." :
                !Echo ? "В Отголоске здесь была линза." : Roll.focus != 4 ? "Кольцо сведёт два контура." : "Нажму на рамку под линзой.");
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (Book || Paused)
            {
                if (keys == null || !UIOverlayGate.IsTopOwner(echo.overlay, this)) return;
                if (keys.escapeKey.wasPressedThisFrame || (Book && keys.tabKey.wasPressedThisFrame)) CloseOverlay();
                else if (Book && keys.spaceKey.wasPressedThisFrame) Backlight = !Backlight;
                return;
            }
            if (Locked) return;
            if (keys != null)
            {
                if (keys.escapeKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame)
                {
                    OpenOverlay(!keys.escapeKey.wasPressedThisFrame);
                    return;
                }
                if (keys.f9Key.wasPressedThisFrame) { Load(); return; }
                if (keys.f5Key.wasPressedThisFrame) Save();
                if (keys.hKey.wasPressedThisFrame && !Exposing && Roll.stage != PrintStage.Developing) Hint();
                if (keys.tKey.wasPressedThisFrame && !Exposing)
                {
                    echo.SetEchoInputMode(echo.inputMode == EchoInputMode.Hold ? EchoInputMode.Toggle : EchoInputMode.Hold);
                    Say(echo.inputMode == EchoInputMode.Hold ? "Q  ·  Удерживать" : "Q  ·  Переключать");
                }
            }
            if (Exposing)
            {
                shutterTime -= Time.deltaTime;
                if (!Echo) CancelExposure();
                else if (!Exposing && Roll.Expose(Echo)) Say("[Щелчок] Бумага готова. Теперь в ванночку.", click);
            }
            if (Roll.stage == PrintStage.Developing)
            {
                Roll.Advance(Time.deltaTime);
                if (Roll.stage == PrintStage.Ready) Say(Roll.print == 1 ? "Только одна стойка. Не тот кадр." :
                    Roll.print == 3 ? "Здесь нет навеса. Это другое место." : "Между детьми — пустое место…", tap);
            }
            Refresh();
        }

        void CancelExposure()
        {
            shutterTime = 0;
            Say("Линза исчезла до щелчка. Бумага цела.");
        }

        void OpenOverlay(bool book)
        {
            if (!UIOverlayGate.Acquire(echo.overlay, this)) return;
            if (Exposing) CancelExposure();
            echo.SetEchoActiveOverride(false);
            Book = book;
            Paused = !book;
            Backlight = false;
            priorScale = Time.timeScale;
            Time.timeScale = 0;
            Refresh();
        }

        void CloseOverlay()
        {
            if (!Book && !Paused) return;
            Book = Paused = false;
            Time.timeScale = priorScale;
            UIOverlayGate.Release(echo.overlay, this);
        }

        void OnDisable() => CloseOverlay();

        public void Refresh()
        {
            whiteLight.SetActive(!Roll.closed);
            lampOn.SetActive(Roll.safeLight);
            lens.SetActive(Echo);
            lightStrip.SetActive(Exposing);
            loaded.SetActive(Roll.negative != 0);
            for (int i = 0; i < selects.Length; i++) selects[i].SetActive(i + 1 == Roll.negative);
            dial.localRotation = Quaternion.Euler(0, 0, (3 - Roll.focus) * 32);
            bool show = Echo && Roll.negative != 0 && Roll.stage == PrintStage.Empty;
            projection.gameObject.SetActive(show);
            if (show)
            {
                int index = Roll.negative - 1;
                projection.sharedMaterial = split;
                density.Clear();
                density.SetTexture("_MainTex", photos[index].mainTexture);
                density.SetFloat("_Separation", .0125f * Mathf.Abs(4 - Roll.focus));
                projection.SetPropertyBlock(density);
            }
            exposed.SetActive(Roll.stage == PrintStage.Exposed);
            wet.SetActive(Roll.stage == PrintStage.Developing || Roll.stage == PrintStage.Ready);
            souvenir.SetActive(Roll.stage == PrintStage.Collected);
            if (wet.activeSelf)
            {
                bool ready = Roll.stage == PrintStage.Ready;
                bath.sharedMaterial = photos[ready ? Layer : Roll.print - 1];
                density.Clear();
                density.SetFloat("_Glow", .17f);
                density.SetColor("_Color", Color.Lerp(new Color(.12f,.1f,.09f),Color.white,Roll.elapsed / DarkroomRoll.Seconds));
                bath.SetPropertyBlock(density);
            }
            if (souvenir.activeSelf) hanging.sharedMaterial = photos[Layer];
            film.SetEffects(echo.EchoBlend, .08f);
        }

        [Serializable] sealed class Slot
        {
            public int version;
            public DarkroomRoll roll;
            public bool first, third;
        }

        void Save()
        {
            try
            {
                string path = SlotPath;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var slot = new Slot { version = 1, roll = Roll, first = rejects[0].activeSelf, third = rejects[1].activeSelf };
                File.WriteAllText(path + ".tmp", JsonUtility.ToJson(slot));
                if (File.Exists(path)) File.Replace(path + ".tmp", path, null);
                else File.Move(path + ".tmp", path);
                Say("Проявочная  ·  Сохранено");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Say("Не удалось записать тестовый файл."); }
        }

        void Load()
        {
            try
            {
                if (!File.Exists(SlotPath)) { Say("Пока нет сохранения. Нажми F5."); return; }
                var slot = JsonUtility.FromJson<Slot>(File.ReadAllText(SlotPath));
                if (slot == null || slot.version != 1 || slot.roll == null || !slot.roll.Valid())
                { Say("Тестовое сохранение повреждено."); return; }
                // Release any pinned target, even on a frame shared by F9 and E.
                UIOverlayGate.Acquire(echo.overlay, this);
                UIOverlayGate.Release(echo.overlay, this);
                echo.SetEchoActiveOverride(false);
                shutterTime = 0;
                Roll = slot.roll;
                Roll.Advance(DarkroomRoll.Seconds);
                rejects[0].SetActive(slot.first);
                rejects[1].SetActive(slot.third);
                Refresh();
                Say("Проявочная  ·  Загружено");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            { Say("Не удалось прочитать тестовый файл."); }
        }
    }
}
