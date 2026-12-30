using System.Collections.Generic;
using UnityEngine;
using MistAndEcho.Core;
using MistAndEcho.UI;
using MistAndEcho.Evidence;
using MistAndEcho.Puzzles;
using MistAndEcho.Localization;

namespace MistAndEcho.Narrative
{
    public sealed partial class CampChapter
    {
        CampPoint active;
        float elapsed, hold, duration;
        int beat;
        public string Acting => active ? active.id : "";
        public float ActionProgress => active ? (Reaching && NeedsEcho(Acting) ? Mathf.Clamp01(elapsed/hold) : 0f) :
            chapter.sensor.CurrentTarget is CampPoint ? chapter.sensor.ContactProgress : 0f;
        public bool Reaching => active && elapsed<hold;
        public Vector3 Contact => active.transform.position+Vector3.up*(.1f*Mathf.Sin(Mathf.PI*elapsed/hold));
        static string Fact(char c)=>c=='A'?"CampDiningSeen":c=='B'?"CampFireSeen":"CampPierSeen";
        bool IsAnchor => Acting is "A" or "B" or "C";
        public bool Available(CampPoint point)
        {
            if (!InCamp || BoardOpen || active || S.noraGlitchPending || S.campRadioScene is "answer" or "glitch" ||
                UIOverlayGate.IsLocked(chapter.overlay) || Time.timeScale<=0 || span.Active) return false;
            string id=point.id;
            if (Speaking && S.campRadioScene!="trail" && !(S.campRadioScene=="tape" && id=="map")) return false;
            return id switch
            {
                "M"=>!Q && Has("MikkelWhistleExposed") && !Has("MikkelWhistleRecovered"),
                "B"=>Q || !Has("MikkelWhistleExposed") || Has("MikkelWhistleRecovered"),
                "ring"=>Has("DockUnlocked") && DockIdle && P.x<235.1f,
                "back"=>Has("DockUnlocked") && DockIdle && P.x>248,
                "lock"=>Has("BoathouseReached") && !Has("CampLockerOpen"),
                "map"=>Has("CampLockerOpen") && !Has("StationRouteOpen"),
                "tape"=>Has("CampLockerOpen") && !Has("TapeRecovered"),
                "deck"=>Has("CampTapeHeard"),
                "shortcut"=>Route && !Has("CampShortcutOpen") && P.x>250.1f,
                "copy"=>Has("Chapter5Ready") && copy.activeSelf,
                "L22"=>Q,
                _=>true
            };
        }
        static float EchoDuration(string id) => id switch
        {
            "A" => 1.4f, "B" => 1.6f, "C" or "ring" or "back" => 1.2f,
            "lock" => 1.8f, "L22" => 1f, _ => 0f
        };
        internal static bool NeedsEcho(string id) => EchoDuration(id) > 0f;
        internal float HoldDuration(CampPoint point) => Q ? EchoDuration(point.id) : 0f;
        public string Prompt(CampPoint p)
        {
            string en=p.id switch
            {
                "board"=>"Evacuation lists","A"=>"Pull out blotter","B"=>"Lift plank","C"=>"Wipe water mark",
                "M"=>"Pick up whistle · M","ring" or "back"=>"Secure ring","lock"=>"Turn handle",
                "deck"=>"Play recording","tape"=>"Take cassette","map"=>"Unfold map","shortcut"=>"Slide bolt",
                "copy"=>"Take copy of mail register","L19"=>"Read sign","L20"=>"Look through binoculars",
                "L21"=>"Open box","L22"=>"Read tag","L23"=>"Tap compass","L24"=>"Inspect cup",_=>p.id
            };
            var text=LocalizationService.GetText("camp.prompt."+p.id,English?en:p.prompt);
            return NeedsEcho(p.id)?(Q?(English?"Hold E · ":"Держать E · "):"Q + E · ")+text:text;
        }
        public void Use(CampPoint p)
        {
            if (!p || p.camp != this || !p.isActiveAndEnabled || !Available(p) || !chapter.mover.IsGrounded ||
                Vector3.Distance(P,p.transform.position)>2.6f || !chapter.sensor.WithinReach(p.GetComponent<Collider>(), p.transform)) return;
            if(S.campRadioScene=="trail") EndVoice();
            string id=p.id;
            if(NeedsEcho(id) && !Q)
            {
                if(id=="lock") Speak("handle");
                else chapter.dialogueManager.ShowTransientSubtitle(English ? "Use Echo first." : "Сначала включите Отголосок.","",1.7f);
                return;
            }
            switch(id)
            {
                case "board":
                    if(!Has("CampBoardRead")) Begin("list");
                    else if(Count<3 || !Has("MikkelWhistleRecovered")) BoardHint();
                    else OpenBoard();
                    return;
                case "deck": Begin("replay");return;
            }
            if (NeedsEcho(id) && !chapter.mover.InteractHeld) return;
            hold=NeedsEcho(id) ? EchoDuration(id) : .45f;
            duration=hold+(id=="A"?7:id=="B"?10:id=="C"?9:0);
            active=p;elapsed=chapter.sensor.ContactProgress*hold;beat=0;
            if(IsAnchor)
                foreach(var key in anchorLines[id[0]-'A'])QueueLine(key);
            if (NeedsEcho(id)) chapter.sensor.SuppressInteractionMove();
            if(id=="A")blotterRest=blotter.localPosition;
            Fx(id is "ring" or "back" or "lock"?"RadioClick":"Coat");
        }
        void BoardHint()=>Speak(Count==0?"empty":Count==1?"one":Count==2?"two":"missingM");
        Vector3 blotterRest;
        void PoseContact(float progress)
        {
            float t=Mathf.SmoothStep(0,1,progress);
            switch(Acting)
            {
                case "A":blotter.localPosition=blotterRest+new Vector3(.045f,.055f,-.39f)*t;break;
                case "B":looseBoard.localRotation=Quaternion.Euler(32*t,0,0);break;
                case "C":silt.localScale=new(.28f*(1-t),.16f,.03f);break;
                case "L22":bunkTag.localRotation=Quaternion.Euler(0,152*t,0);break;
            }
        }
        string heardOf;
        float heardTo;
        int heardBeat;
        // Three stagings. Daniel stands aside, the people of that day are in the light.
        static readonly Vector3[,] shots={
            {new(192.1f,3.25f,181.5f),new(189.95f,2.65f,184.5f)},
            {new(235.6f,3.05f,181.5f),new(232.3f,2.35f,184.4f)},
            {new(231.1f,3.0f,140.3f),new(232.2f,2.5f,137.6f)}};
        void CancelAction()
        {
            if(!active)return;
            PoseContact(0);
            // Letting go of Q does not erase what was already heard: the same moment goes on from there.
            if(IsAnchor && elapsed>hold+1.2f) {heardOf=Acting;heardTo=elapsed;heardBeat=beat;}
            if(IsAnchor) {visions[Acting[0]-'A'].SetActive(false); voiceTicket++;voice.Stop();}
            if(Acting=="lock") handle.localRotation=Quaternion.identity;
            if(Acting=="ring" || Acting=="back") (Acting=="ring"?ring:ringBack).localRotation=Quaternion.identity;
            active=null;elapsed=0;
        }
        void TickActions()
        {
            if(!active)return;
            string id=Acting;
            if(Vector3.Distance(P,active.transform.position)>1.85f ||
               NeedsEcho(id) && (!Q || elapsed<hold && !chapter.mover.InteractHeld) ||
               !chapter.sensor.CanContinueAction(active))
            { CancelAction();return; }
            if (NeedsEcho(id)) chapter.sensor.SuppressInteractionMove();
            if (!chapter.sensor.CanAdvanceAction) return;
            elapsed+=Time.deltaTime;
            float f=Mathf.Clamp01(elapsed/hold);
            PoseContact(f);
            if(id=="lock")
            {
                handle.localRotation=Quaternion.Euler(0,0,-90*f);
                // Over the forearm: his own back must not hide the only thing that matters here.
                chapter.View.Frame(new(254.62f,3.42f,141.15f),handle.position+new Vector3(-.12f,.02f,0),44);
            }
            if(id is "ring" or "back") (id=="ring"?ring:ringBack).localRotation=Quaternion.Euler(-90*f,0,0);
            if(IsAnchor && elapsed>=hold)
            {
                int i=id[0]-'A';
                if(beat==0 && !SequenceReady(anchorLines[i])) { elapsed=hold; return; }
                if(heardOf==id) {elapsed=heardTo;beat=heardBeat;heardOf=null;}
                visions[i].SetActive(true);
                chapter.View.Frame(shots[i,0],shots[i,1],50);
                AnchorScene(i,elapsed-hold,ref beat);
            }
            if(elapsed<duration) return;
            PoseContact(0);
            if(IsAnchor)
            {
                visions[id[0]-'A'].SetActive(false);
                if(Set(Fact(id[0])))
                {
                    S.campSeenOrder+=id;
                    if(id=="B") Set("MikkelWhistleExposed");
                    Speak(id=="A"?"fish":id=="B"?"fallen":"token");
                    Save(NotebookSpread.CampCase);
                }
            }
            else if(id.StartsWith("L")) InspectLore(id);
            else switch(id)
            {
                case "ring":case "back": Launch(id=="back");break;
                case "lock":Set("CampLockerOpen");Fx("Drawer");Save();break;
                case "shortcut":Set("CampShortcutOpen");Fx("Drawer");Save();break;
                case "M":case "map":case "tape":case "copy":
                    var item=items[id=="M"?0:id=="tape"?1:id=="map"?2:3];
                    if(!chapter.inventory.AddItem(item) && !chapter.inventory.HasItem(item))break;
                    Fx("Pickup");
                    if(id=="M"){Set("MikkelWhistleRecovered");Speak("m");}
                    if(id=="map"){Set("StationRouteOpen");if(!Speaking) Speak("channel");}
                    if(id=="tape")Set("TapeRecovered");
                    if(Route)S.Solve("Q7_BoathouseTape");
                    if(id=="tape")Begin("tape");
                    Save(id=="M"?NotebookSpread.CampCase:NotebookSpread.Boathouse);
                    break;
            }
            active=null;
        }
        void InspectLore(string id)
        {
            int index=int.Parse(id.Substring(1))-19;
            bool first=S.SetLoreFlag("Lore_"+id);
            if(first && index>=2) S.campRoadNote="r"+id.Substring(1);
            var key=id;
            if(id=="L22" && S.HasLoreFlag("Lore_L17"))key="alt17";
            if(id=="L24")key=S.HasLoreFlag("Lore_L12")?"alt12":S.HasLoreFlag("Lore_L09")?"alt09":id;
            observation=Observation(index); observeTime=6;
            if(first)
            {
                if(id=="L23")Begin("compass");
                else Speak(key);
                Save(NotebookSpread.CampNotes);
            }
            Fx(index==1?"RadioClick":"Coat");
        }
        static readonly string[] Lore={
            "Пункт сбора → лагерь. Южная тропа закрыта после дождя.\nПоследняя строка закрашена.",
            "Водная станция за озером. Дорога огибает всю бухту.",
            "Уровень воды растёт. Сбор детей перенести на сухую площадку.\nКарандашом — «Проверить южный мыс».",
            "Миккель Холм. Нижняя койка у окна.",
            "Наклейка «Нора». Стрелка заедает.",
            "М. Вест. «Мальчик испугался, держу его за руку»."
        };
        static readonly string[] loreEn={
            "Assembly point → Camp. South trail closed after rain. The last line has been painted over.",
            "The water station is across the lake. The road follows the bay.",
            "Water rising. Move children to dry ground. In pencil: Check the southern cape.",
            "Mikkel Holm. Lower bunk by the window.","A sticker says Nora. The needle sticks.",
            "M. West. The boy was scared. I'm holding his hand."
        };
        static string Observation(int index)=>LocalizationService.GetText("camp.lore.L"+(19+index),English?loreEn[index]:Lore[index]);
        public static string Title(NotebookSpread page)=>English?page switch
        {
            NotebookSpread.Camp=>"Camp",NotebookSpread.CampCase=>"Evacuation day",NotebookSpread.Boathouse=>"Boathouse",_=>"By the lake"
        }:page switch
        {
            NotebookSpread.Camp=>"Лагерь",
            NotebookSpread.CampCase=>"День эвакуации",
            NotebookSpread.Boathouse=>"За причалом",
            _=>"У озера"
        };
        public static IEnumerable<string> Notes(GameStateManager s,NotebookSpread page,bool right)
        {
            bool H(string k)=>s.HasStoryFlag(k);
            if(page==NotebookSpread.CampNotes)
            {
                for(int i=right?3:0;i<(right?6:3);i++) if(s.HasLoreFlag("Lore_L"+(19+i)))yield return Observation(i);
            }
            if(page==NotebookSpread.Camp)
            {
                if(!right)yield return English ? "Dining hall on the left past the flagpole. Campfire on the right, then down to the pier." : "Слева за флагштоком — столовая. Справа навес у костра. От него вниз к причалу.";
                else if (H("CampBoardRead")) yield return English ? "Berg, Nora. 14. A tick under Boarded. The rest is soaked." : "Берг, Нора. 14 лет. В графе «Сели» галочка.\nНиже лист размок.";
                else yield return English ? "Arrival lists under the lamp." : "Под лампой списки прибывших.";
            }
            if(page==NotebookSpread.CampCase)
            {
                if(!right)
                foreach(char c in s.campSeenOrder??"")
                {
                    string entry = English ? c=='A'?"Dry pile. “Only those…”":c=='C'?"Water at the notch. “…marked off. What about the bottom half?”":"Water above the notch. “To the old shelter!”" :
                        c=='A'?"Свая сухая. «В автобус только тех…»":c=='C'?"Вода у скола. «…кого отметили». «А с нижней половиной…»":"Вода выше скола. «…к старому укрытию!»";
                    yield return labels[c-'A']+" · "+details[c-'A']+"\n"+entry;
                }
                else
                {
                    if(H("CampFireSeen"))yield return H("MikkelWhistleRecovered") ? (English ? "An M on the whistle. Mikkel." : "На свистульке M. Миккель.") :
                        (English ? "Something clinked under the bench." : "Под скамьёй что-то звякнуло.");
                    if(s.campAttempts>=2)yield return English ? "“Only those…”   “The bottom half…”" : "«Только тех…»   «С нижней половиной…»";
                    if(s.campBoardSlots!=null && s.campBoardLinks!=null)
                    for(int j=0;j<2;j++)
                    {
                        string Name(char c)=>c=='-'?"…":labels[c-'A'];
                        yield return Name(s.campBoardSlots[j])+" → "+Name(s.campBoardSlots[j+1])+"\n"+reasons["-KUR".IndexOf(s.campBoardLinks[j])];
                    }
                }
            }
            if(page==NotebookSpread.Boathouse)
            {
                if(!right)
                {
                    yield return English ? "A post and a ring. Planks reflected in the water." : "Столб и кольцо. Доски отражаются в воде.";
                    if(H("TapeRecovered"))yield return English ? "A tape from the shelf." : "Кассета с полки.";
                    if(H("CampTapeHeard"))yield return English ? "Three walked to the shelter. “If they can't find me, at least let them write down my name.”" : "К укрытию пошли трое. «Если меня не найдут, пусть хотя бы напишут имя».";
                }
                else if(H("StationRouteOpen"))yield return English ? "Station  • • •\n    │  spillway\n    └── South cape\n           Shelter" : "Станция  • • •\n    │  отводной канал\n    └── Южный мыс\n           Укрытие";
            }
        }
    }
}
