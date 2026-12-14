using System.Collections.Generic;
using MistAndEcho.Core;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using NUnit.Framework;
using UnityEngine;

namespace MistAndEcho.Tests.EditMode
{
    public sealed class Task04InteractionNarrativeEditModeTests
    {
        private readonly List<Object> _createdObjects = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            UIOverlayGate.ResetAll();
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                    Object.DestroyImmediate(_createdObjects[i]);
            }
            _createdObjects.Clear();
        }

        private T Track<T>(T obj) where T : Object
        {
            _createdObjects.Add(obj);
            return obj;
        }

        [Test]
        public void UIOverlayGate_RefCountsOverlappingOwners_AndHandlesEdgeCases()
        {
            BoolEventChannelSO channel = Track(ScriptableObject.CreateInstance<BoolEventChannelSO>());
            List<bool> raisedValues = new List<bool>();
            channel.Raised += v => raisedValues.Add(v);

            object ownerA = new object();
            object ownerB = new object();

            // Null checks
            Assert.IsFalse(UIOverlayGate.Acquire(null, ownerA));
            Assert.IsFalse(UIOverlayGate.Acquire(channel, null));
            Assert.IsFalse(UIOverlayGate.Release(channel, ownerA));
            Assert.AreEqual(0, raisedValues.Count);

            // First acquire raises true
            Assert.IsTrue(UIOverlayGate.Acquire(channel, ownerA));
            Assert.AreEqual(new[] { true }, raisedValues.ToArray());
            Assert.IsTrue(UIOverlayGate.IsLocked(channel));
            Assert.AreEqual(1, UIOverlayGate.GetLockCount(channel));

            // Duplicate acquire by same owner is idempotent
            Assert.IsFalse(UIOverlayGate.Acquire(channel, ownerA));
            Assert.AreEqual(1, raisedValues.Count);

            // Second owner overlaps without re-raising
            Assert.IsTrue(UIOverlayGate.Acquire(channel, ownerB));
            Assert.AreEqual(1, raisedValues.Count);
            Assert.AreEqual(2, UIOverlayGate.GetLockCount(channel));

            // Releasing ownerA keeps overlay locked because ownerB is still open
            Assert.IsTrue(UIOverlayGate.Release(channel, ownerA));
            Assert.AreEqual(1, raisedValues.Count);
            Assert.IsTrue(UIOverlayGate.IsLocked(channel));

            // Releasing ownerB drops count to 0 -> raises false
            Assert.IsTrue(UIOverlayGate.Release(channel, ownerB));
            Assert.AreEqual(new[] { true, false }, raisedValues.ToArray());
            Assert.IsFalse(UIOverlayGate.IsLocked(channel));

            // Double release is a safe no-op
            Assert.IsFalse(UIOverlayGate.Release(channel, ownerB));
            Assert.AreEqual(2, raisedValues.Count);

            // LIFO stack ownership: ownerB acquired on top of ownerA makes ownerB the top owner
            Assert.IsTrue(UIOverlayGate.Acquire(channel, ownerA));
            Assert.IsTrue(UIOverlayGate.IsTopOwner(channel, ownerA));
            Assert.IsFalse(UIOverlayGate.IsTopOwner(channel, ownerB));

            Assert.IsTrue(UIOverlayGate.Acquire(channel, ownerB));
            Assert.IsFalse(UIOverlayGate.IsTopOwner(channel, ownerA));
            Assert.IsTrue(UIOverlayGate.IsTopOwner(channel, ownerB));

            // Releasing top ownerB returns top ownership to ownerA and records release frame
            Assert.IsTrue(UIOverlayGate.Release(channel, ownerB));
            Assert.IsTrue(UIOverlayGate.IsTopOwner(channel, ownerA));
            Assert.AreEqual(Time.frameCount, UIOverlayGate.GetLastReleaseFrame(channel));

            Assert.IsTrue(UIOverlayGate.Release(channel, ownerA));
            Assert.IsFalse(UIOverlayGate.IsLocked(channel));
        }

        [Test]
        public void DialogueInteractable_HandlesFirstRepeatAndOneShotSequences()
        {
            DialogueEventChannelSO channel = Track(ScriptableObject.CreateInstance<DialogueEventChannelSO>());
            DialogueSequenceSO intro = Track(ScriptableObject.CreateInstance<DialogueSequenceSO>());
            intro.Configure("intro", new List<DialogueLine> { new DialogueLine("NPC", "Hello") });

            DialogueSequenceSO repeat = Track(ScriptableObject.CreateInstance<DialogueSequenceSO>());
            repeat.Configure("repeat", new List<DialogueLine> { new DialogueLine("NPC", "Again") });

            GameObject go = Track(new GameObject("TestNPC"));
            DialogueInteractable interactable = go.AddComponent<DialogueInteractable>();

            // Unconfigured cannot interact
            Assert.IsFalse(interactable.CanInteract());

            List<DialogueSequenceSO> received = new List<DialogueSequenceSO>();
            channel.Raised += seq => received.Add(seq);

            interactable.Configure("Поговорить", intro, channel, repeat, isOneShot: false);
            Assert.IsTrue(interactable.CanInteract());
            Assert.AreEqual("Поговорить", interactable.GetPromptText());

            interactable.Interact(new PlayerContext(null, null, null));
            interactable.Interact(new PlayerContext(null, null, null));

            Assert.AreEqual(2, received.Count);
            Assert.AreSame(intro, received[0]);
            Assert.AreSame(repeat, received[1]);

            // One-shot disables further interaction after first use
            interactable.ResetInteractionState();
            interactable.Configure("Спросить", intro, channel, repeatSequence: null, isOneShot: true);
            Assert.IsTrue(interactable.CanInteract());
            interactable.Interact(new PlayerContext(null, null, null));
            Assert.IsFalse(interactable.CanInteract());
        }

        [Test]
        public void ReadableNoteInteractable_SupportsNoteAssetInlineFallbackAndEmptyGuard()
        {
            NoteEventChannelSO channel = Track(ScriptableObject.CreateInstance<NoteEventChannelSO>());
            List<NoteData> openedNotes = new List<NoteData>();
            channel.Raised += data => openedNotes.Add(data);

            GameObject go = Track(new GameObject("TestNote"));
            ReadableNoteInteractable noteComp = go.AddComponent<ReadableNoteInteractable>();

            // Empty note cannot be interacted with
            noteComp.ConfigureInline("Прочитать", "", "   ", channel);
            Assert.IsFalse(noteComp.CanInteract());

            // Inline note works
            noteComp.ConfigureInline("Прочитать лист", "Заголовок", "Текст письма", channel, "— Автор");
            Assert.IsTrue(noteComp.CanInteract());
            Assert.AreEqual("Прочитать лист", noteComp.GetPromptText());

            noteComp.Interact(new PlayerContext(null, null, null));
            Assert.AreEqual(1, openedNotes.Count);
            Assert.AreEqual("Заголовок", openedNotes[0].Title);
            Assert.AreEqual("Текст письма", openedNotes[0].Body);
            Assert.AreEqual("— Автор", openedNotes[0].Footer);

            // ReadableNoteSO asset takes precedence and respects oneShot
            ReadableNoteSO so = Track(ScriptableObject.CreateInstance<ReadableNoteSO>());
            so.Configure("BurnedLetter_Part1", "Обгоревший кусок письма", "Сынок, если ты вернёшься...", "— Родители");

            noteComp.ResetReadState();
            noteComp.Configure("Осмотреть письмо", so, channel, isOneShot: true);
            Assert.IsTrue(noteComp.CanInteract());

            noteComp.Interact(new PlayerContext(null, null, null));
            Assert.AreEqual(2, openedNotes.Count);
            Assert.AreEqual("BurnedLetter_Part1", openedNotes[1].NoteId);
            Assert.AreEqual("Обгоревший кусок письма", openedNotes[1].Title);
            Assert.IsFalse(noteComp.CanInteract());
        }

        [Test]
        public void InteractionPromptState_ValueEqualityWorksCorrectly()
        {
            InteractionPromptState a = new InteractionPromptState(true, "E", "Поговорить", null);
            InteractionPromptState b = new InteractionPromptState(true, "E", "Поговорить", null);
            InteractionPromptState c = new InteractionPromptState(true, "E", "Прочитать", null);

            Assert.IsTrue(a == b);
            Assert.IsTrue(a != c);
            Assert.IsFalse(InteractionPromptState.Hidden.IsVisible);
        }
    }
}
