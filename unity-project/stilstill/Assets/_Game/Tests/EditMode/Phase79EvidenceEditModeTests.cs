#if UNITY_EDITOR
using System.Linq;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MistAndEcho.Tests.EditMode
{
    // Content preflight, not a substitute for human staging, blind play or a Win64 route.
    public sealed class Phase79EvidenceEditModeTests
    {
        const string A="Assets/_Game/";
        DialogueSequenceSO D(string id)=>AssetDatabase.LoadAssetAtPath<DialogueSequenceSO>(A+"ScriptableObjects/Dialogue/DLG_"+id+".asset");
        LocalizedStringTableSO T=>AssetDatabase.LoadAssetAtPath<LocalizedStringTableSO>(A+"ScriptableObjects/Localization/LocalizationStrings.asset");
        [TestCase("46_April",20)] [TestCase("29_TicketEcho",5)] [TestCase("47_Coat",16)] [TestCase("48_Letter",2)] [TestCase("49_Thursday",26)]
        [TestCase("32_Confession",8)] [TestCase("32_Ticket",2)] [TestCase("50_Door",7)] [TestCase("51_Table",3)]
        public void BothLanguagesHaveEveryLine(string id,int count)
        {
            var sequence=D(id);Assert.IsNotNull(sequence);Assert.AreEqual(count,sequence.Lines.Count);
            foreach(var line in sequence.Lines){Assert.IsTrue(T.TryGet(line.textKey,"ru",out var ru),line.textKey);Assert.IsTrue(T.TryGet(line.textKey,"en",out var en),line.textKey);
                Assert.IsFalse(string.IsNullOrWhiteSpace(ru)||string.IsNullOrWhiteSpace(en));if(ru!="Rye.")Assert.AreNotEqual(ru,en,line.textKey);}
        }
        [Test] public void ThursdayKeepsKnocksAnonymousAndEndsInThePresent()
        {
            var q=D("49_Thursday");Assert.IsFalse(q.AllowManualAdvance);var l=q.Lines;
            Assert.IsTrue(T.TryGet(l[22].textKey,"en",out var first));Assert.IsTrue(T.TryGet(l[23].textKey,"en",out var second));
            StringAssert.Contains("knock",first);StringAssert.Contains("fainter",second);Assert.IsEmpty(l[22].speakerKey);Assert.IsEmpty(l[23].speakerKey);
            StringAssert.Contains("мокрая",l[l.Count-1].text);
        }
        [Test] public void AprilDoesNotDateTheFireAndPorchBoltFollowsIdentity()
        {
            string q=string.Join(" ",D("46_April").Lines.Select(x=>x.text));StringAssert.DoesNotContain("пожар",q);StringAssert.Contains("ножниц",q.ToLowerInvariant());
            var d=D("50_Door").Lines;Assert.AreEqual("Это Rye.",d[d.Count-2].text);StringAssert.Contains("засов",d[d.Count-1].text);
        }
        [Test] public void LedgerHasTwoSidesAndOneCrossingInBothLanguages()
        {
            var local=AssetDatabase.LoadAssetAtPath<LocalizedStringTableSO>(A+"ScriptableObjects/Localization/StationLedgerStrings.asset");
            Assert.IsNotNull(local);Assert.AreEqual(13,local.Entries.Count);
            foreach(var entry in local.Entries){Assert.IsTrue(local.TryGet(entry.key,"ru",out var ru));Assert.IsTrue(local.TryGet(entry.key,"en",out var en));
                StringAssert.DoesNotContain("обратный билет",ru.ToLowerInvariant());StringAssert.DoesNotContain("return ticket",en.ToLowerInvariant());}
            Assert.IsTrue(local.TryGet("station.ledger.order28.front","en",out var face));StringAssert.Contains("R. / A.",face);StringAssert.Contains("One boarding punch",face);
            Assert.IsTrue(local.TryGet("station.ledger.order28.back","ru",out var back));StringAssert.Contains("сдачи",back);
        }
    }
}
#endif
