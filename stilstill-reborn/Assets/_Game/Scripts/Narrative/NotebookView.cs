using System.Collections.Generic;
using MistAndEcho.Localization;
using UnityEngine;
using UnityEngine.InputSystem;
using static MistAndEcho.Narrative.NotebookSpread;

namespace MistAndEcho.Narrative
{
    // Shared ink mask for the notebook and the three printed clues. Rasterize once, not per repaint.
    internal sealed class InkSketch
    {
        const int Scale = 4, Width = 104 * Scale, Height = 52 * Scale;
        readonly Color[] pixels = new Color[Width * Height];

        public void Stroke(Color ink, float width, params Vector2[] path)
        {
            float radius = width * Scale * .5f + .5f;
            for (int i = 1; i < path.Length; i++)
            {
                Vector2 a = path[i-1] * Scale, b = path[i] * Scale, delta = b-a;
                float length2 = Mathf.Max(.001f, delta.sqrMagnitude);
                int left = Mathf.Max(0, (int)(Mathf.Min(a.x,b.x)-radius));
                int right = Mathf.Min(Width-1, (int)(Mathf.Max(a.x,b.x)+radius));
                int top = Mathf.Max(0, (int)(Mathf.Min(a.y,b.y)-radius));
                int bottom = Mathf.Min(Height-1, (int)(Mathf.Max(a.y,b.y)+radius));
                for (int y = top; y <= bottom; y++)
                for (int x = left; x <= right; x++)
                {
                    var d = new Vector2(x+.5f,y+.5f) - a;
                    float u = Mathf.Clamp01(Vector2.Dot(d,delta)/length2);
                    float coverage = Mathf.Clamp01(radius - (d-delta*u).magnitude);
                    int index = (Height-1-y)*Width+x;
                    if (coverage > 0 && coverage >= pixels[index].a)
                        pixels[index] = new Color(ink.r,ink.g,ink.b,coverage);
                }
            }
        }

        public Texture2D Finish()
        {
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear };
            texture.SetPixels(pixels);
            texture.Apply(true, true);
            return texture;
        }
    }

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
        static string T(string key, string fallback)
        {
            if (LocalizationService.CurrentLanguage == "en")
                fallback = key switch
                {
                    "arrival" => "The stop", "intro" => "Three days carrying this envelope. I know the hand. But whose?",
                    "village" => "Veil", "road" => "Home is past the square. I remember the way.",
                    "envelope" => "The envelope", "firstLetter" => "“If they forget me, find the house. I left something for you.”",
                    "letters" => "Now I know. It's Alice's handwriting.",
                    "home" => "Our house in Veil", "floor" => "The floorboard by the window creaks. I still step around it.",
                    "coat" => "My jacket is in the cupboard. Mum patched the elbow.", "wall" => "Two children on the wall. One wears my jacket.",
                    "alone" => "I grew up alone.", "doubt" => "Why am I so sure?", "nursery" => "The children's room",
                    "knock" => "A knock behind the wall. There's nothing there.", "drawer" => "My hand found a handle in thin air. Half a drawing inside.",
                    "alice" => "ALICE", "name" => "Alice. Who are you?", "handMatch" => "The same A as on the envelope.",
                    "box" => "The mailbox", "scratches" => "Two scratches. The second barely shows.", "initials" => "D     A",
                    "why" => "Why did I make two marks?", "door" => "On the shed door", "me" => "D.", "height" => "A. 10",
                    "marks" => "The same initial. Lower than mine again.", "fridge" => "On the fridge", "list" => "Bread\nMilk\nTwo juice boxes\nA pencil for A…",
                    "mother" => "Mum's writing. Two juices? But I was an only child.", "kitchen" => "On the table",
                    "chip" => "The big mug was mine. Whose was the little one with a swallow?", "juice" => "Two mugs. Two juices.",
                    "porch" => "By the porch", "outline" => "An outline at my shoulder in the Echo. No face.", "photo" => "The photo fades beside my shoulder.",
                    "empty" => "Space beside me in the photo, too.", "yard" => "Behind the house", "tracks" => "Two paths in the grass. One to the swing, one ending beside it.",
                    "together" => "Did we take turns?\nNo. We sat side by side.", "radio" => "Dad's radio", "cell" => "A battery. Try the radio.",
                    "nora" => "Nora knew me at once. I asked about Alice. Silence.", "square" => "Across the bridge, up the hill. Registers in the staff room.",
                    "post" => "The old post office, past the square. My letter went through there.", "school" => "An empty seat",
                    "schoolYard" => "School on the hill. Nora remembers the yard.", "tag" => "A tag in the drawer. On the back: Camp. Alice.",
                    "surname" => "Notebook — Lind", "class" => "Board — Class 4B", "signature" => "Drawing — Alice",
                    "register" or "emptyRow" => "Line 15", "aliceRow" => "Alice Lind, age 10. Evacuation unconfirmed.",
                    "fieldClass" => fallback.Contains("4-") ? "Class   4B" : "Class   ______   board",
                    "fieldName" => fallback.Contains("Элис") ? "Name    Alice" : "Name    ______   drawing",
                    "fieldFamily" => fallback.Contains("Линд") ? "Surname   Lind" : "Surname   ______   notebook",
                    "missingRow" => fallback.Contains("журнал") ? "Check the staff room register." : "Check the last desk drawer.",
                    "camp" => "Camp by the lake. They gathered the children there.", "bird" => "The swallow points north to the gate.", "siblings" => "I had a sister.",
                    "yards" => "By the school", "l13" => "Mitten on the fence. A tiny white swallow.", "l14" => "The school team. Nora and me at the end.",
                    "l15" => "Bicycles. N + D. Taken. And a bird.", "indoors" => "The corridors", "l16" => "“Even without a nest a swallow has a home.”",
                    "l17" => "“Children assembled. M. Holm asked us to get his whistle.”", "l18" => "My reflection turned before I did. How?",
                    "index" => "My notes", "marksTitle" => "Marks", "houseTitle" => "Home", "kitchenTitle" => "Kitchen", "gardenTitle" => "Yard",
                    _ => fallback
                };
            return LocalizationService.GetText("notebook." + key, fallback);
        }

        public NotebookView(NotebookReader reader)
        {
            this.reader = reader;
            book = reader.Book;
            model = new NotebookModel(Paint);
        }

        Texture frame;
        public void Open() => model.Invalidate();
        public void PrepareFrame() => frame = model.Render(reader);
        readonly Dictionary<NotebookSpread, Texture2D> sketches = new();
        public void Dispose()
        {
            model.Dispose();
            foreach (var sketch in sketches.Values) Object.Destroy(sketch);
            sketches.Clear();
        }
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
                    if (Mathf.Abs(point.y-(IvoryRules[1+(reader.Pages.Count>10?1:2)*i]+30))>23) continue;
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
            hint.font = MistAndEcho.UI.InterfaceFonts.Regular;
            hint.fontSize = Mathf.Clamp(Screen.height/47, 13, 24);
            var bar = new Rect(0,Screen.height-Footer,Screen.width,Footer);
            bool en = LocalizationService.CurrentLanguage == "en";
            var parts = new List<string>(7);
            if (reader.Unread(-1)) parts.Add("!  ←");
            if (reader.Pages.Count > 1)
            {
                parts.Add(T("leaf", en ? "A / D  Turn" : "A / D  Листать").Trim());
                parts.Add(en ? "Home / End  First / last" : "Home / End  В начало / конец");
                if (reader.HasUpdates) parts.Add(en ? "N  Next unread" : "N  К новой записи");
            }
            if (reader.CanEcho) parts.Add(T("echo", en ? "Q  Echo" : "Q  Отголосок").Trim());
            parts.Add(T("close", en ? "Tab  Close" : "Tab  Закрыть").Trim());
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

        void MarginSketch(NotebookSpread page)
        {
            // Never reserve lines that a longer translation or a newly found clue might need.
            if (line >= IvoryRules.Length || IvoryRules[line] > 608) return;
            if (page == Boathouse && !book.Story("TapeRecovered")) return;
            if (page == CampCase && !book.Story("MikkelWhistleRecovered")) return;
            if (!sketches.TryGetValue(page, out var texture))
            {
                var pen = new InkSketch();
                if (page == School || page == SchoolNotes)
                {
                    // Swallow, with a split tail.
                    pen.Stroke(ink,1.1f,new(4,17),new(22,18),new(35,21),new(28,12),new(25,4),new(39,10),new(52,20),new(64,18),new(72,20),new(79,24),new(71,24),new(60,30),new(49,32),new(35,42),new(23,47),new(33,34),new(36,29),new(11,35),new(27,25),new(4,17));
                    pen.Stroke(ink,.7f,new(31,10),new(42,19),new(47,25),new(41,32),new(30,42));
                    pen.Stroke(rust,.9f,new(62,23),new(66,22),new(68,23));
                }
                else if (page == CampCase)
                {
                    // Mikkel's whistle on its cord, only after it has actually been found.
                    pen.Stroke(ink,.9f,new(40,26),new(33,22),new(16,18),new(10,12),new(13,7),new(24,7),new(31,13),new(37,25));
                    pen.Stroke(ink,.9f,new(37,25),new(41,18),new(50,15),new(58,17),new(86,10),new(89,19),new(65,27),new(62,37),new(53,42),new(43,40),new(37,33),new(37,25));
                    pen.Stroke(ink,.8f,new(58,17),new(63,21),new(65,27));
                    pen.Stroke(ink,1.3f,new(67,19),new(73,17));
                    pen.Stroke(rust,1.1f,new(46,34),new(45,24),new(51,29),new(55,23),new(57,32));
                }
                else if (page == Boathouse)
                {
                    pen.Stroke(ink,1,new(17,9),new(86,5),new(88,43),new(19,47),new(17,9));
                    pen.Stroke(ink,.7f,new(24,14),new(80,11),new(81,30),new(25,33),new(24,14));
                    pen.Stroke(ink,.8f,new(30,46),new(34,37),new(73,35),new(77,43));
                    foreach (int i in new[]{0,32})
                        pen.Stroke(ink,1,new(31+i,22),new(34+i,18),new(39+i,18),new(42+i,22),new(41+i,26),new(36+i,28),new(32+i,26),new(31+i,22));
                    pen.Stroke(rust,1.8f,new(47,22),new(58,21));
                }
                else
                {
                    // The flag at the lake, reflected in broken strokes.
                    pen.Stroke(ink,1,new(32,34),new(33,4),new(54,10),new(33,16));
                    pen.Stroke(rust,.8f,new(35,8),new(45,11),new(36,13));
                    pen.Stroke(ink,.9f,new(6,33),new(26,31),new(45,35),new(67,30),new(94,32));
                    pen.Stroke(ink,.7f,new(10,38),new(25,37),new(38,39),new(58,37));
                    pen.Stroke(ink,.8f,new(63,40),new(83,38),new(96,39));
                    pen.Stroke(rust,.6f,new(26,44),new(43,43),new(36,46));
                }
                sketches[page] = texture = pen.Finish();
            }
            Graphics.DrawTexture(new Rect(x+216,608,196,98),texture);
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
                            line+=reader.Pages.Count>10?1:2;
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
                        if (book.Story("PaperSwallow"))
                            Note("swallowFold", LocalizationService.CurrentLanguage == "en" ? "A blue fold on one wing. I used to fold the other one." : "Синий сгиб на крыле. Второе я загибал сам.", false, 30);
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
                    if(book.Story("NoraConfessed") || book.Story("BridgeCrossed")) Note("square","Через мост на холм. Журналы в учительской.",true);
                    else Note("post","Старая почта за площадью. Письмо прошло через неё.",true);
                    break;
                case School:
                    if(!right)
                    {
                        Heading("school","Пустое место");
                        Note("schoolYard","Школа на холме. Нора помнит этот двор.");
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
                case Camp: case CampCase: case Boathouse: case CampNotes:
                    if (!right) Heading("camp."+spread,CampChapter.Title(spread));
                    else line = 0;
                    foreach (var row in CampChapter.Notes(book.Facts,spread,right))
                        Note("camp."+row,row,false,30);
                    if (spread == CampCase && !right && book.Story("CampDiningSeen") && book.Story("Trace_bank_chalk"))
                        Note("bankFish", LocalizationService.CurrentLanguage == "en" ? "The same fish as the one in chalk by the bridge." : "Та же рыбка, что у моста. Там — мелом.", true, 30);
                    break;
                case Post: case Station: case Cape:
                    if (!right) Heading("story."+spread,StoryNotes.Title(spread));
                    else line = 0;
                    foreach (var row in StoryNotes.Lines(book.Facts,spread,right))
                        Note("story."+row,row,false,30);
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
            if ((!right && spread is School or SchoolNotes) || (right && spread is Camp or CampCase or CampNotes or Boathouse))
                MarginSketch(spread);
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
                line+=reader.Pages.Count>10?1:2;
            }
        }

        static string Section(NotebookSpread page) => page switch
        {
            Arrival => T("arrival","Остановка"), Marks => T("marksTitle","Метки"),
            Home => T("houseTitle","Дом"), Kitchen => T("kitchenTitle","Кухня"),
            Garden => T("gardenTitle","Двор"), School => T("school","Пустое место"),
            Camp or CampCase or Boathouse or CampNotes => CampChapter.Title(page),
            Post or Station or Cape => StoryNotes.Title(page),
            SchoolNotes => T("yards","У школы"), _ => T("radio","Папина рация")
        };
    }
}
