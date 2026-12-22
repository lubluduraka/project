using System.Collections.Generic;
using MistAndEcho.Localization;
using UnityEngine;
using UnityEngine.InputSystem;
using static MistAndEcho.Narrative.NotebookSpread;

namespace MistAndEcho.Narrative
{
    // Coordinates follow the 1200 x 780 paper artwork. Scale rectangles, not the glyph atlas:
    // even the enlarged view draws letters at the actual display resolution.
    internal sealed class NotebookView
    {
        readonly NotebookReader reader;
        readonly NotebookContent book;
        readonly Dictionary<string, Texture2D> art = new();
        readonly Font hand = Resources.Load<Font>("Notebook/caveat");
        readonly Font child = Resources.Load<Font>("Notebook/neucha");
        readonly Font script = Resources.Load<Font>("Notebook/badscript");
        readonly GUIContent content = new();
        readonly Color ink = new(.19f, .19f, .16f);
        readonly Color rust = new(.49f, .20f, .13f);
        readonly string[] letterLines = T("letter", NotebookContent.Envelope).Split('\n');
        GUIStyle style;
        float scale, left, top;
        Rect area;
        float Header => Mathf.Clamp(Screen.height * .058f, 35, 75);
        float Footer => Mathf.Clamp(Screen.height * .065f, 40, 84);
        float TabWidth => Mathf.Min(Screen.width * .42f, Header * (reader.ZoomSide == 0 ? 5.2f : 4.8f));
        // Use the side margins for the tabs when a single page has space on both sides.
        Rect Tab(bool diary)
        {
            float offset = reader.ZoomSide != 0 && area.y == 0 ? area.width * .5f + 6 : 5;
            return new Rect(Screen.width * .5f + (diary ? -TabWidth - offset : offset), 1, TabWidth, Header + 7);
        }
        Rect RectAt(float x, float y, float w, float h) => new(left + x*scale, top + y*scale, w*scale, h*scale);
        static string T(string key, string fallback) => LocalizationService.GetText("notebook." + key, fallback);

        public NotebookView(NotebookReader reader)
        {
            this.reader = reader;
            book = reader.Book;
        }

        void Layout()
        {
            bool single = reader.ZoomSide != 0;
            float width = single ? 600 : 1200;
            float height = Screen.height - Footer;
            bool sideTabs = single && width * height / 780 + 2 * (TabWidth + 12) <= Screen.width;
            float header = sideTabs ? 0 : Header;
            height -= header;
            scale = Mathf.Min(Screen.width / width, height / 780);
            float visibleWidth = width * scale;
            area = new Rect((Screen.width - visibleWidth) / 2, header, visibleWidth, height);
            left = reader.ZoomSide == 2 ? -visibleWidth : 0;
            top = (height - scale * 780) / 2;
        }

        public void HandleClick()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            Layout();
            var pos = mouse.position.ReadValue();
            pos.y = Screen.height - pos.y;
            if (Tab(true).Contains(pos)) reader.Section(true);
            else if (Tab(false).Contains(pos)) reader.Section(false);
            else if (area.Contains(pos))
            {
                var point = (pos - area.position - new Vector2(left, top)) / scale;
                if (reader.ZoomSide != 0) reader.Zoom(0);
                else if (point.y >= 20 && point.y <= 735 && point.x > 35 && point.x < 1165)
                    reader.Zoom(point.x < 600 ? 1 : 2);
            }
        }

        void Texture(string name, Rect rect, Color tint)
        {
            if (!art.TryGetValue(name, out var image))
                art[name] = image = Resources.Load<Texture2D>("Notebook/" + name);
            if (!image) return;
            var before = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(rect, image);
            GUI.color = before;
        }

        void Art(string name, float x, float y, float w, float h, float alpha = 1) =>
            Texture(name, RectAt(x,y,w,h), new Color(1,1,1,alpha));

        void Label(Rect rect, string text, Font font, float size, Color color, TextAnchor align = TextAnchor.UpperLeft)
        {
            style.font = font;
            style.fontSize = Mathf.Max(1, Mathf.RoundToInt(size));
            style.normal.textColor = color;
            style.alignment = align;
            content.text = text;
            while (style.fontSize > 9 && style.CalcHeight(content, rect.width) > rect.height) style.fontSize--;
            GUI.Label(rect, content, style);
        }

        void Write(float x, float y, float w, float h, string key, string text, float size = 37, Font font = null, Color? color = null)
        {
            Label(RectAt(x,y,w,h), T(key,text), font ? font : hand, scale * size, color ?? ink);
        }

        void Title(int x, string key, string text)
        {
            Write(x, 58, 448, 70, key, text, 49);
            Art("Underline", x+2, 119, 195, 10, .72f);
        }

        public void Draw()
        {
            if (Event.current.type != EventType.Repaint) return;
            style ??= new GUIStyle { wordWrap = true, clipping = TextClipping.Clip };
            Layout();
            var old = GUI.color;
            GUI.color = new Color(.035f,.043f,.038f,.61f);
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
            GUI.BeginGroup(area);
            try
            {
                Art("Ruled", 0,0,1200,780);
                if (reader.Current == Garden)
                    Texture("Ruled", RectAt(0,0,1200,780), new Color(.77f,.87f,.95f,.48f + reader.EchoBlend*.5f));
                switch (reader.Current)
                {
                    case Arrival: DrawArrival(); break;
                    case Home: DrawHome(); break;
                    case Radio: DrawRadio(); break;
                    case Marks: DrawMarks(); break;
                    case Kitchen: DrawKitchen(); break;
                    case Garden: DrawGarden(); break;
                    case Letter: DrawLetter(); break;
                    case Pocket: DrawPocket(); break;
                }
                if (reader.Turn != 0 && reader.ZoomSide == 0)
                {
                    float w = Mathf.Abs(reader.Turn) * 541;
                    Art("Ruled", reader.Turn > 0 ? 600-w : 600, 0, w, 770, Mathf.Abs(reader.Turn));
                }
            }
            finally { GUI.EndGroup(); }
            DrawTab(true, T("diary","1   Чтобы не забыть"));
            DrawTab(false, T("finds","2   Находки"));
            string zoom = reader.ZoomSide == 0 ? T("zoom","ЛКМ  Приблизить") : T("unzoom","ЛКМ  Разворот");
            string echo = reader.CanEcho ? T("echo","      Q  Отголосок") : "";
            Label(new Rect(5,Screen.height-Footer,Screen.width-10,Footer),
                T("leaf","A / D  Листать") + "      " + zoom + echo + T("close","      Tab  Закрыть"),
                GUI.skin.label.font, Mathf.Clamp(Screen.height*.021f,14,24), new Color(.9f,.89f,.8f), TextAnchor.MiddleCenter);
        }

        void DrawTab(bool diary, string label)
        {
            var tab = Tab(diary);
            bool active = diary == reader.IsDiary;
            Texture("Tab", tab, active ? new Color(.94f,.87f,.67f) : new Color(.39f,.42f,.34f));
            Label(tab, label, hand, Header * .57f,
                active ? ink : new Color(.99f,.98f,.90f), TextAnchor.MiddleCenter);
        }

        void DrawArrival()
        {
            Title(119,"arrival","Остановка");
            Write(118,161,430,185,"intro","Три дня ношу с собой этот конверт. Почерк знакомый. Не могу вспомнить чей.");
            if (book.Story("LetterRead"))
            {
                Art("Note",121,351,398,303);
                Write(156,426,327,165,"quote","«Если меня забудут, найди дом…»",36,child);
            }
            if (book.Story("EnteredVillage"))
            {
                Title(666,"village","Вейл");
                Write(663,164,425,183,"road","Дом за площадью. Дорогу я помню.");
                Art("Underline",666,264,228,12,.7f);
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
                    Write(117,154,442,138,"wall","На стене двое детей. Я всегда думал, что был один.");
                else Write(117,154,442,138,"floor","Я помню, как скрипит половица у окна. Даже сейчас обошёл её.");
                if (book.Story("CoatSeen") && !book.Found("L03"))
                    Write(119,315,432,126,"coat","Куртка всё ещё в шкафу. На локте мамина заплатка.");
            }
            if (book.Found("L03"))
            {
                Write(119,298,432,97,"mugs","На столе две кружки.\nМоя — большая.");
                Art("Cups",131,396,406,198);
                Write(118,597,428,77,"swallow","А маленькая с ласточкой — чья?",34);
            }
            if (!book.Story("QUnlocked") && !book.Story("EchoCabinetOpened") && !book.Drawing) return;
            Title(663,"nursery","В детской");
            if (book.Story("QUnlocked")) Write(664,142,427,88,"knock","За стеной стукнуло. Там ведь ничего нет.",34);
            if (book.Story("EchoCabinetOpened"))
            {
                Write(666,235,431,89,"drawer","Нащупал ручку в пустоте. В ящике — половина рисунка.",34);
            }
            if (book.Drawing)
            {
                ChildDrawing(681,302);
                Write(671,592,345,70,"name","Элис.   Кто ты?",42);
                Art("Underline",672,652,86,8);
            }
        }

        void DrawRadio()
        {
            Title(118,"radio","Папина рация");
            if (book.Battery)
            {
                Write(121,160,435,81,"cell","Батарейка. Проверить рацию.",34);
                if (book.Story("RadioPowered")) Art("Underline",117,180,411,14);
            }
            if (!book.RadioComplete) return;
            Write(117,284,429,208,"nora","Нора.\nОна узнала меня сразу. А когда спросил про Элис — замолчала.");
            Write(665,156,429,122,"post","Надо дойти до старой почты.");
            Art("Underline",942,206,125,11);
            if (book.Story("Chapter1Complete")) Write(668,345,420,187,"square","Вышел на площадь. Дальше — почта.");
        }

        void DrawLetter()
        {
            if (book.Story("LetterRead"))
            {
                Title(118,"envelope","Письмо из Вейла");
                Art("Note",96,169,457,374);
                // One sentence per rule. The first two lines on Note.png are at y=183 and 271.
                for (int i = 0; i < letterLines.Length; i++)
                {
                    float baseline = 169 + (183 + i * 88) * (374f / 550f);
                    var faded = new Color(.30f, .26f, .21f, .78f - i * .08f);
                    Label(RectAt(129, baseline - 23.5f, 390, 43), letterLines[i], child, 30 * scale, faded);
                }
                Write(131,563,401,72,"signature","Подпись почти выцвела.",32);
            }
            if (book.Drawing)
            {
                Title(670,"drawing","Из ящика");
                ChildDrawing(686,162);
                if (book.Linked(Letter)) Link("letters","Сравнил буквы. Похоже, писала одна и та же рука.");
            }
        }

        void Link(string key, string note)
        {
            Art("Arrow",489,315,198,52,.95f);
            Write(669,492,410,142,key,note,35,hand,rust);
        }

        void DrawMarks()
        {
            if (book.Found("L01"))
            {
                Title(117,"box","Почтовый ящик");
                Write(119,168,432,132,"scratches","Две царапины. Вторая еле видна.");
                Write(160,319,320,115,"initials","Д     Э",80,child);
                Write(122,503,404,120,"why","Зачем я делал две метки?");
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
                Art("Note",103,158,426,365);
                Write(150,229,345,246,"list",NotebookContent.ShoppingList.Replace(". ","\n"),32,script,new Color(.21f,.27f,.34f));
                Write(121,548,410,91,"mother","Мамин почерк. Букву «Э» я сначала принял за тройку.",32);
            }
            if (book.Found("L03"))
            {
                Title(666,"kitchen","На столе");
                Art("Cups",690,179,379,189);
                Write(678,383,407,90,"chip","На маленькой сколот край. Эта не моя.",32);
                if (book.Linked(Kitchen)) Link("juice","Две кружки. Два детских сока.");
            }
        }

        void DrawGarden()
        {
            if (book.Found("L04"))
            {
                Title(119,"porch","У крыльца");
                Art("Photo",113,154,404,296);
                if (book.Story("PhotoOutline")) Write(120,455,413,94,"outline","В отголоске у плеча — силуэт. Лица нет.",32);
                else Write(120,455,413,94,"photo","Снимок выцвел у самого плеча.",34);
                if (book.Linked(Garden))
                {
                    Art("Arrow",489,365,210,48,.85f);
                    Write(121,548,411,111,"empty","На снимке рядом со мной тоже осталось место.",32,hand,rust);
                }
            }
            if (!book.Found("L05")) return;
            Title(665,"yard","За домом");
            Art("Garden",679,127,392,326);
            Art("Seat",679,127,392,326,reader.EchoBlend);
            Write(663,466,429,97,"tracks","В траве две дорожки. Одна ведёт к качелям. Другая обрывается рядом.",32);
            Write(666,565,420,95,"together","Мы качались по очереди?\nНет. Мы сидели рядом.",33,hand,
                new Color(.16f,.22f,.22f,reader.EchoBlend));
        }

        void DrawPocket()
        {
            Title(660,"pocket","При себе");
            Art("Pocket",648,336,451,280);
            for (int i = 0; i < book.Items.Count; i++)
                Label(RectAt(666,155+i*65,423,65), book.Items[i].Title, hand, scale*34, ink);
        }
    }
}
