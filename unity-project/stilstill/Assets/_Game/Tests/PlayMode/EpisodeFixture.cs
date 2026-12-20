#if UNITY_EDITOR
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Narrative;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MistAndEcho.Tests.PlayMode
{
    // Private state and event channels; never touch a player's save data.
    public abstract class EpisodeFixture
    {
        protected const string A = "Assets/_Game/";
        protected GameObject root;
        protected BoolEventChannelSO overlay;
        protected DialogueEventChannelSO bus;
        protected DialogueManager talk;
        protected GameStateManager state;
        protected EvidenceInventory pocket;

        [SetUp]
        public void SetUpEpisode()
        {
            root = new GameObject("Episode fixture");
            state = new GameStateManager();
            overlay = ScriptableObject.CreateInstance<BoolEventChannelSO>();
            bus = ScriptableObject.CreateInstance<DialogueEventChannelSO>();
            pocket = root.AddComponent<EvidenceInventory>();
            pocket.catalog = new[] { Item("Photo_Ashwick_A"), Item("Photo_Ashwick_B"), Item("Photo_Ashwick_Full") };
            talk = root.AddComponent<DialogueManager>();
            talk.Configure(bus, overlay, null);
        }

        protected static T Read<T>(string relative) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(A + relative);
            Assert.IsNotNull(asset, relative);
            return asset;
        }

        protected static DialogueSequenceSO Line(string id) =>
            Read<DialogueSequenceSO>("ScriptableObjects/Dialogue/DLG_" + id + ".asset");
        protected static EvidenceItemSO Item(string id) =>
            Read<EvidenceItemSO>("ScriptableObjects/Evidence/EV_" + id + ".asset");
        protected Transform Point(string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(root.transform, false);
            return child;
        }
        protected void Finish()
        {
            Assert.IsNotNull(talk.CurrentSequence);
            var sequence = talk.CurrentSequence;
            for (int i = 0; i < sequence.Lines.Count; i++) talk.AdvanceOrComplete();
            Assert.AreNotSame(sequence, talk.CurrentSequence);
        }
        [TearDown]
        public void TearDownEpisode()
        {
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(overlay);
            Object.DestroyImmediate(bus);
        }
    }
}
#endif
