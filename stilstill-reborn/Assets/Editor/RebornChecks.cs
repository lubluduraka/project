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
            state.SetStoryFlag("QUnlocked");
            state.SetLoreFlag("Lore_L01");
            Check(state.HasStoryFlag("QUnlocked") && state.HasLoreFlag("Lore_L01"), "Story/lore flag setters");
            Check(!state.SetLoreFlag("Lore_L01"), "Duplicate lore flag should be ignored");
            Check(!state.HasStoryFlag("Lore_L01"), "Lore flag must never set story flag");

            Check(SaveSystem.Write(state, file), "First save failed");
            Check(SaveSystem.Write(state, file), "Could not replace the first save");
            Check(!SaveSystem.Write(state, Path.Combine(file, "unwritable.json")), "Write error reported as success");
            var restored = SaveSystem.Read("MechanicsLab", file);
            Check(restored != null && restored.itemIds.SequenceEqual(state.itemIds), "Checkpoint round-trip");
            Check(restored.HasStoryFlag("QUnlocked") && restored.HasLoreFlag("Lore_L01"), "Story/lore flag round-trip");
            Check(SaveSystem.Read("Other", file) == null, "Save belongs to a different scene");

            // Canonical Q EchoObject & Q1 EchoCabinetPuzzle verification
            var echoRoot = new GameObject("EchoTest");
            var echoCtrl = root.AddComponent<MistAndEcho.Player.MemoryFlashController>();
            echoCtrl.echoModeEnabled = true;
            echoCtrl.qUnlocked = true;
            var vis = new GameObject("EchoVisual");
            vis.transform.SetParent(echoRoot.transform, false);
            var col = vis.AddComponent<BoxCollider>();
            var eo = echoRoot.AddComponent<EchoObject>();
            eo.controller = echoCtrl;
            eo.state = EchoObjectState.EchoAnchored;
            eo.echoVisuals = new[] { vis };
            eo.stateColliders = new Collider[] { col };
            eo.ApplyState(false);
            Check(!vis.activeSelf && !col.enabled, "EchoAnchored must hide & disable collider when Q is off");
            eo.ApplyState(true);
            Check(vis.activeSelf && col.enabled, "EchoAnchored must show & enable collider when Q is on");
            eo.state = EchoObjectState.EchoHidden;
            eo.ApplyState(true);
            Check(vis.activeSelf && !col.enabled, "EchoHidden must show without collider when Q is on");
            eo.PromoteToPersistent();
            eo.ApplyState(false);
            Check(vis.activeSelf && col.enabled, "Persistent must remain visible/collidable when Q is off");

            var batt = new GameObject("Battery");
            var cab = echoRoot.AddComponent<EchoCabinetPuzzle>();
            cab.echoController = echoCtrl;
            cab.batteryPickup = batt;
            cab.enabled = true;
            echoCtrl.SetEchoActiveOverride(false);
            Check(!cab.CanInteract(), "Q1 cabinet must not be interactable when Q is off");
            echoCtrl.SetEchoActiveOverride(true);
            Check(cab.CanInteract(), "Q1 cabinet must be interactable when Q is on");
            cab.Interact(null);
            Check(cab.isOpened && batt.activeSelf, "Q1 cabinet must reveal battery on interact");
            echoCtrl.SetEchoActiveOverride(false);
            Check(batt.activeSelf, "Battery must stay active after Q is released");
            UnityEngine.Object.DestroyImmediate(batt);
            UnityEngine.Object.DestroyImmediate(echoRoot);

            Check(FieldLinePuzzle.RoutesToOutput(2,1,3,3) && !FieldLinePuzzle.RoutesToOutput(2,1,3,2), "Routing");
            Check(PhotoAlignmentPuzzle.Match(PhotoAlignmentPuzzle.Frame.Second, true), "Alignment");
            Check(!AssetDatabase.FindAssets("t:DialogueSequenceSO").Any(), "Old dialogue assets");
            Check(AssetDatabase.FindAssets("t:Scene", new[]{"Assets"}).Length >= 1, "Expected at least sandbox scene");
            Debug.Log("REBORN CORE PASS");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            if (File.Exists(file)) File.Delete(file);
        }
    }
}
