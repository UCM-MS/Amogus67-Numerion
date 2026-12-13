using Lumen.Core;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern int NumerionDownloadStudyResult(string filename, string json);
#endif

        private void ExportStudyResult(StudyTest test, StudyTestService service = null, System.Action back = null)
        {
            if (test == null || !(service ?? game.StudyTests).IsValid(test) || !test.Completed) return;

            // Reuse the test record. The reward flag is local and has no role in assessment.
            string json = JsonUtility.ToJson(new StudyTest
            {
                Id = test.Id,
                Grade = test.Grade,
                Subject = test.Subject,
                QuestionIds = test.QuestionIds,
                Answers = test.Answers
            }, true);

#if UNITY_WEBGL && !UNITY_EDITOR
            if (NumerionDownloadStudyResult("Numerion-vysledok-" + test.Id + ".json", json) != 0)
                game.Notify("Výsledok je pripravený na stiahnutie.");
            else
                ShowStudyReportCopy(json, back ?? ShowStudyResults);
#else
            GUIUtility.systemCopyBuffer = json;
            game.Notify("Výsledok je v schránke. Vlož ho do správy alebo súboru pre učiteľa.");
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        private void ShowStudyReportCopy(string json, System.Action back)
        {
            Open("Výsledok pre učiteľa", ""); FeaturePanel = "study-report";
            CompactLabel(body, "Prehliadač nepovolil stiahnutie. Označ text a skopíruj ho.", 17, Muted);
            var field = Input(body, "Výsledok", json.Replace("\n", "").Replace("\r", ""), false, 16384);
            field.readOnly = true;
            CompactButton(body, "Späť na výsledok", back, Lime, 17);
            ApplyViewportLayout(true);
        }
#endif
    }
}
