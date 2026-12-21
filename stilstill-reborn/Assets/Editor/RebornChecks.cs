using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Puzzles;

[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static partial class RebornChecks
{
    static void Check(bool ok, string detail)
    {
        if (!ok) throw new InvalidOperationException(detail);
    }

    public static void Core()
    {
        Check(Application.productName == "stilstill-reborn", "Product must have its own save directory");
        var root = new GameObject("Test");
        var file = Path.Combine(Application.temporaryCachePath, Guid.NewGuid() + ".json");
        try
        {
            var items = AssetDatabase.FindAssets("t:EvidenceItemSO").Select(id =>
                AssetDatabase.LoadAssetAtPath<EvidenceItemSO>(AssetDatabase.GUIDToAssetPath(id))).ToArray();
            var part = items.Single(x => x.itemId == "part-a");
            Check(part.combinePartner && part.combinedResult, "Lost evidence references");
            var inventory = root.AddComponent<EvidenceInventory>();
            inventory.AddItem(part);
            Check(!inventory.AddItem(part) && inventory.ExportIds().Count == 1, "Duplicate evidence");
            inventory.AddItem(part.combinePartner);
            Check(inventory.HasItem(part.combinedResult) && inventory.Items.Count == 1, "Fragments did not combine");
            var puzzle = root.AddComponent<CipherBoxPuzzle>();
            Check(!puzzle.TrySubmitCode("000") && !puzzle.IsSolved, "Wrong combination accepted");
            var state = new GameStateManager { currentScene = "MechanicsLab", itemIds = inventory.ExportIds() };
            SaveSystem.Write(state, file);
            var restored = SaveSystem.Read("MechanicsLab", file);
            Check(restored != null && restored.itemIds.SequenceEqual(state.itemIds), "Checkpoint round-trip");
            Check(SaveSystem.Read("Other", file) == null, "Save belongs to a different scene");
            Check(FieldLinePuzzle.RoutesToOutput(2,1,3,3) && !FieldLinePuzzle.RoutesToOutput(2,1,3,2), "Routing");
            Check(PhotoAlignmentPuzzle.Match(PhotoAlignmentPuzzle.Frame.Second, true), "Alignment");
            Check(!AssetDatabase.FindAssets("t:DialogueSequenceSO").Any(), "Old dialogue assets");
            Check(AssetDatabase.FindAssets("t:Scene", new[]{"Assets"}).Length == 1, "Expected the sandbox only");
            Debug.Log("REBORN CORE PASS");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            if (File.Exists(file)) File.Delete(file);
        }
    }
}
