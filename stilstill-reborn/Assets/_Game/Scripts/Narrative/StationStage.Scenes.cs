using System.Collections;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    public sealed partial class StationStage
    {
        // ---- Q8: three things that survived ----------------------------------------------------
        static string Thing(int bay) => bay switch
        {
            0 => T("Почтовый журнал", "The mail register"),
            1 => T("Школьный жетон", "The school tag"),
            _ => T("Свистулька", "The whistle")
        };
        static (string ru, string en) Refuse(int bay, int thing) => (bay, thing) switch
        {
            (0, 1) => ("Семнадцатый нёс фонарь. Школьникам фонарей не дают.", "Seventeen carried the lantern. Nobody hands a lantern to a schoolchild."),
            (0, _) => ("Семнадцатый — почтальон. Свистулька не по службе.", "Seventeen is the postal worker. A whistle isn't part of the uniform."),
            (1, 0) => ("Девятой десять лет. За неё ещё никто не расписывался.", "Nine is ten years old. Nobody ever signed for her."),
            (1, _) => ("Девятая не свистела. Она рисовала птиц.", "Nine didn't whistle. She drew birds."),
            (_, 0) => ("Четырнадцатому восемь. Журнал ему тяжёлый.", "Fourteen is eight. The register is too heavy for him."),
            _ => ("Нижняя койка — мальчик. Жетон не его.", "The lower bunk was a boy's. The tag isn't his.")
        };

        IEnumerator Shelve(int bay)
        {
            var lines = new string[4];
            var bays = new int[3];
            int count = 0;
            // The same things in the same pockets: the order on screen never gives the answer away.
            foreach (int thing in new[] { 1, 2, 0 })
                if (Owns(thing) && !Has("Bay" + thing)) { bays[count] = thing; lines[count++] = Thing(thing); }
            if (count == 0)
            {
                yield return Say("Даниэль", "Мне нечего сюда положить.", "I have nothing to put here.");
                yield break;
            }
            lines[count] = T("Ничего", "Nothing");
            // His hand is already on the shelf. Keep the number visible while the
            // player takes their finger off Q to choose, even on a small keyboard.
            sections[bay].insist = true;
            yield return Choose(lines);
            sections[bay].insist = false;
            if (Picked >= count) yield break;
            int chosen = bays[Picked];
            Fx("Wood", .35f);
            if (chosen != bay)
            {
                var (ru, en) = Refuse(bay, chosen);
                yield return Wait(.35f);
                yield return Say("Даниэль", ru, en);
                yield break;
            }
            Set("Bay" + bay);
            sections[bay].Anchor();
            gifts[bay].SetActive(true);
            FxAt("Stage/Stone", sections[bay].transform.position, .5f, 1.25f);
            owners[bay].wanted = true;
            owners[bay].Anchor();
            yield return Wait(.7f);
            if (bay == 1) yield return Say("Даниэль", "Школьный жетон. Элис Линд, десять лет.", "The school tag. Alice Lind, ten years old.", pause: .8f);
            else if (bay == 2) yield return Say("Даниэль", "Свистулька из-под матраса. Миккель Холм.", "The whistle from under the mattress. Mikkel Holm.", pause: .8f);
            else yield return Say("Даниэль", "Почтовый журнал. Мара Вест.", "The mail register. Mara West.", pause: .9f);
            yield return Wait(1.2f);
            owners[bay].Release();
            if (CompleteArchive()) chapter.Score("Discovery");
            Save(NotebookSpread.Station);
        }

        bool CompleteArchive()
        {
            if (!Has("ArchiveOpen") || !Has("Bay0") || !Has("Bay1") || !Has("Bay2")) return false;
            bool restored = Set("ArchiveRestored");
            S.Solve("Q8_Archive");
            return restored;
        }

        IEnumerator Tape()
        {
            Fx("Gear4", .6f);
            yield return Wait(.6f);
            yield return Say("Дежурный", "В южное укрытие ушли трое… отметка о возврате не поступала. Повторяю: не поступала.",
                "Three headed to the south shelter… no return logged. Repeat: no return logged.", Tone.Tape, pause: 1.1f);
            Fx("Gear4", .5f);
            yield return Say("Даниэль", "Всё на месте. Теперь надо успеть передать имена Норе, пока её связь совсем не осыпалась.",
                "All three accounted for. Have to get these names to Nora before her line fades out completely.");
            Set("StationTapeHeard");
            Save(NotebookSpread.Station);
        }

        // ---- She forgets. Facts do not help, only what was alive. --------------------------------
        IEnumerator CallNora()
        {
            Radio(true);
            yield return Wait(.5f);
            yield return Say("Даниэль", "Нора? Слышишь меня? Я нашёл архив. Запиши, пожалуйста, три имени…", "Nora? You there? I found the archive. Please write down three names…", pause: .8f);
            yield return Say("Нора", "Кто… кто вы? Извините, я не понимаю, о каком посёлке речь.", "Who… who is this? Sorry, I don't know what town you're talking about.", Tone.Radio, pause: 1.1f);
            yield return Say("Даниэль", "Подожди. Не вешай трубку, прошу. Это я — Дан.", "Wait. Don't hang up, please. It's me — Dan.");
            yield return Remind(2,
                T("Даниэль Линд. Двадцать восемь лет", "Daniel Lind. Twenty-eight"), "Записываю… Линд. Простите, у меня пустая строка.", "Writing it down… Lind. I'm sorry, the line is blank.",
                T("Посёлок Вейл, номер сорок", "The village of Vale, number forty"), "Такого номера нет. Сорок первый есть. Сорокового нет.", "There's no such number. There's a forty-one. No forty.",
                T("Я разбил тебе нос мячом", "I broke your nose with a ball"));
            yield return Say("Даниэль", "Ты коротко стриглась в четвёртом классе. Я разбил тебе нос мячом у школы, а ты потом неделю молчала.",
                "You wore your hair cropped short in fourth grade. I hit you in the nose with a ball by the school, and you didn't talk to me for a week.", pause: .9f);
            yield return Say("Нора", "…Неделю. Да. Я считала дни.", "…A week. Yes. I counted the days.", Tone.Radio);
            yield return Remind(0,
                T("Девочка дала тебе карандаш", "A girl lent you her pencil"), "Девочек было много. Извините.", "There were many girls. I'm sorry.",
                T("Ты работаешь в окружной базе", "You work in the district office"), "Работаю. Это не значит, что я вас знаю.", "I do. It doesn't mean I know you.",
                T("Эвакуация была в октябре", "The evacuation was in October"));
            yield return Say("Даниэль", "У тебя всё время ломался грифель, и одна девочка отдала тебе свой карандаш.",
                "Your pencil lead kept snapping, and a girl lent you hers.", pause: .7f);
            yield return Say("Нора", "Он был обкусанный. С одной стороны синий.", "It was chewed. Blue on one end.", Tone.Radio);
            yield return Remind(1,
                T("В списках ошибка, Нора", "The lists are wrong, Nora"), "В списках не бывает ошибок. Нам так говорили.", "The lists are never wrong. That's what they told us.",
                Has("BlueBikeSeen") ? T("Твой синий велосипед стоит у почты", "Your blue bike is still by the post office") : T("Синий велосипед у крыльца", "The blue bike by the porch"), "", "",
                T("Тебе было тринадцать", "You were thirteen"));
            yield return Say("Даниэль", "Синий велосипед у крыльца… вспомни!", "The blue bike by the porch… remember!", pause: 1.6f);
            yield return Say("Нора", "…Синий… я его ободрала о забор.", "…Blue… I scraped it against the fence.", Tone.Radio, pause: 1);
            chapter.Score("Call");
            yield return Say("Нора", "Дан. Я здесь. Я тебя слышу.", "Dan. I'm here. I hear you.", Tone.Radio, pause: .9f);
            yield return Say("Нора", "Диктуй. Я запишу на бумагу и прямо сейчас позвоню в окружной архив — пусть след будет не только у нас.",
                "Go ahead. I'll put them on paper and call the district archive right now — so they exist in more than one place.", Tone.Radio, pause: .8f);
            yield return Say("Даниэль", "Элис Линд. Миккель Холм. Мара Вест.", "Alice Lind. Mikkel Holm. Mara West.", pause: 1);
            Radio(false);
            Set("NoraRemembers");
            S.Solve("Ch5_NoraRemembers");
            Save(NotebookSpread.Station);
        }

        /// <summary>Three things to say. Only one of them still has a smell. The wrong ones cost nothing but a pause.</summary>
        IEnumerator Remind(int alive, string a, string aRu, string aEn, string b, string bRu, string bEn, string c)
        {
            // Answers belong to the two dead lines in reading order.
            string[] lines = { a, b, c };
            string[] ru = alive == 0 ? new[] { "", bRu, "Я знаю дату. Дату знают все." } : alive == 1 ? new[] { aRu, "", "Всем нам сколько-то было. Кто это говорит?" } : new[] { aRu, bRu, "" };
            string[] en = alive == 0 ? new[] { "", bEn, "I know the date. Everybody knows the date." } : alive == 1 ? new[] { aEn, "", "We were all some age once. Who is this?" } : new[] { aEn, bEn, "" };
            while (true)
            {
                yield return Choose(lines);
                int pick = Picked;
                if (pick == alive) yield break;
                yield return Say("Нора", ru[pick], en[pick], Tone.Radio, pause: .7f);
                lines[pick] = null;
            }
        }

        // ---- Q9: pressure ------------------------------------------------------------------------
        void Valve(int valve, Vector3 at)
        {
            turned[valve] = 0;
            if (valve == Order[step])
            {
                step++;
                pressureGoal = step / 3f;
                holdLeft = 26;
                FxAt("Stage/Hiss", at, .25f, .7f);
                if (step == 3) Play(OpenGate());
                return;
            }
            Leak(at);
            Thought(step == 0 ? "Не с этого. Стрелка даже не вздрогнула." : "Давление ушло. Он делал это в другом порядке.",
                step == 0 ? "Not this one first. The needle didn't even flinch." : "The pressure's gone. He did it in a different order.");
            step = 0;
        }
        void Leak(Vector3 at)
        {
            pressureGoal = 0;
            FxAt("Stage/Hiss", at, .8f);
        }

        IEnumerator OpenGate()
        {
            solving = true;
            yield return Wait(1.1f);
            // The pumps stop. This is the only complete silence in the game.
            silence = true;
            yield return Wait(1.5f);
            yield return Say("Даниэль", "Элис Линд. Миккель Холм. Мара Вест.", "Alice Lind. Mikkel Holm. Mara West.", pause: 1.2f);
            gate.PlayOneShot(Resources.Load<AudioClip>("Stage/Grate"), UI.SettingsManager.Current.sfxVolume);
            float t = 0;
            while (t < 1)
            {
                yield return null;
                if (Paused) continue;
                t += Time.deltaTime / 5.4f;
                // The chain pulls in jerks, not in a tween.
                grateUp = Mathf.Clamp01(t + .012f * Mathf.Sin(t * 130));
                pressure = Mathf.Max(pressure, .97f);
            }
            grateUp = 1;
            Set("SouthServiceGateOpen");
            S.Solve("Q9_SouthGate");
            silence = false;
            yield return Say("Даниэль", "Южный канал открыт. Впереди мыс.", "The south channel is open. The cape is straight ahead.");
            solving = false;
            Save(NotebookSpread.Station);
        }

        static readonly Vector3[] Stand = { new(20.98f, 0, 2.05f), new(20.98f, 0, 7.05f), new(20.98f, 0, 11.25f) };
        void Corridor()
        {
            bool inside = Local.x > 19.9f && Local.x < 24 && Local.z > .4f;
            pressure = Mathf.MoveTowards(pressure, pressureGoal, Time.deltaTime * (pressureGoal < pressure ? .9f : .28f));
            if (!GateOpen && !solving && step is > 0 and < 3)
            {
                holdLeft -= Time.deltaTime;
                if (holdLeft <= 0) { step = 0; Leak(transform.TransformPoint(Stand[1])); Hint(T("Давление ушло", "The pressure is gone")); }
            }
            bool people = Has("CanalDoorOpen") && inside && !GateOpen;
            foreach (var form in waiting) form.wanted = Has("CanalDoorOpen") && inside;
            if (Echo && inside && Has("CanalDoorOpen")) seenWaiting += Time.deltaTime;
            if (seenWaiting > 2.2f && !Busy && Set("WaitingSeen"))
                Play(Quiet());
            // He repeats his round: walks out of one valve and into the next.
            attendant.wanted = false;
            if (!people || !Echo) { ghostTime = 0; return; }
            ghostTime += Time.deltaTime;
            float[] length = { 4.4f, 3.2f, 5.6f };
            float t = Mathf.Repeat(ghostTime, 4.4f + 3.2f + 5.6f + 2.2f);
            int at = -1;
            for (int i = 0; i < 3 && at < 0; i++) { if (t < length[i]) at = i; else t -= length[i]; }
            if (at < 0) return;
            attendant.wanted = t < length[at] - .55f;
            if (t < .1f || attendant.Shown < .02f)
            {
                attendant.transform.localPosition = Stand[at];
                attendant.transform.localRotation = Quaternion.Euler(0, 270, 0);
            }
            float work = Mathf.Clamp01((t - .9f) / (length[at] - 1.9f));
            attendant.transform.localRotation = Quaternion.Euler(0, 270 + 5 * Mathf.Sin(work * Turns[at] * Mathf.PI * 2), 2.2f * Mathf.Sin(work * Turns[at] * Mathf.PI * 2 + 1));
            if (!Reaching && step == 0) turned[at] = work * Turns[at] * .999f;
            int beat = Mathf.FloorToInt(work * Turns[at] * 5);
            if (beat != ghostBeat && work is > 0 and < 1) FxAt("Gear3", wheels[at].position, beat % 5 == 0 ? .34f : .13f, .55f);
            ghostBeat = beat;
        }
        int ghostBeat;

        IEnumerator Quiet()
        {
            yield return Say("Даниэль", "Они просто стояли и ждали… Никаких врагов. Одни отсутствующие строки.", "They were just standing there waiting… No monsters. Just missing lines.", pause: 1);
        }
    }
}
