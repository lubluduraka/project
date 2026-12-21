using System;
using MistAndEcho.Localization;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// Immutable payload passed to <see cref="NoteReaderUI"/> when the player inspects a note or letter.
    /// </summary>
    public readonly struct NoteData : IEquatable<NoteData>
    {
        public readonly string NoteId;
        public readonly string Title;
        public readonly string Body;
        public readonly string Footer;

        public bool IsValid =>
            !string.IsNullOrWhiteSpace(Title) ||
            !string.IsNullOrWhiteSpace(Body);

        public NoteData(string noteId, string title, string body, string footer = "")
        {
            NoteId = noteId ?? string.Empty;
            Title = title ?? string.Empty;
            Body = body ?? string.Empty;
            Footer = footer ?? string.Empty;
        }

        public bool Equals(NoteData other)
        {
            return string.Equals(NoteId, other.NoteId, StringComparison.Ordinal) &&
                   string.Equals(Title, other.Title, StringComparison.Ordinal) &&
                   string.Equals(Body, other.Body, StringComparison.Ordinal) &&
                   string.Equals(Footer, other.Footer, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return obj is NoteData other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(NoteId, Title, Body, Footer);
        }
    }

    /// <summary>
    /// Data-driven note or letter asset that can be referenced by <c>ReadableNoteInteractable</c>.
    /// </summary>
    [CreateAssetMenu(fileName = "Note_NewNote", menuName = "Mist & Echo/Narrative/Readable Note")]
    public sealed class ReadableNoteSO : ScriptableObject
    {
        [SerializeField] private string noteId;
        [SerializeField] private string title = "Записка";

        [TextArea(4, 14)]
        [SerializeField] private string body = string.Empty;

        [SerializeField] private string footer = string.Empty;

        [Header("Localization Keys (Optional)")]
        [SerializeField] private string titleKey = string.Empty;
        [SerializeField] private string bodyKey = string.Empty;
        [SerializeField] private string footerKey = string.Empty;

        public string NoteId => string.IsNullOrWhiteSpace(noteId) ? name : noteId;
        public string Title => LocalizationService.GetText(titleKey, title);
        public string Body => LocalizationService.GetText(bodyKey, body);
        public string Footer => LocalizationService.GetText(footerKey, footer);
        public string TitleKey => titleKey;
        public string BodyKey => bodyKey;
        public string FooterKey => footerKey;

        public NoteData ToNoteData()
        {
            return new NoteData(NoteId, Title, Body, Footer);
        }

        public void Configure(string id, string noteTitle, string noteBody, string noteFooter = "")
        {
            noteId = id ?? string.Empty;
            title = noteTitle ?? string.Empty;
            body = noteBody ?? string.Empty;
            footer = noteFooter ?? string.Empty;
        }

        public void SetLocalizationKeys(
            string titleLocalizationKey,
            string bodyLocalizationKey,
            string footerLocalizationKey = "")
        {
            titleKey = titleLocalizationKey ?? string.Empty;
            bodyKey = bodyLocalizationKey ?? string.Empty;
            footerKey = footerLocalizationKey ?? string.Empty;
        }
    }
}
