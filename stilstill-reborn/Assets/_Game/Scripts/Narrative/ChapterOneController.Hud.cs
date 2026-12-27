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
            if (en) text = EnglishHudText(text);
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
            ShowHudLabel(goal, reply != null ? null : en ? EnglishHudText(currentObjective) : currentObjective, GoalAlpha());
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
                string speaker = dialogueManager.Speaker;
                if (lastSpeaker != speaker || lastLine != dialogueManager.Text)
                {
                    lastSpeaker = speaker;
                    lastLine = dialogueManager.Text;
                    spokenLine = string.IsNullOrWhiteSpace(speaker) ? lastLine : speaker + "   ·   " + lastLine;
                }
            }
            ShowHudLabel(subtitle, spokenLine, subAlpha);
            // A sign that burns all the time says nothing. It speaks up for each new page, then steps back.
            int fresh = reader.FreshPages;
            if (fresh > badgeKnown) badgeUntil = Time.unscaledTime + 12;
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
        static string EnglishHudText(string text) => text switch
        {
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
