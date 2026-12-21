using System.Linq;
using MistAndEcho.Core;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.Puzzles;
using MistAndEcho.Evidence;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public sealed class BenchController : MonoBehaviour
{
    public BoolEventChannelSO overlay;
    public EvidenceInventory pocket;
    public MemoryAnchor memory;
    public EvidencePickupInteractable pickup;
    public CipherBoxPuzzle box;
    public KeyLockInteractable door;
    DialogueManager messages;
    public Camera view;
    static GameStateManager pending;
    InteractionSensor sensor;
    Vector3 offset;
    bool inventory;
    string digits, notice;
    float noticeEnd;
    int selected;
    GUIStyle text;
    Transform[] stations;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearPending() => pending = null;

    void Start()
    {
        messages = GetComponent<DialogueManager>();
        sensor = pocket.GetComponent<InteractionSensor>();
        offset = view.transform.position - sensor.transform.position;
        stations = new[]{memory.transform, pickup.transform, box.transform, door.transform};
        box.requested.Raised += OpenBox;
        if (pending == null) return;
        var state = pending;
        pending = null;
        if (!pocket.ImportIds(state.itemIds)) { Notify("Предметы не найдены"); return; }
        if (state.collectedIds.Contains(pickup.evidenceItem.itemId)) pickup.gameObject.SetActive(false);
        if (state.Solved("box")) box.RestoreSolved();
        if (state.Solved("lock")) door.RestoreUnlocked();
        Notify("Прогресс загружен");
    }

    void OnDestroy()
    {
        UIOverlayGate.Release(overlay, this);
        if (box && box.requested) box.requested.Raised -= OpenBox;
    }

    void LateUpdate() => view.transform.position = sensor.transform.position + offset;
    void Notify(string value) { notice = value; noticeEnd = Time.time + 2; }
    void OpenBox(CipherBoxPuzzle box)
    {
        if (box == this.box && UIOverlayGate.Acquire(overlay, this)) digits = "";
    }
    void Close()
    {
        digits = null;
        inventory = false;
        UIOverlayGate.Release(overlay, this);
    }

    void Update()
    {
        var k = Keyboard.current;
        if (k == null) return;
        bool toggle = k.tabKey.wasPressedThisFrame || k.iKey.wasPressedThisFrame;
        if (digits != null)
        {
            if (k.escapeKey.wasPressedThisFrame) { Close(); return; }
            for (int i = 0; i < 10 && digits.Length < box.targetCode.Length; i++)
            {
                var key = i == 0 ? Key.Digit0 : Key.Digit1 + i - 1;
                if (k[key].wasPressedThisFrame || k[Key.Numpad0 + i].wasPressedThisFrame) digits += i;
            }
            if (k.backspaceKey.wasPressedThisFrame && digits.Length > 0) digits = digits.Substring(0, digits.Length - 1);
            if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)
            {
                if (box.TrySubmitCode(digits)) { Close(); Notify("Шкатулка открыта"); }
                else { digits = ""; Notify("Неверный код"); }
            }
            return;
        }
        if (inventory)
        {
            if (toggle || k.escapeKey.wasPressedThisFrame) Close();
            if (k.rightArrowKey.wasPressedThisFrame) selected++;
            if (k.leftArrowKey.wasPressedThisFrame) selected--;
            return;
        }
        if (sensor.IsApproaching || UIOverlayGate.IsLocked(overlay)) return;
        if (toggle)
        {
            selected = 0;
            inventory = UIOverlayGate.Acquire(overlay, this);
        }
        else if (k.f5Key.wasPressedThisFrame)
        {
            var state = new GameStateManager { currentScene = gameObject.scene.name };
            state.Capture(pocket);
            if (box.IsSolved) state.Solve("box");
            if (door.IsUnlocked) state.Solve("lock");
            SaveSystem.Write(state);
            var saved = SaveSystem.Read(gameObject.scene.name);
            Notify(saved != null && saved.itemIds.SequenceEqual(state.itemIds) && saved.solvedIds.SequenceEqual(state.solvedIds)
                ? "Прогресс сохранён" : "Ошибка сохранения");
        }
        else if (k.f9Key.wasPressedThisFrame)
        {
            pending = SaveSystem.Read(gameObject.scene.name);
            if (pending == null) Notify("Нет сохранения");
            else SceneManager.LoadScene(gameObject.scene.name);
        }
    }

    void OnGUI()
    {
        if (!sensor) return;
        text ??= new GUIStyle(GUI.skin.box) { fontSize = 17, wordWrap = true, alignment = TextAnchor.MiddleCenter };
        float scale = Mathf.Min(Screen.width / 900f, Screen.height / 510f);
        if (scale <= 0) return;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
        float w = Screen.width / scale, h = Screen.height / scale;
        void Panel(float y, float height, string label) => GUI.Box(new Rect((w-860)/2, y, 860, height), label, text);
        Panel(10, 58, (memory.IsPulsing ? "Q • Временный слой" : "Стенд механик    •    Сфера: Q    •    Детали A + B = ключ") + "\nWASD — ходьба    Shift — бег    E — действие    Q — память    Tab — предметы    F5 / F9 — запись / загрузка");
        foreach (var station in stations)
        {
            if (!station.gameObject.activeSelf) continue;
            var pos = view.WorldToScreenPoint(station.position + Vector3.up * 1.5f);
            if (pos.z > 0 && pos.y / scale < h-90)
                GUI.Box(new Rect(pos.x/scale-60, h-pos.y/scale-16, 120, 32), station.name, text);
        }
        if (Time.time < noticeEnd) Panel(78,36,notice);
        if (inventory)
        {
            var items = pocket.Items;
            selected = Mathf.Clamp(selected,0,Mathf.Max(0,items.Count-1));
            Panel(h/2-110,220,items.Count == 0 ? "Инвентарь пуст   •   Tab — закрыть" :
                $"{selected+1} / {items.Count}   {items[selected].Title}\n\n{items[selected].Description}\n\n← / → — выбор    Tab — закрыть");
        }
        else if (digits != null) Panel(h/2-54,108,"Шкатулка     " + digits.PadRight(box.targetCode.Length,'_') + "\n0–9 — код    Enter — проверить    Backspace — стереть    Esc — выйти");
        else if (messages.IsDialogueActive)
            Panel(h-136,124,messages.Speaker + "\n" + messages.Text + (messages.IsBlockingMovement ? "\nE / Пробел — дальше    Esc — пропустить" : ""));
        else if (sensor.CurrentPromptState.IsVisible) Panel(h-60,48,"E   " + sensor.CurrentPromptState.PromptText);
    }
}
