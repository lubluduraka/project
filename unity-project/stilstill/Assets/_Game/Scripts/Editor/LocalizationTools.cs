using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace MistAndEcho.Editor
{
    /// <summary>
    /// Editor tooling for multi-language setup:
    /// - Builds LocalizedStringTableSO &amp; LocalizedTextureTableSO (RU + EN)
    /// - Imports Evidence textures as dual-use Sprite + Texture2D assets
    /// - Wires localization keys onto TASK-04 Dialogue/Note assets and LocalizationBootstrap on PF_NarrativeHUD
    /// - Regenerates localized letter PNGs directly from tools/localized_textures/generate_letter_textures.py
    /// </summary>
    public static class LocalizationTools
    {
        public const string LocalizationFolder = "Assets/_Game/ScriptableObjects/Localization";
        public const string StringTablePath = LocalizationFolder + "/LocalizationStrings.asset";
        public const string TextureTablePath = LocalizationFolder + "/LocalizationTextures.asset";
        public const string EvidenceTexFolder = "Assets/_Game/Art/Textures/Evidence";
        public const string PropsPrefabsFolder = "Assets/_Game/Prefabs/Props";
        public const string LetterPaperMatPath = "Assets/_Game/Art/Materials/M_BurnedLetter_Paper.mat";
        public const string LetterPart1FbxPath = "Assets/_Game/Art/Models/Props/SM_BurnedLetter_Part1.fbx";
        public const string LetterPart2FbxPath = "Assets/_Game/Art/Models/Props/SM_BurnedLetter_Part2.fbx";
        public const string LetterPart1PrefabPath = PropsPrefabsFolder + "/PF_BurnedLetter_Part1.prefab";
        public const string LetterPart2PrefabPath = PropsPrefabsFolder + "/PF_BurnedLetter_Part2.prefab";
        public const string NarrativeHudPrefabPath = "Assets/_Game/Prefabs/UI/PF_NarrativeHUD.prefab";
        public const string SandboxScenePath = "Assets/_Game/Scenes/Sandbox_Test.unity";

        public const string FishermanIntroPath = "Assets/_Game/ScriptableObjects/Dialogue/DLG_ShoreFisherman_Intro.asset";
        public const string FishermanRepeatPath = "Assets/_Game/ScriptableObjects/Dialogue/DLG_ShoreFisherman_Repeat.asset";
        public const string BurnedLetter1Path = "Assets/_Game/ScriptableObjects/Dialogue/Note_BurnedLetter_Part1.asset";
        public const string BurnedLetter2Path = "Assets/_Game/ScriptableObjects/Dialogue/Note_BurnedLetter_Part2.asset";

        [MenuItem("Tools/Mist & Echo/Localization/Build Localization Tables (RU + EN)")]
        public static void BuildTablesFromMenu()
        {
            BuildAllInternal(exitOnComplete: false);
        }

        public static void BuildTablesBatchMode()
        {
            BuildAllInternal(exitOnComplete: true);
        }

        [MenuItem("Tools/Mist & Echo/Localization/Regenerate Letter Textures (Python)")]
        public static void RegenerateLetterTexturesFromPython()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string repoRoot = Path.GetFullPath(Path.Combine(projectRoot, "..", ".."));
            string scriptPath = Path.Combine(repoRoot, "tools", "localized_textures", "generate_letter_textures.py");

            if (!File.Exists(scriptPath))
            {
                Debug.LogError($"[LocalizationTools] Texture generator script not found at '{scriptPath}'.");
                return;
            }

            string pythonExe = FindPythonExecutable();
            var psi = new ProcessStartInfo
            {
                FileName = pythonExe,
                Arguments = $"\"{scriptPath}\"",
                WorkingDirectory = Path.GetDirectoryName(scriptPath) ?? repoRoot,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using Process proc = Process.Start(psi);
            if (proc == null)
            {
                Debug.LogError($"[LocalizationTools] Failed to launch '{pythonExe}'.");
                return;
            }

            string stdout = proc.StandardOutput.ReadToEnd();
            string stderr = proc.StandardError.ReadToEnd();
            proc.WaitForExit();

            if (proc.ExitCode != 0)
            {
                Debug.LogError($"[LocalizationTools] Texture generation failed (exit {proc.ExitCode}):\n{stderr}\n{stdout}");
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            BuildAllInternal(exitOnComplete: false);
            Debug.Log($"[LocalizationTools] Regenerated localized letter textures and rebuilt tables:\n{stdout}");
        }

        [MenuItem("Tools/Mist & Echo/Localization/Preview Language/Russian (ru)")]
        public static void PreviewRussian()
        {
            LocalizationService.SetLanguage(LocalizationService.DefaultLanguage, savePreference: true);
            Debug.Log("[LocalizationTools] Active language set to 'ru'.");
        }

        [MenuItem("Tools/Mist & Echo/Localization/Preview Language/English (en)")]
        public static void PreviewEnglish()
        {
            LocalizationService.SetLanguage(LocalizationService.EnglishLanguage, savePreference: true);
            Debug.Log("[LocalizationTools] Active language set to 'en'.");
        }

        private static void BuildAllInternal(bool exitOnComplete)
        {
            try
            {
                EnsureFolder(LocalizationFolder);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                EnsureEvidenceTexturesImportedAsSprites();

                LocalizedStringTableSO stringTable = LoadOrCreateAsset<LocalizedStringTableSO>(StringTablePath);
                PopulateStringTable(stringTable);
                PopulateEvidence(stringTable);
                PopulateMenuAndSettings(stringTable);
                EditorUtility.SetDirty(stringTable);

                LocalizedTextureTableSO textureTable = LoadOrCreateAsset<LocalizedTextureTableSO>(TextureTablePath);
                PopulateTextureTable(textureTable);
                EditorUtility.SetDirty(textureTable);

                BuildLetterMaterialAndPrefabs();
                WireExistingDialogueAndNotes();
                WireLocalizationBootstrapOnHud(stringTable, textureTable);
                WirePromptKeysAndLetterModelInSandboxScene();

                LocalizationService.RegisterTables(stringTable, textureTable);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Debug.Log("[LocalizationTools] Successfully built RU + EN LocalizationStrings & LocalizationTextures tables.");

                if (exitOnComplete)
                    EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LocalizationTools] Build failed:\n{ex}");
                if (exitOnComplete)
                    EditorApplication.Exit(1);
            }
        }

        public static void PopulateEvidence(LocalizedStringTableSO table)
        {
            AddBi(table, "evidence.heading", "Улики", "Evidence");
            AddBi(table, "evidence.empty", "Карман пуст", "Empty pocket");
            AddBi(table, "evidence.take", "Взять", "Take");
            AddBi(table, "evidence.close", "[ I / Tab / Esc ]   Закрыть", "[ I / Tab / Esc ]   Close");
            AddBi(table, "evidence.joined", "Фрагменты сложились воедино", "The pieces fit together");
            AddBi(table, "evidence.inspect.controls",
                "ЛКМ — вращать    ·    Колесо — масштаб    ·    ПКМ — сдвиг",
                "LMB — rotate    ·    Wheel — zoom    ·    RMB — pan");
            AddBi(table, "evidence.inspect.read", "[T] Текст", "[T] Text");
            AddBi(table, "evidence.inspect.hide", "[T] Скрыть текст", "[T] Hide text");
            AddBi(table, "evidence.inspect.flip", "[F] Перевернуть", "[F] Flip");
            AddBi(table, "evidence.inspect.reset", "[R] Сброс", "[R] Reset");
            AddBi(table, "evidence.side.front", "ЛИЦЕВАЯ СТОРОНА", "FRONT SIDE");
            AddBi(table, "evidence.side.back", "ОБРАТНАЯ СТОРОНА", "BACK SIDE");
            AddBi(table, "evidence.cat.document", "Документ", "Document");
            AddBi(table, "evidence.cat.photo", "Фотоснимок", "Photograph");
            AddBi(table, "evidence.cat.key", "Ключ", "Key");
            AddBi(table, "evidence.cat.keepsake", "Личная вещь", "Keepsake");
            AddBi(table, "evidence.tag.fragment", "Фрагмент", "Fragment");
            AddBi(table, "evidence.tag.combined", "Собрано", "Combined");
            AddBi(table, "evidence.ColdLighter.title", "Холодная металлическая зажигалка", "Cold metal lighter");
            AddBi(table, "evidence.ColdLighter.body", "Мокрый металл холодит ладонь. На крышке осталась тёмная полоска копоти.", "The wet metal chills my palm. A streak of soot marks the lid.");
            AddBi(table, "evidence.Photo_Ashwick_A.title", "Фотография · левая часть", "Photograph · left half");
            AddBi(table, "evidence.Photo_Ashwick_A.body", "Старый снимок со столбами у воды. На потёртом обороте проступают выцветшие чернила.", "An old snapshot of poles leading toward the water. Faded ink shows through on the worn back.");
            AddBi(table, "evidence.Photo_Ashwick_B.title", "Фотография · правая часть", "Photograph · right half");
            AddBi(table, "evidence.Photo_Ashwick_B.body", "В тумане проступает силуэт крыши. Похоже, на обратной стороне что-то записано от руки.", "A roof silhouette emerges from the fog. Something appears to be handwritten on the reverse.");
            AddBi(table, "evidence.Photo_Ashwick_Full.title", "Фотография Ashwick", "Ashwick photograph");
            AddBi(table, "evidence.Photo_Ashwick_Full.body", "Сложенный снимок Ashwick. Переверни фотографию, чтобы рассмотреть пометку на обороте.", "The joined photograph of Ashwick. Flip the photograph to inspect the note written on the back.");
            AddBi(table, "evidence.Key_ShoreGate.title", "Ключ от ворот", "Gate key");
            AddBi(table, "evidence.Key_ShoreGate.body", "Соль въелась в бородку. Подойдёт к старым воротам у берега.", "Salt has eaten into the bit. It fits the old shore gate.");
            AddBi(table, "evidence.Key_Attic.title", "Ключ от чердака", "Attic key");
            AddBi(table, "evidence.Key_Attic.body", "Отпирает дверь на чердак.", "Unlocks the attic door.");
            AddBi(table, "evidence.Key_TowerPath.title", "Ключ от калитки", "Tower path key");
            AddBi(table, "evidence.Key_TowerPath.body", "Открывает путь к маяку.", "Opens the path to the lighthouse.");
            AddBi(table, "evidence.BurnedLetter_Combined.title", "Письмо от родителей", "Letter from home");
            foreach (string language in new[] { "ru", "en" })
            {
                if (table.TryGet("note.burned_letter_1.body", language, out string first) &&
                    table.TryGet("note.burned_letter_2.body", language, out string second))
                    table.SetEntry("evidence.BurnedLetter_Combined.body", language,
                        first.TrimEnd('»', '"', '.') + " " + second.TrimStart('«', '"', '.'));
            }
        }

        public static void PopulateMenuAndSettings(LocalizedStringTableSO table)
        {
            // Main Menu
            AddBi(table, "menu.title", "MIST & ECHO", "MIST & ECHO");
            AddBi(table, "menu.subtitle", "Туманы берега Эшвик", "Mists of Ashwick Shore");
            AddBi(table, "menu.continue", "Продолжить", "Continue");
            AddBi(table, "menu.new_game", "Новая игра", "New Game");
            AddBi(table, "menu.settings", "Настройки", "Settings");
            AddBi(table, "menu.quit", "Выход", "Quit");
            AddBi(table, "menu.confirm_new_game.title", "Начать заново?", "Start a New Game?");
            AddBi(table, "menu.confirm_new_game.body",
                "Текущий чекпоинт будет удалён. Вы уверены, что хотите начать с берега?",
                "Your current checkpoint will be overwritten. Are you sure you want to start from the shore?");
            AddBi(table, "menu.confirm_yes", "Подтвердить", "Confirm");
            AddBi(table, "menu.confirm_no", "Отмена", "Cancel");

            // Pause Menu
            AddBi(table, "pause.title", "ПАУЗА", "PAUSED");
            AddBi(table, "pause.hint", "[Esc] Вернуться в игру", "[Esc] Resume");
            AddBi(table, "pause.resume", "Продолжить", "Resume");
            AddBi(table, "pause.settings", "Настройки", "Settings");
            AddBi(table, "pause.restart", "Рестарт зоны", "Restart Zone");
            AddBi(table, "pause.main_menu", "В главное меню", "Main Menu");
            AddBi(table, "pause.quit", "Выход", "Quit");
            AddBi(table, "pause.confirm_menu.title", "Выйти в главное меню?", "Return to Main Menu?");
            AddBi(table, "pause.confirm_menu.body",
                "Несохранённый прогресс в текущей зоне может быть потерян.",
                "Unsaved progress in the current zone may be lost.");

            // Settings Panel
            AddBi(table, "settings.title", "НАСТРОЙКИ", "SETTINGS");
            AddBi(table, "settings.section.audio", "ЗВУК", "AUDIO");
            AddBi(table, "settings.section.controls", "УПРАВЛЕНИЕ И КАМЕРА", "CONTROLS & CAMERA");
            AddBi(table, "settings.section.language", "ЯЗЫК", "LANGUAGE");
            AddBi(table, "settings.section.graphics", "ЭКРАН И ГРАФИКА", "DISPLAY & GRAPHICS");

            AddBi(table, "settings.audio.master", "Общая громкость", "Master Volume");
            AddBi(table, "settings.audio.music", "Музыка / Эмбиент", "Music / Ambience");
            AddBi(table, "settings.audio.sfx", "Эффекты (SFX)", "Effects (SFX)");

            AddBi(table, "settings.controls.sensitivity", "Чувствительность камеры", "Camera Sensitivity");
            AddBi(table, "settings.controls.fov", "Поле зрения (FOV)", "Field of View (FOV)");
            AddBi(table, "settings.controls.invert_y", "Инверсия оси Y", "Invert Y-Axis");

            AddBi(table, "settings.language.label", "Язык интерфейса", "Interface Language");
            AddBi(table, "settings.lang.ru", "Русский", "Русский");
            AddBi(table, "settings.lang.en", "English", "English");

            AddBi(table, "settings.graphics.window_mode", "Режим окна", "Window Mode");
            AddBi(table, "settings.graphics.resolution", "Разрешение экрана", "Resolution");
            AddBi(table, "settings.graphics.vsync", "Вертикальная синхронизация", "VSync");
            AddBi(table, "settings.graphics.quality", "Качество графики", "Graphics Quality");
            AddBi(table, "settings.graphics.pixelation", "Ретро-пикселизация", "Retro Pixelation");

            AddBi(table, "settings.window.fullscreen", "Полноэкранный", "Fullscreen");
            AddBi(table, "settings.window.borderless", "Без рамки", "Borderless");
            AddBi(table, "settings.window.windowed", "В окне", "Windowed");

            AddBi(table, "settings.quality.low", "Низкое", "Low");
            AddBi(table, "settings.quality.medium", "Среднее", "Medium");
            AddBi(table, "settings.quality.high", "Высокое", "High");

            AddBi(table, "settings.state.on", "Вкл", "On");
            AddBi(table, "settings.state.off", "Выкл", "Off");

            AddBi(table, "settings.reset", "Сбросить настройки", "Reset Defaults");
            AddBi(table, "settings.apply_back", "Применить / Назад", "Apply / Back");
        }

        private static void PopulateStringTable(LocalizedStringTableSO table)
        {
            // UI Hints
            AddBi(table, "ui.dialogue.continue", "[E] Далее", "[E] Next");
            AddBi(table, "ui.dialogue.finish", "[E] Завершить", "[E] Finish");
            AddBi(table, "ui.note.close", "[E / Esc] Закрыть", "[E / Esc] Close");

            // Interaction Prompts
            AddBi(table, "prompt.fisherman.talk", "Поговорить с рыбаком", "Talk to the fisherman");
            AddBi(table, "prompt.note.read", "Прочитать обгоревший кусок письма", "Read burned letter scrap");

            // Fisherman Dialogues
            AddBi(table, "speaker.fisherman", "Рыбак-отшельник", "Hermit Fisherman");
            AddBi(
                table,
                "dlg.fisherman.intro.0",
                "Живой? Вот это удача... Тебя выбросило на камни ещё до рассвета. Погрейся, парень, туман сегодня сырой.",
                "Still breathing? That's luck... You washed up on the rocks before dawn. Warm up, lad — the fog is damp today.");
            AddBi(
                table,
                "dlg.fisherman.intro.1",
                "Лицо у тебя знакомое... Не ты ли тот самый Rye из Ashwick? Давно я в поселение не ходил, всё здесь у берега сижу.",
                "Your face looks familiar... Aren't you Rye from Ashwick? Been a long while since I went up to the village — I mostly keep to the shore.");
            AddBi(
                table,
                "dlg.fisherman.intro.2",
                "Если ищешь дорогу назад — держись старых столбов с проводами. Они выведут прямо к окраине.",
                "If you're looking for the way back — follow the old utility poles and wires. They'll lead you straight to the outskirts.");
            AddBi(
                table,
                "dlg.fisherman.repeat.0",
                "Держись старых столбов с проводами — в таком тумане они не дадут сбиться с тропы.",
                "Keep to the old utility poles — in fog like this they'll keep you from losing the trail.");

            // Burned Letter Part 1 (canon GDD)
            AddBi(
                table,
                "note.burned_letter_1.title",
                "Обгоревший кусок письма",
                "Burned Letter Fragment");
            AddBi(
                table,
                "note.burned_letter_1.body",
                "«Сынок, если ты когда-нибудь вернёшься к причалу... Мы долго ждали, что туман рассеется и ты снова переступишь наш порог. Никто здесь не забыл ту ночь у старой пристани, и свет в окне до сих пор...»",
                "\"Son, if you ever find your way back to the pier... We waited so long for the fog to lift and for you to cross our threshold again. No one here has forgotten that night by the old dock, and the light in the window still...\"");
            AddBi(
                table,
                "note.burned_letter_1.footer",
                "— Край листа обуглен. Вторая половина утрачена.",
                "— The torn edge is charred. The second half is missing.");

            // Burned Letter Part 2 (canon GDD)
            AddBi(
                table,
                "note.burned_letter_2.title",
                "Вторая половина письма",
                "Second Half of the Letter");
            AddBi(
                table,
                "note.burned_letter_2.body",
                "«...горит лишь на маяке — от нашего дома остался только пепел. Мы не сразу узнали правду о вашей ссоре с Ansin и разбитой керосиновой лампе. Но бросив огонь и сбежав в порт до рассвета, ты сам вынес себе приговор — и оставил близких в руинах. Мы уезжаем с берега. Если когда-нибудь вернёшься сюда — не ищи оправданий. Либо прими то, что натворил, либо не возвращайся вовсе.»",
                "\"...burns only in the lighthouse — nothing remains of our home but ash. We did not learn the truth at once about your fight with Ansin and the shattered kerosene lantern. Yet by leaving the fire behind and fleeing to the harbor before dawn, you passed judgment on yourself — and left those who loved you in ruins. We are leaving the shore. If you ever return here — do not look for excuses. Either face what you have done, or do not come back at all.\"");
            AddBi(
                table,
                "note.burned_letter_2.footer",
                "— Отец и мать. Ashwick.",
                "— Father and Mother. Ashwick.");
        }

        private static void PopulateTextureTable(LocalizedTextureTableSO table)
        {
            RegisterTextureVariant(table, "tex.burned_letter.full", "ru", EvidenceTexFolder + "/Localized/ru/T_BurnedLetter_Full_ru.png");
            RegisterTextureVariant(table, "tex.burned_letter.full", "en", EvidenceTexFolder + "/Localized/en/T_BurnedLetter_Full_en.png");

            RegisterTextureVariant(table, "tex.burned_letter.part1", "ru", EvidenceTexFolder + "/Localized/ru/T_BurnedLetter_Part1_ru.png");
            RegisterTextureVariant(table, "tex.burned_letter.part1", "en", EvidenceTexFolder + "/Localized/en/T_BurnedLetter_Part1_en.png");

            RegisterTextureVariant(table, "tex.burned_letter.part2", "ru", EvidenceTexFolder + "/Localized/ru/T_BurnedLetter_Part2_ru.png");
            RegisterTextureVariant(table, "tex.burned_letter.part2", "en", EvidenceTexFolder + "/Localized/en/T_BurnedLetter_Part2_en.png");

            // Language-neutral blank torn paper textures (for dynamic TMP overlay)
            RegisterTextureVariant(table, "tex.burned_letter.blank_full", "ru", EvidenceTexFolder + "/T_BurnedLetter_Blank_Full.png");
            RegisterTextureVariant(table, "tex.burned_letter.blank_part1", "ru", EvidenceTexFolder + "/T_BurnedLetter_Blank_Part1.png");
            RegisterTextureVariant(table, "tex.burned_letter.blank_part2", "ru", EvidenceTexFolder + "/T_BurnedLetter_Blank_Part2.png");

            // Double-sided inspect cards (TASK-36)
            RegisterTextureVariant(table, "tex.farewell.front", "ru", EvidenceTexFolder + "/Localized/ru/T_Farewell_Front_ru.png");
            RegisterTextureVariant(table, "tex.farewell.front", "en", EvidenceTexFolder + "/Localized/en/T_Farewell_Front_en.png");
        }

        private static void WireExistingDialogueAndNotes()
        {
            DialogueSequenceSO intro = AssetDatabase.LoadAssetAtPath<DialogueSequenceSO>(FishermanIntroPath);
            if (intro != null && intro.Lines.Count >= 3)
            {
                var updated = new List<DialogueLine>(intro.Lines.Count);
                for (int i = 0; i < intro.Lines.Count; i++)
                {
                    DialogueLine line = intro.Lines[i];
                    line.speakerKey = "speaker.fisherman";
                    line.textKey = $"dlg.fisherman.intro.{i}";
                    updated.Add(line);
                }

                intro.Configure(intro.SequenceId, updated, intro.LockPlayerMovement, intro.AllowManualAdvance, intro.AllowSkip);
                EditorUtility.SetDirty(intro);
            }

            DialogueSequenceSO repeat = AssetDatabase.LoadAssetAtPath<DialogueSequenceSO>(FishermanRepeatPath);
            if (repeat != null && repeat.Lines.Count >= 1)
            {
                var updated = new List<DialogueLine>(repeat.Lines.Count);
                for (int i = 0; i < repeat.Lines.Count; i++)
                {
                    DialogueLine line = repeat.Lines[i];
                    line.speakerKey = "speaker.fisherman";
                    line.textKey = $"dlg.fisherman.repeat.{i}";
                    updated.Add(line);
                }

                repeat.Configure(repeat.SequenceId, updated, repeat.LockPlayerMovement, repeat.AllowManualAdvance, repeat.AllowSkip);
                EditorUtility.SetDirty(repeat);
            }

            ReadableNoteSO note1 = AssetDatabase.LoadAssetAtPath<ReadableNoteSO>(BurnedLetter1Path);
            if (note1 != null)
            {
                note1.SetLocalizationKeys(
                    "note.burned_letter_1.title",
                    "note.burned_letter_1.body",
                    "note.burned_letter_1.footer");
                EditorUtility.SetDirty(note1);
            }

            EnsureFolder(Path.GetDirectoryName(BurnedLetter2Path) ?? "Assets/_Game/ScriptableObjects/Dialogue");
            ReadableNoteSO note2 = LoadOrCreateAsset<ReadableNoteSO>(BurnedLetter2Path);
            note2.Configure(
                "BurnedLetter_Part2",
                "Вторая половина письма",
                "«...горит лишь на маяке — от нашего дома остался только пепел. Мы не сразу узнали правду о вашей ссоре с Ansin и разбитой керосиновой лампе. Но бросив огонь и сбежав в порт до рассвета, ты сам вынес себе приговор — и оставил близких в руинах. Мы уезжаем с берега. Если когда-нибудь вернёшься сюда — не ищи оправданий. Либо прими то, что натворил, либо не возвращайся вовсе.»",
                "— Отец и мать. Ashwick.");
            note2.SetLocalizationKeys(
                "note.burned_letter_2.title",
                "note.burned_letter_2.body",
                "note.burned_letter_2.footer");
            EditorUtility.SetDirty(note2);
        }

        private static void WireLocalizationBootstrapOnHud(
            LocalizedStringTableSO stringTable,
            LocalizedTextureTableSO textureTable)
        {
            if (!File.Exists(Path.GetFullPath(NarrativeHudPrefabPath)))
                return;

            GameObject root = PrefabUtility.LoadPrefabContents(NarrativeHudPrefabPath);
            try
            {
                LocalizationBootstrap bootstrap = root.GetComponent<LocalizationBootstrap>();
                if (bootstrap == null)
                    bootstrap = root.AddComponent<LocalizationBootstrap>();

                bootstrap.Configure(stringTable, textureTable, LocalizationService.DefaultLanguage, useSavedLanguage: true);
                PrefabUtility.SaveAsPrefabAsset(root, NarrativeHudPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void BuildLetterMaterialAndPrefabs()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
                throw new InvalidOperationException("URP Lit shader not found.");

            EnsureFolder("Assets/_Game/Art/Materials");
            EnsureFolder(PropsPrefabsFolder);

            Texture2D defaultRuTex = AssetDatabase.LoadAssetAtPath<Texture2D>(EvidenceTexFolder + "/Localized/ru/T_BurnedLetter_Full_ru.png");
            if (defaultRuTex == null)
                defaultRuTex = AssetDatabase.LoadAssetAtPath<Texture2D>(EvidenceTexFolder + "/T_BurnedLetter_Full.png");

            Material paperMat = AssetDatabase.LoadAssetAtPath<Material>(LetterPaperMatPath);
            if (paperMat == null)
            {
                paperMat = new Material(urpLit);
                AssetDatabase.CreateAsset(paperMat, LetterPaperMatPath);
            }
            else if (paperMat.shader != urpLit)
            {
                paperMat.shader = urpLit;
            }

            paperMat.SetColor("_BaseColor", Color.white);
            if (defaultRuTex != null)
                paperMat.SetTexture("_BaseMap", defaultRuTex);
            paperMat.SetFloat("_Smoothness", 0.12f);
            paperMat.SetFloat("_Metallic", 0f);
            paperMat.DisableKeyword("_EMISSION");
            EditorUtility.SetDirty(paperMat);
            AssetDatabase.SaveAssets();

            ReimportLetterModel(LetterPart1FbxPath, paperMat);
            ReimportLetterModel(LetterPart2FbxPath, paperMat);

            BuildLocalizedLetterPrefab(LetterPart1FbxPath, LetterPart1PrefabPath, defaultRuTex);
            BuildLocalizedLetterPrefab(LetterPart2FbxPath, LetterPart2PrefabPath, defaultRuTex);
        }

        private static void ReimportLetterModel(string fbxPath, Material paperMat)
        {
            if (!File.Exists(Path.GetFullPath(fbxPath)))
                return;

            AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
                return;

            Material shadowCool = AssetDatabase.LoadAssetAtPath<Material>(PaletteModelImporter.MatShadowCool);
            foreach (UnityEngine.Object subAsset in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (subAsset is Material embeddedMat)
                {
                    string lower = embeddedMat.name.ToLowerInvariant();
                    Material target = (lower.Contains("charred") || lower.Contains("edge")) ? shadowCool : paperMat;
                    if (target != null)
                        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embeddedMat.name), target);
                }
            }

            importer.SaveAndReimport();
        }

        private static void BuildLocalizedLetterPrefab(string fbxPath, string prefabPath, Texture2D fallbackTex)
        {
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (modelAsset == null)
                return;

            string rootName = Path.GetFileNameWithoutExtension(prefabPath);
            GameObject root = new GameObject(rootName);
            try
            {
                GameObject visual = PrefabUtility.InstantiatePrefab(modelAsset) as GameObject;
                if (visual != null)
                {
                    visual.name = "Visual";
                    visual.transform.SetParent(root.transform, false);
                }

                foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    LocalizedRendererTexture locTex = mr.gameObject.GetComponent<LocalizedRendererTexture>();
                    if (locTex == null)
                        locTex = mr.gameObject.AddComponent<LocalizedRendererTexture>();

                    locTex.Configure(mr, "tex.burned_letter.full", fallbackTex, "_BaseMap", 0);
                }

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void WirePromptKeysAndLetterModelInSandboxScene()
        {
            if (!File.Exists(Path.GetFullPath(SandboxScenePath)))
                return;

            Scene scene = EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
                return;

            bool dirty = false;
            DialogueInteractable[] dialogues = UnityEngine.Object.FindObjectsByType<DialogueInteractable>();
            foreach (DialogueInteractable d in dialogues)
            {
                if (d.gameObject.name.Contains("Fisherman"))
                {
                    d.SetPromptKey("prompt.fisherman.talk");
                    EditorUtility.SetDirty(d);
                    dirty = true;
                }
            }

            GameObject letterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LetterPart1PrefabPath);
            ReadableNoteInteractable[] notes = UnityEngine.Object.FindObjectsByType<ReadableNoteInteractable>();
            foreach (ReadableNoteInteractable n in notes)
            {
                if (n.gameObject.name.Contains("BurnedLetter"))
                {
                    n.SetPromptKey("prompt.note.read");
                    EditorUtility.SetDirty(n);
                    dirty = true;

                    if (letterPrefab != null)
                    {
                        Transform placeholder = n.transform.Find("LetterSheet");
                        if (placeholder != null)
                            UnityEngine.Object.DestroyImmediate(placeholder.gameObject);

                        Transform existingModel = n.transform.Find("LetterModel_Part1");
                        if (existingModel != null)
                            UnityEngine.Object.DestroyImmediate(existingModel.gameObject);

                        GameObject letterInstance = PrefabUtility.InstantiatePrefab(letterPrefab, n.transform) as GameObject;
                        if (letterInstance != null)
                        {
                            letterInstance.name = "LetterModel_Part1";
                            letterInstance.transform.localPosition = new Vector3(0f, 0.803f, 0f);
                            letterInstance.transform.localRotation = Quaternion.Euler(0f, 16f, 0f);
                            letterInstance.transform.localScale = new Vector3(1.8f, 1.8f, 1.8f);
                        }

                        Transform marker = n.transform.Find("WarmMarker");
                        if (marker != null)
                            marker.localPosition = new Vector3(0.24f, 0.84f, 0.18f);
                    }
                }
            }

            if (dirty)
                EditorSceneManager.SaveScene(scene);
        }

        private static void EnsureEvidenceTexturesImportedAsSprites()
        {
            if (!Directory.Exists(Path.GetFullPath(EvidenceTexFolder)))
                return;

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { EvidenceTexFolder });
            bool reimported = false;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (AssetImporter.GetAtPath(path) is TextureImporter importer)
                {
                    if (importer.textureType != TextureImporterType.Sprite ||
                        importer.spriteImportMode != SpriteImportMode.Single)
                    {
                        importer.textureType = TextureImporterType.Sprite;
                        importer.spriteImportMode = SpriteImportMode.Single;
                        importer.alphaIsTransparency = true;
                        importer.mipmapEnabled = false;
                        importer.SaveAndReimport();
                        reimported = true;
                    }
                }
            }

            if (reimported)
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        private static void RegisterTextureVariant(
            LocalizedTextureTableSO table,
            string key,
            string languageCode,
            string assetPath)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (tex == null && sprite == null)
                return;

            table.SetEntry(key, languageCode, tex, sprite);
        }

        private static void AddBi(LocalizedStringTableSO table, string key, string ru, string en)
        {
            table.SetEntry(key, "ru", ru);
            table.SetEntry(key, "en", en);
        }

        private static T LoadOrCreateAsset<T>(string assetPath) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }
            return asset;
        }

        private static void EnsureFolder(string assetFolderPath)
        {
            string fullPath = Path.GetFullPath(assetFolderPath);
            if (!Directory.Exists(fullPath))
                Directory.CreateDirectory(fullPath);
        }

        private static string FindPythonExecutable()
        {
            string localPython313 = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs", "Python", "Python313", "python.exe");
            if (File.Exists(localPython313))
                return localPython313;

            return "python";
        }
    }
}
