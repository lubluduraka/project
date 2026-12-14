using System.Collections.Generic;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace MistAndEcho.Tests.EditMode
{
    public sealed class LocalizationEditModeTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            LocalizationService.Reset();
            for (int i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null)
                    Object.DestroyImmediate(_created[i]);
            }
            _created.Clear();
        }

        private T Track<T>(T obj) where T : Object
        {
            _created.Add(obj);
            return obj;
        }

        [Test]
        public void StringTable_ResolvesLanguageAndFallbacksCleanly()
        {
            LocalizedStringTableSO table = Track(ScriptableObject.CreateInstance<LocalizedStringTableSO>());
            table.SetEntry("note.title", "ru", "Обгоревший кусок письма");
            table.SetEntry("note.title", "en", "Burned Letter Fragment");

            Assert.IsTrue(table.TryGet("note.title", "ru", out string ru));
            Assert.AreEqual("Обгоревший кусок письма", ru);

            Assert.IsTrue(table.TryGet("note.title", "EN", out string en));
            Assert.AreEqual("Burned Letter Fragment", en);

            // Unknown language falls back to default ("ru")
            Assert.IsTrue(table.TryGet("note.title", "fr", out string frFallback));
            Assert.AreEqual("Обгоревший кусок письма", frFallback);

            Assert.IsFalse(table.TryGet("missing.key", "en", out _));
        }

        [Test]
        public void LocalizationService_SwitchesLanguageAcrossNotesPromptsAndTMPText()
        {
            LocalizedStringTableSO table = Track(ScriptableObject.CreateInstance<LocalizedStringTableSO>());
            table.SetEntry("note.1.title", "ru", "Письмо");
            table.SetEntry("note.1.title", "en", "Letter");
            table.SetEntry("note.1.body", "ru", "Русский текст");
            table.SetEntry("note.1.body", "en", "English text");
            table.SetEntry("prompt.talk", "ru", "Поговорить");
            table.SetEntry("prompt.talk", "en", "Talk");
            table.SetEntry("ui.header", "ru", "Улики");
            table.SetEntry("ui.header", "en", "Evidence");

            LocalizationService.RegisterTables(table);
            LocalizationService.SetLanguage("ru", savePreference: false);

            ReadableNoteSO note = Track(ScriptableObject.CreateInstance<ReadableNoteSO>());
            note.Configure("n1", "Fallback Title", "Fallback Body");
            note.SetLocalizationKeys("note.1.title", "note.1.body");

            GameObject go = Track(new GameObject("Interactable"));
            DialogueInteractable dialogue = go.AddComponent<DialogueInteractable>();
            dialogue.SetPromptKey("prompt.talk");

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            LocalizedTMPText locTmp = go.AddComponent<LocalizedTMPText>();
            locTmp.SetKey("ui.header", "Fallback");

            int eventsFired = 0;
            LocalizationService.LanguageChanged += _ => eventsFired++;

            Assert.AreEqual("Письмо", note.ToNoteData().Title);
            Assert.AreEqual("Поговорить", dialogue.GetPromptText());
            Assert.AreEqual("Улики", tmp.text);

            LocalizationService.SetLanguage("en", savePreference: false);
            // In EditMode (outside PlayMode), Unity does not invoke OnEnable() on newly added components.
            locTmp.Refresh();

            Assert.AreEqual(1, eventsFired);
            Assert.AreEqual("Letter", note.ToNoteData().Title);
            Assert.AreEqual("English text", note.ToNoteData().Body);
            Assert.AreEqual("Talk", dialogue.GetPromptText());
            Assert.AreEqual("Evidence", tmp.text);

            // Setting same language does not re-fire LanguageChanged
            LocalizationService.SetLanguage("en", savePreference: false);
            Assert.AreEqual(1, eventsFired);
        }

        [Test]
        public void TextureTable_AndLocalizedRenderer_SwapTextureViaPropertyBlock()
        {
            Texture2D texRu = Track(new Texture2D(4, 4));
            Texture2D texEn = Track(new Texture2D(4, 4));

            LocalizedTextureTableSO texTable = Track(ScriptableObject.CreateInstance<LocalizedTextureTableSO>());
            texTable.SetEntry("tex.letter", "ru", texRu);
            texTable.SetEntry("tex.letter", "en", texEn);

            LocalizationService.RegisterTables(null, texTable);
            LocalizationService.SetLanguage("ru", savePreference: false);

            GameObject quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            MeshRenderer mr = quad.GetComponent<MeshRenderer>();
            LocalizedRendererTexture locTex = quad.AddComponent<LocalizedRendererTexture>();
            locTex.Configure(mr, "tex.letter", texRu, "_BaseMap");

            var mpb = new MaterialPropertyBlock();
            mr.GetPropertyBlock(mpb, 0);
            Assert.AreSame(texRu, mpb.GetTexture("_BaseMap"));

            LocalizationService.SetLanguage("en", savePreference: false);
            locTex.Refresh();
            mr.GetPropertyBlock(mpb, 0);
            Assert.AreSame(texEn, mpb.GetTexture("_BaseMap"));
        }
    }
}
