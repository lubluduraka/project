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
            bool hide = MainMenuSession.IsMenuBlockingGameplay || notebookOpen || noteOpen || titleCardActive || (camp && camp.BoardOpen);
            hud.style.display = hide ? DisplayStyle.None : DisplayStyle.Flex;
            if (hide) return;

            bool en = HudEnglish;
            float amount = Mathf.Clamp01(Mathf.Max(school ? school.ActionProgress : 0, camp ? Mathf.Max(camp.ActionProgress,camp.SpanProgress) : 0));
            meter.style.display = amount > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            fill.style.width = Length.Percent(amount * 100);
            string reply = camp ? camp.ReplyHint : null;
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
            ShowHudLabel(goal, reply != null ? null : en ? EnglishHudText(currentObjective) : currentObjective);
            string help = null;
            if (controlsHintTimer > 0 && hint == null && amount == 0 && subAlpha <= .01f && !reader.HasUpdates && currentObjective?.Contains("Tab") != true)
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
            float badge = reader.HasUpdates ? 1 : 0;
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
            "Прочитать письмо на остановке" => "Read the letter at the bus stop",
            "Прочитать письмо на скамейке слева" => "Read the letter on the bench to the left",
            "Прочитать письмо" => "Read the letter",
            "Идти по лесной дороге в Вейл" => "Follow the forest road to Veil",
            "Найти родительский дом за площадью" => "Find your childhood home beyond the square",
            "Осмотреть дом и зайти в детскую за кухней" => "Explore the house and enter the children's room past the kitchen",
            "Исследовать пустую стену в детской" => "Inspect the empty wall in the children's room",
            "Подобрать батарейку и обрывок рисунка" => "Pick up the battery and the torn drawing",
            "Подобрать батарейку в детской" => "Take the battery in the children's room",
            "Подобрать обрывок рисунка в детской" => "Take the torn drawing in the children's room",
            "Вставить батарейку в рацию в гостиной" => "Put the battery in the living room radio",
            "Вернуться в дом к рации" => "Return to the radio in the house",
            "Вернуться через мост и связаться с Норой дома" => "Cross back over the bridge and call Nora from home",
            "Через площадь к мосту" => "Cross the square to the bridge",
            "Выйти на площадь к старой почте" => "Go to the old post office on the square",
            "Слушать Нору по рации" or "Выслушать Нору по рации" => "Listen to Nora on the radio",
            "Глава II: дойти до старой почты" => "Chapter II · Reach the old post office",
            "Перейти ручей по мосту к школе · Q" => "Cross the bridge to the school · Q",
            "За мостом — вверх по тропе к школе" => "Follow the uphill path to the school",
            "Глава III · Пустое место — войти в школу" => "Chapter III · Empty seat — Enter the school",
            "Поднять жетон у последней парты" => "Pick up the token by the last desk",
            "Сверить следы с журналом · Tab — блокнот" => "Check the clues against the register · Tab — Notebook",
            "Восстановить строку журнала в учительской · Q + E" => "Restore the entry in the staff room register · Q + E",
            "У заднего крыльца — доска с ласточкой · Q" => "Find the swallow board by the back steps · Q",
            "Ласточка на северной калитке · Q + E" => "Swallow on the north gate · Q + E",
            "Выйти за северную калитку" => "Go through the north gate",
            "Идти по тропе" => "Follow the path",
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
            "Восстановить день эвакуации · Tab" => "Reconstruct evacuation day · Tab",
            "Под скамьёй у костра" => "Look under the bench by the campfire",
            "Сопоставить записи на стенде" => "Compare the notes on the board",
            "Выслушать Нору" => "Listen to Nora",
            "К лодочному сараю · кольцо на причале" => "Reach the boathouse · Ring on the pier",
            "Вернуть ручку шкафчика · Q + E" => "Restore the locker handle · Q + E",
            "Забрать кассету" => "Take the cassette",
            "Развернуть схему канала" => "Unfold the canal map",
            "По береговой дороге к станции" => "Follow the shore road to the station",
            "Прослушать кассету дежурного" => "Listen to the attendant's tape",
            "Назвать имя — Элис" => "Say her name — Alice",
            "Глава V · Водная станция" => "Chapter V · Water station",
            _ => text
        };
    }
}
