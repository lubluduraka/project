using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MistAndEcho.Task56ArtReview
{
    // Standalone dev scene. Nothing registers in the game bootstrap or Build Settings.
    [DisallowMultipleComponent]
    public sealed partial class Task56ArtReviewScene : MonoBehaviour
    {
        [SerializeField] private TextAsset catalogAsset;
        private ArtReviewCatalog _catalog;
        private ArtReviewStore _store;
        private ArtReviewProfile _profile;
        private ArtReviewCard _card;
        private List<ArtReviewCard> _shown = new List<ArtReviewCard>();
        private string _zone = "", _subject = ArtReviewCatalog.WholeCard, _lastExport;
        private int _series, _height = 360;
        private bool _compare, _onlyUnrated, _imageAvailable;
        private Texture2D _primaryTexture, _pairedTexture;
        private string _previewRoot;
        private readonly Dictionary<string, EditState> _drafts = new Dictionary<string, EditState>(StringComparer.Ordinal);

        private sealed class EditState
        {
            public string baseRevision;
            public int score;
            public string note;
            public bool dirty;
        }

#if UNITY_EDITOR
        // The play-mode probe uses a clean temporary directory so real review files are never touched by tests.
        public static string PlayTestFolder { private get; set; }
        public string LastLocalExport => _lastExport;
#endif

        private void Awake()
        {
            if (!Application.isEditor) return;
            CreateInterface();
            try
            {
                if (catalogAsset == null) throw new InvalidDataException("Не назначен Task56ReviewCatalog.json.");
                _catalog = ArtReviewCatalog.Parse(catalogAsset.text);
                _previewRoot = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? "",
                                             "ArtSource", "TASK-56", "ReviewPreviews");
                var folder = ArtReviewStore.DefaultFolder;
#if UNITY_EDITOR
                if (!string.IsNullOrEmpty(PlayTestFolder)) folder = PlayTestFolder;
#endif
                _store = new ArtReviewStore(folder, _catalog);
                Status("Введи свою подпись (например, dev-1), чтобы начать. Каждому участнику нужна своя.");
                ApplyFilters(false);
            }
            catch (Exception e)
            {
                Status("Стенд не запущен: " + e.Message, true);
                _save.interactable = false;
                _enter.interactable = false;
            }
        }

        private void OnDestroy()
        {
            DisposePreview(ref _primaryTexture);
            DisposePreview(ref _pairedTexture);
        }

        private void Status(string text, bool warning = false)
        {
            if (_notice == null) return;
            _notice.text = text;
            _notice.color = warning ? Amber : Memory;
        }

        private void OpenReviewer()
        {
            if (_store == null) return;
            try
            {
                var newProfile = _store.Open(_nameBox.text);
                _profile = newProfile;
                _nameBox.SetTextWithoutNotify(newProfile.reviewer);
                Status("Подпись «" + newProfile.reviewer + "» открыта. Оценки остальных участников не меняются.");
                ApplyFilters(false);
            }
            catch (Exception e)
            {
                // A failed switch preserves the active reviewer and their drafts.
                if (_profile != null) _nameBox.SetTextWithoutNotify(_profile.reviewer);
                Status(e.Message, true);
            }
        }

        private void ReloadProfile()
        {
            if (_store == null || _profile == null) return;
            try
            {
                var fresh = _store.Open(_profile.reviewer);
                foreach (var key in _drafts.Keys.Where(k => k.StartsWith(fresh.profileId + "\n", StringComparison.Ordinal)).ToArray())
                {
                    var draft = _drafts[key];
                    if (!draft.dirty) _drafts.Remove(key);
                    else
                    {
                        var id = key.Split('\n');
                        // Reload never saves. Keep the comment and score until the reviewer explicitly presses Save.
                        draft.baseRevision = fresh.Find(id[1], id[2])?.revision ?? "";
                    }
                }
                _profile = fresh;
                Status("Файл оценок перечитан. Несохранённый черновик оставлен.");
                ApplyFilters(false);
            }
            catch (Exception e) { Status(e.Message, true); }
        }

        private bool Rated(string draftId) => _profile != null && Array.Exists(_profile.entries, item => item.draftId == draftId);

        private static bool ContainsIgnore(string text, string query)
            => (text ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;

        private void ApplyFilters(bool resetScroll)
        {
            if (_catalog == null) return;
            CloseSubjects();
            var q = _search.text.Trim();
            _shown = _catalog.cards.Where(c => (_series == 0 || c.series == _series) &&
                (_zone.Length == 0 || c.zone == _zone) && (!_onlyUnrated || !Rated(c.id)) &&
                (q.Length == 0 || ContainsIgnore(c.id, q) || ContainsIgnore(c.title, q) ||
                 ContainsIgnore(c.location, q) || ContainsIgnore(ArtReviewCard.SceneLabel(c.zone), q) ||
                 Array.Exists(c.subjects, a => ContainsIgnore(a.id, q) || ContainsIgnore(a.label, q)))).ToList();

            if (!_shown.Contains(_card))
            {
                _card = _shown.FirstOrDefault();
                _subject = ArtReviewCatalog.WholeCard;
            }
            RebuildList(resetScroll);
            RenderDraft();
        }

        private void RebuildList(bool resetScroll)
        {
            var scroll = _scroller.verticalNormalizedPosition;
            for (int i = _rows.childCount - 1; i >= 0; --i)
            {
                var item = _rows.GetChild(i).gameObject;
                item.SetActive(false);
                Destroy(item);
            }
            _rows.sizeDelta = new Vector2(_rows.sizeDelta.x, Mathf.Max(298, _shown.Count * 49));
            for (int i = 0; i < _shown.Count; i++)
            {
                var c = _shown[i];
                var btn = Btn(_rows, "Draft_" + c.id, "", 1, 2 + 49 * i, 239, 43,
                    () => Select(c), c == _card ? Line : Dock);
                Label(btn.transform, "Draft label", c.title, 8, 3, 225, 21, 13, Paper, true);
                Label(btn.transform, "Draft summary", c.id + "   " + (Rated(c.id) ? "• есть оценка" : ""), 8, 23, 224, 18,
                    12, Rated(c.id) ? Memory : Muted);
            }
            _selectionInfo.text = _shown.Count + " из " + _catalog.cards.Length + " кадров";
            if (_profile != null)
                _selectionInfo.text += "  •  оценено " + _catalog.cards.Count(c => Rated(c.id));
            for (int i = 0; i < _seriesButtons.Length; i++) ButtonTint(_seriesButtons[i], i == _series ? Line : Field);
            var z = _zone == "shore" ? 1 : _zone == "house" ? 2 : _zone == "tower" ? 3 : 0;
            for (int i = 0; i < _zoneButtons.Length; i++) ButtonTint(_zoneButtons[i], i == z ? Line : Field);
            ButtonTint(_states[0], !_onlyUnrated ? Line : Field);
            ButtonTint(_states[1], _onlyUnrated ? Line : Field);
            Canvas.ForceUpdateCanvases();
            _scroller.verticalNormalizedPosition = resetScroll ? 1 : scroll;
        }

        private void Select(ArtReviewCard card)
        {
            if (_card != card) _subject = ArtReviewCatalog.WholeCard;
            _card = card;
            CloseSubjects();
            RebuildList(false);
            RenderDraft();
            if (_profile != null) Status("Оценки по подписи «" + _profile.reviewer + "». Сохраняются только по кнопке.");
        }

        private void Step(int direction)
        {
            var index = _shown.IndexOf(_card) + direction;
            if (index >= 0 && index < _shown.Count)
            {
                Select(_shown[index]);
                var max = Mathf.Max(1, _shown.Count * 49 - 298);
                var offset = (1 - _scroller.verticalNormalizedPosition) * max;
                if (index * 49 < offset || index * 49 + 49 > offset + 298)
                    _scroller.verticalNormalizedPosition = 1 - Mathf.Clamp01((index * 49 - 113) / (float)max);
            }
        }

        private void SetResolution(int height) { _height = height; RenderDraft(); }

        private void ToggleCompare()
        {
            if (_card == null || string.IsNullOrEmpty(_card.compareId)) return;
            _compare = !_compare;
            CloseSubjects();
            RenderDraft();
        }

        private static void DisposePreview(ref Texture2D t)
        {
            if (t != null) Destroy(t);
            t = null;
        }

        private static int ReadInt(byte[] b, int index)
            => (b[index] << 24) | (b[index + 1] << 16) | (b[index + 2] << 8) | b[index + 3];

        private Texture2D Preview(string id)
        {
            var file = Path.Combine(_previewRoot, ArtReviewCatalog.PreviewName(id, _height));
            var info = new FileInfo(file);
            if (!info.Exists || info.Length < 24 || info.Length > 2_000_000) return null;
            var bytes = File.ReadAllBytes(file);
            if (bytes.Length < 24 || ReadInt(bytes, 0) != unchecked((int)0x89504E47) ||
                ReadInt(bytes, 4) != 0x0D0A1A0A || ReadInt(bytes, 16) != _height * 16 / 9 ||
                ReadInt(bytes, 20) != _height) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.name = id + " " + _height + "p";
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            if (tex.LoadImage(bytes, true)) return tex;
            Destroy(tex);
            return null;
        }

        private void RenderDraft()
        {
            DisposePreview(ref _primaryTexture);
            DisposePreview(ref _pairedTexture);
            _preview.texture = _comparison.texture = null;
            var paired = _compare && _card != null ? _catalog.Find(_card.compareId) : null;
            try
            {
                if (_card != null) _primaryTexture = Preview(_card.id);
                if (paired != null) _pairedTexture = Preview(paired.id);
            }
            catch (IOException e) { Status("Не удалось прочитать превью: " + e.Message, true); }
            catch (UnauthorizedAccessException e) { Status("Нет доступа к превью: " + e.Message, true); }
            _imageAvailable = _primaryTexture != null;
            bool showPair = paired != null && _pairedTexture != null && _imageAvailable;
            RectChange(_preview, showPair ? 10 : 197, showPair ? 29 : 8, showPair ? 434 : 514, showPair ? 244 : 289);
            _preview.texture = _primaryTexture;
            _preview.gameObject.SetActive(_primaryTexture != null);
            _comparison.texture = _pairedTexture;
            _comparison.gameObject.SetActive(showPair);
            _pairTitle.gameObject.SetActive(showPair);
            _pairTitle.text = showPair ? paired.id + " · для сравнения" : "";
            _emptyTitle.gameObject.SetActive(!_imageAvailable);
            _emptyTitle.text = _card == null
                ? "Нет кадров по этому фильтру."
                : "Не найден кадр " + _card.id + ".\nПроверь папку ArtSource/TASK-56/ReviewPreviews.";
            var i = _shown.IndexOf(_card);
            _prev.interactable = i > 0;
            _next.interactable = i >= 0 && i < _shown.Count - 1;
            _pageCount.text = i >= 0 ? (i + 1) + " / " + _shown.Count : "0 / 0";
            _switchCompare.interactable = _card != null && !string.IsNullOrEmpty(_card.compareId);
            _compareText.text = showPair ? "Скрыть сравнение" : "Рядом: парный кадр";
            _title.text = _card?.title ?? "Выбери другой фильтр";
            _meta.text = _card == null ? "КАТАЛОГ ЭСКИЗОВ" : _card.id + "    ·    " + ArtReviewCard.SceneLabel(_card.zone) + "    ·    " + _card.location;
            _assetHint.text = _card == null ? "" : !_imageAvailable ? "Сохранение отключено без превью." :
                _card.series == 3 ? (showPair ? "А и Б: два ракурса одной модели. Оценка слева." :
                    "А и Б: два ракурса одной модели. Можно оценить каждый отдельно.") :
                (showPair ? "Оценка применяется только к левому кадру." :
                    "Рендер Blender. Оценивай форму, состояние и читаемость.");
            ButtonTint(_sizeButtons[0], _height == 270 ? Line : Field);
            ButtonTint(_sizeButtons[1], _height == 360 ? Line : Field);
            PaintRating();
        }

        private void CloseSubjects()
        {
            if (_subjectPopup == null) return;
            _subjectPopup.gameObject.SetActive(false);
            Destroy(_subjectPopup.gameObject);
            _subjectPopup = null;
        }

        private void ToggleSubjects()
        {
            if (_card == null) return;
            if (_subjectPopup != null) { CloseSubjects(); return; }
            var options = new[] { new ArtReviewSubject { id = ArtReviewCatalog.WholeCard, label = "Весь кадр" } }.Concat(_card.subjects).ToArray();
            var height = Mathf.Min(332, 35 + 30 * options.Length);
            _subjectPopup = Box(_surface, "Subject choices", 332, 534 - height, 728, height, Line);
            Label(_subjectPopup, "Subject picker title", "Что оценить в этом кадре", 8, 0, 575, 26, 15, Paper, true);
            Btn(_subjectPopup, "CloseSubjectList", "Закрыть", 631, 3, 89, 24, CloseSubjects, Field, 13);
            Scroll(_subjectPopup, "SubjectsList", 5, 28, 718, height - 34, out var content);
            content.sizeDelta = new Vector2(content.sizeDelta.x, options.Length * 30);
            for (int i = 0; i < options.Length; ++i)
            {
                var option = options[i];
                var button = Btn(content, "Subject_" + option.id, "", 2, i * 30, 701, 28,
                    () => { _subject = option.id; CloseSubjects(); PaintRating(); }, option.id == _subject ? Field : Ink);
                Label(button.transform, "Object name", option.label + "  /  " + option.id, 8, 0, 680, 28, 14, Paper);
            }
        }

        private EditState Draft()
        {
            if (_profile == null || _card == null) return null;
            string key = _profile.profileId + "\n" + _card.id + "\n" + _subject;
            if (_drafts.TryGetValue(key, out var edit)) return edit;
            var saved = _profile.Find(_card.id, _subject);
            edit = new EditState { baseRevision = saved?.revision ?? "", score = saved?.score ?? 0, note = saved?.comment ?? "" };
            _drafts.Add(key, edit);
            return edit;
        }

        private void PaintRating()
        {
            var item = _card == null ? null : Array.Find(_card.subjects, x => x.id == _subject);
            _selectorText.text = _card == null ? "Выбери кадр" :
                item == null ? "Весь кадр · ALL   ▾" : item.label + "  /  " + item.id + "   ▾";
            _subjectSelector.interactable = _card != null;
            _copyId.interactable = _card != null;
            _reload.interactable = _profile != null;
            var d = Draft();
            bool active = d != null && _imageAvailable;
            for (int i = 0; i < 5; i++)
            {
                bool selected = d?.score == i + 1;
                _scores[i].interactable = active;
                ButtonTint(_scores[i], selected ? Memory : Field);
                _scores[i].GetComponentInChildren<Text>().color = selected ? Ink : Paper;
            }
            _scoreLabel.text = d == null ? "Сначала открой свою подпись" : ScaleText[d.score];
            _comment.SetTextWithoutNotify(d?.note ?? "");
            _comment.interactable = active;
            _save.interactable = active && d != null && d.score > 0 && d.dirty;
            _profileNote.text = _profile == null ? "Локально   ·   без отправки" : "Сейчас: " + _profile.reviewer;
        }

        private void PickScore(int value)
        {
            var pending = Draft();
            if (!_imageAvailable || pending == null) return;
            pending.score = value;
            pending.dirty = true;
            PaintRating();
            Status("Черновик оценки. «Сохранить оценку» запишет его на этом ПК.");
        }

        private void WritePendingComment(string text)
        {
            var pending = Draft();
            if (pending == null || !_imageAvailable) return;
            pending.note = text;
            pending.dirty = true;
            _save.interactable = pending.score > 0;
        }

        private void SaveRating()
        {
            var pending = Draft();
            if (!_imageAvailable || pending == null || pending.score == 0 || !pending.dirty) return;
            try
            {
                var line = _card.id;
                var subject = _subject;
                var score = pending.score;
                _profile = _store.Save(_profile.reviewer, line, subject, score, pending.note, pending.baseRevision);
                var committed = _profile.Find(line, subject);
                pending.baseRevision = committed.revision;
                pending.note = committed.comment;
                pending.dirty = false;
                ApplyFilters(false);
                Status("Сохранено: " + line + " / " + subject + "  →  " + score + "/5.");
            }
            catch (Exception e)
            {
                Status("Не записано. " + e.Message, true);
            }
        }

        private void CopyCurrentId()
        {
            if (_card == null) return;
            GUIUtility.systemCopyBuffer = _card.id + " | " + _subject;
            Status("ID скопированы для строки в Obsidian: " + _card.id + " / " + _subject);
        }

        private void ExportLocal()
        {
            if (_store == null) return;
            try
            {
                _lastExport = _store.Export();
                Status("Все сохранённые оценки на этом ПК собраны в " + Path.GetFileName(_lastExport) + ". Ничего не отправлено.");
            }
            catch (Exception e) { Status("JSON не создан. " + e.Message, true); }
        }

        private void RevealLocal()
        {
            if (_store == null) return;
            var path = _lastExport ?? _store.Root;
            if (!Directory.Exists(path) && !File.Exists(path))
            {
                Status("Файлы появятся после сохранения оценки: " + _store.Root);
                return;
            }
#if UNITY_EDITOR
            UnityEditor.EditorUtility.RevealInFinder(path);
#endif
            Status(path);
        }
    }
}

