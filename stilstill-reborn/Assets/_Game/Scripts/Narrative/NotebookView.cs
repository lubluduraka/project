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

        Rect Marker(int index)
        {
            float size = Mathf.Clamp(scale * 64, 34, 96);
            return new Rect(area.x+1226*scale,area.y+(105+index*Mathf.Min(102, 672 / Mathf.Max(1, reader.Pages.Count-1)))*scale,size,size*.77f);
        }

        public void HandleClick()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            Layout();
            var pos = mouse.position.ReadValue();
            pos.y = Screen.height - pos.y;
            if (reader.ZoomSide == 0)
            {
                for (int i = 0; i < reader.Pages.Count; ++i)
                {
                    var page = reader.Pages[i];
                    if (!reader.Updated(page) || !Marker(i).Contains(pos)) continue;
                    reader.Select(page);
                    return;
                }
            }
            var point = (pos - area.position) / scale;
            if (point.y < 39 || point.y > 814 || point.x < 46 || point.x > 1234) return;
            if (point.x < 92) reader.Move(-1);
            else if (point.x > 1188) reader.Move(1);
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

        void WriteRuled(float x, float y, float w, float h, string key, string text, float size = 37, Font font = null, Color? color = null)
        {
            string resolved = T(key, text);
            Font usedFont = font ? font : hand;
            Color inkColor = color ?? ink;
            float firstMinY = y + size * 0.55f;
            int first = -1;
            for (int i = 0; i < IvoryRules.Length; i++)
            {
                if (IvoryRules[i] >= firstMinY) { first = i; break; }
            }
            if (first >= 0)
            {
                var doubleRules = new List<float>();
                for (int i = first; i < IvoryRules.Length && IvoryRules[i] <= y + h + 18f; i += 2)
                    doubleRules.Add(IvoryRules[i]);
                var singleRules = new List<float>();
                for (int i = first; i < IvoryRules.Length && IvoryRules[i] <= y + h + 14f; i++)
                    singleRules.Add(IvoryRules[i]);

                if (doubleRules.Count > 0 && model.CountLines(w, resolved, usedFont, size) <= doubleRules.Count)
                {
                    model.WriteOnRules(x, w, doubleRules.ToArray(), resolved, usedFont, size, inkColor, 2f);
                    return;
                }
                if (singleRules.Count > 0)
                {
                    model.WriteOnRules(x, w, singleRules.ToArray(), resolved, usedFont, Mathf.Min(size, 29f), inkColor, 1.5f);
                    return;
                }
            }
            Write(x, y, w, h, key, text, size, font, color);
        }

        void Title(int x, string key, string text)
        {
            Write(x, 49, 467, 70, key, text, 52);
            Art("Underline", x+2, 112, 195, 10, .82f);
        }

        void Paint(NotebookSpread spread)
        {
            var paper = Image("Ivory");
            Graphics.DrawTexture(new Rect(0,0,600,780),paper,new Rect(1,0,-1,1),0,0,0,0);
            Graphics.DrawTexture(new Rect(600,0,600,780),paper);
            switch (spread)
            {
                case Arrival: DrawArrival(); break;
                case Home: DrawHome(); break;
                case Radio: DrawRadio(); break;
                case School: DrawSchool(); break;
                case SchoolNotes: DrawSchoolNotes(); break;
                case Marks: DrawMarks(); break;
                case Kitchen: DrawKitchen(); break;
                case Garden: DrawGarden(); break;
            }
        }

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
            if (reader.ZoomSide == 0 && reader.Opening == 0)
            {
                for (int i = 0; i < reader.Pages.Count; i++)
                {
                    if (!reader.Updated(reader.Pages[i])) continue;
                    var rect = Marker(i);
                    GUI.color = new Color(.94f,.78f,.52f);
                    GUI.DrawTexture(rect,Image("Tab"));
                    GUI.color = original;
                    hint.normal.textColor = ink;
                    GUI.Label(rect, (i+1).ToString(), hint);
                }
            }
            var bar = new Rect(0,Screen.height-Footer,Screen.width,Footer);
            var parts = new List<string>(3);
            if (reader.Pages.Count > 1) parts.Add(T("leaf", "A / D  Листать").Trim());
            if (reader.CanEcho) parts.Add(T("echo", "Q  Отголосок").Trim());
            parts.Add(T("close", "Tab  Закрыть").Trim());
            string keys = string.Join("      ", parts);
            while (hint.fontSize > 10 && hint.CalcSize(new GUIContent(keys)).x > bar.width) hint.fontSize--;
            hint.normal.textColor = Color.black;
            GUI.Label(bar,keys,hint);
            bar.y -= 2;
            hint.normal.textColor = new Color(1,.96f,.86f);
            GUI.Label(bar,keys,hint);
        }

        void DrawArrival()
        {
            Title(75,"arrival","Остановка");
            WriteRuled(73,154,474,191,"intro","Три дня ношу с собой этот конверт. Почерк знакомый. Не могу вспомнить чей.",39);
            if (book.Story("LetterRead"))
            {
                Art("Slip",69,340,454,353);
                WriteSlip(69,340,454,353,"firstLetter","«Если меня забудут, найди дом. Я оставила тебе кое-что.»",36,child);
                if (book.Linked(Arrival))
                {
                    Art("Underline",105,278,275,10);
                    Write(84,685,476,70,"letters","Теперь узнал. Это почерк Элис.",33,hand,rust);
                }
            }
            if (book.Story("EnteredVillage"))
            {
                Title(666,"village","Вейл");
                WriteRuled(663,164,425,183,"road","Дом за площадью. Дорогу я помню.");
                Art("Underline",666,257,235,12,.7f);
            }
        }

        void ChildDrawing(int x, int y)
        {
            Art("Drawing",x,y,373,292);
            Write(x+169,y+212,156,52,"alice","ЭЛИС",36,child,new Color(.26f,.31f,.43f));
        }

        void DrawHome()
        {
            if (book.Story("EnteredHouse"))
            {
                Title(117,"home","Вейл. Наш дом");
                if (book.Story("WallDrawingSeen"))
                    WriteRuled(117,154,442,138,"wall","На стене двое детей. Один в моей куртке.");
                else WriteRuled(117,154,442,138,"floor","Я помню, как скрипит половица у окна. Даже сейчас обошёл её.");
                if (book.Story("CoatSeen"))
                    WriteRuled(119,315,432,126,"coat","Куртка всё ещё в шкафу. На локте мамина заплатка.");
                WriteRuled(117,495,425,92,"alone","Я рос один.",40);
                if (book.Drawing || book.Story("WallDrawingSeen"))
                {
                    Art("Underline",110,518,181,13);
                    WriteRuled(125,565,426,108,"doubt","Почему я так в этом уверен?",35,hand,rust);
                }
            }
            if (!book.Story("QUnlocked") && !book.Story("EchoCabinetOpened") && !book.Drawing) return;
            Title(663,"nursery","В детской");
            if (book.Story("QUnlocked")) WriteRuled(664,142,427,88,"knock","За стеной стукнуло. Там ведь ничего нет.",34);
            if (book.Story("EchoCabinetOpened"))
            {
                WriteRuled(666,235,431,89,"drawer","Нащупал ручку в пустоте. В ящике — половина рисунка.",34);
            }
            if (book.Drawing)
            {
                ChildDrawing(681,302);
                WriteRuled(671,592,345,70,"name","Элис.   Кто ты?",42);
                Art("Underline",672,652,86,8);
                if (book.Linked(Home)) WriteRuled(668,668,446,83,"handMatch","Та же «Э», что на конверте.",32,hand,rust);
            }
        }

        void DrawSchool()
        {
            Title(118,"school","Пустое место");
            WriteRuled(118,151,431,114,"yard","Школа на холме. Нора помнит этот двор.",33);
            if (book.Story("SchoolTokenRecovered"))
                WriteRuled(118,274,431,128,"tag","Жетон из ящика. На обороте: «Лагерь. Элис».",33,hand,rust);
            if (book.Story("SchoolSurname")) WriteRuled(118,421,431,83,"surname","Тетрадь  —  Линд",34);
            if (book.Story("SchoolClass")) WriteRuled(118,510,431,83,"class","Доска  —  4 «Б»",34);
            if (book.Story("SchoolSignature")) WriteRuled(118,598,431,84,"signature","Рисунок  —  Элис",34);
            if (book.Story("AliceConfirmed"))
            {
                Title(668,"register","Строка № 15");
                WriteRuled(668,151,421,187,"aliceRow","Элис Линд, 10 лет. Эвакуация — не подтверждена.",36,hand,rust);
                Art("Underline",668,196,146,8);
            }
            if (book.Story("CampDestinationKnown")) WriteRuled(668,349,420,119,"camp","Лагерь у озера. Там собирали детей.",33);
            if (book.Story("SchoolSwallow")) WriteRuled(668,487,420,111,"bird","Ласточка ведёт на север, к калитке.",32);
            if (book.Story("SchoolClarity")) WriteRuled(668,619,420,111,"siblings","У меня была сестра.",38,hand,rust);
        }

        void DrawSchoolNotes()
        {
            Title(118,"yards","У школы");
            Title(668,"indoors","В коридорах");
            if (book.Found("L13")) WriteRuled(118,152,430,155,"l13","Варежка на сетке. Крохотная белая ласточка.",33);
            if (book.Found("L14")) WriteRuled(118,341,430,153,"l14","Школьная сборная. Мы с Норой — с краю.",33);
            if (book.Found("L15")) WriteRuled(118,520,430,169,"l15","Велосипеды. «Н. + Д. — место занято». И птица.",33);
            if (book.Found("L16")) WriteRuled(668,152,420,165,"l16","«У ласточки есть дом даже тогда, когда гнезда нет».",32,child);
            if (book.Found("L17")) WriteRuled(668,342,420,167,"l17","«Дети на сборе. М. Холм просил забрать его свистульку».",32);
            if (book.Found("L18")) WriteRuled(668,530,420,169,"l18","Отражение повернулось раньше меня. Как это возможно?",32,hand,rust);
        }

        void DrawRadio()
        {
            Title(118,"radio","Папина рация");
            if (book.Battery)
            {
                WriteRuled(121,160,435,81,"cell","Батарейка. Проверить рацию.",34);
                if (book.Story("RadioPowered")) Art("Underline",117,180,411,14);
            }
            if (!book.RadioComplete) return;
            WriteRuled(117,284,429,208,"nora","Нора.\nОна узнала меня сразу. А когда спросил про Элис — замолчала.");
            WriteRuled(665,156,429,122,"post","Надо дойти до старой почты.");
            Art("Underline",942,206,125,11);
            if (book.Story("Chapter1Complete")) WriteRuled(668,345,420,187,"square","Вышел на площадь. Дальше — почта.");
        }

        void Link(string key, string note)
        {
            Art("Arrow",489,315,198,52,.95f);
            WriteRuled(669,492,410,142,key,note,35,hand,rust);
        }

        void DrawMarks()
        {
            if (book.Found("L01"))
            {
                Title(117,"box","Почтовый ящик");
                WriteRuled(119,168,432,132,"scratches","Две царапины. Вторая еле видна.");
                Write(160,319,320,115,"initials","Д     Э",80,child);
                WriteRuled(122,503,404,120,"why","Зачем я делал две метки?");
            }
            if (book.Found("L02"))
            {
                Title(661,"door","На двери сарая");
                Art("Marks",698,174,372,238);
                Write(811,174,101,63,"me","Д.",36);
                Write(995,235,90,64,"height","Э. 10",31);
                if (book.Linked(Marks))
                {
                    Art("Underline",313,423,71,11);
                    Art("Underline",984,281,86,10);
                    Link("marks","Та же буква. И опять ниже моей.");
                }
            }
        }

        void DrawKitchen()
        {
            if (book.Found("L06"))
            {
                Title(112,"fridge","С холодильника");
                Art("Slip",103,158,426,365);
                WriteSlip(103,158,426,365,"list",NotebookContent.ShoppingList.Replace(". ","\n"),32,script,new Color(.21f,.27f,.34f));
                WriteRuled(112,548,436,149,"mother","Мамин почерк. Два сока?.. Но я ведь был единственным ребёнком.",34);
            }
            if (book.Found("L03"))
            {
                Title(666,"kitchen","На столе");
                Art("Cups",690,179,379,189);
                WriteRuled(678,383,437,97,"chip","Моя — большая. А маленькая, с ласточкой, — чья?",32);
                if (book.Linked(Kitchen)) Link("juice","Две кружки. Два детских сока.");
            }
        }

        void DrawGarden()
        {
            if (book.Found("L04"))
            {
                Title(119,"porch","У крыльца");
                Art("Photo",113,154,404,296);
                if (book.Story("PhotoOutline")) WriteRuled(120,455,413,94,"outline","В отголоске у плеча — силуэт. Лица нет.",32);
                else WriteRuled(120,455,413,94,"photo","Снимок выцвел у самого плеча.",34);
                if (book.Linked(Garden))
                {
                    Art("Arrow",489,365,210,48,.85f);
                    WriteRuled(121,548,411,111,"empty","На снимке рядом со мной тоже осталось место.",32,hand,rust);
                }
            }
            if (!book.Found("L05")) return;
            Title(665,"yard","За домом");
            Art("Garden",679,127,392,326);
            Art("Seat",679,127,392,326,reader.EchoBlend);
            WriteRuled(663,466,429,97,"tracks","В траве две дорожки. Одна ведёт к качелям. Другая обрывается рядом.",32);
            WriteRuled(666,565,420,95,"together","Мы качались по очереди?\nНет. Мы сидели рядом.",33,hand,
                new Color(.16f,.22f,.22f,reader.EchoBlend));
        }

    }
}
