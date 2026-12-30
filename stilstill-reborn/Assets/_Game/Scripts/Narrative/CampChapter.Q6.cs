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
    public sealed partial class CampChapter
    {
        public bool BoardOpen {get; private set;}
        bool openingBook, returnBoard, heldCard, boardQ;
        int focus, boardFrame;
        bool submitPressed;
        char selected;
        float press, preview;
        string lastError, returned;
        float releaseTime;
        CursorLockMode cursor;
        bool cursorVisible;
        static readonly string[] labelsRu={"Столовая","Костёр","Причал"};
        static readonly string[] labelsEn={"Dining hall","Campfire","Pier"};
        static string[] labels=>English?labelsEn:labelsRu;
        static readonly string[] reasonsEn={"Select a reason","Board if checked off","Others go to the shelter","Wait for a second bus"};
        static string[] reasons=>English?reasonsEn:reasonsRu;
        static readonly string[] reasonsRu={"Выбрать причину","В автобус по отметкам","Остальных ведут в укрытие","Все ждут второй автобус"};
        static readonly string[] detailsEn={"Whole list · first drops","Tail of the fish · footsteps","Paper tears · two horns"};
        static string[] details=>English?detailsEn:detailsRu;
        static readonly string[] detailsRu={"Целый лист · первые капли","Хвост рыбы · уходят пешком","Лист рвут · два гудка"};
        static string Replace(string value,int index,char c) => value.Remove(index,1).Insert(index,c.ToString());
        public static string Validate(string order,string links)
        {
            if (order!="ACB") return order;
            if (links[0]!='K') return "AC."+links[0];
            return links[1]=='U' ? "" : "CB."+links[1];
        }
        public static void Reject(GameStateManager s)
        {
            var o=s.campBoardSlots;
            var l=s.campBoardLinks;
            s.campAttempts=Mathf.Min(3,s.campAttempts+1);
            s.campTrayPair=o=="BAC" ? "AC" : o=="CBA" ? "CB" : "";
            s.campBoardLinks=o=="ACB" ? (l[0]=='K'?"K":"-")+(l[1]=='U'?"U":"-") : "--";
            if(o=="BAC" && l[1]=='K') s.campTrayPair+="K";
            if(o=="CBA" && l[0]=='U') s.campTrayPair+="U";
            for(int i=0;i<3;i++) if(o[i]!="ACB"[i]) o=Replace(o,i,'-');
            s.campBoardSlots=o;
        }
        void NormalizeBoard()
        {
            string order=S.campBoardSlots;
            if(order==null || order.Length!=3) order="---";
            S.campSeenOrder??="";
            string seen="";
            foreach(char c in S.campSeenOrder+"ABC")
                if("ABC".Contains(c) && Has(Fact(c)) && !seen.Contains(c)) seen+=c;
            S.campSeenOrder=seen;
            for(int i=0;i<3;i++)
                if (!seen.Contains(order[i]) || order.IndexOf(order[i])!=i) order=Replace(order,i,'-');
            S.campBoardSlots=order;
            S.campTrayPair??="";
            if(S.campTrayPair is not ("AC" or "ACK" or "CB" or "CBU")) S.campTrayPair="";
            var l=S.campBoardLinks;
            if(l==null || l.Length!=2) l="--";
            for(int i=0;i<2;i++) if(!"KUR".Contains(l[i]) || order.Substring(i,2).Contains('-')) l=Replace(l,i,'-');
            S.campBoardLinks=l;
        }
        void OpenBoard()
        {
            if (BoardOpen || !UIOverlayGate.Acquire(chapter.overlay,this)) return;
            BoardOpen=true;
            heldCard=boardQ=submitPressed=false;
            press=preview=0;
            cursor=Cursor.lockState; cursorVisible=Cursor.visible;
            Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
            boardFrame=Time.frameCount;
        }
        void CloseBoard()
        {
            BoardOpen=false;
            UIOverlayGate.Release(chapter.overlay,this);
            Cursor.lockState=cursor; Cursor.visible=cursorVisible;
            StopMontage();
            press=preview=0;
        }
        void Choose(int i)
        {
            if (preview>0 || Has("CampSequenceSolved")) return;
            focus=i;
            if(i<3)
            {
                if(i>=S.campSeenOrder.Length) return;
                selected=S.campSeenOrder[i]; heldCard=true;
                return;
            }
            if(i<6)
            {
                int pos=i-3;
                var o=S.campBoardSlots;
                if(!heldCard)
                {
                    if(o[pos]!='-'){selected=o[pos];heldCard=true;}
                    return;
                }
                var pair=S.campTrayPair;
                int old=o.IndexOf(selected);
                if(pair.Contains(selected) && old<0)
                {
                    int start=Mathf.Clamp(pos-pair.IndexOf(selected),0,1);
                    if(o.Substring(start,2)!="--") return;
                    o=o.Remove(start,2).Insert(start,pair.Substring(0,2));
                    if(pair.Length==3) S.campBoardLinks=Replace(S.campBoardLinks,start,pair[2]);
                    S.campTrayPair="";
                }
                else
                {
                    if (old>=0) o=Replace(o,old,o[pos]);
                    o=Replace(o,pos,selected);
                }
                for(int j=0;j<2;j++)
                    if(o.Substring(j,2)!=S.campBoardSlots.Substring(j,2) && !(pair.Length==3 && o.Substring(j,2)==pair.Substring(0,2)))
                        S.campBoardLinks=Replace(S.campBoardLinks,j,'-');
                S.campBoardSlots=o;
                heldCard=false;
            }
            else if(i<8 && !S.campBoardSlots.Contains('-'))
            {
                int j=i-6;
                S.campBoardLinks=Replace(S.campBoardLinks,j,"-KUR"[("-KUR".IndexOf(S.campBoardLinks[j])+1)%4]);
            }
            lastError=null;
        }
        bool Ready => !S.campBoardSlots.Contains('-') && !S.campBoardLinks.Contains('-');
        void TickBoard()
        {
            if(openingBook && Time.frameCount>boardFrame)
            {
                openingBook=false; returnBoard=true; chapter.OpenNotebook(); return;
            }
            if(returnBoard && !chapter.IsNotebookOpen && UIOverlayGate.GetLastReleaseFrame(chapter.overlay)!=Time.frameCount)
            {returnBoard=false;OpenBoard();}
            var k=Keyboard.current;
            if(!BoardOpen || boardFrame==Time.frameCount) return;
            if(k?.tabKey.wasPressedThisFrame==true)
            {
                CloseBoard(); openingBook=true; boardFrame=Time.frameCount;return;
            }
            if(k?.escapeKey.wasPressedThisFrame==true)
            {
                if(heldCard) heldCard=false;
                else {CloseBoard();Save();}
                return;
            }
            if(preview>0)
            {
                if(segment<0 && !SequenceReady(track))return;
                preview+=Time.deltaTime; TickMontage();
                if(preview>=montageEnd)
                {
                    preview=0; StopMontage();
                    lastError=Validate(S.campBoardSlots,S.campBoardLinks);
                    if(lastError=="")
                    {
                        CloseBoard();Set("CampSequenceSolved");S.Solve("Q6_CampSequence");
                        Begin("memory");Save(NotebookSpread.CampCase);
                    }
                    else
                    {
                        releaseTime=Time.time; returned=S.campBoardSlots;Reject(S);Speak(lastError);
                        Save(NotebookSpread.CampCase);
                    }
                }
                return;
            }
            if(k?.aKey.wasPressedThisFrame==true) focus=(focus+8)%9;
            if(k?.dKey.wasPressedThisFrame==true) focus=(focus+1)%9;
            if(k?.xKey.wasPressedThisFrame==true) {S.campTrayPair="";heldCard=false;}
            if(k?.spaceKey.wasPressedThisFrame==true && focus<3) Listen(S.campSeenOrder[focus]);
            if(chapter.mover.InteractDown && focus<8) Choose(focus);
            if(chapter.echoController.inputMode==MistAndEcho.Player.EchoInputMode.Toggle)
            {if(chapter.echoController.Pressed) boardQ=!boardQ;}
            else boardQ=chapter.echoController.Held;
            bool mouse=Mouse.current!=null && Mouse.current.leftButton.isPressed && submitPressed;
            if(!mouse)submitPressed=false;
            press=focus==8 && Ready && boardQ && (chapter.mover.InteractHeld || mouse) && !Has("CampSequenceSolved") ? press+Time.deltaTime : 0;
            if(press>=.8f) {press=0;preview=.001f;heldCard=false;Montage(S.campBoardSlots,S.campBoardLinks);}
        }
        static void Fill(Rect r,Color color)
        {
            var before=GUI.color; GUI.color=color; GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=before;
        }
        static GUIStyle Text(int size,Color color,TextAnchor anchor=TextAnchor.MiddleCenter)
        {
            var st=new GUIStyle(GUI.skin.label){font=InterfaceFonts.Regular,fontSize=size,alignment=anchor,wordWrap=true};
            st.normal.textColor=st.hover.textColor=color; return st;
        }
        readonly Texture2D[] fishPrints = new Texture2D[3];
        void OnDestroy()
        {
            foreach (var print in fishPrints) if (print) Destroy(print);
        }

        void Fish(float x, float y, char card, float scale = 1)
        {
            if (Event.current.type != EventType.Repaint || card < 'A' || card > 'C') return;
            int index = card - 'A';
            if (!fishPrints[index]) fishPrints[index] = PrintFish(card);
            GUI.DrawTexture(new Rect(x-5*scale,y-7*scale,104*scale,52*scale),fishPrints[index]);
        }

        internal static Texture2D PrintFish(char card)
        {
            var pen = new InkSketch();
            var ink = new Color(.095f,.205f,.236f);
            var tear = new Color(.55f,.235f,.15f);
            if (card != 'B')
            {
                pen.Stroke(ink,1.65f,new(5,28),new(11,22),new(17,18),new(24,15),new(32,12.7f),new(39,12),new(46,12.7f),new(55,16),new(70,24));
                pen.Stroke(ink,1.65f,new(5,28),new(12,33),new(20,36.5f),new(28,38.5f),new(36,39),new(45,38),new(58,34),new(70,29));
                pen.Stroke(ink,1.3f,new(24,15),new(27,20),new(28,25),new(27.5f,31),new(25,37));
                pen.Stroke(ink,1.3f,new(34,12),new(41,8),new(47,7),new(51,14));
                pen.Stroke(ink,1.1f,new(37,39),new(45,44),new(48,38));
                pen.Stroke(ink,1.2f,new(36,25),new(47,22),new(42,29),new(36,25));
                pen.Stroke(ink,1.2f,new(9,30),new(15,28));
                pen.Stroke(ink,3.8f,new(18,24),new(18,24));
            }
            if (card != 'C')
            {
                pen.Stroke(ink,1.65f,new(70,24),new(86,15),new(97,12),new(93,20),new(92,26),new(94,33),new(98,41),new(83,36),new(70,29));
                pen.Stroke(ink,1.2f,new(75,26),new(87,22));
                pen.Stroke(ink,1.2f,new(75,28),new(87,32));
            }
            if (card != 'A') pen.Stroke(tear,1.5f,new(72,5),new(69,12),new(73,18),new(69,24),new(72,28),new(69,34),new(73,38),new(70,46));
            return pen.Finish();
        }
        Texture2D boardPaper,boardLinen;
        Font boardHand;
        GUIStyle Hand(int size,Color color)
        {
            var st=Text(size,color);
            st.font=boardHand;
            return st;
        }
        static void Tinted(Rect r,Texture2D texture,Color tint)
        {
            var old=GUI.color;
            GUI.color=tint;
            GUI.DrawTexture(r,texture?texture:Texture2D.whiteTexture,ScaleMode.ScaleAndCrop);
            GUI.color=old;
        }
        void Sheet(Rect r,bool focused,Color accent)
        {
            Fill(new Rect(r.x+3,r.y+5,r.width,r.height),new Color(0,0,0,.4f));
            if(focused) Fill(new Rect(r.x-3,r.y-3,r.width+6,r.height+6),accent);
            Tinted(r,boardPaper,Color.white);
            if(focused)Fill(r,new Color(.83f,.73f,.55f,.15f));
        }
        void DrawBoard()
        {
            if(!boardPaper)boardPaper=Resources.Load<Texture2D>("Notebook/Ivory");
            if(!boardLinen)boardLinen=Resources.Load<Texture2D>("Notebook/Linen");
            if(!boardHand)boardHand=Resources.Load<Font>("Notebook/neucha");
            Color paper=new(.91f,.86f,.73f), ink=new(.14f,.16f,.16f), gold=new(.81f,.73f,.57f);
            var rule=new Color(.85f,.79f,.65f,.43f);
            float border=Mathf.Max(Screen.width,Screen.height);
            Tinted(new(-border,-border,1280+border*2,720+border*2),boardLinen,new Color(.28f,.33f,.33f));
            Fill(new(-border,-border,1280+border*2,720+border*2),new Color(.035f,.055f,.05f,.52f));
            GUI.Label(new Rect(60,12,1160,58),English?"Why did Alice take the children to the shelter?":"Почему Элис повела детей к укрытию?",Hand(37,paper));
            Fill(new(108,79,1062,1),rule);
            for(int i=0;i<3;i++)
            {
                float x=108+374*i;
                char c=S.campSeenOrder[i];
                var r=new Rect(x,102,314,58);
                bool selectedHere=heldCard && selected==c;
                bool paired=S.campTrayPair.Contains(c);
                bool placed=S.campBoardSlots.Contains(c);
                bool highlighted=focus==i || selectedHere;
                Fill(r,highlighted?gold:new Color(.89f,.85f,.73f,placed?.09f:.17f));
                Fill(new(x,102,3,58),paired?gold:paper);
                string info=paired?(English?"Joined":"В паре"):placed?(English?"Placed":"На стенде"):English?"Take":"Взять";
                if(selectedHere)info=English?"In hand":"В руке";
                var tint=highlighted?ink:paper;
                GUI.Label(new Rect(x+10,103,196,55),labels[c-'A'],Hand(26,tint));
                GUI.Label(new Rect(x+202,103,105,55),info,Text(15,tint));
                if(GUI.Button(r,"",GUIStyle.none))Choose(i);
                if(!string.IsNullOrEmpty(returned) && Time.time-releaseTime<.35f && returned.IndexOf(c)>=0 && !placed)
                {
                    float t=Mathf.SmoothStep(0,1,(Time.time-releaseTime)/.35f);
                    var slide=new Rect(Mathf.Lerp(108+374*returned.IndexOf(c),x,t),Mathf.Lerp(213,102,t),314,58);
                    Fill(slide,gold);GUI.Label(slide,labels[c-'A'],Hand(25,ink));
                }
                if(GUI.Button(new Rect(x,164,314,31),English?"Listen":"Прослушать",Text(17,paper))) Listen(c);
                c=S.campBoardSlots[i];r=new Rect(x,214,314,166);
                bool activeSlot=focus==i+3;
                if(c=='-')
                {
                    Fill(r,activeSlot?gold:new Color(.05f,.06f,.06f,.54f));
                    Fill(new(x,214,314,2),rule);
                    GUI.Label(r,new string('I',i+1),Hand(37,activeSlot?ink:paper));
                }
                else
                {
                    Sheet(r,activeSlot,gold);
                    GUI.Label(new Rect(x,222,314,38),labels[c-'A'],Hand(29,ink));
                    Fill(new(x+26,263,262,1),new Color(.4f,.3f,.21f,.31f));
                    Fish(x+87,274,c,1.5f);
                    GUI.Label(new Rect(x+4,337,306,35),details[c-'A'],Hand(21,ink));
                }
                if(GUI.Button(r,"",GUIStyle.none))Choose(i+3);
            }
            for(int j=0;j<2;j++)
            {
                float x=283+j*374;
                var r=new Rect(x,411,340,50);
                var pair=S.campBoardSlots.Substring(j,2);
                bool match=pair=="AC" && S.campBoardLinks[j]=='K' || pair=="CB" && S.campBoardLinks[j]=='U';
                bool heard=segment>j;
                var line=heard?(match?gold:new Color(.83f,.38f,.25f)):rule;
                Fill(new Rect(x+139,297,62,2),line);
                Fill(new Rect(x+169,297,2,114),line);
                if(heard && !match)Fill(new Rect(x+164,292,12,12),ink);
                bool hot=focus==6+j;
                Fill(r,hot?gold:new Color(.15f,.18f,.17f));
                Fill(new Rect(x,411,340,2),line);
                GUI.Label(r,reasons["-KUR".IndexOf(S.campBoardLinks[j])],Text(19,hot?ink:paper));
                if(GUI.Button(r,"",GUIStyle.none))Choose(j+6);
            }
            var submit=new Rect(446,491,388,54);
            bool solved=Has("CampSequenceSolved");
            bool ready=Ready && !solved;
            Fill(submit,focus==8 && ready?gold:paper);
            Fill(new Rect(446,545,388*press/.8f,5),gold);
            string button=English?(solved?"Restored":boardQ?"Hold E · compare":"Q + E · compare"):
                solved?"Восстановлено":boardQ?"Держать E · сопоставить":"Q + E · сопоставить";
            if(!Ready)button=S.campBoardSlots.Contains('-')?(English?"Place the three cards":"Расставь три карточки"):
                (English?"Choose both reasons":"Выбери обе причины");
            GUI.Label(submit,button,Text(20,ink));
            if(submit.Contains(Event.current.mousePosition) && Event.current.type==EventType.MouseDown && Event.current.button==0)
            {focus=8;submitPressed=true;}
            string hint=English?(S.campAttempts>=3?"Compare the fish. Where is the tear?":S.campAttempts>=2?"Listen to the end of the announcement.":""):
                S.campAttempts>=3?"Сравни рыбу на трёх листах. Где проходит разрыв?":S.campAttempts>=2?"Послушай, как заканчивается объявление.":"";
            if(heldCard)hint=English?"Select a position and press E":"Выбери место и нажми E";
            GUI.Label(new Rect(50,562,1180,54),preview>0?MontageText:!heldCard && lastError!=null?LineText(lastError):hint,Hand(25,gold));
            Fill(new(108,630,1062,1),rule);
            GUI.Label(new Rect(40,635,1200,55),English?"A/D   select      E   pick / place / change reason      Space   listen      X   separate      Tab   notebook      Esc   back":"A/D   выбор      E   взять / положить / сменить причину      Пробел   слушать      X   разъединить      Tab   блокнот      Esc   назад",Text(17,paper));
        }
    }
}
