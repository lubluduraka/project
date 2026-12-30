using MistAndEcho.UI;
using MistAndEcho.Player;
using UnityEngine;
using UnityEngine.UIElements;

namespace MistAndEcho.Narrative
{
    public sealed partial class ChapterOneController
    {
        MainMenuController hudHost;
        VisualElement hud, meter, fill;
        Label goal, keys, prompt, subtitle, status, notebookBadge;
        int badgeKnown;
        float badgeUntil;
        string lastSpeaker, lastLine, spokenLine;
        static bool HudEnglish => SettingsManager.Current.languageCode == "en";

        static VisualElement HudPart(VisualElement parent, string name)
        {
            var part = new VisualElement { name = name, pickingMode = PickingMode.Ignore };
            parent.Add(part);
            return part;
        }

        static Label HudLabel(VisualElement parent, string name)
        {
            var label = new Label { name = name, pickingMode = PickingMode.Ignore, enableRichText = false };
            label.AddToClassList("hud-label");
            label.style.unityFont = InterfaceFonts.Regular;
            parent.Add(label);
            return label;
        }

        void CreateHud(VisualElement root)
        {
            hud?.RemoveFromHierarchy();
            while (root.Q("chapter-hud") is VisualElement stale) stale.RemoveFromHierarchy();
            hud = HudPart(root, "chapter-hud");
            hud.StretchToParentSize();
            var header = HudPart(hud, "hud-header");
            goal = HudLabel(header, "goal");
            keys = HudLabel(header, "keys");
            var alerts = HudPart(hud, "hud-alerts");
            notebookBadge = HudLabel(alerts, "notebook-badge");
            status = HudLabel(alerts, "status");
            var footer = HudPart(hud, "hud-footer");
            prompt = HudLabel(footer, "prompt");
            meter = HudPart(footer, "meter");
            fill = HudPart(meter, "fill");
            subtitle = HudLabel(footer, "subtitle");
        }

        static void ShowHudLabel(Label label, string text, float alpha = 1f)
        {
            bool visible = alpha > .01f && !string.IsNullOrWhiteSpace(text);
            label.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visible) return;
            label.text = text;
            label.style.opacity = alpha;
        }

        string InteractionHint(bool en)
        {
            if (!promptState.IsVisible) return null;
            string text = promptState.PromptText;
            if (string.IsNullOrWhiteSpace(text)) return null;
            if (text == "Взять: Обрывок рисунка «ЭЛИС»") text = en ? "Pick up the torn drawing" : "Поднять обрывок рисунка";
            else if (en) text = EnglishHudText(text);
            string key = promptState.KeyLabel;
            if (string.IsNullOrEmpty(key) || text.StartsWith("Q + E") || text.StartsWith("[") ||
                text.Contains("Hold E") || text.Contains("Держать E") || text.Contains("держать E")) return text;
            return $"[{key}]  {text}";
        }

        void RefreshHud()
        {
            if (!hudHost) hudHost = FindAnyObjectByType<MainMenuController>();
            if (!hudHost || hudHost.Root == null) return;
            if (hud == null || hud.parent != hudHost.Root) CreateHud(hudHost.Root);
            bool hide = MainMenuSession.IsMenuBlockingGameplay || notebookOpen || noteOpen || titleCardActive || (camp && camp.BoardOpen) || StageModal;
            hud.style.display = hide ? DisplayStyle.None : DisplayStyle.Flex;
            if (notebookOpen) goalAfterBook = true;
            if (hide) return;

            bool en = HudEnglish;
            float amount = Mathf.Clamp01(Mathf.Max(school ? school.ActionProgress : 0, camp ? Mathf.Max(camp.ActionProgress,camp.SpanProgress) : 0));
            var stage = Stage;
            if (stage) amount = Mathf.Max(amount, stage.ActionProgress);
            meter.style.display = amount > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            fill.style.width = Length.Percent(amount * 100);
            string reply = (camp ? camp.ReplyHint : null) ?? ChoosingStage?.ReplyHint;
            string hint = reply;
            float hintAlpha = 1;
            if (reply == null && NeedsDrawer && echoController && !echoController.IsEchoActive && echoCabinet &&
                Vector3.Distance(mover.transform.position, echoCabinet.transform.position) < 3.8f)
            {
                bool hold = echoController.inputMode == EchoInputMode.Hold;
                hint = en ? (hold ? "Hold [Q] by the empty wall" : "Press [Q] by the empty wall") :
                            (hold ? "Удерживайте [Q] у пустой стены" : "Нажмите [Q] у пустой стены");
            }
            else if (reply == null && !(camp && camp.SpanProgress > 0))
            {
                hint = InteractionHint(en);
                hintAlpha = amount > 0 ? 1 : promptAlpha;
            }
            ShowHudLabel(prompt, hint, hintAlpha);
            // On arrival the voice gets the frame first. An action replaces its own explanation.
            bool firstLetter = !state.HasStoryFlag("LetterRead");
            bool quiet = firstLetter && (subAlpha > .01f || hint != null) || NeedsDrawer && hint != null;
            ShowHudLabel(goal, reply != null || quiet ? null : en ? EnglishHudText(currentObjective) : currentObjective, quiet ? 0 : GoalAlpha());
            RefreshStrip();
            string help = null;
            if (controlsHintTimer > 0 && hint == null && amount == 0 && subAlpha <= .01f && badgeUntil < Time.unscaledTime && currentObjective?.Contains("Tab") != true)
                help = echoController && echoController.qUnlocked ?
                    (en ? "[Q] Echo    [Tab] Notebook    [F5/F9] Save / Load" : "[Q] Отголосок    [Tab] Блокнот    [F5/F9] Сохранить / загрузить") :
                    (en ? "[WASD] Move    [E] Inspect    [Tab] Notebook" : "[WASD] Движение    [E] Осмотр    [Tab] Блокнот");
            ShowHudLabel(keys, help);

            // Keep the last spoken line only for its short fade, never a blank backing strip.
            if (subAlpha > .01f && dialogueManager && !string.IsNullOrWhiteSpace(dialogueManager.Text))
            {
                string speaker = en ? EnglishHudText(dialogueManager.Speaker) : dialogueManager.Speaker;
                string line = en ? EnglishHudText(dialogueManager.Text) : dialogueManager.Text;
                if (lastSpeaker != speaker || lastLine != line)
                {
                    lastSpeaker = speaker;
                    lastLine = line;
                    spokenLine = string.IsNullOrWhiteSpace(speaker) ? lastLine : speaker + "   ·   " + lastLine;
                }
            }
            subtitle.EnableInClassList("large-subtitles", SettingsManager.Current.largeSubtitles);
            ShowHudLabel(subtitle, spokenLine, subAlpha);
            // A sign that burns all the time says nothing. It speaks up for each new page, then steps back.
            int fresh = reader.FreshPages;
            if (fresh > badgeKnown && !firstLetter) badgeUntil = Time.unscaledTime + 6;
            if (firstLetter) badgeUntil = 0;
            badgeKnown = fresh;
            float badge = reader.HasUpdates ? Mathf.Clamp01(badgeUntil - Time.unscaledTime) : 0;
            if (badgeFadeStart >= 0)
            {
                badge = Mathf.Clamp01(1 - (Time.unscaledTime-badgeFadeStart)/BadgeFadeDuration);
                if (badge <= 0) badgeFadeStart = -1;
            }
            string badgeText = reader.HasUpdates ? (en ? "[Tab]  New entry" : "[Tab]  Новая запись") :
                (en ? "Notebook read" : "Записи прочитаны");
            ShowHudLabel(notebookBadge, badgeText, badge);
            ShowHudLabel(status, en ? EnglishHudText(transientBanner) : transientBanner, bannerAlpha);
        }

        // Goals arrive as display strings, not IDs. Pass through localized prompts and authored text.
        internal static string EnglishHudText(string text) => text switch
        {
            "Даниэль" => "Daniel", "Нора" => "Nora", "Рация" => "Radio", "Элис" => "Alice",
            "Нора  ·  рация" => "Nora · radio", "Сбор у озера" => "Assembly by the lake",
            "Глава IV  ·  День исчезновения" => "Chapter IV · The day they vanished",
            "Три дня назад пришло письмо. От кого? Я ведь знаю этот почерк." => "A letter came three days ago. Who from? I know this handwriting.",
            "Озеро… отсюда уже видна вода." => "The lake… I can see the water from here.",
            "Вейл. А я всё ещё помню дорогу домой." => "Veil. I still know the way home.",
            "За часовней. Дом с открытой дверью." => "Behind the chapel. The house with the open door.",
            "Как будто только что вышли." => "As if they just stepped out.",
            "[У стены стукнул деревянный ящик]" => "[A wooden drawer knocks against the wall]",
            "Открыть ящик тумбы" => "Open the drawer",
            "Что-то выпало на пол. Сейчас…" => "Something fell out. Just a moment…",
            "Взять: Батарейка" => "Take the battery",
            "Вставить батарейку в рацию" => "Put the battery in the radio",
            "Элис?" => "Alice?",
            "В детской остался кусочек рисунка. Надо взглянуть." => "There's a scrap of a drawing in the children's room. I should take a look.",
            "Папина рация. Нужна батарейка. Проверю детскую." => "Dad's radio. Needs a battery. I'll check the children's room.",
            "[Щелчок переключателя]" => "[A switch clicks]", "[Шипение помех]" => "[Static]",
            "Ты всё-таки приехал, Даниэль." => "You came after all, Daniel.",
            "Это Нора. Я знала твою семью. Я сейчас на выезде, в соседнем районе." => "It's Nora. I knew your family. I'm out in the next district right now.",
            "Найди старую почту. Письмо прошло через неё. Там осталась схема эвакуации." => "Find the old post office. Your letter went through there. There's an evacuation map inside.",
            "Нора, кто такая Элис?" => "Nora, who is Alice?", "Я… не уверена. Найди почту." => "I… I'm not sure. Find the post office.",
            "Сначала — договорить с Норой." => "I should finish talking to Nora first.",
            "Осмотреть велосипед" => "Inspect the bicycle", "Брошен прямо у обочины. Цепь вся в ржавчине." => "Left by the road. The chain is all rust.",
            "Осмотреть поленницу" => "Inspect the woodpile", "Дрова ещё не сгнили. Как будто кололи совсем недавно." => "The wood hasn't rotted. It looks freshly split.",
            "Осмотреть настенные часы" => "Inspect the clock", "Стрелки идут… значит, завод ещё не кончился." => "The hands are moving… It hasn't wound down yet.",
            "Осмотреть старую куртку" => "Inspect the old jacket", "Рассмотреть рисунок" => "Look at the drawing",
            "Моя куртка. Мама сама зашила рукав." => "My jacket. Mum mended the sleeve herself.", "Я не помню, кто это рисовал." => "I don't remember who drew this.",
            "Осмотреть ящик" => "Inspect the mailbox", "Осмотреть отметки (Q)" => "Look at the marks (Q)", "Осмотреть кружки" => "Look at the mugs",
            "Осмотреть фотографию" => "Look at the photo", "Осмотреть качели" => "Inspect the swings", "Прочитать список" => "Read the list",
            "У моего плеча проступает контур. Лица совсем не видно." => "An outline appears by my shoulder. No face at all.",
            "Доска выпускников" => "Graduation board", "Классный журнал" => "Class register",
            "Варежка на сетке" => "Mitten on the fence", "Снимок под навесом" => "Photo under the canopy", "Велосипедный номер" => "Bicycle plate",
            "Осмотреть прозрачный пенал" => "Look at the pencil case", "Прочитать дежурный лист" => "Read the duty sheet", "Всмотреться в отражение" => "Study the reflection",
            "Вот здесь ты мне разбил нос мячом. Прости, я почему-то только сейчас вспомнила." => "This is where you hit me in the nose with that ball. Sorry. It only just came back to me.",
            "А ты потом неделю со мной не разговаривала." => "And you didn't talk to me for a week.",
            "Здесь что-то стояло." => "There was something here.", "Дан, обещай, что не забудешь." => "Dan, promise you won't forget.",
            "Что-то упало на пол." => "Something fell on the floor.", "Лагерь… Элис. Почему он здесь?" => "Camp… Alice. What's this doing here?",
            "Линд. Наша фамилия." => "Lind. Our surname.", "Четвёртый «Б». Четырнадцать мест. А в задаче — пятнадцать." => "Class 4B. Fourteen seats. But the sum says fifteen.",
            "Элис. Та же буква «Э», что на рисунке из дома." => "Alice. The same initial as on the drawing at home.",
            "Элис Линд, 10 лет, эвакуация — не подтверждена." => "Alice Lind, age 10. Evacuation unconfirmed.",
            "Через северную калитку. Идите по меткам ласточки." => "Through the north gate. Follow the swallows.",
            "Пятнадцать лет назад вода поднялась за ночь. Вывезли весь посёлок. В списках Элис нет." => "Fifteen years ago the water rose overnight. They evacuated the whole village. Alice isn't on the lists.",
            "Но я помню девочку. Она дала мне карандаш. У меня вечно ломался грифель." => "But I remember a girl. She gave me a pencil. Mine kept breaking.",
            "Нора, куда она ушла? Скажи мне, куда!" => "Nora, where did she go? Tell me!",
            "Я была ребёнком. Я не знаю. Но лагерь был нашим пунктом сбора." => "I was a child. I don't know. But we all met at the camp.",
            "У меня была сестра." => "I had a sister.", "Да." => "Yes.", "Лагерь у северного озера." => "Camp by the northern lake.",
            "С краю — мы с Норой. А я и забыл, как она коротко стриглась." => "Nora and me at the end. I'd forgotten how short she wore her hair.",
            "Я ещё не понял, чьё место пустует." => "I still don't know whose seat is empty.",
            "Такая птица есть на доске у заднего крыльца." => "There's a bird like that on the board by the back steps.",
            "Здесь что-то держит створку. Взгляну через отголосок." => "Something's holding the gate shut. I'll try the Echo.",
            "КЛАССНЫЙ ЖУРНАЛ" => "CLASS REGISTER", "Класс" => "Class", "Фамилия" => "Surname", "Имя" => "Name", "Возраст" => "Age", "Эвакуация" => "Evacuation",
            "4-Б" => "4B", "доска" => "board", "Линд" => "Lind", "тетрадь" => "notebook", "рисунок" => "drawing", "10 лет" => "10", "не подтверждена" => "unconfirmed",
            "Нет жетона с последней парты" => "Missing the tag from the last desk", "Жетон · «Лагерь. Элис»" => "Tag · Camp. Alice", "Совместите следы с пустой строкой" => "Match the traces to the blank line",
            "Почтовый ящик с двумя отметками" => "Mailbox", "Детская линейка роста" => "Height marks", "Две кружки" => "Two mugs",
            "Семейная фотография" => "Family photo", "Качели и два следа" => "The swings", "Семейный список покупок" => "Shopping list",
            "Две маленькие царапины: «Д» и едва заметная «Э». Даниэль: «Зачем я делал две метки?»" => "Two scratches. A D and a faint A. Why did I make two marks?",
            "При Q рядом со шкалой Даниэля появляется более низкая: «Э. 10»." => "A shorter set of marks beside Daniel's. A. 10.",
            "Одна кружка большая; на маленькой сколот край и нарисована ласточка. «Эта не моя»." => "A swallow on the smaller mug. A chip on the rim. That one's not mine.",
            "Край снимка выцвел так, будто оттуда вырезали ещё одного человека." => "The photo has faded as if someone had been cut out.",
            "На земле две вытоптанные дорожки; одна ведёт к давно убранной второй качели." => "Two paths worn into the grass. One leads to a swing that's long gone.",
            NotebookContent.ShoppingList => "Bread. Milk. Two juice boxes. A pencil for A…",
            "Потерянная варежка" => "Lost mitten", "Командная фотография" => "Team photo", "Карандаш и рисунок озера" => "Pencil and lake drawing",
            "Дежурный школьный лист" => "Duty sheet", "Неправильное отражение" => "The wrong reflection",
            "Детская варежка. На серой шерсти белой ниткой вышита ласточка." => "A child's mitten. A white swallow stitched into grey wool.",
            "В конце ряда — мы с Норой. То лето, когда мы играли в одной команде." => "Nora and me at the end. That summer we played on the same team.",
            "Мелом: «Н. + Д. — место занято». Внизу маленький рисунок птицы." => "In chalk: N + D. Taken. A little bird underneath.",
            "На обороте: «У ласточки есть дом даже тогда, когда гнезда нет»." => "On the back: Even without a nest, a swallow has a home.",
            "Дети на сборе. М. Холм просил забрать его свистульку." => "Children assembled. M. Holm asked us to fetch his whistle.",
            "Мальчик в стекле повернулся раньше меня. А потом рассыпался." => "The boy in the glass turned before I did. Then he fell apart.",
            "Сохранено" => "Saved",
            "Режим Q: удержание" => "Q mode: hold",
            "Режим Q: переключатель" => "Q mode: toggle",
            "Не достать. Попробуйте подойти с другой стороны." => "Out of reach. Try the other side.",
            "Нора ещё на связи…" => "Nora is still on the line…",
            "Письмо на скамейке. Я знаю этот почерк" => "The letter on the bench. I know that handwriting",
            "Прочитать письмо" => "Read the letter",
            "В Вейл одна дорога. Через лес" => "One road to Veil. Through the forest",
            "Наш дом — за площадью, за часовней" => "Home is past the square, behind the chapel",
            "Детская — за кухней. Ноги помнят" => "The children's room is past the kitchen. My feet remember",
            "У пустой стены в детской что-то стояло" => "Something stood by that empty wall in the children's room",
            "Батарейка и обрывок рисунка" => "A battery and a torn drawing",
            "Батарейка осталась в детской" => "The battery is still in the children's room",
            "Обрывок рисунка остался в детской" => "The torn drawing is still in the children's room",
            "Рация в гостиной. Батарейка подойдёт" => "The radio in the living room. The battery should fit",
            "Рация осталась дома" => "The radio is back at the house",
            "Нора ждёт у рации. Назад, через мост" => "Nora is waiting on the radio. Back over the bridge",
            "Через площадь, к мосту" => "Across the square, to the bridge",
            "Старая почта — за площадью" => "The old post office, past the square",
            "Слушать Нору по рации" or "Выслушать Нору по рации" => "Listen to Nora on the radio",
            "Глава II: дойти до старой почты" => "Chapter II · Reach the old post office",
            "Школа за ручьём. Мост я помню целым · Q" => "The school is across the creek. I remember the bridge whole · Q",
            "Вверх по склону. Школа там" => "Up the slope. The school is there",
            "Дверь школы не заперта" => "The school door isn't locked",
            "Что-то выпало у последней парты" => "Something fell by the last desk",
            "Её следы — в классе. Сверить с журналом · Tab" => "Her traces are in the classroom. Check the register · Tab",
            "Пятнадцатая строка в журнале пуста · Q + E" => "Line fifteen of the register is empty · Q + E",
            "Ласточка у заднего крыльца. Так мы метили дорогу · Q" => "A swallow by the back steps. That's how we marked the way · Q",
            "Ласточка на северной калитке · Q + E" => "Swallow on the north gate · Q + E",
            "Тропа к лагерю — за школой" => "The path to the camp is behind the school",
            "Школа — за ручьём" => "The school is across the creek",
            "Сначала — почта. Письмо прошло через неё." => "The post office first. The letter went through it.",
            "Калитка открыта. Дальше — лес" => "The gate is open. Then the forest",
            "По тропе, следом за ними" => "Along the path, after them",
            "Держать E · вытянуть ящик" => "Hold E · Pull out the drawer",
            "Держать E · разгладить угол тетради" => "Hold E · Smooth the corner of the exercise book",
            "Поднять жетон" => "Pick up the token",
            "Шаг вбок · совместить берега  /  держать E" => "Step sideways to align the banks · Hold E",
            "Держать E · провести губкой" => "Hold E · Wipe the board",
            "Держать E · совместить строку" => "Hold E · Align the entry",
            "Осмотреть пустую строку" => "Inspect the blank entry",
            "Держать E · приподнять лист" => "Hold E · Lift the sheet",
            "Потянуть калитку" => "Pull the gate",
            "Держать E · сдвинуть засов" => "Hold E · Slide the bolt",
            "Осмотреть крепление" => "Inspect the fitting",
            "Глава IV · Лагерь у озера" => "Chapter IV · Lakeside camp",
            "Лагерь у северного озера" => "Camp by the northern lake",
            "Списки под навесом" => "Check the lists under the canopy",
            "Что здесь было в тот день? · Tab" => "What happened here that day? · Tab",
            "У костра что-то упало под скамью" => "Something fell under the bench by the campfire",
            "Три записи — один день. К стенду" => "Three moments, one day. To the board",
            "Выслушать Нору" => "Listen to Nora",
            "К лодочному сараю. На причале было кольцо · Q" => "To the boathouse. There was a ring on the pier · Q",
            "У шкафчика нет ручки · Q + E" => "The locker has no handle · Q + E",
            "Кассета дежурного" => "The attendant's tape",
            "Под кассетой — схема канала" => "A canal map under the tape",
            "Берегом, к станции" => "Along the shore, to the station",
            "Голос на плёнке" => "A voice on the tape",
            "Назвать имя — Элис" => "Say her name — Alice",
            "Глава V · Водная станция" => "Chapter V · Water station",
            _ => text
        };
    }
}
