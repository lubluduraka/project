using System.Collections;
using MistAndEcho.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// The way back. The same road as in the first ten minutes, walked the other way, in the morning.
    /// World origin: the stage only owns the list on the square and the last bench.
    /// </summary>
    public sealed class ReturnStage : StoryStage
    {
        public Transform arrival, stop;
        public GameObject list, photo, stand;
        [Tooltip("The envelope on the bench. It left with him in chapter one.")]
        public GameObject[] letter;
        public MemoryForm fourth;
        float white = 1, since, fourthSeen;
        bool ending;
        float revealPhoto;
        float card = -1;
        int asked;

        bool Going => chapter && chapter.state.HasStoryFlag("ReturnWalk");
        public override bool Here => Going;
        public override bool Modal => card >= 0 || ending;
        public override bool Sheltered => (P - stop.position).sqrMagnitude < 7;
        public override string Goal() => !Has("ListHung") ? T("Повесить список на площади", "Hang the list on the square") :
            !Has("PhotoHung") ? T("И снимок рядом", "And the photo next to it") :
            Has("EndingComplete") ? "" : T("К остановке. Той же дорогой", "To the bus stop. By the same road");
        public override string Checkpoint() => Has("PhotoHung") ? "square" : "return";
        public override bool Restore(string key, out Vector3 point, out float yaw)
        {
            point = key == "square" ? stand.transform.position + new Vector3(0, 0, -2.4f) : arrival.position;
            yaw = key == "square" ? 180 : arrival.eulerAngles.y;
            return key is "square" or "return";
        }

        protected override void Start()
        {
            base.Start();
            Sync();
            if (Going) white = 0;
        }
        void Sync()
        {
            stand.SetActive(Going);
            SyncLetter();
            list.SetActive(Has("ListHung"));
            photo.SetActive(Has("PhotoHung"));
        }

        internal void SyncLetter()
        {
            bool onBench = !Going && !Has("LetterRead");
            if (chapter.envelope) chapter.envelope.gameObject.SetActive(onBench);
            if (letter != null) foreach (var paper in letter) if (paper) paper.SetActive(onBench);
        }

        internal void Arrive()
        {
            chapter.Carry(arrival.position, arrival.eulerAngles.y);
            white = 1;
            since = 0;
            Sync();
            chapter.Whiteout(0, 3.4f);
            Save();
        }

        protected override bool Open(StoryPoint point) => point.id switch
        {
            "list" => !Has("ListHung") && !Busy,
            "photo" => Has("ListHung") && !Has("PhotoHung") && !Busy,
            "bus" => Has("PhotoHung") && !ending && !Busy,
            _ => false
        };
        protected override void Done(StoryPoint point)
        {
            if (point.id == "list")
            {
                Set("ListHung");
                Sync();
                Fx("Notebook/Paper", .7f);
                Save(NotebookSpread.Cape);
                Play(Line("Пусть висит прямо на площади. На виду у всех, кто когда-нибудь вернётся.", "Let it hang right on the square. Where anyone who ever comes back can read it."));
            }
            else if (point.id == "photo")
            {
                Set("PhotoHung");
                revealPhoto = 5.8f;
                Sync();
                Fx("Notebook/Paper", .7f);
                Save(NotebookSpread.Cape);
                Play(Line("Восстановил снимок из найденных копий. На нём снова двое детей.", "I pieced the photo back together from the copies. There are two kids in it again."));
            }
            else { ending = true; Play(End()); }
        }
        IEnumerator Line(string ru, string en) { yield return Wait(.5f); yield return Say("Даниэль", ru, en, pause: .8f); }

        protected override void Tick()
        {
            if (!Going) return;
            if (ending) chapter.View.Frame(new Vector3(4.6f, 1.72f, -150.2f), new Vector3(-1.1f, 1.42f, -159.4f), 44);
            else if (revealPhoto > 0)
            {
                // The two children deserve a readable frame, not the back of his coat.
                // Walking away cancels the insert; the list and the photograph stay.
                revealPhoto -= Time.deltaTime;
                if (chapter.mover.CurrentHorizontalSpeed > .35f || Echo) revealPhoto = 0;
                else
                {
                    var print = photo.transform.position;
                    chapter.View.Frame(print + new Vector3(.38f,.085f,-.89f), print - Vector3.right*.21f, 42);
                }
            }
            since += Time.deltaTime;
            white = Mathf.MoveTowards(white, 0, Time.deltaTime / 13);
            chapter.Air.Ask(VeilMood.Blend(VeilMood.Morning, VeilMood.White, white * white * .8f), 1);
            if (since > 3.2f && !Has("NoraArchive") && !Busy) { Set("NoraArchive"); Play(Nora()); }
            fourth.wanted = Has("ListHung");
            if (Echo && Has("ListHung") && !S.HasLoreFlag("Lore_L36") && (P - stand.transform.position).sqrMagnitude < 7 && !Busy)
            {
                fourthSeen += Time.deltaTime;
                if (fourthSeen > 1.3f)
                {
                    S.SetLoreFlag("Lore_L36");
                    Thought("Под нашим списком на секунду проступает четвёртая пустая полоска. Имени не разобрать.", "Beneath our list, a fourth blank line flickers for a second. Can't make out any name.");
                    Save(NotebookSpread.Cape);
                }
            }
            // The strip does not stay, not even for someone who looks.
            fourth.presence = fourthSeen > 1.3f ? Mathf.MoveTowards(fourth.presence, 0, Time.deltaTime * .5f) : 1.1f;
            if (!Has("PhotoHung") && P.z < -9 && !Has("ListRemembered") && !Busy)
            {
                Set("ListRemembered");
                Play(Has("ListHung") ? Line("Снимок всё ещё у меня. Одному списку там пусто.", "I still have the photo. The list looks lonely without it.") :
                    Line("Список всё ещё у меня в кармане. Если увезу его с собой — всё повторится.", "The list is still in my pocket. If I take it with me, it all happens again."));
            }
            if (Has("PhotoHung") && !Has("LastRoad") && P.z < -118 && !Busy)
            {
                Set("LastRoad");
                Play(Line("Та же дорога… только утро уже другое.", "Same road… just a different morning."));
            }
        }
        IEnumerator Nora()
        {
            Radio(true);
            yield return Wait(.5f);
            yield return Say("Нора", "Дан, копии уже у внешнего архива. Они приняли все три имени. Теперь это не только в наших головах.",
                "Dan, the copies are with the district archive now. They logged all three names. It's not just in our heads anymore.", Tone.Radio, pause: .9f);
            Radio(false);
            Save();
        }

        // ---- Titles ------------------------------------------------------------------------------
        IEnumerator End()
        {
            // One held frame: the bench, the empty road, two lamps coming out of the morning fog.
            yield return Wait(2.8f);
            FxAt("Horn", stop.position + new Vector3(5, 2, -44), .5f, .92f, 130);
            yield return Wait(1.4f);
            FxAt("Bus", stop.position + new Vector3(5, 1, -30), .8f, 1, 90);
            const float far = 56, near = 25.5f;
            float left = far - near, speed = 6;
            bool white = false;
            while (left > .02f)
            {
                speed = Mathf.Min(6, Mathf.Sqrt(2 * 1.5f * left) + .05f);
                float step = Mathf.Min(left, speed * Time.deltaTime);
                left -= step;
                chapter.ReturnBus(near + left, step);
                if (!white && left < 9) { white = true; chapter.Whiteout(1, 6); }
                yield return null;
            }
            yield return Wait(4.2f);
            Set("EndingComplete");
            Save(NotebookSpread.Cape);
            chapter.Score("Transition");
            UIOverlayGate.Acquire(chapter.overlay, this);
            card = 0;
        }

        static string[] Cards => En ? new[]
        {
            "Where We Were Forgotten", "Alice Lind, 10\nMikkel Holm, 8\nMara West, postal worker", "Nora kept the copies.\nDaniel kept the road.",
            "And everyone who stood in that corridor\nand waited to be read aloud.", "Thank you for reading."
        } : new[]
        {
            "Там, где нас забыли", "Элис Линд, 10 лет\nМиккель Холм, 8 лет\nМара Вест, почтальон", "Копии остались у Норы.\nДорога — у Даниэля.",
            "И все, кто стоял в том коридоре\nи ждал, что их прочтут вслух.", "Спасибо, что прочитали."
        };
        const float Each = 6.2f;
        bool Asks => S.HasLoreFlag("Lore_L18") && S.HasLoreFlag("Lore_L30") && S.HasLoreFlag("Lore_L36");

        protected override void Update()
        {
            base.Update();
            if (card < 0 || MainMenuSession.IsMenuBlockingGameplay) return;
            float before = card;
            var keys = Keyboard.current;
            bool skip = keys != null && (keys.eKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame);
            card += Time.unscaledDeltaTime;
            float end = Cards.Length * Each;
            if (skip && card < end && card % Each > 1) card = (Mathf.Floor(card / Each) + 1) * Each;
            if (card < end) return;
            if (Asks && asked == 0) { asked = 1; Fx("StaticShort", .3f); }
            if (Asks && card < end + 6.5f) return;
            if (before < 0) return;
            card = -1;
            UIOverlayGate.Release(chapter.overlay, this);
            MainMenuSession.SkipMenuOnNextLoad = false;
            Time.timeScale = 1;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        Font hand;
        void OnGUI()
        {
            if (card < 0 || Application.isBatchMode) return;
            if (!hand) hand = Resources.Load<Font>("Notebook/badscript");
            GUI.depth = -10;
            var cards = Cards;
            int index = (int)(card / Each);
            string words;
            float age, stay = Each;
            if (index < cards.Length) { words = cards[index]; age = card - index * Each; }
            else { words = Asks ? T("А меня?", "What about me?") : ""; age = card - cards.Length * Each - 1.4f; stay = 4.6f; }
            float show = Mathf.Clamp01(age * .9f) * Mathf.Clamp01((stay - age) * 1.3f);
            if (show <= 0) return;
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, font = hand, fontSize = Mathf.Clamp(Screen.width / (index == 0 ? 26 : 38), 20, 84), wordWrap = true };
            style.normal.textColor = new Color(.20f, .23f, .33f, show * (index < cards.Length ? .92f : .45f));
            // The pointer rests in the middle of the page: without this the skin repaints the words white.
            style.hover.textColor = style.normal.textColor;
            GUI.Label(new Rect(Screen.width * .1f, Screen.height * .2f, Screen.width * .8f, Screen.height * .55f), words, style);
        }
    }
}
