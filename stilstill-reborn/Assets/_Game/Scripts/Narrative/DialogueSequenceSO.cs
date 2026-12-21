using System;
using System.Collections.Generic;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// Single spoken or inner-monologue line within a <see cref="DialogueSequenceSO"/>.
    /// </summary>
    [Serializable]
    public struct DialogueLine
    {
        [Tooltip("Optional speaker name shown above the subtitle. Leave empty for narration or inner thoughts.")]
        public string speakerName;

        [TextArea(2, 5)]
        public string text;

        [Tooltip("Auto-advance duration in seconds when movement is not locked or manual advance is disabled.")]
        [Min(0f)]
        public float displayDuration;

        [Tooltip("Uses AccentMemory (#78B7B2) instead of AccentWarm (#E89B4C) for memory echoes.")]
        public bool isMemoryWhisper;

        [Tooltip("Optional voice or SFX clip played when this line begins.")]
        public AudioClip voiceClip;

        [Header("Localization Keys (Optional)")]
        public string speakerKey;
        public string textKey;

        public DialogueLine(
            string speakerName,
            string text,
            float displayDuration = 3.5f,
            bool isMemoryWhisper = false,
            AudioClip voiceClip = null,
            string speakerKey = "",
            string textKey = "")
        {
            this.speakerName = speakerName;
            this.text = text;
            this.displayDuration = Mathf.Max(0f, displayDuration);
            this.isMemoryWhisper = isMemoryWhisper;
            this.voiceClip = voiceClip;
            this.speakerKey = speakerKey ?? string.Empty;
            this.textKey = textKey ?? string.Empty;
        }
    }

    /// <summary>
    /// Data-driven sequence of dialogue or memory subtitle lines.
    /// </summary>
    [CreateAssetMenu(fileName = "DLG_NewDialogue", menuName = "Mist & Echo/Narrative/Dialogue Sequence")]
    public sealed class DialogueSequenceSO : ScriptableObject
    {
        [SerializeField] private string sequenceId;

        [Tooltip("When enabled, pauses player movement and camera via OnUIOverlayToggled while dialogue plays.")]
        [SerializeField] private bool lockPlayerMovement = true;

        [Tooltip("Allows advancing lines with Interact (E), Space, Enter, or clicking the continue prompt.")]
        [SerializeField] private bool allowManualAdvance = true;

        [Tooltip("Allows closing the sequence early with Escape.")]
        [SerializeField] private bool allowSkip = true;

        [SerializeField] private List<DialogueLine> lines = new List<DialogueLine>();

        public string SequenceId => string.IsNullOrWhiteSpace(sequenceId) ? name : sequenceId;
        public bool LockPlayerMovement => lockPlayerMovement;
        public bool AllowManualAdvance => allowManualAdvance;
        public bool AllowSkip => allowSkip;
        public IReadOnlyList<DialogueLine> Lines => lines;
        public bool HasLines => lines != null && lines.Count > 0;

        public void Configure(
            string id,
            List<DialogueLine> sequenceLines,
            bool lockMovement = true,
            bool manualAdvance = true,
            bool canSkip = true)
        {
            sequenceId = id ?? string.Empty;
            lines = sequenceLines != null ? new List<DialogueLine>(sequenceLines) : new List<DialogueLine>();
            lockPlayerMovement = lockMovement;
            allowManualAdvance = manualAdvance;
            allowSkip = canSkip;
        }
    }
}
