using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace MistAndEcho.UI
{
    public sealed partial class MainMenuUI
    {
        [SerializeField] DialogueSequenceSO[] episodes;
        bool archive;
        int episode, line;
        Vector2 scroll;
        bool English => LocalizationService.CurrentLanguage == "en";
        string L(string ru, string en) => English ? en : ru;

        void ToggleArchive()
        {
            archive = !archive;
            SetMenuInteractable(!archive);
            if (!archive) SelectPrimaryButton();
        }

        bool ArchiveInput()
        {
            var k = Keyboard.current;
            if (k != null && (k.f4Key.wasPressedThisFrame || (archive && k.escapeKey.wasPressedThisFrame)))
            {
                ToggleArchive();
                return true;
            }
            if (!archive) return false;
            if (k != null && k.rightArrowKey.wasPressedThisFrame) StepLine(1);
            if (k != null && k.leftArrowKey.wasPressedThisFrame) StepLine(-1);
            return true;
        }

        void StepLine(int delta)
        {
            line = Mathf.Clamp(line + delta, 0, episodes[episode].Lines.Count - 1);
        }

        void OnGUI()
        {
            if (IsSettingsOpen || IsConfirmDialogOpen || episodes == null || episodes.Length == 0) return;
            float scale = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
            if (scale <= 0) return;
            var matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width-960*scale)/2,(Screen.height-540*scale)/2,0), Quaternion.identity, Vector3.one*scale);
            try
            {
                var button = new GUIStyle(GUI.skin.button) { fontSize = 16 };
                if (!archive)
                {
                    if (GUI.Button(new Rect(755,28,165,36), L("F4   Архив", "F4   Archive"),button)) ToggleArchive();
                    return;
                }
                var text = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true };
                var tint = GUI.color;
                GUI.color = new Color32(21,32,38,252);
                GUI.DrawTexture(new Rect(20,18,920,504),Texture2D.whiteTexture);
                GUI.color = tint;
                GUI.Label(new Rect(50,34,750,36),L("АРХИВ   /   Эскизы эпизодов · без сохранения", "ARCHIVE   /   Episode studies · no saves"),text);
                if (GUI.Button(new Rect(810,30,100,36),"Esc   ×",button)) ToggleArchive();
                if (GUI.Button(new Rect(50,78,420,48),L("Играть  ·  Качели", "Play  ·  Swings"),button)) SceneManager.LoadScene("TASK24_SwingBench");
                if (GUI.Button(new Rect(485,78,425,48),L("Играть  ·  Заказ № 28", "Play  ·  Order 28"),button)) SceneManager.LoadScene("TASK30_StationLedgerBench");
                GUI.Label(new Rect(50,142,860,36), L("Диалоги команды   /   Внимание: сюжетные спойлеры", "Team dialogues   /   Story spoilers"), text);
                scroll = GUI.BeginScrollView(new Rect(50,186,280,306),scroll,new Rect(0,0,254,episodes.Length*40));
                for (int i=0;i<episodes.Length;i++)
                {
                    var first = episodes[i].Lines[0];
                    string caption = LocalizationService.GetText(first.textKey, first.text).Replace('\n',' ');
                    if (caption.Length>21) caption=caption.Substring(0,20)+"…";
                    if (GUI.Button(new Rect(0,i*40,253,36),(i==episode?"› ":"")+caption,button)) { episode=i; line=0; }
                }
                GUI.EndScrollView();
                var lines = episodes[episode].Lines;
                var current = lines[line];
                GUI.Label(new Rect(370,196,520,50),string.IsNullOrEmpty(current.speakerKey) ? current.speakerName : LocalizationService.GetText(current.speakerKey,current.speakerName),text);
                GUI.Label(new Rect(370,252,520,190),LocalizationService.GetText(current.textKey,current.text),text);
                if (GUI.Button(new Rect(370,452,155,38),L("Назад","Back"),button)) StepLine(-1);
                GUI.Label(new Rect(588,456,110,34),$"{line+1} / {lines.Count}",text);
                if (GUI.Button(new Rect(710,452,180,38),L("Далее","Next"),button)) StepLine(1);
            }
            finally { GUI.matrix = matrix; }
        }
    }
}
