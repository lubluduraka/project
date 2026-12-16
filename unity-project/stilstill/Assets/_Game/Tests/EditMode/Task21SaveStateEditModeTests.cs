using System;
using System.IO;
using System.Linq;
using MistAndEcho.Core;
using MistAndEcho.UI;
using NUnit.Framework;

namespace MistAndEcho.Tests.EditMode
{
    public sealed class Task21SaveStateEditModeTests
    {
        private string directory, path;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "Mist21_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            path = Path.Combine(directory, CheckpointSaveProbe.DefaultSaveFileName);
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(directory, true);
        }

        private GameStateManager Resume(string scene)
        {
            Assert.IsTrue(CheckpointSaveProbe.TryReadValidCheckpoint(out var info, path));
            Assert.AreEqual(scene, info.SceneName);
            var state = SaveSystem.Read(scene, path);
            Assert.IsNotNull(state);
            Assert.AreEqual(2, state.schemaVersion);
            Assert.AreEqual(state.questStepId ?? "", info.QuestStepId);
            return state;
        }

        [TestCase(PrologueStages.ShipwreckDone)]
        [TestCase(PrologueStages.CabinAwake)]
        [TestCase(PrologueStages.RoundStarted)]
        [TestCase(PrologueStages.CrateFound)]
        [TestCase(PrologueStages.LanternsLit)]
        [TestCase(PrologueStages.BoatReplied)]
        [TestCase(PrologueStages.SupperDone)]
        [TestCase(PrologueStages.NightComplete)]
        public void SaveSystemRead_WorksWithoutColdLighterInInventory(string stage)
        {
            var state = new GameStateManager { currentScene = SceneLoader.Shore, prologueStage = stage };
            SaveSystem.Write(state, path);
            File.WriteAllText(path + ".tmp", "{");
            var loaded = Resume(SceneLoader.Shore);
            Assert.IsEmpty(loaded.itemIds);
            Assert.AreEqual(stage, loaded.prologueStage);
            Assert.IsNull(SaveSystem.Read(SceneLoader.House, path));

            state.Solve(StoryFactIds.Truth);
            state.Solve(StoryFactIds.TicketInspected);
            state.Solve(StoryFactIds.ConfirmedB);
            SaveSystem.Write(state, path);
            Assert.IsFalse(File.Exists(path + ".tmp"));
            loaded = Resume(SceneLoader.Shore);
            Assert.IsEmpty(loaded.itemIds);
            Assert.AreEqual(GameStateManager.EndingB, loaded.endingChoice);
            Assert.IsFalse(loaded.epilogueCompleted);
        }

        [TestCase(SceneLoader.Shore, "shore.key", "", false)]
        [TestCase(SceneLoader.Shore, "shore.exit", "\"Zone_01_Shore.gate\"", true)]
        [TestCase(SceneLoader.House, "house.talk", "", true)]
        [TestCase(SceneLoader.House, "garden.cross", "\"Zone_01_Shore.gate\"", true)]
        [TestCase(SceneLoader.Tower, "tower.choice", "\"truth\"", true)]
        public void LegacySlots_MigrateCleanlyPerZone(string scene, string step, string facts, bool hadKey)
        {
            // Use raw JSON. Serializing a new GameStateManager would add the v2 fields.
            string raw = "{\"currentScene\":\"" + scene + "\",\"questStepId\":\"" + step +
                         "\",\"solvedIds\":[" + facts + "],\"itemIds\":[\"ColdLighter\",\"ColdLighter\"]}";
            File.WriteAllText(path, raw);
            var state = Resume(scene);
            Assert.AreEqual(raw, File.ReadAllText(path), "A probe must not overwrite v1");
            Assert.AreEqual(step, state.questStepId);
            Assert.AreEqual(1, state.itemIds.Count(id => id == "ColdLighter"));
            Assert.AreEqual(hadKey ? 1 : 0, state.itemIds.Count(id => id == GameStateManager.ShoreKey));
            Assert.AreEqual(hadKey, state.collectedIds.Contains(GameStateManager.ShoreKey));
            Assert.AreEqual(hadKey, state.Solved(StoryFactIds.MorningKeyGiven));
            Assert.AreEqual(hadKey, state.Solved(StoryFactIds.ShoreGateOpened));
            if (!hadKey) Assert.IsTrue(state.Solved(StoryFactIds.Rescued));
            Assert.AreEqual(SwingPhotoStates.Missed, state.swingPhotoState);
            Assert.IsFalse(state.swingJarMemory);
            if (scene == SceneLoader.Tower)
            {
                Assert.IsTrue(state.Solved(StoryFactIds.TowerBox));
                Assert.IsTrue(state.CanInspectTicket);
                Assert.IsFalse(state.CanRevealTicket);
            }
            SaveSystem.Write(state, path);
            var reloaded = Resume(scene);
            CollectionAssert.AreEqual(state.itemIds, reloaded.itemIds);
            CollectionAssert.AreEqual(state.solvedIds, reloaded.solvedIds);
        }

        [Test]
        public void AlreadyReturnedKeyAndCompletedLegacyEndingStayFinal()
        {
            File.WriteAllText(path, "{\"schemaVersion\":1,\"currentScene\":\"Zone_03_Tower\"," +
                "\"solvedIds\":[\"truth\",\"ending.a.key_returned\"]}");
            Assert.IsFalse(Resume(SceneLoader.Tower).itemIds.Contains(GameStateManager.ShoreKey));
            const string final = "{\"currentScene\":\"Zone_01_Shore\",\"endingChoice\":\"EndingB\"}";
            File.WriteAllText(path, final);
            Assert.IsFalse(CheckpointSaveProbe.TryReadValidCheckpoint(out var info, path));
            Assert.IsTrue(info.EpilogueCompleted);
            Assert.AreEqual(GameStateManager.EndingB, info.EndingChoice);
            Assert.IsNull(SaveSystem.Read(SceneLoader.Shore, path));
            Assert.AreEqual(final, File.ReadAllText(path));
        }

        [TestCase("{\"currentScene\":\"Zone_01_Shore\",\"itemIds\":[123]}")]
        [TestCase("{\"currentScene\":\"Zone_02_House\",\"currentScene\":\"Zone_01_Shore\"}")]
        [TestCase("")]
        [TestCase("{{CORRUPTED_DATA")]
        [TestCase("{bad}")]
        [TestCase("{}")]
        [TestCase("{\"currentScene\":\"MainMenu\"}")]
        [TestCase("{\"sceneName\":\"Zone_01_Shore\"}")]
        [TestCase("{\"currentScene\":\"Zone_01_Shore\",\"schemaVersion\":3}")]
        [TestCase("{\"currentScene\":\"Zone_01_Shore\",\"schemaVersion\":2}")]
        [TestCase("{\"currentScene\":\"Zone_01_Shore\",\"schemaVersion\":2,\"itemIds\":null,\"collectedIds\":[],\"solvedIds\":[]}")]
        [TestCase("{\"currentScene\":\"Zone_01_Shore\",\"swingPhotoState\":\"Unknown\"}")]
        public void CorruptedOrEmptySave_ReturnsNullWithoutException(string raw)
        {
            Assert.IsFalse(CheckpointSaveProbe.HasValidCheckpoint(path));
            File.WriteAllText(path, raw);
            Assert.IsNull(SaveSystem.Read(SceneLoader.Shore, path));
            Assert.IsFalse(CheckpointSaveProbe.HasValidCheckpoint(path));
        }

        [TestCase(SwingPhotoStates.Together, true)]
        [TestCase(SwingPhotoStates.Late, true)]
        [TestCase(SwingPhotoStates.Missed, true)]
        [TestCase(SwingPhotoStates.Missed, false)]
        public void SwingPhotoAndJarMemory_AreIndependentAndWriteOnce(string result, bool jar)
        {
            var state = new GameStateManager { currentScene = SceneLoader.House };
            state.Solve(StoryFactIds.SwingVisited);
            if (jar) Assert.IsTrue(state.Solve(StoryFactIds.SwingJar));
            SaveSystem.Write(state, path);
            var retry = Resume(SceneLoader.House);
            Assert.IsFalse(retry.swingPhotoRecorded);
            Assert.IsFalse(retry.RecordSwingPhoto("invalid"));
            Assert.IsTrue(retry.RecordSwingPhoto(result));
            SaveSystem.Write(retry, path);
            var loaded = Resume(SceneLoader.House);
            Assert.IsFalse(loaded.RecordSwingPhoto(SwingPhotoStates.Late));
            Assert.AreEqual(result, loaded.swingPhotoState);
            Assert.AreEqual(jar, loaded.swingJarMemory);
            Assert.AreEqual(jar, loaded.Solved(StoryFactIds.SwingJar));
            Assert.AreEqual(!jar, loaded.Solve(StoryFactIds.SwingJar));
            Assert.IsFalse(loaded.Solve(StoryFactIds.SwingJar));
            Assert.AreEqual(result, loaded.swingPhotoState);
            Assert.IsEmpty(loaded.itemIds);
        }

        [Test]
        public void RoundCheckpointsDoNotAwardAMorningKey()
        {
            var state = new GameStateManager { currentScene = SceneLoader.Shore };
            Assert.IsTrue(state.Solve(StoryFactIds.Rescued));
            Assert.IsTrue(state.Solve(StoryFactIds.RoundStarted));
            Assert.IsTrue(state.Solve(StoryFactIds.CrateFound));
            Assert.IsFalse(state.Solve(StoryFactIds.RoundStarted));
            SaveSystem.Write(state, path);
            state = Resume(SceneLoader.Shore);
            Assert.AreEqual(PrologueStages.CrateFound, state.prologueStage);
            Assert.IsFalse(state.Solved(StoryFactIds.MorningKeyGiven));
            Assert.IsFalse(state.itemIds.Contains(GameStateManager.ShoreKey));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TicketChoiceKeyAndCreditsAreSeparateCheckpoints(bool a)
        {
            var state = new GameStateManager { currentScene = SceneLoader.Tower };
            state.itemIds.Add(GameStateManager.ShoreKey);
            state.Solve(StoryFactIds.Ebb);
            Assert.IsFalse(state.Solve(StoryFactIds.TicketInspected));
            Assert.IsFalse(state.CanRevealTicket);
            state.Solve(StoryFactIds.Truth);
            Assert.IsFalse(state.Solve(StoryFactIds.ConfirmedB));
            Assert.IsTrue(state.Solve(StoryFactIds.TicketInspected));
            Assert.IsTrue(state.CanRevealTicket);
            Assert.IsTrue(state.Solve(a ? StoryFactIds.ConfirmedA : StoryFactIds.ConfirmedB));
            Assert.IsFalse(state.Solve(a ? StoryFactIds.ConfirmedB : StoryFactIds.ConfirmedA));
            SaveSystem.Write(state, path);
            state = Resume(SceneLoader.Tower);
            Assert.IsTrue(state.Solved(StoryFactIds.Ebb));
            Assert.IsTrue(state.CanRevealTicket);
            Assert.Contains(GameStateManager.ShoreKey, state.itemIds);
            Assert.IsFalse(state.Solve(a ? StoryFactIds.KeyReturnedB : StoryFactIds.KeyReturnedA));
            Assert.IsTrue(state.Solve(a ? StoryFactIds.KeyReturnedA : StoryFactIds.KeyReturnedB));
            SaveSystem.Write(state, path);
            state = Resume(SceneLoader.Tower);
            Assert.IsEmpty(state.itemIds);
            Assert.IsTrue(state.Solve(a ? StoryFactIds.CompletedA : StoryFactIds.CompletedB));
            SaveSystem.Write(state, path);
            Assert.IsFalse(CheckpointSaveProbe.TryReadValidCheckpoint(out var info, path));
            Assert.IsTrue(info.EpilogueCompleted);
            Assert.AreEqual(a ? GameStateManager.EndingA : GameStateManager.EndingB, info.EndingChoice);
            Assert.IsNull(SaveSystem.Read(SceneLoader.Tower, path));
        }
    }
}
