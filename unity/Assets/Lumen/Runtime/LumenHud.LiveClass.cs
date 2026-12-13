using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Lumen.Content;
using Lumen.Core;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        [Serializable] private sealed class ClassRequest
        {
            public string code, alias, joinKey;
            public string[] questionIds;
            public int[] answers;
        }

        [Serializable] private sealed class LiveClassSeat
        {
            public bool ok, closed, finished;
            public int answered;
            public string code, alias, pupilToken, archive, fingerprint, message;
            public string[] questionIds;
            public int[] answers;
            [NonSerialized] public string origin;
        }

        private LiveClassSeat liveClass;
        private bool classSending, classRefreshing, nativeEntering;
        private int classAcknowledged;
        private string classNetworkMessage;
        private Text classStatusLabel;
        private string LiveAttemptSuffix => liveClass == null ? "" :
            "-room-" + Hash128.Compute(liveClass.origin + "|" + liveClass.code + "|" + liveClass.pupilToken);

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern string NumerionClassroomLiveSession();
        [DllImport("__Internal")] private static extern void NumerionGoToClassroom();
        [DllImport("__Internal")] private static extern void NumerionLeaveClassroom();

        private void ReadBrowserClassSession()
        {
            string json = NumerionClassroomLiveSession();
            if (string.IsNullOrEmpty(json)) return;
            var seat = JsonUtility.FromJson<LiveClassSeat>(json);
            // A web ticket belongs to the page origin that issued it.
            AttachSeat(seat, new Uri(Application.absoluteURL).GetLeftPart(UriPartial.Authority));
        }
#endif

        private void AttachSeat(LiveClassSeat seat, string origin)
        {
            if (seat == null || !Regex.IsMatch(seat.code ?? "", "^[A-HJ-NP-Z2-9]{6}$") ||
                !Regex.IsMatch(seat.pupilToken ?? "", "^[a-f0-9]{64}$") || !OnlineAcademyClient.ValidOrigin(origin))
                throw new InvalidDataException("Pripoj sa znova cez kód hodiny.");
            seat.origin = origin.TrimEnd('/');
            liveClass = seat;
            classSending = classRefreshing = false;
            classNetworkMessage = null;
        }

        private void PrepareLiveAttempt()
        {
            var seat = liveClass;
            if (classBook == null || seat.fingerprint != classBook.Fingerprint || seat.questionIds?.Length != 6 ||
                seat.questionIds.Distinct().Count() != 6 || seat.answers == null || seat.answers.Length > 6 ||
                seat.answers.Any(a => a < 0 || a > 3)) throw new InvalidDataException("Učivo a pridelený test sa nezhodujú.");
            var fresh = new StudyTest { Id = "class-" + classBook.Fingerprint + "-" + Guid.NewGuid().ToString("N"),
                Grade = classBook.Grade, Subject = classBook.Topic, QuestionIds = seat.questionIds,
                Answers = Enumerable.Repeat(-1, seat.questionIds.Length).ToArray() };
            Array.Copy(seat.answers, fresh.Answers, seat.answers.Length);
            if (!classBook.Course.StudyTests.IsValid(fresh)) throw new InvalidDataException("Otázky hodiny sa v učebnici nenašli.");
            // Retain an unsent local suffix only if the server has accepted the same prefix.
            if (classAttempt == null || !classAttempt.QuestionIds.SequenceEqual(seat.questionIds) ||
                !classAttempt.Answers.Take(seat.answers.Length).SequenceEqual(seat.answers))
                classAttempt = fresh;
            classAcknowledged = seat.answers.Length;
            SaveClassroomAttempt();
        }

        private void ShowLiveClassStatus()
        {
            classStatusLabel = CompactLabel(body, LiveStatus(), 16, Ink);
        }

        private string LiveStatus()
        {
            if (liveClass == null) return "";
            string message = classNetworkMessage;
            if (string.IsNullOrEmpty(message))
            {
                if (classAcknowledged == 6) message = "Učiteľ dostal tvoj výsledok.";
                else if (liveClass.closed) message = "Hodina sa skončila. Odovzdané odpovede: " + classAcknowledged + "/6.";
                else if (classAttempt != null && classAcknowledged < classAttempt.NextIndex) message = "Odosielam odpovede učiteľovi…";
                else message = classAcknowledged == 0 ? "Učiteľ uvidí tvoj postup." : "Učiteľ vidí " + classAcknowledged + "/6 odpovedí.";
            }
            return liveClass.alias + " · " + liveClass.code + "   " + message;
        }

        private void UpdateLiveStatus() { if (classStatusLabel) classStatusLabel.text = LiveStatus(); }

        private static IEnumerator ClassPost(string origin, string route, ClassRequest data, string token,
            Action<long, LiveClassSeat> done)
        {
            if (!OnlineAcademyClient.ValidOrigin(origin)) { done(400, null); yield break; }
            using var request = new UnityWebRequest(origin.TrimEnd('/') + "/api/unity/classroom/" + route, "POST");
            request.timeout = 15;
            request.redirectLimit = 0;
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(data)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            if (!string.IsNullOrEmpty(token)) request.SetRequestHeader("Authorization", "Bearer " + token);
            yield return request.SendWebRequest();
            LiveClassSeat reply = null;
            try { reply = JsonUtility.FromJson<LiveClassSeat>(request.downloadHandler.text); } catch (ArgumentException) { }
            done(request.responseCode, reply);
        }

        private static bool TerminalClassStatus(long status) =>
            status >= 400 && status < 500 && status != 408 && status != 429;

        private IEnumerator RefreshLiveClass(LiveClassSeat seat)
        {
            if (seat != liveClass || classRefreshing) yield break;
            classRefreshing = true;
            int delay = 2;
            while (seat == liveClass)
            {
                long status = 0;
                LiveClassSeat reply = null;
                yield return ClassPost(seat.origin, "resume", new ClassRequest { code = seat.code }, seat.pupilToken,
                    (s, r) => { status = s; reply = r; });
                if (seat != liveClass) yield break;
                if (reply != null && reply.ok)
                {
                    int previous = classAttempt.NextIndex;
                    var before = classAttempt;
                    seat.answers = reply.answers; seat.questionIds = reply.questionIds; seat.closed = reply.closed;
                    try
                    {
                        if (reply.fingerprint != seat.fingerprint) throw new InvalidDataException("Učivo sa nezhoduje s hodinou.");
                        PrepareLiveAttempt();
                        classNetworkMessage = null;
                    }
                    catch (Exception error) { seat.closed = true; classNetworkMessage = error.Message; }
                    classRefreshing = false;
                    UpdateLiveStatus();
                    if ((before != classAttempt || previous != classAttempt.NextIndex || seat.closed) &&
                        (FeaturePanel == "classroom-test" || FeaturePanel == "classroom-feedback")) ShowClassroomTest();
                    QueueLiveProgress();
                    yield break;
                }
                if (TerminalClassStatus(status))
                {
                    seat.closed = true; classRefreshing = false;
                    classNetworkMessage = reply?.message ?? "Hodinu sa nepodarilo obnoviť.";
                    UpdateLiveStatus(); yield break;
                }
                classNetworkMessage = "Čakám na spojenie. Odpovede máš uložené na tomto zariadení.";
                UpdateLiveStatus();
                yield return new WaitForSecondsRealtime(delay);
                delay = Math.Min(delay * 2, 20);
            }
        }

        private void QueueLiveProgress()
        {
            if (liveClass == null || liveClass.closed || classSending || classRefreshing ||
                classAttempt == null || classAttempt.NextIndex <= classAcknowledged) return;
            StartCoroutine(SendLiveProgress(liveClass));
        }

        private IEnumerator SendLiveProgress(LiveClassSeat seat)
        {
            classSending = true;
            int delay = 2;
            while (seat == liveClass && classAcknowledged < classAttempt.NextIndex)
            {
                var prefix = classAttempt.Answers.Take(classAttempt.NextIndex).ToArray();
                long status = 0;
                LiveClassSeat reply = null;
                yield return ClassPost(seat.origin, "progress", new ClassRequest { code = seat.code,
                    questionIds = classAttempt.QuestionIds, answers = prefix }, seat.pupilToken,
                    (s, r) => { status = s; reply = r; });
                if (seat != liveClass) yield break;
                if (reply != null && reply.ok && reply.answered == prefix.Length)
                {
                    classAcknowledged = reply.answered; classNetworkMessage = null; delay = 2;
                    UpdateLiveStatus(); continue;
                }
                if (status == 409 || reply != null && reply.ok && reply.answered > prefix.Length)
                {
                    classSending = false;
                    yield return RefreshLiveClass(seat);
                    yield break;
                }
                if (TerminalClassStatus(status))
                {
                    seat.closed = true; classSending = false;
                    classNetworkMessage = (reply?.message ?? "Hodina neprijíma odpovede.") + " Učiteľ dostal " + classAcknowledged + "/6.";
                    UpdateLiveStatus(); yield break;
                }
                classNetworkMessage = "Odpovede sú uložené tu. Skúšam ich znova odoslať.";
                UpdateLiveStatus();
                yield return new WaitForSecondsRealtime(delay);
                delay = Math.Min(delay * 2, 20);
            }
            if (seat == liveClass) classSending = false;
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        private IEnumerator EnterNativeClass(string code, string alias, string joinKey, string savedToken, Action<string> joined)
        {
            if (nativeEntering) yield break;
            nativeEntering = true;
            string panel = FeaturePanel, origin = game.Online.BaseUrl;
            LiveClassSeat reply = null;
            yield return ClassPost(origin, string.IsNullOrEmpty(savedToken) ? "join" : "resume",
                new ClassRequest { code = code, alias = alias, joinKey = joinKey }, savedToken, (s, r) => reply = r);
            nativeEntering = false;
            if (FeaturePanel != panel || liveClass != null) yield break;
            if (reply == null || !reply.ok)
                classProblem = reply?.message ?? "Spojenie sa nepodarilo. Skontroluj sieť a kód hodiny.";
            else
            {
                try
                {
                    var pack = ClassroomWorkbook.Read(Convert.FromBase64String(reply.archive));
                    reply.archive = null;
                    if (!string.IsNullOrEmpty(savedToken)) reply.pupilToken = savedToken;
                    AttachSeat(reply, origin);
                    UseWorkbook(pack); PrepareLiveAttempt(); classLoaded = true;
                    joined?.Invoke(reply.pupilToken);
                    QueueLiveProgress();
                }
                catch (Exception error) { liveClass = null; classAttempt = null; classBook = null; classProblem = error.Message; }
            }
            ShowClassroomShelf();
        }
#endif

        private void LeaveLiveClass()
        {
            if (!liveClass.closed && classAttempt.NextIndex > classAcknowledged)
            {
                Open("Odpovede čakajú na odoslanie", ""); FeaturePanel = "classroom-leave";
                SetStudyBack(ShowClassroomShelf);
                ShowLiveClassStatus();
                CompactButton(body, "Zostať v hodine", ShowClassroomShelf, Lime, 18);
                CompactButton(body, "Opustiť aj tak", ClearLiveClass, Cream, 16);
                ApplyViewportLayout(true);
            }
            else ClearLiveClass();
        }

        private void ClearLiveClass()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            NumerionLeaveClassroom();
#else
            ClearDesktopLiveTicket();
#endif
            liveClass = null; classAttempt = null; classBook = null; classLoaded = false;
            classNetworkMessage = null; classProblem = null; classSending = classRefreshing = false;
            ShowClassroomShelf();
        }
    }
}
