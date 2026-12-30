using System.Collections;
using MistAndEcho.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MistAndEcho.Narrative
{
    public sealed partial class CapeStage
    {
        static readonly string[] Written = { "Элис Линд, 10 лет", "Миккель Холм, 8 лет", "Мара Вест, почтальон" };
        static readonly float[] Width = { .69f, .77f, .79f };
        static readonly Color Pencil = new(1, .95f, .82f);
        bool writing, leading;
        int line { get => S.nameLine; set => S.nameLine = value; }
        int letters { get => S.nameLetters; set => S.nameLetters = value; }
        float between, held, board, seen, hint;
        readonly Mesh[] sheets = new Mesh[3];
        AudioSource scratch;

        void PrepareNames()
        {
            line = Has("NamesWritten") ? Written.Length : Mathf.Clamp(line, 0, Written.Length);
            letters = line < Written.Length ? Mathf.Clamp(letters, 0, Written[line].Length - 1) : 0;
            for (int i = 0; i < 3; i++)
            {
                var filter = names[i].GetComponent<MeshFilter>();
                sheets[i] = Instantiate(filter.sharedMesh);
                filter.sharedMesh = sheets[i];
                Reveal(i, i < line ? 1 : i == line && letters > 0 ? LetterShare() : 0);
            }
            scratch = Channel("Pencil", "SFX", 0);
        }

        /// <summary>Uncovers the strip from the left, exactly as far as the hand has got.</summary>
        void Reveal(int name, float share)
        {
            names[name].gameObject.SetActive(share > 0);
            if (share <= 0) return;
            sheets[name].vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(share - .5f, -.5f), new Vector3(-.5f, .5f), new Vector3(share - .5f, .5f) };
            sheets[name].uv = new[] { new Vector2(0, 0), new Vector2(share, 0), new Vector2(0, 1), new Vector2(share, 1) };
        }

        void SyncShelter()
        {
            for (int i = 0; i < 3; i++) gifts[i].SetActive(i < line);
            birdNote.SetActive(Has("NoteTied"));
            rope.SetActive(!Has("CapeRope"));
        }

        // ---- Q11: any key is the next letter -----------------------------------------------------
        void BeginWriting()
        {
            if (!UIOverlayGate.Acquire(chapter.overlay, this)) return;
            writing = true;
            held = 0;
            between = .9f;
            hint = 0;
            chapter.mover.ResetVelocity();
        }
        void EndWriting()
        {
            writing = false;
            UIOverlayGate.Release(chapter.overlay, this);
        }
        protected override void OnDisable()
        {
            base.OnDisable();
            Shader.SetGlobalVector("_QuayWake", Vector4.zero);
            Shader.SetGlobalVector("_VeilLantern", Vector4.zero);
            if (writing) EndWriting();
        }

        void OnDestroy()
        {
            foreach (var sheet in sheets) if (sheet) Destroy(sheet);
        }

        float LetterShare() => letters >= Written[line].Length ? 1 : .035f + (Width[line] - .035f) * letters / Written[line].Length;

        void TickWriting()
        {
            if (Time.timeScale <= 0 || MainMenuSession.IsMenuBlockingGameplay) return;
            Vector3 look = shelter.TransformPoint(1.55f, 1.46f - .05f * line, .06f);
            chapter.View.Frame(shelter.TransformPoint(.06f, 1.58f, .14f), look, 44);
            // The candle is lit by hand before the first letter.
            flame.SetActive(true);
            shelterLight.enabled = true;
            shelterLight.intensity = Mathf.MoveTowards(shelterLight.intensity, 1.5f + .2f * Mathf.PerlinNoise(Time.time * 4, 7), Time.deltaTime * 1.2f);
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.escapeKey.wasPressedThisFrame) { EndWriting(); return; }
            hint += Time.deltaTime;
            between -= Time.deltaTime;
            if (between > 0) return;
            if (line >= 3)
            {
                Set("NamesWritten");
                S.Solve("Q11_Names");
                EndWriting();
                Save(NotebookSpread.Cape);
                return;
            }
            bool down = false, press = false;
            foreach (var key in keys.allKeys)
                if (key != null && key != keys.f5Key && key != keys.f9Key && key != keys.tabKey)
                {
                    press |= key.wasPressedThisFrame;
                    down |= key.isPressed;
                }
            if (Mouse.current != null) { press |= Mouse.current.leftButton.wasPressedThisFrame; down |= Mouse.current.leftButton.isPressed; }
            held = down ? held + Time.deltaTime : 0;
            if (!press && !(held > .42f)) return;
            if (held > .42f) held = .42f - .13f;
            string words = Written[line];
            letters++;
            while (letters < words.Length && words[letters - 1] == ' ') letters++;
            Reveal(line, LetterShare());
            var clip = Resources.Load<AudioClip>("Stage/Writing");
            scratch.clip = clip;
            scratch.pitch = Random.Range(.92f, 1.1f);
            scratch.volume = SettingsManager.Current.sfxVolume * .5f;
            scratch.time = Random.Range(0, Mathf.Max(0, clip.length - .5f));
            scratch.Play();
            scratch.SetScheduledEndTime(AudioSettings.dspTime + .17f);
            if (letters < words.Length) return;
            // The line is finished: what was carried here is put down beside it.
            gifts[line].SetActive(true);
            FxAt("Wood", gifts[line].transform.position, .4f, 1.3f);
            line++;
            letters = 0;
            between = line < 3 ? 1.1f : 2.2f;
        }

        void OnGUI()
        {
            if (!writing || Application.isBatchMode || MainMenuSession.IsMenuBlockingGameplay) return;
            float show = Mathf.Clamp01((hint - .9f) * 1.4f) * (line == 0 && letters < 6 ? 1 : 0);
            if (show <= 0) return;
            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Clamp(Screen.width / 70, 14, 28), font = Resources.Load<Font>("Notebook/badscript")
            };
            style.normal.textColor = style.hover.textColor = new Color(Pencil.r, Pencil.g, Pencil.b, show);
            GUI.Label(new Rect(0, Screen.height * .86f, Screen.width, style.fontSize * 2), T("Писать — любые клавиши", "Any keys to write"), style);
        }

        // ---- The meeting -------------------------------------------------------------------------
        void Shelter()
        {
            bool open = Has("FinalAnchorsFixed"), inside = InShelter, done = Has("NamesPreserved");
            if (open && inside && Set("ShelterSeen"))
            {
                Save(NotebookSpread.Cape);
                Play(Enter());
            }
            bool people = Has("NamesWritten") && !done;
            foreach (var form in ghostNames) form.wanted = open && !Has("NamesWritten");
            aliceSit.wanted = people && !Has("AliceMet") || people && !leading && !Has("AliceFaded");
            mikkel.wanted = mara.wanted = people;
            aliceLead.wanted = leading && !Has("AliceFaded");
            bool stays = Has("AliceFaded") && !done;
            aliceStand.wanted = stays;
            // The candle belongs to the echo until the names do.
            float glow = Mathf.Max(Has("NamesWritten") ? .75f : 0, open ? chapter.echoController.EchoBlend : 0) * (done ? .35f : 1);
            shelterLight.intensity = Mathf.MoveTowards(shelterLight.intensity, 1.5f * glow * (.92f + .16f * Mathf.PerlinNoise(Time.time * 4, 7)), Time.deltaTime * 2);
            shelterLight.enabled = shelterLight.intensity > .01f;
            flame.SetActive(glow > .05f);

            if (inside && Echo && Has("ShelterSeen") && !Has("NamesSeen") && !Busy)
            {
                seen += Time.deltaTime;
                if (seen > 1.5f && Set("NamesSeen"))
                {
                    Thought("Три строки. Их держит только отголосок… Вписать надо наяву.", "Three lines. Only the echo is holding them… They have to be written awake.");
                    Save();
                }
            }
            if (inside && Echo && Has("NamesWritten") && !Has("AliceMet") && !Busy) Play(Meet());
            if (meeting && Echo && inside && chapter.mover.CurrentHorizontalSpeed < .3f)
                chapter.View.Frame(shelter.TransformPoint(-1.25f, 1.5f, 1.55f), shelter.TransformPoint(.9f, .98f, -.12f), 43);
            if (leading) LeadOut();
            if (inside && Room.x > -1.5f && Echo && Has("AliceFaded") && !Has("AliceRead") && !Busy) Play(Read());
            if (Has("NoteTied") && !done && !letting) Let();
        }

        IEnumerator Enter()
        {
            yield return Say("Даниэль", "Старое укрытие. Три пустых места… Пора разложить всё, что я донёс сюда.",
                "The old shelter. Three empty spots… Time to set down everything I carried here.", pause: .8f);
        }

        /// <summary>Her words exist only while someone listens. If Q is let go the sentence waits.</summary>
        IEnumerator Listen(string who, string ru, string en, float pause)
        {
            while (!Echo || !InShelter) yield return null;
            yield return Say(who, ru, en, who == "Элис" ? Tone.Written : Tone.Voice, pause: pause);
        }

        bool meeting;
        IEnumerator Meet()
        {
            meeting = true;
            yield return Wait(1.4f);
            yield return Listen("Элис", "Ты долго.", "You took a long time.", 1);
            yield return Listen("Даниэль", "Я не знал, что забыл.", "I didn't know I'd forgotten.", .9f);
            yield return Listen("Элис", "Я знаю.", "I know.", 1);
            yield return Listen("Элис", "Мы дошли сюда вместе — Миккель устал, а Мара несла фонарь. Нам сказали ждать… но это место не попало в отчёт.",
                "We made it here together — Mikkel was tired, and Mara carried the lantern. They told us to wait… but this shelter never made it into the report.", 1);
            yield return Listen("Даниэль", "Что с вами стало?", "What happened to you?", 1);
            yield return Listen("Элис", "Не знаю. Потом всё стало тихим.", "I don't know. After a while, everything just went quiet.", 1.3f);
            meeting = false;
            Set("AliceMet");
            Save(NotebookSpread.Cape);
        }

        float gone;
        void LeadOut()
        {
            var body = aliceLead.transform;
            Vector3 room = Room;
            bool atEdge = room.x < -1.75f;
            Vector3 goal = room + new Vector3(.72f, 0, -.34f);
            goal.x = Mathf.Clamp(goal.x, -1.42f, .75f);
            goal.z = Mathf.Clamp(goal.z, -2, 2);
            goal.y = .13f;
            Vector3 way = goal - body.localPosition;
            float walk = Mathf.Min(1.9f * Time.deltaTime, way.magnitude);
            if (Echo && way.magnitude > .02f) body.localPosition += way.normalized * walk;
            Vector3 face = chapter.mover.transform.position - body.position;
            face.y = 0;
            if (face.sqrMagnitude > .05f) body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(face), 1 - Mathf.Exp(-4 * Time.deltaTime));
            // The roof is where the report would have ended.
            gone = Mathf.Clamp01(gone + Time.deltaTime * (atEdge && Echo ? .8f : -1.2f));
            aliceLead.cold = gone;
            aliceLead.presence = 1.12f * (1 - gone);
            if (gone < 1 || Busy) return;
            leading = false;
            Set("AliceFaded");
            Save();
            Play(Edge());
        }
        IEnumerator Edge()
        {
            yield return Wait(.7f);
            yield return Say("Даниэль", "Погоди… за порогом ты пропадаешь даже в отголоске. Я не могу тебя увести.",
                "Wait… past the threshold you fade even in the echo. I can't lead you out.", pause: 1);
        }
        IEnumerator Read()
        {
            yield return Wait(.9f);
            yield return Listen("Элис", "Если забудешь, просто прочитай.", "If you forget, just read it.", 1.1f);
            yield return Say("Даниэль", "Я не обещаю никогда не забывать. Но теперь знаю, где искать.", "I can't promise I'll never forget. But now I know where to look.", pause: 1.2f);
            Set("AliceRead");
            Save(NotebookSpread.Cape);
        }

        // ---- Letting go has no timer and no prompt to hurry ---------------------------------------
        bool letting, heldOn;
        void Let()
        {
            if (Echo && InShelter) { heldOn = true; aliceStand.insist = mikkel.insist = mara.insist = true; }
            if (!heldOn || Echo) return;
            letting = true;
            Play(LetGo());
        }
        IEnumerator LetGo()
        {
            foreach (var form in new[] { mikkel, mara, aliceStand }) { form.leave = .3f; form.wanted = false; }
            mikkel.insist = mara.insist = false;
            yield return Wait(1.6f);
            aliceStand.insist = false;
            yield return Wait(4.4f);
            Set("NamesPreserved");
            Save(NotebookSpread.Cape);
            chapter.Score("Transition");
            FxAt("Birds", shelter.position + new Vector3(-6, 5, -4), .7f, 1, 60);
            yield return Wait(5);
            yield return Say("Даниэль", "Тропа на площадь открыта.", "The path back to the square is open.", pause: .8f);
        }
    }
}
