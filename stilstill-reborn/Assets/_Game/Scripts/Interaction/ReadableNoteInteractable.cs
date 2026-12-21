using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using UnityEngine;

namespace MistAndEcho.Interaction
{
    /// <summary>
    /// World interactable for letters, diaries, and environmental notes.
    /// Reads either a data-driven <see cref="ReadableNoteSO"/> or inline fallback fields
    /// and raises <see cref="NoteEventChannelSO"/> for <see cref="NoteReaderUI"/>.
    /// </summary>
    public sealed class ReadableNoteInteractable : MonoBehaviour, IInteractable
    {
        [Header("Prompt")]
        [SerializeField] private string promptText = "Прочитать записку";
        [SerializeField] private string promptKey = string.Empty;

        [Header("Note Data")]
        [Tooltip("Optional ScriptableObject note asset. When assigned, overrides inline fields below.")]
        [SerializeField] private ReadableNoteSO noteAsset;
        [SerializeField] private string noteTitle = "Записка";
        [TextArea(4, 12)]
        [SerializeField] private string noteBody = string.Empty;
        [SerializeField] private string noteFooter = string.Empty;
        [SerializeField] private bool oneShot;

        [Header("Event Channel")]
        [SerializeField] private NoteEventChannelSO onNoteRequested;

        private bool _hasBeenRead;

        public bool HasBeenRead => _hasBeenRead;

        public string GetPromptText()
        {
            string fallback = string.IsNullOrWhiteSpace(promptText) ? "Прочитать" : promptText;
            return LocalizationService.GetText(promptKey, fallback);
        }

        public void SetPromptKey(string localizationKey)
        {
            promptKey = localizationKey ?? string.Empty;
        }

        public bool CanInteract()
        {
            if (!isActiveAndEnabled)
                return false;

            if (oneShot && _hasBeenRead)
                return false;

            return onNoteRequested != null && BuildNoteData().IsValid;
        }

        public void Interact(PlayerContext context)
        {
            if (!CanInteract())
                return;

            NoteData data = BuildNoteData();
            _hasBeenRead = true;
            onNoteRequested.Raise(data);
        }

        public NoteData BuildNoteData()
        {
            if (noteAsset != null)
                return noteAsset.ToNoteData();

            return new NoteData(gameObject.name, noteTitle, noteBody, noteFooter);
        }

        public void ResetReadState()
        {
            _hasBeenRead = false;
        }

        public void Configure(
            string prompt,
            ReadableNoteSO asset,
            NoteEventChannelSO noteChannel,
            bool isOneShot = false)
        {
            promptText = prompt ?? "Прочитать записку";
            noteAsset = asset;
            onNoteRequested = noteChannel;
            oneShot = isOneShot;
        }

        public void ConfigureInline(
            string prompt,
            string title,
            string body,
            NoteEventChannelSO noteChannel,
            string footer = "",
            bool isOneShot = false)
        {
            promptText = prompt ?? "Прочитать записку";
            noteAsset = null;
            noteTitle = title ?? string.Empty;
            noteBody = body ?? string.Empty;
            noteFooter = footer ?? string.Empty;
            onNoteRequested = noteChannel;
            oneShot = isOneShot;
        }
    }
}
