using MistAndEcho.Core;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MistAndEcho.Puzzles
{
    // Private QA session. No save manager, no PlayerPrefs writes, no persistent manager instantiation.
    public sealed class StationLedgerBenchInput:MonoBehaviour
    {
        public StationLedgerStand stand;public BoolEventChannelSO channel {get;private set;}
        public GameStateManager Session {get;private set;}string previous;bool changed;
        void Awake(){previous=LocalizationService.CurrentLanguage;Session=new GameStateManager();channel=ScriptableObject.CreateInstance<BoolEventChannelSO>();stand.Bind(Session,channel);}
        void OnDestroy(){if(stand)stand.Close();if(channel)Destroy(channel);if(changed)LocalizationService.SetLanguage(previous,false);}
        void Update(){
            if (Keyboard.current != null && Keyboard.current.f4Key.wasPressedThisFrame)
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
                return;
            }

            var k=Keyboard.current;if(k==null)return;
            if(k.lKey.wasPressedThisFrame){changed=true;LocalizationService.SetLanguage(LocalizationService.CurrentLanguage=="en"?"ru":"en",false);}
            if(k.eKey.wasPressedThisFrame && !stand.Opened && UIOverlayGate.GetLastReleaseFrame(channel)!=Time.frameCount)stand.Interact(null);
        }
        void OnGUI(){
            GUI.Label(new Rect(12, Screen.height-28, 180, 26), LocalizationService.CurrentLanguage == "en" ? "F4   Main menu" : "F4   Главное меню");
            if(!stand || stand.Opened)return;
            GUI.Box(new Rect(Screen.width*.15f,Screen.height*.77f,Screen.width*.7f,Screen.height*.16f),
                "E · "+stand.GetPromptText()+"     L · RU / EN\n"+(Session.Solved(StoryFactIds.Ledger)?"№ 28  ✓":"№ 28"));
        }
    }
}
