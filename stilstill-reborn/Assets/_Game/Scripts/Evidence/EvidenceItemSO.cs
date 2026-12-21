using MistAndEcho.Localization;
using UnityEngine;

namespace MistAndEcho.Evidence
{
    public enum EvidenceCategory { Document, PhotoFragment, KeyItem, Keepsake }

    [CreateAssetMenu(menuName = "Mist & Echo/Evidence/Evidence Item")]
    public sealed class EvidenceItemSO : ScriptableObject
    {
        public string itemId;
        public EvidenceCategory category;
        public string title, titleKey;
        [TextArea] public string description;
        public string descriptionKey;
        public Sprite iconSprite, inspectSprite;
        public string inspectTextureKey;
        public EvidenceItemSO combinePartner, combinedResult;
        public bool isKeyItem;

        [Header("3D / Double-Sided Inspect (TASK-36)")]
        public GameObject inspectPrefab;
        public Sprite backInspectSprite;
        public string backInspectTextureKey;
        public Vector3 inspectInitialEuler;
        public float inspectDefaultDistance = 0.65f;
        public float inspectScale = 1f;
        public bool canFlip = true;

        public string Title => LocalizationService.GetText(titleKey, title);
        public string Description => LocalizationService.GetText(descriptionKey, description);
        public Sprite Preview => LocalizationService.GetSprite(inspectTextureKey, inspectSprite);
        public Sprite BackPreview => LocalizationService.GetSprite(backInspectTextureKey, backInspectSprite);
    }
}