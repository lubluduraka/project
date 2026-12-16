using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace MistAndEcho.Task56ArtReview
{
    [Serializable] public sealed class ArtReviewSubject
    {
        public string id;
        public string label;
    }

    [Serializable] public sealed class ArtReviewCard
    {
        public string id;
        public int series;
        public string zone;
        public string title;
        public string location;
        public string compareId;
        public ArtReviewSubject[] subjects;

        public static string SceneLabel(string zone) => zone switch
        {
            "shore" => "Zone_01_Shore",
            "house" => "Zone_02_House",
            "tower" => "Zone_03_Tower",
            _ => "",
        };
    }

    [Serializable] public sealed class ArtReviewCatalog
    {
        public const string WholeCard = "ALL";
        private static readonly Regex DraftId = new Regex(@"^S0[1-3]-[A-Z0-9.]{2,7}$", RegexOptions.CultureInvariant);
        private static readonly Regex ModelId = new Regex(@"^S[MK]_[A-Za-z0-9_]{2,50}$", RegexOptions.CultureInvariant);
        public int schemaVersion;
        public string pack;
        public ArtReviewCard[] cards;

        public static ArtReviewCatalog Parse(string text)
        {
            var value = JsonUtility.FromJson<ArtReviewCatalog>(text);
            if (value == null || value.schemaVersion != 1 || string.IsNullOrEmpty(value.pack) ||
                value.cards == null || value.cards.Length == 0)
                throw new InvalidDataException("Каталог моделей не найден или формат не поддерживается.");

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var c in value.cards)
            {
                if (c == null || !DraftId.IsMatch(c.id ?? "") || !ids.Add(c.id) ||
                    c.series < 1 || c.series > 3 || c.id[2] != '0' + c.series ||
                    ArtReviewCard.SceneLabel(c.zone).Length == 0 ||
                    string.IsNullOrWhiteSpace(c.title) || string.IsNullOrWhiteSpace(c.location) ||
                    c.subjects == null || c.subjects.Length == 0 ||
                    c.subjects.Any(m => m == null || !ModelId.IsMatch(m.id ?? "") || string.IsNullOrWhiteSpace(m.label)) ||
                    c.subjects.Select(m => m.id).Distinct(StringComparer.Ordinal).Count() != c.subjects.Length)
                    throw new InvalidDataException("Повреждена строка в каталоге: " + (c?.id ?? "?"));
            }
            foreach (var c in value.cards)
                if (!string.IsNullOrEmpty(c.compareId) &&
                    (c.compareId == c.id || !ids.Contains(c.compareId) || value.Find(c.compareId).compareId != c.id))
                    throw new InvalidDataException("Несогласованные ID парных кадров: " + c.id);
            return value;
        }

        public ArtReviewCard Find(string id) => Array.Find(cards, v => v.id == id);
        public static string PreviewName(string id, int height)
        {
            if (!DraftId.IsMatch(id ?? "") || (height != 270 && height != 360))
                throw new ArgumentException("Неверный ID превью.");
            return id + "-" + height.ToString(CultureInfo.InvariantCulture) + ".png";
        }
    }

    [Serializable] public sealed class ArtRating
    {
        public string draftId;
        public string modelId;
        public string draftTitle;
        public string location;
        public int score;
        public string comment;
        public string savedUtc;
        public string revision;
    }

    [Serializable] public sealed class ArtReviewProfile
    {
        public int schemaVersion = 1;
        public string taskId = "TASK-56";
        public string catalogId;
        public string profileId;
        public string reviewer;
        public ArtRating[] entries = Array.Empty<ArtRating>();
        public ArtRating Find(string cardId, string item) => Array.Find(entries, x => x.draftId == cardId && x.modelId == item);
    }

    [Serializable] public sealed class ArtReviewExport
    {
        public int schemaVersion = 1;
        public string project = "Mist & Echo";
        public string taskId = "TASK-56";
        public string catalogId;
        public string exportedUtc;
        public ArtReviewProfile[] reviewers;
    }

    // Review files are local and not under Assets/vault. A generated development scene never sends them anywhere.
    public sealed class ArtReviewStore
    {
        public const int MaxComment = 600;
        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
        private static readonly Regex SafeLabel = new Regex(@"^[\p{L}\p{Nd}][\p{L}\p{Nd} _-]{0,30}[\p{L}\p{Nd}]$", RegexOptions.CultureInvariant);
        private static readonly Regex ValidRev = new Regex(@"^[a-f0-9]{32}$", RegexOptions.CultureInvariant);
        private readonly ArtReviewCatalog _catalog;
        public string Root { get; }
        public string RatingsDirectory => Path.Combine(Root, "ratings");
        public string ExportDirectory => Path.Combine(Root, "exports");
        public static string DefaultFolder => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MistAndEcho", "Task56Review");

        public ArtReviewStore(string folder, ArtReviewCatalog catalog)
        {
            Root = Path.GetFullPath(folder);
            _catalog = catalog;
        }

        public static string NormalizeLabel(string label)
        {
            var value = (label ?? "").Trim().Normalize(NormalizationForm.FormKC);
            value = Regex.Replace(value, " +", " ");
            if (!SafeLabel.IsMatch(value))
                throw new ArgumentException("Подпись от 2 до 32 знаков: буквы, цифры, пробел, дефис или подчёркивание.");
            return value;
        }

        public static string Identity(string raw)
        {
            var label = NormalizeLabel(raw).ToUpperInvariant();
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Utf8.GetBytes(label));
            return string.Concat(bytes.Select(x => x.ToString("x2", CultureInfo.InvariantCulture)));
        }

        public ArtReviewProfile Open(string label)
        {
            var normalized = NormalizeLabel(label);
            var who = Identity(normalized);
            var path = Path.Combine(RatingsDirectory, "reviewer-" + who + ".json");
            return File.Exists(path)
                ? Read(path, who)
                : new ArtReviewProfile { catalogId = _catalog.pack, profileId = who, reviewer = normalized };
        }

        private ArtReviewProfile Read(string path, string id)
        {
            // FileShare.Delete permits atomic replacement by another editor process while an export reads.
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            if (stream.Length > 4_000_000) throw new InvalidDataException("Файл оценок неожиданно большой.");
            using var reader = new StreamReader(stream, Utf8, true);
            var profile = JsonUtility.FromJson<ArtReviewProfile>(reader.ReadToEnd());
            if (profile == null || profile.schemaVersion != 1 || profile.taskId != "TASK-56" ||
                profile.catalogId != _catalog.pack || profile.profileId != id ||
                Identity(profile.reviewer) != id || profile.entries == null ||
                profile.entries.Any(r => r == null || r.score < 1 || r.score > 5 ||
                    string.IsNullOrEmpty(r.draftId) || string.IsNullOrEmpty(r.modelId) ||
                    (r.comment?.Length ?? 0) > MaxComment || !ValidRev.IsMatch(r.revision ?? "")) ||
                profile.entries.Select(r => r.draftId + "\n" + r.modelId).Distinct(StringComparer.Ordinal).Count() != profile.entries.Length)
                throw new InvalidDataException("Несовместимый или повреждённый файл оценок. Ничего не перезаписано.");
            return profile;
        }

        public ArtReviewProfile Save(string label, string draftId, string modelId, int score,
                                     string note, string expectedRevision)
        {
            if (score < 1 || score > 5) throw new ArgumentOutOfRangeException(nameof(score));
            var card = _catalog.Find(draftId);
            if (card == null || (modelId != ArtReviewCatalog.WholeCard && !Array.Exists(card.subjects, s => s.id == modelId)))
                throw new ArgumentException("Выбери кадр и предмет из каталога.");
            if ((note?.Length ?? 0) > MaxComment) throw new ArgumentException("Комментарий длиннее 600 знаков.");

            label = NormalizeLabel(label);
            var who = Identity(label);
            Directory.CreateDirectory(RatingsDirectory);
            var path = Path.Combine(RatingsDirectory, "reviewer-" + who + ".json");

            // Same-reviewer saves serialize across editor processes. Distinct pseudonyms have distinct files.
            // Keep the lock path to avoid the unlink/recreate race. The file handle is the lock.
            using var gate = new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            var doc = File.Exists(path) ? Read(path, who) :
                new ArtReviewProfile { catalogId = _catalog.pack, profileId = who, reviewer = label };
            var old = doc.Find(draftId, modelId);
            if (!string.Equals(old?.revision ?? "", expectedRevision ?? "", StringComparison.Ordinal))
                throw new InvalidOperationException("Эта оценка уже изменилась в другом окне. Нажми «Обновить», чтобы увидеть её.");

            var now = new ArtRating
            {
                draftId = draftId, modelId = modelId, draftTitle = card.title, location = card.location,
                score = score, comment = (note ?? "").Trim(), savedUtc = Stamp(),
                revision = Guid.NewGuid().ToString("N")
            };
            doc.entries = doc.entries.Where(x => x != old).Append(now)
                             .OrderBy(x => x.draftId, StringComparer.Ordinal)
                             .ThenBy(x => x.modelId, StringComparer.Ordinal).ToArray();

            WriteAtomic(path, JsonUtility.ToJson(doc, true));
            return doc;
        }

        public string Export()
        {
            if (!Directory.Exists(RatingsDirectory)) throw new InvalidOperationException("Пока нет сохранённых оценок.");
            var docs = new List<ArtReviewProfile>();
            foreach (var path in Directory.EnumerateFiles(RatingsDirectory, "reviewer-*.json"))
            {
                var stem = Path.GetFileNameWithoutExtension(path);
                var id = stem.Substring("reviewer-".Length);
                if (id.Length != 64 || !id.All(Uri.IsHexDigit))
                    throw new InvalidDataException("Неизвестный файл в каталоге оценок: " + Path.GetFileName(path));
                var doc = Read(path, id);
                if (doc.entries.Length != 0) docs.Add(doc);
            }
            if (docs.Count == 0) throw new InvalidOperationException("Пока нет сохранённых оценок.");
            var output = new ArtReviewExport
            {
                catalogId = _catalog.pack,
                exportedUtc = Stamp(),
                reviewers = docs.OrderBy(d => d.reviewer, StringComparer.OrdinalIgnoreCase).ToArray()
            };
            Directory.CreateDirectory(ExportDirectory);
            var suffix = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            var target = Path.Combine(ExportDirectory, "TASK-56-feedback-" + suffix + ".json");
            WriteAtomic(target, JsonUtility.ToJson(output, true));
            return target;
        }

        private static string Stamp() => DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);

        private static void WriteAtomic(string path, string content)
        {
            var tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                var bytes = Utf8.GetBytes(content + "\n");
                using (var file = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    file.Write(bytes, 0, bytes.Length);
                    file.Flush(true);
                }
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
            }
            finally
            {
                if (File.Exists(tmp)) File.Delete(tmp);
            }
        }
    }
}

