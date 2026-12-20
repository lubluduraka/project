#if UNITY_EDITOR
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MistAndEcho.Tests.EditMode
{
    public sealed class Task26WitnessViewEditModeTests
    {
        [TestCase(false,false,"Street")]
        [TestCase(false,true,"StreetPhoto")]
        [TestCase(true,false,"Reminder")]
        [TestCase(true,true,"Confirmed")]
        public void MatrixContainsTwoLanguagesAndNoPuzzleSolution(bool met,bool photo,string id)
        {
            const string a="Assets/_Game/";
            var table=AssetDatabase.LoadAssetAtPath<LocalizedStringTableSO>(a+"ScriptableObjects/Localization/LocalizationStrings.asset");
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(a+"Prefabs/Expansion/Dialogue/PF_WitnessView.prefab");
            var witness=source.GetComponent<NeighbourWitnessDialogue>();
            var seq=witness.Select(met,photo);
            Assert.AreEqual("DLG_26_"+id,seq.SequenceId);
            Assert.IsTrue(seq.HasLines); Assert.IsFalse(seq.AllowSkip);
            foreach (var phrase in seq.Lines)
            foreach (var lang in new[]{"ru","en"})
            {
                Assert.IsTrue(table.TryGet(phrase.textKey,lang,out var text),phrase.textKey);
                Assert.IsNotEmpty(text);
                Assert.IsFalse(text.Contains("417")||text.Contains("4 / 17")||text.Contains("three wheels"));
                Assert.IsTrue(table.TryGet(phrase.speakerKey,lang,out _));
            }
        }
    }
}
#endif
