using System.Collections.Generic;
using MistAndEcho.Localization;
using UnityEngine;
using UnityEngine.InputSystem;
using static MistAndEcho.Narrative.NotebookSpread;

namespace MistAndEcho.Narrative
{
    internal sealed class NotebookView : System.IDisposable
    {
        readonly NotebookReader reader;
        readonly NotebookContent book;
        readonly Dictionary<string, Texture2D> art = new();
        readonly Font hand = Resources.Load<Font>("Notebook/caveat");
        readonly Font child = Resources.Load<Font>("Notebook/neucha");
        readonly Font script = Resources.Load<Font>("Notebook/badscript");
        readonly Color ink = new(.18f,.155f,.132f);
        readonly Color rust = new(.47f,.18f,.105f);
        readonly NotebookModel model;
        readonly GUIStyle hint = new() { alignment = TextAnchor.MiddleCenter };
        Rect area;
        float scale;
        static string T(string key, string fallback) => LocalizationService.GetText("notebook." + key, fallback);

        public NotebookView(NotebookReader reader)
        {
            this.reader = reader;
            book = reader.Book;
            model = new NotebookModel(Paint);
        }

        Texture frame;
        public void Open() => model.Invalidate();
        public void PrepareFrame() => frame = model.Render(reader);
        public void Dispose() => model.Dispose();
        float Footer => Mathf.Clamp(Screen.height * .054f, 35, 68);
        void Layout()
        {
            int side = reader.ZoomSide;
            float w = Screen.width, h = Screen.height - Footer;
            scale = Mathf.Min(w/(side == 0 ? 1320 : 625), h/(side == 0 ? 846 : 755));
            float center = side == 0 ? 640 : side == 1 ? 354 : 926;
            area = new Rect(w/2-center*scale, h/2-428*scale, 1280*scale, 864*scale);
        }

        public void HandleClick()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            Layout();
            var pos = mouse.position.ReadValue();
            pos.y = Screen.height - pos.y;
            var point = (pos - area.position) / scale;
            if (point.y < 39 || point.y > 814 || point.x < 46 || point.x > 1234) return;
            if (point.x < 92) reader.Move(-1);
            else if (point.x > 1188) reader.Move(1);
            else if (reader.Turn == 0 && reader.Opening == 0 && reader.Single(reader.Current)
                     && !reader.Companion(reader.Current).HasValue && point.x>=694 && point.x<=1144)
            {
                // In the open book the paper starts 40 px below the render surface.
                for (int i=0; i<reader.Pages.Count; i++)
                {
                    if (Mathf.Abs(point.y-(IvoryRules[1+2*i]+30))>23) continue;
                    reader.Select(reader.Pages[i]);
                    return;
                }
            }
        }

        Texture2D Image(string name)
        {
            if (!art.TryGetValue(name, out var value)) art[name] = value = Resources.Load<Texture2D>("Notebook/" + name);
            return value;
        }

        void Art(string name, float x, float y, float w, float h, float alpha = 1)
        {
            var texture = Image(name);
            if (name is "Slip" or "Drawing" or "Photo")
                Graphics.DrawTexture(new Rect(x+3,y+6,w,h),texture,new Rect(0,0,1,1),0,0,0,0,new Color(0,0,0,.14f));
            Graphics.DrawTexture(new Rect(x,y,w,h),texture,new Rect(0,0,1,1),0,0,0,0,new Color(.5f,.5f,.5f,.5f*alpha));
        }

        static readonly float[] IvoryRules = {
            133.5f, 161.3f, 189.4f, 217.2f, 245.2f, 273.4f, 301.6f,
            329.7f, 358.3f, 386.3f, 415.2f, 443.1f, 471.7f, 500.0f,
            528.8f, 556.9f, 585.3f, 613.9f, 642.6f, 671.2f, 700.1f
        };

        static float[] SlipRules(float sy, float sh) => new[] {
            sy + sh * 0.3328f,
            sy + sh * 0.4929f,
            sy + sh * 0.6528f,
            sy + sh * 0.8128f
        };

        void Write(float x, float y, float w, float h, string key, string text, float size = 37, Font font = null, Color? color = null) =>
            model.Write(new Rect(x,y,w,h),T(key,text),font ? font : hand,size,color ?? ink);

        void WriteSlip(float sx, float sy, float sw, float sh, string key, string text, float size, Font font, Color? color = null) =>
            model.WriteOnRules(sx + sw * 0.105f, sw * 0.80f, SlipRules(sy, sh), T(key, text), font ? font : child, size, color ?? ink, 2.5f);

        public void Draw()
        {
            if (Event.current.type != EventType.Repaint) return;
            Layout();
            var original = GUI.color;
            GUI.color = new Color(.028f,.036f,.026f,.41f);
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
            GUI.color = original;
            if (!frame) return;
            var shown = area;
            var uv = new Rect(0,0,1,1);
            if (reader.ZoomSide != 0)
            {
                // Isolate the chosen page even on ultrawide displays.
                shown.width *= .5f;
                if (reader.ZoomSide == 2) shown.x += shown.width;
                uv = new Rect(reader.ZoomSide == 2 ? .5f : 0,0,.5f,1);
            }
            var shadow = shown;
            shadow.position += new Vector2(4,9)*scale;
            GUI.color = new Color(0,0,0,.35f);
            GUI.DrawTextureWithTexCoords(shadow,frame,uv);
            GUI.color = original;
            GUI.DrawTextureWithTexCoords(shown,frame,uv);
            hint.font = GUI.skin.label.font;
            hint.fontSize = Mathf.Clamp(Screen.height/47, 13, 24);
            var bar = new Rect(0,Screen.height-Footer,Screen.width,Footer);
            var parts = new List<string>(4);
            if (reader.Unread(-1)) parts.Add("!  ←");
            if (reader.Pages.Count > 1) parts.Add(T("leaf", "A / D  Листать").Trim());
            if (reader.CanEcho) parts.Add(T("echo", "Q  Отголосок").Trim());
            parts.Add(T("close", "Tab  Закрыть").Trim());
            if (reader.Unread(1)) parts.Add("→  !");
            string keys = string.Join("      ", parts);
            while (hint.fontSize > 10 && hint.CalcSize(new GUIContent(keys)).x > bar.width) hint.fontSize--;
            hint.normal.textColor = Color.black;
            GUI.Label(bar,keys,hint);
            bar.y -= 2;
            hint.normal.textColor = new Color(1,.96f,.86f);
            GUI.Label(bar,keys,hint);
        }

        // The next paragraph starts one rule below the last actual line.
        int line;
        float x;
        const float Width = 444;
        void Heading(string key, string text)
        {
            Write(x,48,Width,66,key,text,48);
            Art("Underline",x,105,182,9,.78f);
            line=1;
        }

        void Note(string key, string text, bool accent=false, float size=33, Font font=null)
        {
            var usedFont = font ? font : hand;
            var words = T(key,text);
            int count = model.CountLines(Width,words,usedFont,size);
            int available = IvoryRules.Length-line;
            while (count>available && size>26) count=model.CountLines(Width,words,usedFont,--size);
            if (available<=0) return;
            var rules = new float[Mathf.Clamp(count,1,available)];
            System.Array.Copy(IvoryRules,line,rules,0,rules.Length);
            model.WriteOnRules(x,Width,rules,words,usedFont,size,accent ? rust : ink);
            line+=rules.Length+1;
        }

        void Attachment(string asset, float width, float height)
        {
            float top=IvoryRules[line-1]-6;
            Art(asset,x+(Width-width)/2,top,width,height);
            After(top+height);
        }

        void After(float bottom)
        {
            while (line<IvoryRules.Length-1 && IvoryRules[line]<bottom+30) line++;
        }

        void Paint(NotebookSpread spread)
        {
            var paper=Image("Ivory");
            Graphics.DrawTexture(new Rect(0,0,600,780),paper,new Rect(1,0,-1,1),0,0,0,0);
            Graphics.DrawTexture(new Rect(600,0,600,780),paper);
            int first=0;
            while (first<reader.Pages.Count && reader.Pages[first]!=spread) first++;
            for(int side=0;side<2;side++)
            {
                x=side==0 ? 93 : 662;
                if (side==1 && reader.Single(spread))
                {
                    if (reader.Companion(spread) is NotebookSpread other) Entry(other,false);
                    else Contents();
                }
                else Entry(spread,side==1);
                model.Write(new Rect(side==0?90:1084,714,56,45),(first*2+side+1).ToString(),hand,25,rust);
            }
        }

        void Entry(NotebookSpread spread, bool right)
        {
            switch(spread)
            {
                case Arrival:
                    if(!right)
                    {
                        Heading("arrival","Остановка");
                        Note("intro","Три дня ношу этот конверт с собой.\nЗнакомый почерк. Только чей?");
                        if (book.Story("EnteredVillage"))
                        {
                            Write(x,IvoryRules[line]-34,Width,54,"village","Вейл",41);
                            line+=2;
                            Note("road","Дом за площадью. Дорогу я помню.");
                        }
                    }
                    else
                    {
                        Heading("envelope","Конверт");
                        if (book.Story("LetterRead"))
                        {
                            Art("Slip",x-5,133,452,295);
                            WriteSlip(x-5,133,452,295,"firstLetter","«Если меня забудут, найди дом. Я оставила тебе кое-что.»",34,child);
                            After(428);
                            if (book.Linked(Arrival)) Note("letters","Теперь узнал. Это почерк Элис.",true);
                        }
                        else Attachment("Envelope",430,278);
                    }
                    break;
                case Home:
                    if (!right && book.Story("EnteredHouse"))
                    {
                        Heading("home","Вейл. Наш дом");
                        Note("floor","Я помню, как скрипит половица у окна. Даже сейчас обошёл её.");
                        if(book.Story("CoatSeen")) Note("coat","Куртка всё ещё в шкафу. На локте мамина заплатка.");
                        if(book.Story("WallDrawingSeen")) Note("wall","На стене двое детей. Один в моей куртке.");
                        Note("alone","Я рос один.");
                        if(book.Drawing || book.Story("WallDrawingSeen")) Note("doubt","Почему я так в этом уверен?",true);
                    }
                    else
                    {
                        Heading("nursery","В детской");
                        if(book.Story("QUnlocked")) Note("knock","За стеной стукнуло.\nТам ведь ничего нет.");
                        if(book.Story("EchoCabinetOpened")) Note("drawer","Нащупал ручку в пустоте. В ящике — половина рисунка.");
                        if(book.Drawing)
                        {
                            float top=IvoryRules[line-1]-5;
                            Art("Drawing",x+46,top,350,274);
                            Write(x+204,top+198,145,54,"alice","ЭЛИС",34,child,new Color(.26f,.31f,.43f));
                            After(top+274);
                            Note("name","Элис. Кто ты?",false,36);
                            if(book.Linked(Home)) Note("handMatch","Та же «Э», что на конверте.",true,31);
                        }
                    }
                    break;
                case Marks:
                    if(!right && book.Found("L01"))
                    {
                        Heading("box","Почтовый ящик");
                        Note("scratches","Две царапины. Вторая еле видна.");
                        float top=IvoryRules[line-1];
                        Write(x+60,top,315,102,"initials","Д     Э",74,child);
                        After(top+98);
                        Note("why","Зачем я делал две метки?",true);
                    }
                    else
                    {
                        Heading("door","На двери сарая");
                        Art("Marks",x+25,142,372,238);
                        Write(x+138,142,101,63,"me","Д.",36);
                        Write(x+322,203,90,64,"height","Э. 10",31);
                        After(380);
                        if(book.Linked(Marks)) Note("marks","Та же буква. И опять ниже моей.",true);
                    }
                    break;
                case Kitchen:
                    if(!right && book.Found("L06"))
                    {
                        Heading("fridge","С холодильника");
                        Art("Slip",x,130,423,324);
                        WriteSlip(x,130,423,324,"list",NotebookContent.ShoppingList.Replace(". ","\n"),31,script,new Color(.21f,.27f,.34f));
                        After(454);
                        Note("mother","Мамин почерк. Два сока?.. Но я ведь был единственным ребёнком.");
                    }
                    else
                    {
                        Heading("kitchen","На столе");
                        Attachment("Cups",395,197);
                        Note("chip","Моя — большая. А маленькая, с ласточкой, — чья?");
                        if(book.Linked(Kitchen)) Note("juice","Две кружки. Два детских сока.",true);
                    }
                    break;
                case Garden:
                    if(!right && book.Found("L04"))
                    {
                        Heading("porch","У крыльца");
                        Attachment("Photo",415,304);
                        if(book.Story("PhotoOutline")) Note("outline","В отголоске у плеча — силуэт. Лица нет.");
                        else Note("photo","Снимок выцвел у самого плеча.");
                        if(book.Linked(Garden)) Note("empty","На снимке рядом со мной тоже осталось место.",true);
                    }
                    else
                    {
                        Heading("yard","За домом");
                        Art("Garden",x+20,122,392,326);
                        Art("Seat",x+20,122,392,326,reader.EchoBlend);
                        After(448);
                        Note("tracks","В траве две дорожки. Одна ведёт к качелям. Другая обрывается рядом.",false,31);
                        if(reader.EchoBlend>0)
                            model.WriteOnRules(x,Width,new[]{IvoryRules[17],IvoryRules[18],IvoryRules[19]},T("together","Мы качались по очереди?\nНет. Мы сидели рядом."),hand,32,new Color(.16f,.22f,.22f,reader.EchoBlend));
                    }
                    break;
                case Radio:
                    Heading("radio","Папина рация");
                    if(book.Battery) Note("cell","Батарейка. Проверить рацию.");
                    if(!book.RadioComplete) break;
                    Note("nora","Нора узнала меня сразу. Когда я спросил про Элис, она замолчала.");
                    if(book.Story("Chapter1Complete")) Note("square","Через мост на холм. Журналы в учительской.",true);
                    else Note("post","Школа за ручьём. Надо выйти на площадь.",true);
                    break;
                case School:
                    if(!right)
                    {
                        Heading("school","Пустое место");
                        Note("yard","Школа на холме. Нора помнит этот двор.");
                        if(book.Story("SchoolTokenRecovered"))
                            Note("tag","Жетон из ящика. На обороте: «Лагерь. Элис».",true);
                        if(book.Story("SchoolSurname")) Note("surname","Тетрадь  —  Линд",false,34);
                        if(book.Story("SchoolClass")) Note("class","Доска  —  4 «Б»",false,34);
                        if(book.Story("SchoolSignature")) Note("signature","Рисунок  —  Элис",false,34);
                    }
                    else
                    {
                        if(book.Story("AliceConfirmed"))
                        {
                            Heading("register","Строка № 15");
                            Note("aliceRow","Элис Линд, 10 лет. Эвакуация — не подтверждена.",true,36);
                        }
                        else
                        {
                            Heading("emptyRow","Строка № 15");
                            Note("fieldClass",book.Story("SchoolClass") ? "Класс     4-Б" : "Класс     ______   доска",false,30);
                            Note("fieldName",book.Story("SchoolSignature") ? "Имя       Элис" : "Имя       ______   рисунок",false,30);
                            Note("fieldFamily",book.Story("SchoolSurname") ? "Фамилия   Линд" : "Фамилия   ______   тетрадь",false,30);
                            Note("missingRow",book.Story("SchoolTokenRecovered") ? "Сверить с журналом в учительской." : "Осмотреть ящик последней парты.",true,29);
                        }
                        if(book.Story("CampDestinationKnown")) Note("camp","Лагерь у озера. Там собирали детей.");
                        if(book.Story("SchoolSwallow")) Note("bird","Ласточка ведёт на север, к калитке.",false,32);
                        if(book.Story("SchoolClarity")) Note("siblings","У меня была сестра.",true,38);
                    }
                    break;
                case SchoolNotes:
                    if(!right && (book.Found("L13") || book.Found("L14") || book.Found("L15")))
                    {
                        Heading("yards","У школы");
                        if(book.Found("L13")) Note("l13","Варежка на сетке. Крохотная белая ласточка.");
                        if(book.Found("L14")) Note("l14","Школьная сборная. Мы с Норой — с краю.");
                        if(book.Found("L15")) Note("l15","Велосипеды. «Н. + Д. — место занято». И птица.");
                    }
                    else
                    {
                        Heading("indoors","В коридорах");
                        if(book.Found("L16")) Note("l16","«У ласточки есть дом даже тогда, когда гнезда нет».",false,32,child);
                        if(book.Found("L17")) Note("l17","«Дети на сборе. М. Холм просил забрать его свистульку».",false,32);
                        if(book.Found("L18")) Note("l18","Отражение повернулось раньше меня. Как это возможно?",true,32);
                    }
                    break;
            }
        }

        void Contents()
        {
            Heading("index","Мои записи");
            for(int i=0;i<reader.Pages.Count;i++)
            {
                var page=reader.Pages[i];
                string label=Section(page);
                string number=(i*2+1).ToString();
                if (reader.Companion(page) is NotebookSpread other)
                {
                    label+=" · "+Section(other);
                    number+="–"+(i*2+2);
                }
                model.Write(new Rect(x,IvoryRules[line]-29,62,48),number,hand,30,rust);
                model.WriteOnRules(x+62,Width-62,new[]{IvoryRules[line]},label,hand,33,ink);
                line+=2;
            }
        }

        static string Section(NotebookSpread page) => page switch
        {
            Arrival => T("arrival","Остановка"), Marks => T("marksTitle","Метки"),
            Home => T("houseTitle","Дом"), Kitchen => T("kitchenTitle","Кухня"),
            Garden => T("gardenTitle","Двор"), School => T("school","Пустое место"),
            SchoolNotes => T("yards","У школы"), _ => T("radio","Папина рация")
        };
    }
}
