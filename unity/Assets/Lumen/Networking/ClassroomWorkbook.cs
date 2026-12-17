using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Lumen.Core;

namespace Lumen.Content
{
    public sealed class ClassroomWorkbook
    {
        public const int MaximumBytes = 1024 * 1024;
        public readonly int Grade;
        public readonly Subject Topic;
        public readonly string Fingerprint;
        public readonly UnityCurriculum Course;
        public Section Cover => Course.Catalog.Sections[0];
        public IReadOnlyList<Lesson> Chapters => Course.LessonsFor(Grade, Topic);

        private ClassroomWorkbook(int grade, Subject topic, string fingerprint, UnityCurriculum course)
        { Grade = grade; Topic = topic; Fingerprint = fingerprint; Course = course; }

        public static ClassroomWorkbook Read(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0 || bytes.Length > MaximumBytes)
                throw new InvalidDataException("Vyber školský ZIP s veľkosťou najviac 1 MiB.");
            using var stream = new MemoryStream(bytes, false);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
            if (archive.Entries.Count != 3 || archive.Entries.Sum(entry => entry.Length) > MaximumBytes)
                throw new InvalidDataException("Balík musí obsahovať učivo, kapitoly a jeden test.");
            var files = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var entry in archive.Entries)
            {
                if (entry.Length <= 0 || entry.Length > MaximumBytes || files.ContainsKey(entry.FullName))
                    throw new InvalidDataException("Prázdny, opakovaný alebo príliš veľký súbor.");
                using var input = entry.Open();
                var buffer = new byte[(int)entry.Length];
                int offset = 0;
                while (offset < buffer.Length)
                {
                    int n = input.Read(buffer, offset, buffer.Length - offset);
                    if (n == 0) throw new InvalidDataException("Súbor v balíku je neúplný.");
                    offset += n;
                }
                if (input.ReadByte() != -1) throw new InvalidDataException("Veľkosť súboru nesedí.");
                files.Add(entry.FullName, new UTF8Encoding(false, true).GetString(buffer).TrimStart('\uFEFF'));
            }
            if (!files.TryGetValue("curriculum.json", out string questions) || !files.TryGetValue("lessons.json", out string lessons))
                throw new InvalidDataException("Chýba curriculum.json alebo lessons.json.");
            for (int grade = 7; grade <= 9; grade++)
            foreach (var topic in CurriculumLabels.MathTopics.Concat(CurriculumLabels.SchoolTopics))
            {
                var path = "StudyTests/" + UnityCurriculum.StudyTestAssetName(grade, topic) + ".json";
                if (!files.TryGetValue(path, out string test)) continue;
                var course = UnityCurriculum.ReadClassroom(questions, lessons, test, grade, topic);
                using var sha = SHA256.Create();
                string fingerprint = BitConverter.ToString(sha.ComputeHash(bytes), 0, 8).Replace("-", "").ToLowerInvariant();
                return new ClassroomWorkbook(grade, topic, fingerprint, course);
            }
            throw new InvalidDataException("Chýba test pre zvolený ročník a predmet.");
        }
    }
}
