using System.IO;
using System.Linq;
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using UnityEngine;
using static MistAndEcho.Narrative.NotebookSpread;

public static partial class RebornChecks
{
    public static void Notebook()
    {
        var state = new GameStateManager { currentScene = "Chapter01_Veil" };
        var book = new NotebookContent(state, null);
        var held = new NotebookReader(book);
        held.Open();
        Check(held.Pages.SequenceEqual(new[] { Arrival }), "Unseen pages");
        state.SetLoreFlag("Lore_L01");
        held.Mark(Marks);
        held.Open();
        Check(held.Current == Arrival && held.Updated(Marks), "New evidence stole the bookmark");
        held.Move(1);
        Check(held.Current == Marks && !held.Updated(Marks) && held.Previous == Arrival && held.Turn > 0, "Evidence outside the journal");
        state.SetStoryFlag("EchoCabinetOpened");
        Check(!book.Drawing && !book.Linked(Home), "Opening drawer is not taking the drawing");
        state.SetLoreFlag("Lore_L05");
        Check(!book.Echo, "Swing echo before learning Q");
        state.SetStoryFlag("QUnlocked");
        Check(book.Echo, "Earlier swing visit not available after learning Q");
        state.SetStoryFlag("RadioPowered");
        Check(book.RadioComplete, "Legacy save should have the radio note");
        state.SetStoryFlag("NoraStarted");
        Check(!book.RadioComplete, "Spoiler before last line");
        held.Open();
        held.Select(Garden);
        state.SetLoreFlag("Lore_L06");
        held.Mark(Kitchen);
        held.Mark(Kitchen);
        var path = Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid() + ".json");
        try
        {
            SaveSystem.Write(state, path);
            var restored = SaveSystem.Read("Chapter01_Veil", path);
            var after = new NotebookContent(restored, null);
            var compact = new NotebookReader(after);
            compact.Open();
            Check(compact.Current == Kitchen && compact.CanEcho && !compact.Updated(Kitchen),
                "Restored garden and kitchen must share a spread with working Q");
            restored.SetLoreFlag("Lore_L03");
            compact.Mark(Kitchen);
            var loaded = new NotebookReader(after);
            loaded.Open();
            Check(loaded.Current == Garden && loaded.Updated(Kitchen), "Lost place after earlier insert and reload");
            loaded.Move(-1);
            Check(loaded.Current == Kitchen && !loaded.Updated(Kitchen) && loaded.Turn < 0, "Stale marker");
            Check(after.Echo && !after.RadioComplete, "Interrupted call or swing lost after restore");
            restored.SetStoryFlag("NoraFinished");
            Check(after.RadioComplete && after.Pages().Last() == Radio, "Finished call missing");
            restored.notebookPlace = "RemovedPage";
            Check(new NotebookReader(after).Current == Arrival, "Unknown bookmark");
        }
        finally { if (File.Exists(path)) File.Delete(path); }
        foreach (var (spread, left, right) in new[] {
            (Marks,"L01","L02"), (Kitchen,"L03","L06"), (Garden,"L04","L05"), (Home,"LetterRead","alice_drawing") })
        foreach (bool reversed in new[] { true, false })
        {
            var s = new GameStateManager();
            var b = new NotebookContent(s, null);
            void Add(string id)
            {
                if (id == "LetterRead") s.SetStoryFlag(id);
                else if (id == "alice_drawing") s.collectedIds.Add(id);
                else s.SetLoreFlag("Lore_" + id);
            }
            Add(reversed ? right : left);
            Check(!b.Linked(spread), "Premature pair: " + spread);
            Add(reversed ? left : right);
            Add(left);
            Check(b.Pages().SequenceEqual(new[] { Arrival, spread }) && b.Linked(spread), "Duplicate or lost pair: " + spread);
        }
        state.SetLoreFlag("Lore_L03");
        var sparse = new GameStateManager();
        sparse.SetLoreFlag("Lore_L03");
        sparse.SetLoreFlag("Lore_L04");
        var paired = new NotebookReader(new NotebookContent(sparse,null));
        paired.Mark(Kitchen);
        paired.Mark(Garden);
        paired.Open();
        Check(paired.HasUpdates && paired.Pages.Count == 2, "Unpaired single finds");
        paired.Select(Garden);
        Check(!paired.HasUpdates && paired.Current == Kitchen, "Both visible finds should be read");
        sparse.SetLoreFlag("Lore_L06");
        paired.Open();
        Check(paired.Current == Garden && paired.Pages.Count == 3, "Lost photo when kitchen expanded");
        var reader = new NotebookReader(book);
        reader.Open();
        reader.SetEcho(true, true, false);
        Check(reader.EchoActive, "Q missing from swing page");
        reader.Move(-1);
        Check(reader.Current == Kitchen && !reader.EchoActive, "Echo leaked into kitchen");
        reader.Zoom(1);
        Check(reader.ZoomSide == 0 && !reader.Back(), "Zoom must stay disabled");
        reader.Open();
        Check(reader.Current == Kitchen, "Lost place");
        reader.Select(Garden);
        reader.SetEcho(true, true, true);
        reader.SetEcho(false, false, true);
        Check(reader.EchoActive, "Toggle mode requires a held key");
        reader.SetEcho(true, true, true);
        Check(!reader.EchoActive, "Toggle mode did not release");
        var route = new GameStateManager();
        route.SetStoryFlag("PostEntered"); route.SetStoryFlag("SchoolYard");
        var ordered = new NotebookReader(new NotebookContent(route,null));
        ordered.Open(); ordered.Select(Post); ordered.Move(1);
        Check(ordered.Current == NotebookSpread.School && ordered.Turn > 0, "Turning from post office to school went backwards");
        ordered.Move(-1);
        Check(ordered.Current == Post && ordered.Turn < 0, "Turning from school to post office went forwards");
        var model = Resources.Load<GameObject>("Notebook/FieldBook");
        Check(model && model.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => r.sharedMesh.blendShapeCount == 12), "Missing Blender leaf poses");
        foreach (var name in new[] { "Linen", "Ivory", "Cups", "Drawing", "Slip", "Envelope", "Garden", "Seat", "Marks", "Photo", "Arrow", "Underline" })
            Check(Resources.Load<Texture2D>("Notebook/" + name), "Missing notebook art: " + name);
        foreach (var name in new[] { "caveat", "badscript", "neucha" })
            Check(Resources.Load<Font>("Notebook/" + name), "Missing notebook hand: " + name);
        foreach (var name in new[] { "Pencil", "Paper" })
            Check(Resources.Load<AudioClip>("Notebook/" + name), "Missing sound: " + name);
        foreach (var clip in new[] { "Start", "Letter", "L01", "L02", "L03", "L04", "L05", "L06", "Outline" })
            Check(Resources.Load<AudioClip>("Chapter01/Journal" + clip), "Missing journal voice: " + clip);
        var shader = Resources.Load<Shader>("Notebook/Binding");
        Check(shader && shader.isSupported && !UnityEditor.ShaderUtil.ShaderHasError(shader), "Notebook shader failed");
        Debug.Log("NOTEBOOK PASS");
    }
}
