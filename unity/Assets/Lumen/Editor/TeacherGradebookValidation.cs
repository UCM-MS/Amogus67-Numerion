#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using Lumen.Content;
using Lumen.Core;
using UnityEditor;
using UnityEngine;

namespace Lumen.Editor
{
    public static class TeacherGradebookValidation
    {
        [MenuItem("Numerion/Validate Teacher Gradebook")]
        public static void Run()
        {
            foreach (var subject in new[] { Subject.Mathematics, Subject.Chemistry })
            {
                var curriculum = UnityCurriculum.ForTopic(subject);
                var profile = new PlayerProfile { Grade = 8 };
                var test = curriculum.StudyTests.CreateTest(profile, subject, 2026);
                Require(test.QuestionIds.Length == 6, "The classroom test has six questions.");
                Reject(() => TeacherGradebook.ReadSubmission(JsonUtility.ToJson(test)), "An incomplete test cannot be graded.");
                for (int i = 0; i < test.QuestionIds.Length; i++)
                {
                    var question = curriculum.Catalog.Find(test.QuestionIds[i]);
                    int answer = i < 4 ? question.CorrectOption : (question.CorrectOption + 1) % 4;
                    Require(curriculum.StudyTests.Submit(test, question.Id, answer).Accepted, "The authored test accepts the fixture answer.");
                }
                string id = test.Id;
                test.Id = id.ToUpperInvariant();
                var imported = TeacherGradebook.ReadSubmission(JsonUtility.ToJson(test));
                Require(imported.Id == id, "Import normalizes the attempt key for duplicate checks.");
                var reviewed = TeacherGradebook.Review("8B-07", imported, curriculum.Catalog, test);
                Require(reviewed.CorrectCount == 4 && reviewed.Percent == 66 && reviewed.Mark == 0
                    && reviewed.AssignmentStatus == "Zhodná zostava testu", "Imported score, fixed assignment, and ungraded state match.");
                reviewed.Mark = 3;
                string csv = TeacherGradebook.ToCsv(new[] { reviewed });
                Require(csv.Contains("\"8B-07\",8,") && csv.Contains(",4,6,66,\"Zhodná zostava testu\",3"), "CSV contains the teacher-selected mark separately from the score.");
                reviewed.TopicName = "=@SUM(1,2)";
                Require(TeacherGradebook.ToCsv(new[] { reviewed }).Contains("\"'=@SUM(1,2)\""), "Author text cannot be interpreted as a spreadsheet formula.");

                test.QuestionIds = test.QuestionIds.Reverse().ToArray();
                Require(TeacherGradebook.Review("8B-07", imported, curriculum.Catalog, test).AssignmentStatus == "Odlišná zostava testu",
                    "A different question order is visible in the teacher review.");
                imported.QuestionIds[1] = imported.QuestionIds[0];
                Reject(() => TeacherGradebook.Review("8B-07", imported, curriculum.Catalog, null), "A repeated question ID is invalid.");
                Reject(() => TeacherGradebook.Review("=fake()", test, curriculum.Catalog, null), "Teacher codes accept only safe identifiers.");
            }
            Debug.Log("NUMERION_TEACHER_GRADEBOOK_PASSED: math and chemistry records, known questions, six responses, incomplete and duplicate rejection, match checks, and CSV marks.");
        }

        private static void Reject(Action action, string message)
        {
            try { action(); }
            catch (InvalidDataException) { return; }
            throw new InvalidOperationException(message);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
#endif
