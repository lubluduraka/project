using System.Collections.Generic;
using MistAndEcho.Core;
using MistAndEcho.UI;

namespace MistAndEcho.Narrative
{
    /// <summary>What Daniel writes down about the post office, the station and the cape.</summary>
    public static class StoryNotes
    {
        static bool En => SettingsManager.Current.languageCode == "en";
        static string T(string ru, string en) => En ? en : ru;

        public static bool Owns(NotebookSpread page) => page is NotebookSpread.Post or NotebookSpread.Station or NotebookSpread.Cape;

        public static string Title(NotebookSpread page) => page switch
        {
            NotebookSpread.Post => T("Старая почта", "The old post office"),
            NotebookSpread.Station => T("Водная станция", "The water station"),
            _ => T("Южный мыс", "The south cape")
        };

        public static IEnumerable<string> Lines(GameStateManager s, NotebookSpread page, bool right)
        {
            bool H(string key) => s.HasStoryFlag(key);
            bool L(string id) => s.HasLoreFlag("Lore_" + id);
            if (page == NotebookSpread.Post)
            {
                if (!right)
                {
                    yield return H("QMailRecovered") ? T("Лоток «При возвращении». Письмо ждало пятнадцать лет.", "The tray marked “On return”. The letter waited fifteen years.") :
                        T("Стена с лотками. Посередине пусто, а обои там светлее.", "A wall of trays. Nothing in the middle, and the wallpaper is paler there.");
                    if (H("QMailRecovered")) yield return T("Журнал выдачи: Линд Д., дом 17.\nОтправитель — пустая графа.", "Register: Lind D., house 17.\nSender: left blank.");
                }
                else
                {
                    if (H("QMailRecovered")) yield return T("М. Вест. Почтальон. Она его приняла — и записала.", "M. West. Postal worker. She took it in, and wrote it down.");
                    if (H("NoraConfessed")) yield return T("Письмо переслала Нора.", "Nora was the one who forwarded it.");
                    if (H("BlueBikeSeen")) yield return T("У крыльца синий велосипед. Краска содрана.", "A blue bike by the porch. The paint is scraped.");
                    for (int i = 7; i <= 12; i++) if (L("L" + (i < 10 ? "0" : "") + i)) yield return Short(i);
                }
                yield break;
            }
            if (page == NotebookSpread.Station)
            {
                if (!right)
                {
                    if (H("ArchiveSearchActive")) yield return T("Черновик и сводка за одну ночь. В сводке нет строк 9, 14, 17.", "Rough sheet and final sheet, same night. Lines 9, 14 and 17 are missing.");
                    else yield return T("Дежурный вёл два отчёта. Оба на столе.", "The attendant kept two reports. Both are on the desk.");
                    if (H("ArchiveSearchActive") && !H("ArchiveRestored"))
                        yield return T("9 — девочка, 10. Светлый плащ.\n14 — мальчик, 8. Нижняя койка.\n17 — почтальон. С фонарём.", "9: girl, 10. Light coat.\n14: boy, 8. Lower bunk.\n17: postal worker. With a lantern.");
                    if (H("ArchiveRestored")) yield return T("Линд Элис. Холм Миккель. Вест Мара.\nСекции стоят на месте.", "Alice Lind. Mikkel Holm. Mara West.\nThe bays are back.");
                    if (H("StationTapeHeard")) yield return T("Кассета: «Отметка о возврате не поступала».", "Tape: “No return logged.”");
                }
                else
                {
                    if (H("NoraRemembers")) yield return T("Нора записала всех троих. Синий велосипед она помнит.", "Nora has all three on paper. She remembers the blue bike.");
                    else if (H("CanalDoorOpen") || H("ArchiveRestored")) yield return T("Дежурный: «Вентиль у окна. Сначала ДВА поворота».", "Attendant: “The valve by the window. TWO turns first.”");
                    if (H("CanalDoorOpen") && H("NoraRemembers") && !H("SouthServiceGateOpen")) yield return T("Три вентиля. Точки на щитках: сколько поворотов.", "Three valves. The dots on the plates count the turns.");
                    if (H("SouthServiceGateOpen")) yield return T("Решётка поднята. Дальше вода и мыс.", "The gate is up. Water ahead, then the cape.");
                    for (int i = 25; i <= 30; i++) if (L("L" + i)) yield return Short(i);
                }
                yield break;
            }
            if (!right)
            {
                yield return T("Набережной нет. Кольца на тумбах остались.", "The quay is gone. The rings on the bollards are still here.");
                if (H("FinalAnchorsFixed")) yield return T("Три пролёта держатся сами.", "Three spans, holding by themselves.");
                if (H("ShelterSeen")) yield return T("Укрытие. Скамья на троих и доска без имён.", "The shelter. A bench for three and a board with no names.");
            }
            else
            {
                if (H("NamesPreserved")) yield return T("Элис Линд, 10 лет\nМиккель Холм, 8 лет\nМара Вест, почтальон", "Alice Lind, 10\nMikkel Holm, 8\nMara West, postal worker");
                if (H("NamesPreserved")) yield return T("«Если забудешь, просто прочитай».", "“If you forget, just read it.”");
                for (int i = 31; i <= 36; i++) if (L("L" + i)) yield return Short(i);
            }
        }

        static string Short(int id) => id switch
        {
            7 => T("Чек: два детских сока, карандаш.", "Receipt: two kids' juices, a pencil."),
            8 => T("«Верните велосипед». Подпись — Н…", "“Bring the bike back.” Signed N…"),
            9 => T("Мара не забрала свой чай.", "Mara never picked up her tea."),
            10 => T("Колокольчик на нашей ленте.", "A bell on our ribbon."),
            11 => T("Жетон с буквой Э.", "A token with the letter A."),
            12 => T("Пустая строка в адресах. Вест, Мара.", "A blank line in the addresses. West, Mara."),
            25 => T("Рейка: вода +2,5. Часы отмечены мелом.", "Gauge: water +2.5. Hours in chalk."),
            26 => T("Цепочка не от этой двери.", "The chain is not from this door."),
            27 => T("«Проверить южное укрытие — после рассвета».", "“Check south shelter — after dawn.”"),
            28 => T("Три строчки в журнале обведены.", "Three circled lines in the log."),
            29 => T("Копирка помнит всех.", "The carbon sheet remembers everyone."),
            30 => T("Часы идут назад.", "The clock runs backward."),
            31 => T("Ласточка на камне. Как на нашей кружке.", "A swallow on the stone. Like on our mug."),
            32 => T("Верёвка обрезана в спешке.", "Rope cut in a hurry."),
            33 => T("След на воде.", "A wake on the water."),
            34 => T("На скамье инициалы Линд.", "Lind initials on the bench."),
            35 => T("Птица под сиденьем. Почерк Элис.", "A bird under the seat. Alice's hand."),
            _ => T("Четвёртая полоска. Имени не разобрать.", "A fourth strip. The name won't come.")
        };
    }
}
