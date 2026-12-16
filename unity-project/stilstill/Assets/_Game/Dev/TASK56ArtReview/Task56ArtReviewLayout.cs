using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MistAndEcho.Task56ArtReview
{
    public sealed partial class Task56ArtReviewScene : MonoBehaviour
    {
        private static readonly Color Ink = Rgb("#1B1F24");
        private static readonly Color Dock = Rgb("#222428");
        private static readonly Color Field = Rgb("#303441");
        private static readonly Color Line = Rgb("#414653");
        private static readonly Color Muted = Rgb("#B3B7BF");
        private static readonly Color Paper = Rgb("#D5D8DC");
        private static readonly Color Memory = Rgb("#78B7B2");
        private static readonly Color Amber = Rgb("#E89B4C");
        private static readonly string[] ScaleText = {
            "Выбери балл", "Нужен другой силуэт", "Нужны крупные правки", "Направление подходит",
            "Остались мелкие правки", "Оставить как есть"
        };

        private Font _font;
        private RectTransform _surface, _rows, _subjectPopup;
        private ScrollRect _scroller;
        private InputField _nameBox, _search, _comment;
        private Button _save, _reload, _enter, _prev, _next, _switchCompare, _subjectSelector, _copyId, _filePath;
        private Button[] _seriesButtons, _zoneButtons, _sizeButtons, _scores, _states;
        private RawImage _preview, _comparison;
        private Text _notice, _profileNote, _pageCount, _title, _meta, _scoreLabel, _pairTitle, _assetHint, _selectionInfo, _emptyTitle;
        private Text _selectorText, _compareText;

        private static Color Rgb(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var color);
            return color;
        }

        private void CreateInterface()
        {
            _font = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial", "Liberation Sans" }, 16);
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var host = new GameObject("TASK-56 Screen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            host.transform.SetParent(transform, false);
            var canvas = host.GetComponent<Canvas>();
            var cam = new GameObject("TASK-56 Preview Camera", typeof(Camera));
            cam.transform.SetParent(transform, false);
            cam.transform.localPosition = new Vector3(0, 0, -10);
            var camera = cam.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Ink;
            camera.orthographic = true;
            camera.farClipPlane = 30;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            canvas.worldCamera = camera;
            // Keep buttons and type at native resolution; project-wide pixel retro affects only the camera.
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = host.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            if (EventSystem.current == null)
            {
                var es = new GameObject("TASK-56 Input", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(transform, false);
                var module = es.GetComponent<InputSystemUIInputModule>();
                if (module.actionsAsset == null) module.AssignDefaultActions();
            }

            var fullBackground = Fill(host.transform, "Background");
            Tint(fullBackground, Ink);
            var root = new GameObject("Review Board", typeof(RectTransform));
            _surface = root.GetComponent<RectTransform>();
            _surface.SetParent(fullBackground, false);
            _surface.anchorMin = _surface.anchorMax = _surface.pivot = new Vector2(.5f, .5f);
            _surface.sizeDelta = new Vector2(1280f, 720f);

            Label(_surface, "Eyebrow", "MIST & ECHO   /   TASK-56", 24, 14, 390, 24, 15, Memory, true);
            Label(_surface, "Title", "Десять секунд", 24, 39, 420, 40, 31, Paper, true);
            Label(_surface, "Header hint", "Оценка 3D-эскизов · три серии", 244, 48, 374, 30, 17, Muted);
            Rule(_surface, 24, 88, 1232);

            Label(_surface, "Reviewer label", "Твоя подпись", 641, 12, 220, 21, 14, Muted);
            _nameBox = FieldInput(_surface, "ReviewerInput", "например, dev-1", 641, 37, 201, 34, 32);
            _enter = Btn(_surface, "OpenReviewer", "Открыть оценки", 852, 37, 139, 34, OpenReviewer, Field);
            Btn(_surface, "ExportRatings", "Собрать JSON", 1007, 37, 122, 34, ExportLocal, Field);
            _filePath = Btn(_surface, "RatingsFolder", "Папка", 1139, 37, 117, 34, RevealLocal, Field);
            _nameBox.onSubmit.AddListener(_ => OpenReviewer());

            var left = Box(_surface, "Browse", 24, 103, 278, 584, Dock);
            Label(left, "Catalog title", "Кадры для оценки", 13, 12, 252, 28, 21, Paper, true);
            _search = FieldInput(left, "SearchDrafts", "Название, ID или предмет…", 13, 51, 252, 33, 80);
            _search.onValueChanged.AddListener(_ => ApplyFilters(true));
            Label(left, "Series label", "Серия", 13, 91, 252, 19, 14, Muted);
            _seriesButtons = new Button[4];
            for (int i = 0; i < _seriesButtons.Length; i++)
            {
                var value = i;
                var title = i == 0 ? "Все" : "0" + i;
                _seriesButtons[i] = Btn(left, "Series" + i, title, 13 + i * 64, 112, 60, 30, () => { _series = value; ApplyFilters(false); }, Field);
            }
            Label(left, "Zone label", "Локация", 13, 149, 252, 20, 14, Muted);
            var display = new[] { "Все", "Берег", "Дом", "Маяк" };
            var keys = new[] { "", "shore", "house", "tower" };
            _zoneButtons = new Button[4];
            for (int i = 0; i < 4; i++)
            {
                var zone = keys[i];
                _zoneButtons[i] = Btn(left, "Zone" + i, display[i], 13 + i * 64, 171, 60, 29,
                    () => { _zone = zone; ApplyFilters(false); }, Field);
            }
            _states = new Button[2];
            _states[0] = Btn(left, "FilterAll", "Все кадры", 13, 211, 122, 29, () => { _onlyUnrated = false; ApplyFilters(false); }, Field);
            _states[1] = Btn(left, "FilterUnrated", "Без моей оценки", 143, 211, 122, 29, () => { _onlyUnrated = true; ApplyFilters(false); }, Field, 13);
            _selectionInfo = Label(left, "Matches", "", 13, 245, 252, 24, 13, Muted);
            _scroller = Scroll(left, "DraftList", 13, 272, 252, 298, out _rows);

            var right = Box(_surface, "Work", 316, 103, 940, 584, Dock);
            _meta = Label(right, "DraftMeta", "", 16, 11, 758, 20, 14, Memory, true);
            _title = Label(right, "DraftTitle", "", 16, 30, 745, 38, 25, Paper, true);
            _pageCount = Label(right, "BoardIndex", "", 789, 35, 78, 26, 14, Muted, false, TextAnchor.MiddleCenter);
            _prev = Btn(right, "PreviousDraft", "‹", 750, 32, 35, 31, () => Step(-1), Field, 25);
            _next = Btn(right, "NextDraft", "›", 872, 32, 52, 31, () => Step(1), Field, 25);

            var previewBox = Box(right, "Projection", 16, 77, 908, 307, Ink);
            _preview = Rect(previewBox, "MainPreview", 197, 8, 514, 289).gameObject.AddComponent<RawImage>();
            _preview.raycastTarget = false;
            _comparison = Rect(previewBox, "ComparisonPreview", 463, 29, 434, 244).gameObject.AddComponent<RawImage>();
            _comparison.raycastTarget = false;
            _pairTitle = Label(previewBox, "Compare caption", "", 464, 280, 435, 24, 14, Muted, false, TextAnchor.MiddleCenter);
            _emptyTitle = Label(previewBox, "Missing preview label", "", 112, 128, 684, 52, 19, Muted, false, TextAnchor.MiddleCenter);
            _pairTitle.gameObject.SetActive(false);

            _sizeButtons = new[]
            {
                Btn(right, "Show270", "270p", 16, 391, 65, 29, () => SetResolution(270), Field),
                Btn(right, "Show360", "360p", 90, 391, 65, 29, () => SetResolution(360), Field),
            };
            _switchCompare = Btn(right, "CompareDraft", "Рядом: парный кадр", 167, 391, 171, 29, ToggleCompare, Field);
            _compareText = _switchCompare.GetComponentInChildren<Text>();
            _assetHint = Label(right, "Preview detail", "", 356, 392, 567, 25, 13, Muted);
            Rule(right, 16, 427, 908);

            _subjectSelector = Btn(right, "ChooseSubject", "Весь кадр · ALL", 16, 438, 485, 32, ToggleSubjects, Field);
            _selectorText = _subjectSelector.GetComponentInChildren<Text>();
            _selectorText.alignment = TextAnchor.MiddleLeft;
            _selectorText.rectTransform.offsetMin = new Vector2(12, 0);
            _copyId = Btn(right, "CopySubjectId", "Копировать ID", 510, 438, 140, 32, CopyCurrentId, Field);
            _reload = Btn(right, "ReloadReviewer", "Обновить оценки", 670, 438, 254, 32, ReloadProfile, Field);

            _scores = new Button[5];
            for (int i = 0; i < 5; i++)
            {
                var points = i + 1;
                _scores[i] = Btn(right, "Rating" + points, points.ToString(), 16 + i * 47, 480, 41, 36,
                    () => PickScore(points), Field, 19);
            }
            _scoreLabel = Label(right, "Rubric", "Выбери балл", 16, 516, 313, 22, 14, Muted);
            _save = Btn(right, "SaveRating", "Сохранить оценку", 16, 539, 219, 32, SaveRating, Memory, 15, Ink);
            Label(right, "Comment label", "Комментарий (необязательно)", 270, 478, 652, 20, 14, Muted);
            _comment = FieldInput(right, "RatingComment", "Что стоит оставить или поменять?", 270, 499, 654, 72, ArtReviewStore.MaxComment, multiline: true);
            _comment.onValueChanged.AddListener(WritePendingComment);

            _notice = Label(_surface, "Status", "", 24, 689, 978, 25, 14, Memory);
            _profileNote = Label(_surface, "Local only", "Локально   ·   не в Unity Assets", 1014, 689, 241, 25, 13, Muted, false, TextAnchor.MiddleRight);
        }

        private static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            Place(r, x, y, w, h);
            return r;
        }

        private static void Place(RectTransform r, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
        }

        private static RectTransform Fill(Transform parent, string name)
        {
            var r = Rect(parent, name, 0, 0, 0, 0);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        private static Image Tint(RectTransform r, Color c, bool interactive = false)
        {
            var image = r.gameObject.AddComponent<Image>();
            image.color = c;
            image.raycastTarget = interactive;
            return image;
        }

        private static RectTransform Box(Transform p, string id, float x, float y, float w, float h, Color c)
        {
            var r = Rect(p, id, x, y, w, h);
            Tint(r, c);
            return r;
        }

        private static void Rule(Transform p, float x, float y, float w) => Box(p, "Divider", x, y, w, 1, Line);

        private Text Label(Transform p, string id, string value, float x, float y, float w, float h,
                           int size, Color color, bool bold = false, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var r = Rect(p, id, x, y, w, h);
            return LabelAt(r, value, size, color, bold, align);
        }

        private Text LabelAt(RectTransform r, string value, int size, Color color, bool bold, TextAnchor a)
        {
            var t = r.gameObject.AddComponent<Text>();
            t.text = value;
            t.font = _font;
            t.fontSize = size;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.color = color;
            t.alignment = a;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false;
            return t;
        }

        private static void ButtonTint(Button b, Color baseColor)
        {
            var c = b.colors;
            c.normalColor = baseColor;
            c.highlightedColor = Color.Lerp(baseColor, Paper, .17f);
            c.selectedColor = Color.Lerp(baseColor, Paper, .14f);
            c.pressedColor = Color.Lerp(baseColor, Memory, .37f);
            c.disabledColor = Color.Lerp(baseColor, Ink, .45f);
            c.colorMultiplier = 1f;
            c.fadeDuration = 0f;
            b.colors = c;
        }

        private Button Btn(Transform p, string id, string text, float x, float y, float w, float h,
                           UnityAction action, Color bg, int size = 14, Color? foreground = null)
        {
            var r = Rect(p, id, x, y, w, h);
            var image = Tint(r, Color.white, true);
            var b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = image;
            ButtonTint(b, bg);
            b.onClick.AddListener(action);
            LabelAt(Fill(r, "Caption"), text, size, foreground ?? Paper, false, TextAnchor.MiddleCenter);
            return b;
        }

        private InputField FieldInput(Transform p, string id, string placeholder, float x, float y, float w, float h,
                                      int limit, bool multiline = false)
        {
            var r = Rect(p, id, x, y, w, h);
            Tint(r, Field, true);
            var f = r.gameObject.AddComponent<InputField>();
            f.characterLimit = limit;
            f.lineType = multiline ? InputField.LineType.MultiLineNewline : InputField.LineType.SingleLine;
            f.selectionColor = new Color(Memory.r, Memory.g, Memory.b, .35f);
            f.customCaretColor = true; f.caretColor = Memory;
            var cell = Fill(r, "Text content");
            cell.offsetMin = new Vector2(9, 5);
            cell.offsetMax = new Vector2(-9, -5);
            var align = multiline ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft;
            var body = LabelAt(Fill(cell, "Value"), "", 15, Paper, false, align);
            var ph = LabelAt(Fill(cell, "Placeholder"), placeholder, 14, Muted, false, align);
            f.textComponent = body;
            f.placeholder = ph;
            return f;
        }

        private static ScrollRect Scroll(Transform p, string id, float x, float y, float w, float h, out RectTransform content)
        {
            var r = Box(p, id, x, y, w, h, Ink);
            var scroll = r.gameObject.AddComponent<ScrollRect>();
            var view = Fill(r, "Viewport");
            view.offsetMax = new Vector2(-9, 0);
            Tint(view, Color.clear, true);
            view.gameObject.AddComponent<RectMask2D>();
            content = Rect(view, "Rows", 0, 0, w - 9, 1);
            scroll.viewport = view; scroll.content = content;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 36f;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            var sb = Rect(r, "Scrollbar", w - 7, 0, 7, h);
            Tint(sb, Line, true);
            var work = Fill(sb, "Track");
            var handle = Fill(work, "Grip");
            Tint(handle, Muted, true);
            var bar = sb.gameObject.AddComponent<Scrollbar>();
            bar.targetGraphic = handle.GetComponent<Image>();
            bar.handleRect = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = bar;
            return scroll;
        }

        private static void RectChange(RawImage image, float x, float y, float w, float h)
            => Place(image.rectTransform, x, y, w, h);
    }
}
