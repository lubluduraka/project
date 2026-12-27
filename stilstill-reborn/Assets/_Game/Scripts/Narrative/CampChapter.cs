using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using MistAndEcho.Core;
using MistAndEcho.UI;
using MistAndEcho.Evidence;
using MistAndEcho.Puzzles;
using MistAndEcho.Localization;

namespace MistAndEcho.Narrative
{
    // Immutable caption and cue tables contain no session or scene references.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed partial class CampChapter : MonoBehaviour
    {
        public ChapterOneController chapter;
        public Transform blotter, looseBoard, silt, bunkTag;
        public Transform locker, handle, gate, shortcut, ring, ringBack;
        public GameObject plankRoot, stops, pathRails, whistle, tape, map, copy;
        public GameObject[] visions;
        public EvidenceItemSO[] items;
        public Transform[] planks;
        public Light[] lamps;
        public GameObject reflection;
        GameStateManager S => chapter.state;
        Vector3 P => chapter.mover.transform.position;
        bool Q => chapter.echoController.IsEchoActive;
        bool Has(string key) => S.HasStoryFlag(key);
        bool Set(string key) => S.SetStoryFlag(key);
        bool Route => Has("TapeRecovered") && Has("StationRouteOpen") && Has("CampLockerOpen");
        public bool InCamp => Has("Chapter4Active") && P.x > 130 && P.z > 80;
        bool Near(float x,float z,float dx,float dz) => Mathf.Abs(P.x-x)<dx && Mathf.Abs(P.z-z)<dz;
        public bool Inside => Near(190,185,6,5) || Near(221,168,6,5) || Near(254,138,6,5);
        public bool Sheltered => Inside || Near(235,183,5,5) || Near(221,158,3,2);
        public int Count => (Has("CampDiningSeen")?1:0)+(Has("CampFireSeen")?1:0)+(Has("CampPierSeen")?1:0);
        public string Goal()
        {
            if (S.noraGlitchPending) return "Назвать имя — Элис";
            if (Has("Chapter4Complete")) return "Глава V · Водная станция";
            var crossing=DockGoal();
            if(crossing!=null)return crossing;
            if (S.campRadioScene=="tape") return "Голос на плёнке";
            if (S.campRadioScene is "answer" or "glitch") return "Выслушать Нору";
            if (Route) return "Берегом, к станции";
            if (Has("BoathouseReached")) return !Has("CampLockerOpen") ? "У шкафчика нет ручки · Q + E" :
                !Has("TapeRecovered") ? "Кассета дежурного" : "Под кассетой — схема канала";
            if (Has("DockUnlocked")) return "К лодочному сараю. На причале было кольцо · Q";
            if (Has("CampSequenceSolved")) return "Выслушать Нору";
            if (!Has("CampEntered")) return "Лагерь у северного озера";
            if (!Has("CampBoardRead")) return "Списки под навесом";
            if (Count<3) return "Что здесь было в тот день? · Tab";
            return Has("MikkelWhistleRecovered") ? "Три записи — один день. К стенду" : "У костра что-то упало под скамью";
        }

        public static string Place(string key,bool en) => key switch
        {
            "camp_board" => en ? "Noticeboard" : "Лагерь · Стенд",
            "camp_solved" => en ? "Lists" : "Лагерь · Списки",
            "pier" => en ? "Pier" : "Причал",
            "boathouse" => en ? "Boathouse" : "Лодочный сарай",
            "station_road" => en ? "Station road" : "Дорога к станции",
            _ => en ? "The camp · Ch. IV" : "Лагерь · Глава IV"
        };
        public string Checkpoint()
        {
            if (OnSpan) return fromEast ? "boathouse" : "pier";
            if (Route && (P.x>260 || P.x>248 && P.z>145)) return "station_road";
            if (Has("BoathouseReached") && P.x>=248.2f && P.z<146) return "boathouse";
            if (Near(233,138,10,9)) return "pier";
            return P.x<180 || !Has("CampEntered") ? "camp" : Has("CampSequenceSolved") ? "camp_solved" : "camp_board";
        }
        public (Vector3,float) Restore(string key) => key switch
        {
            "station_road" when Route => (new(263,1.83f,171),15),
            "boathouse" when Has("BoathouseReached") => (new(249.5f,1.83f,138),270),
            "pier" when Has("CampEntered") => (new(233.8f,1.83f,138),90),
            "camp_board" or "camp_solved" when Has("CampEntered") => (new(221,1.83f,156),0),
            _ => SchoolChapter.Restore("camp")
        };
        void Save(NotebookSpread? page=null)
        {
            if(page.HasValue) chapter.Mark(page.Value);
            chapter.SaveCheckpoint();
        }
        void Start()
        {
            NormalizeBoard();
            SetupAudio();
            SetupLight();
            SyncProps();
            if (Has("CampSequenceSolved") && !Has("CampNotAbandonedHeard") && string.IsNullOrEmpty(S.campRadioScene))
                Begin("memory");
        }
        void SyncProps()
        {
            whistle.SetActive(Has("MikkelWhistleExposed") && !Has("MikkelWhistleRecovered"));
            tape.SetActive(!Has("TapeRecovered"));
            map.SetActive(!Has("StationRouteOpen"));
            copy.SetActive(!Has("QMailRecovered") && !chapter.inventory.HasItem("mail_register_copy"));
            gate.gameObject.SetActive(!Route);
            shortcut.gameObject.SetActive(!Has("CampShortcutOpen"));
            if (Has("CampLockerOpen")) locker.localRotation=Quaternion.Euler(0,105,0);
            handle.gameObject.SetActive(!Has("CampLockerOpen") && Q);
        }
        void Update()
        {
            if (!chapter || !chapter.mover) return;
            UpdateLight();
            if (!Has("SchoolTrail")) return;
            bool paused=Time.timeScale<=0 || MainMenuSession.IsMenuBlockingGameplay ||
                (UIOverlayGate.IsLocked(chapter.overlay) && (!BoardOpen || !UIOverlayGate.IsTopOwner(chapter.overlay,this)));
            if (paused) { CancelAction(); PauseSound(true); return; }
            PauseSound(false);
            if (!Has("Chapter4Active") || !Has("CampEntered"))
            {
                if (P.z>66 && !chapter.school.Speaking && !chapter.dialogueManager.IsDialogueActive && S.campTrailSeconds<38)
                {
                    S.campTrailSeconds+=Time.deltaTime;
                    if (S.campTrailSeconds>=38 && !Speaking) Begin("trail");
                }
            }
            if (!Has("Chapter4Active"))
            {
                if(S.campRadioScene=="trail")TickVoice();
                return;
            }
            TickVoice();
            TickBoard();
            TickDock();
            if (!InCamp) { CancelAction(); return; }
            if ((Near(220,162,28,19) || Near(190,185,9,10) || Near(235,138,10,10) || Near(235,183,8,8)) && Set("CampEntered"))
                Save(NotebookSpread.Camp);
            TickActions();
            SyncProps();
            if(Route && P.x>251 && P.z>144 && P.z<169 && !Speaking && !string.IsNullOrEmpty(S.campRoadNote))
            {
                Speak(S.campRoadNote);S.campRoadNote="";
            }
            if (Route && P.x>251 && P.z>145 && Set("CampRoadEntered")) Save();
            if (Has("CampRoadEntered") && Has("CampTapeHeard") && !Has("NoraNameRestored") && !S.noraGlitchPending && !Speaking)
                Begin("glitch");
            if (Route && Has("CampTapeHeard") && Has("NoraNameRestored") && Near(267,183,5,4) && Set("Chapter4Complete"))
            {
                Set("Chapter5Ready");
                Save(NotebookSpread.Boathouse);
            }
        }
        void OnDisable()
        {
            if (BoardOpen) CloseBoard();
            span.Stop();
            RestoreLight();
        }
    }
}
