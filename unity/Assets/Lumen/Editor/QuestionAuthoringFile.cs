#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Lumen.Content;
using Lumen.Core;
using UnityEditor;
using UnityEngine;

namespace Lumen.Editor
{
    internal static class QuestionAuthoringFile
    {
        internal const string CurriculumAssetPath = "Assets/Lumen/Resources/Content/curriculum.json";
        internal const string SchoolCurriculumAssetPath = "Assets/Lumen/Resources/Content/school-curriculum.json";
        internal static bool IsSchool(Subject subject) => CurriculumLabels.IsSchoolTopic(subject);
        internal static string AssetPath(bool school) => school ? SchoolCurriculumAssetPath : CurriculumAssetPath;
        internal static string ReadQuestions(bool school = false) => CurriculumAuthoringDocument.ReadAsset(AssetPath(school));

        internal static ContentCatalog ReadCatalog(string questionsJson, bool school = false)
        {
            string questions = CurriculumAuthoringDocument.WithoutBom(questionsJson);
            string lessons = CurriculumAuthoringDocument.WithoutBom(LessonAuthoringFile.ReadLessons(school));
            return (school ? UnityCurriculum.ReadSchool(questions, lessons) : UnityCurriculum.Read(questions, lessons)).Catalog;
        }

        internal static string Update(string questionsJson, string originalId, Question draft)
        {
            if (questionsJson == null) throw new ArgumentNullException(nameof(questionsJson));
            if (draft == null) throw new ArgumentNullException(nameof(draft));
            var questions = JsonUtility.FromJson<QuestionFile>(CurriculumAuthoringDocument.WithoutBom(questionsJson))?.Questions;
            return CurriculumAuthoringDocument.Update(questionsJson, "Questions", "QuestionCount", questions, question => question.Id,
                originalId, draft, (existing, edited) => existing.Prompt != edited.Prompt || existing.CorrectOption != edited.CorrectOption
                    || !(existing.Options ?? Array.Empty<string>()).SequenceEqual(edited.Options ?? Array.Empty<string>()) ? "MathProof" : null);
        }

        internal static void Save(string originalJson, string updatedJson, bool school = false)
        {
            ReadCatalog(updatedJson, school);
            CurriculumAuthoringDocument.SaveAsset(AssetPath(school), originalJson, updatedJson);
        }

        internal static bool ReplaceFile(string path, string originalJson, string updatedJson) =>
            CurriculumAuthoringDocument.ReplaceFile(path, originalJson, updatedJson);

        [Serializable]
        private sealed class QuestionFile
        {
            public Question[] Questions = null; // Filled by JsonUtility.
        }
    }

    internal static class CurriculumAuthoringDocument
    {
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        private static readonly string[] Packs = { "Matematika", "Školské predmety" };

        internal static bool PackPopup(bool school) => EditorGUILayout.Popup(school ? 1 : 0, Packs, GUILayout.Width(149)) == 1;

        internal static string Update<T>(string json, string arrayName, string countName, T[] records,
            Func<T, string> getId, string originalId, T draft, Func<T, T, string> obsoleteField = null) where T : class
        {
            var root = ReadObject(json, SkipSpace(json, 0));
            var array = Find(root, arrayName).Value;
            var rows = ReadArray(json, array.Start);
            if (records == null || records.Length != rows.Count || records.Any(record => record == null))
                throw new InvalidOperationException("Súbor neobsahuje platný zoznam „" + arrayName + "“.");

            bool adding = string.IsNullOrEmpty(originalId);
            int index = adding ? -1 : Array.FindIndex(records, record => getId(record) == originalId);
            if (!adding && (index < 0 || Array.FindLastIndex(records, record => getId(record) == originalId) != index))
                throw new InvalidOperationException("Pôvodný záznam sa nenašiel jednoznačne. Načítaj súbor znova.");
            string newId = getId(draft);
            if (records.Where((record, row) => row != index).Any(record => getId(record) == newId))
                throw new InvalidOperationException("Záznam s ID „" + newId + "“ už existuje.");

            string serialized = JsonUtility.ToJson(draft);
            var edits = adding
                ? Append(json, array, root.Find(field => field.Name == countName), rows, serialized)
                : ReplaceRecord(json, rows[index], JsonUtility.ToJson(records[index]), serialized, obsoleteField?.Invoke(records[index], draft));
            // Apply from the end so every edit still uses offsets in the original text.
            var result = new StringBuilder(json);
            foreach (var edit in edits.OrderByDescending(edit => edit.Range.Start))
                result.Remove(edit.Range.Start, edit.Range.End - edit.Range.Start).Insert(edit.Range.Start, edit.Text);
            return result.ToString();
        }

        internal static void SaveAsset(string assetPath, string originalJson, string updatedJson)
        {
            if (ReplaceFile(DiskPath(assetPath), originalJson, updatedJson))
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        }

        internal static bool ReplaceFile(string path, string originalJson, string updatedJson)
        {
            string temporary = Path.Combine(Path.GetDirectoryName(path), ".curriculum-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                // Let the filesystem rename the file while preventing in-place writes during the check.
                using (var current = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
                using (var contents = new MemoryStream())
                {
                    current.CopyTo(contents);
                    EnsureOriginal(originalJson, Utf8.GetString(contents.ToArray()));
                    if (originalJson == updatedJson) return false;
                    File.WriteAllBytes(temporary, Utf8.GetBytes(updatedJson));
                    EnsureOriginal(originalJson, ReadText(path));
                    File.Replace(temporary, path, null);
                }
                return true;
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        private static void EnsureOriginal(string expected, string current)
        {
            if (!string.Equals(expected, current, StringComparison.Ordinal))
                throw new InvalidOperationException("Súbor učiva sa medzitým zmenil. Pred uložením ho načítaj znova.");
        }

        internal static string ReadAsset(string assetPath) => ReadText(DiskPath(assetPath));
        private static string ReadText(string path) => Utf8.GetString(File.ReadAllBytes(path));
        internal static string DiskPath(string assetPath) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
        internal static string WithoutBom(string json) => json != null && json.Length > 0 && json[0] == '\uFEFF' ? json.Substring(1) : json;

        private static List<Edit> ReplaceRecord(string json, Span row, string canonical, string serialized, string obsoleteField)
        {
            var fields = ReadObject(json, row.Start);
            var replacements = ReadObject(serialized, 0);
            var previous = ReadObject(canonical, 0);
            var edits = new List<Edit>();
            foreach (var replacement in replacements)
            {
                string newValue = Read(serialized, replacement.Value);
                if (newValue == Read(canonical, Find(previous, replacement.Name).Value)) continue;
                edits.Add(new Edit(Find(fields, replacement.Name).Value, newValue));
            }

            int obsolete = obsoleteField == null ? -1 : fields.FindIndex(field => field.Name == obsoleteField);
            if (obsolete >= 0)
            {
                // Remove the adjacent comma with the obsolete field while preserving unknown fields.
                var removal = obsolete > 0
                    ? new Span(fields[obsolete - 1].Value.End, fields[obsolete].Value.End)
                    : new Span(fields[0].Start, fields[1].Start);
                edits.Add(new Edit(removal, ""));
            }
            return edits;
        }

        private static List<Edit> Append(string json, Span array, Field count, List<Span> rows, string serialized)
        {
            var edits = new List<Edit>();
            int position = array.Start + 1;
            string entry = serialized;
            if (rows.Count > 0)
            {
                var last = rows[rows.Count - 1];
                position = last.End;
                string indent = IndentAt(json, last.Start);
                if (indent != null)
                {
                    string newline = json[last.Start - indent.Length - 1] == '\n' && last.Start - indent.Length > 1
                        && json[last.Start - indent.Length - 2] == '\r' ? "\r\n"
                        : json[last.Start - indent.Length - 1].ToString();
                    var currentFields = ReadObject(json, last.Start);
                    string fieldIndent = currentFields.Count == 0 ? null : IndentAt(json, currentFields[0].Start);
                    fieldIndent ??= indent + "  ";
                    entry = newline + indent + "{" + newline + string.Join("," + newline,
                        ReadObject(serialized, 0).Select(field => fieldIndent + Read(serialized, new Span(field.Start, field.Value.Start))
                            + " " + Read(serialized, field.Value)))
                        + newline + indent + "}";
                }
                entry = "," + entry;
            }
            edits.Add(new Edit(new Span(position, position), entry));
            if (count != null) edits.Add(new Edit(count.Value, (rows.Count + 1).ToString(CultureInfo.InvariantCulture)));
            return edits;
        }

        private static string IndentAt(string json, int position)
        {
            int start = position;
            while (start > 0 && (json[start - 1] == ' ' || json[start - 1] == '\t')) start--;
            return start > 0 && (json[start - 1] == '\n' || json[start - 1] == '\r') ? json.Substring(start, position - start) : null;
        }

        private static Field Find(List<Field> fields, string name)
        {
            int first = fields.FindIndex(field => field.Name == name);
            if (first < 0) throw new InvalidOperationException("V súbore učiva chýba pole „" + name + "“.");
            if (fields.FindLastIndex(field => field.Name == name) != first)
                throw new InvalidOperationException("V súbore učiva je duplicitné pole „" + name + "“.");
            return fields[first];
        }

        private static string Read(string json, Span span) => json.Substring(span.Start, span.End - span.Start);

        // Locate source spans only. JsonUtility and the curriculum loader validate the actual JSON and schema.
        private static List<Field> ReadObject(string json, int start)
        {
            var fields = new List<Field>();
            int at = After(json, start, '{');
            while (at < json.Length && json[at] != '}')
            {
                int keyEnd = StringEnd(json, at);
                string name = json.Substring(at + 1, keyEnd - at - 2);
                int valueStart = After(json, SkipSpace(json, keyEnd), ':');
                int valueEnd = ValueEnd(json, valueStart);
                fields.Add(new Field(name, at, new Span(valueStart, valueEnd)));
                at = SkipSpace(json, valueEnd);
                if (at < json.Length && json[at] == '}') break;
                at = After(json, at, ',');
            }
            After(json, at, '}');
            return fields;
        }

        private static List<Span> ReadArray(string json, int start)
        {
            var rows = new List<Span>();
            int at = After(json, start, '[');
            while (at < json.Length && json[at] != ']')
            {
                int end = ValueEnd(json, at);
                rows.Add(new Span(at, end));
                at = SkipSpace(json, end);
                if (at < json.Length && json[at] == ']') break;
                at = After(json, at, ',');
            }
            After(json, at, ']');
            return rows;
        }

        private static int ValueEnd(string json, int start)
        {
            if (start >= json.Length) throw InvalidJson();
            if (json[start] == '"') return StringEnd(json, start);
            if (json[start] != '{' && json[start] != '[')
            {
                int end = start;
                while (end < json.Length && !char.IsWhiteSpace(json[end]) && json[end] != ',' && json[end] != '}' && json[end] != ']') end++;
                return end > start ? end : throw InvalidJson();
            }
            var closers = new Stack<char>();
            for (int at = start; at < json.Length; at++)
            {
                switch (json[at])
                {
                    case '"': at = StringEnd(json, at) - 1; break;
                    case '{': closers.Push('}'); break;
                    case '[': closers.Push(']'); break;
                    case '}':
                    case ']':
                        if (closers.Count == 0 || json[at] != closers.Pop()) throw InvalidJson();
                        if (closers.Count == 0) return at + 1;
                        break;
                }
            }
            throw InvalidJson();
        }

        private static int StringEnd(string json, int start)
        {
            if (start >= json.Length || json[start] != '"') throw InvalidJson();
            for (int at = start + 1; at < json.Length; at++)
            {
                if (json[at] == '\\') at++;
                else if (json[at] == '"') return at + 1;
            }
            throw InvalidJson();
        }

        private static int After(string json, int at, char expected)
        {
            if (at >= json.Length || json[at] != expected) throw InvalidJson();
            return SkipSpace(json, at + 1);
        }

        private static int SkipSpace(string json, int at)
        {
            if (at == 0 && json.Length > 0 && json[0] == '\uFEFF') at++;
            while (at < json.Length && char.IsWhiteSpace(json[at])) at++;
            return at;
        }

        private static InvalidOperationException InvalidJson() => new InvalidOperationException("Súbor učiva nemá platnú štruktúru JSON.");

        private readonly struct Span
        {
            public readonly int Start, End;
            public Span(int start, int end) { Start = start; End = end; }
        }

        private sealed class Field
        {
            public readonly string Name;
            public readonly int Start;
            public readonly Span Value;
            public Field(string name, int start, Span value) { Name = name; Start = start; Value = value; }
        }

        private readonly struct Edit
        {
            public readonly Span Range;
            public readonly string Text;
            public Edit(Span range, string text) { Range = range; Text = text; }
        }

    }
}
#endif
