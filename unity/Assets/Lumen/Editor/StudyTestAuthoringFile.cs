#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using Lumen.Content;
using Lumen.Core;
using UnityEditor;
using UnityEngine;

namespace Lumen.Editor
{
    internal static class StudyTestAuthoringFile
    {
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        private const string Stale = "Test sa medzitým zmenil. Pred uložením ho načítaj znova.";

        internal static ContentCatalog ReadCatalog(bool school = false) =>
            QuestionAuthoringFile.ReadCatalog(QuestionAuthoringFile.ReadQuestions(school), school);

        internal static string AssetPath(int grade, Subject subject) => "Assets/Lumen/Resources/" +
            (QuestionAuthoringFile.IsSchool(subject) ? UnityCurriculum.SchoolStudyTestResourceFolder : UnityCurriculum.StudyTestResourceFolder)
            + "/" + UnityCurriculum.StudyTestAssetName(grade, subject) + ".json";

        internal static string Read(int grade, Subject subject)
        {
            try { return CurriculumAuthoringDocument.ReadAsset(AssetPath(grade, subject)); }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
        }

        internal static StudyTest Decode(int grade, Subject subject, string json, ContentCatalog catalog) =>
            UnityCurriculum.ReadStudyTest(UnityCurriculum.StudyTestAssetName(grade, subject), CurriculumAuthoringDocument.WithoutBom(json), catalog,
                QuestionAuthoringFile.IsSchool(subject) ? UnityCurriculum.SchoolStudyTestResourceFolder : UnityCurriculum.StudyTestResourceFolder);

        internal static string Save(int grade, Subject subject, string originalJson, string[] orderedIds)
        {
            var test = new StudyTest
            {
                Id = UnityCurriculum.StudyTestAssetName(grade, subject), Grade = grade, Subject = subject,
                QuestionIds = orderedIds, Answers = Enumerable.Repeat(-1, orderedIds.Length).ToArray(), RewardClaimed = false
            };
            string json = JsonUtility.ToJson(test, true) + "\n";
            Decode(grade, subject, json, ReadCatalog(QuestionAuthoringFile.IsSchool(subject)));

            if (!string.Equals(Read(grade, subject), originalJson, StringComparison.Ordinal))
                throw new InvalidOperationException(Stale);

            string asset = AssetPath(grade, subject);
            string path = CurriculumAuthoringDocument.DiskPath(asset);
            if (originalJson != null)
            {
                if (QuestionAuthoringFile.ReplaceFile(path, originalJson, json)) Import(asset);
            }
            else
            {
                string folder = Path.GetDirectoryName(path);
                bool newFolder = !Directory.Exists(folder);
                Directory.CreateDirectory(folder);
                string temporary = Path.Combine(folder, ".study-test-" + Guid.NewGuid().ToString("N") + ".tmp");
                try
                {
                    File.WriteAllBytes(temporary, Utf8.GetBytes(json));
                    try { File.Move(temporary, path); }
                    catch (IOException error) when (File.Exists(path)) { throw new InvalidOperationException(Stale, error); }
                }
                finally { if (File.Exists(temporary)) File.Delete(temporary); }
                if (newFolder) AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                else Import(asset);
            }
            return json;
        }

        private static void Import(string asset) => AssetDatabase.ImportAsset(asset,
            ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
    }
}
#endif
