#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Collections;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        [Serializable]
        private sealed class DesktopClassTicket
        {
            public string origin, code, alias, joinKey, token;
            public long expires;
        }

        private DesktopClassTicket desktopClassTicket;
        private bool desktopJoinBusy;

        private string DesktopClassOrigin => (game.Online?.BaseUrl ?? "").Trim().TrimEnd('/');

        private string DesktopClassTicketKey()
        {
            using var hash = SHA256.Create();
            var bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(DesktopClassOrigin + "\n" + ProfileStore.SavePath));
            return "numerion-class-pupil-v1-" + BitConverter.ToString(bytes, 0, 16).Replace("-", "");
        }

        private DesktopClassTicket ReadDesktopTicket()
        {
            string origin = DesktopClassOrigin;
            if (desktopClassTicket != null && desktopClassTicket.origin == origin &&
                desktopClassTicket.expires > DateTime.UtcNow.Ticks) return desktopClassTicket;
            desktopClassTicket = null;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            string key = DesktopClassTicketKey();
            string envelope = PlayerPrefs.GetString(key);
            if (string.IsNullOrEmpty(envelope)) return null;
            if (envelope.Length <= 8192)
            {
                try
                {
                    var plain = DesktopClassProtection.Transform(Convert.FromBase64String(envelope), false);
                    if (plain != null)
                    {
                        try
                        {
                            var ticket = JsonUtility.FromJson<DesktopClassTicket>(Encoding.UTF8.GetString(plain));
                            if (ticket != null && ticket.origin == origin && ticket.expires > DateTime.UtcNow.Ticks &&
                                Regex.IsMatch(ticket.code ?? "", "^[A-HJ-NP-Z2-9]{6}$") &&
                                Regex.IsMatch(ticket.joinKey ?? "", "^[a-f0-9]{48}$") &&
                                Regex.IsMatch(ticket.token ?? "", "^(?:[a-f0-9]{64})?$") && !string.IsNullOrEmpty(ticket.alias))
                                return desktopClassTicket = ticket;
                        }
                        finally { Array.Clear(plain, 0, plain.Length); }
                    }
                }
                catch (ArgumentException) { }
                catch (FormatException) { }
            }
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
#endif
            return null;
        }

        private void RememberDesktopTicket(DesktopClassTicket ticket, bool keepOnDevice)
        {
            desktopClassTicket = ticket;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            string key = DesktopClassTicketKey();
            if (keepOnDevice)
            {
                var plain = Encoding.UTF8.GetBytes(JsonUtility.ToJson(ticket));
                try
                {
                    var envelope = DesktopClassProtection.Transform(plain, true);
                    if (envelope != null) PlayerPrefs.SetString(key, Convert.ToBase64String(envelope));
                    else PlayerPrefs.DeleteKey(key);
                }
                finally { Array.Clear(plain, 0, plain.Length); }
            }
            else PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
#endif
        }

        private void ClearDesktopLiveTicket()
        {
            desktopClassTicket = null;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            PlayerPrefs.DeleteKey(DesktopClassTicketKey());
            PlayerPrefs.Save();
#endif
        }

        private void AddLiveJoinEntry()
        {
            var ticket = ReadDesktopTicket();
            if (desktopJoinBusy)
                CompactLabel(body, "Pripájanie k hodine…", 18, StudyInk);
            else if (ticket != null)
            {
                CompactButton(body, "Pokračovať ako " + ticket.alias + " · " + ticket.code,
                    () => JoinDesktopClass(ticket, HasSavedDesktopTicket()), Lime, 18);
                CompactButton(body, "Iný žiak alebo hodina", ShowDesktopClassJoin, Lavender, 16);
                CompactButton(body, "Zabudnúť toto pripojenie", () => { ClearDesktopLiveTicket(); ShowClassroomShelf(); }, Cream, 15);
            }
            else CompactButton(body, "Pripojiť sa k hodine", ShowDesktopClassJoin, Lime, 18);
        }

        private bool HasSavedDesktopTicket()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            return PlayerPrefs.HasKey(DesktopClassTicketKey());
#else
            return false;
#endif
        }

        private void ShowDesktopClassJoin()
        {
            Open("Triedna hodina", "");
            FeaturePanel = "classroom-join";
            SetStudyBack(ShowClassroomShelf);
            var info = CompactCard(body, StudyPaper);
            CompactLabel(info, "Učiteľ ti dá šesťznakový kód. Po pripojení otvoríš jeho učebnicu aj test.", 17, StudyInk);
            var codeField = Input(body, "Kód hodiny", "", false, 6);
            var aliasField = Input(body, "Tvoja prezývka", game.Profile?.DisplayName ?? "", false, 48);
            var status = CompactLabel(body, "", 16, StudyMuted);
            Toggle remember = null;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            remember = CheckBox(body, "Zapamätať pripojenie na tomto účte Windows", false);
#endif
            var join = CompactButton(body, "Vstúpiť do hodiny", null, Lime, 18);
            join.onClick.AddListener(() =>
            {
                if (desktopJoinBusy) return;
                string code = codeField.text.Trim().ToUpperInvariant();
                string alias = Regex.Replace(aliasField.text.Normalize(NormalizationForm.FormKC).Trim(), @"\s+", " ");
                if (!Regex.IsMatch(code, "^[A-HJ-NP-Z2-9]{6}$")) { status.text = "Skontroluj šesť písmen a číslic v kóde od učiteľa."; return; }
                if (!Regex.IsMatch(alias, @"^[\p{L}\p{N}\p{M} ._'-]{1,24}$")) { status.text = "Použi prezývku s najviac 24 písmenami, číslicami alebo medzerami."; return; }
                if (string.IsNullOrEmpty(DesktopClassOrigin)) { status.text = "Chýba adresa online servera."; return; }
                var ticket = ReadDesktopTicket();
                if (ticket == null || ticket.code != code || !string.Equals(ticket.alias, alias, StringComparison.OrdinalIgnoreCase))
                {
                    byte[] entropy = new byte[24];
                    using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(entropy);
                    ticket = new DesktopClassTicket { origin = DesktopClassOrigin, code = code, alias = alias,
                        joinKey = BitConverter.ToString(entropy).Replace("-", "").ToLowerInvariant(), token = "",
                        expires = DateTime.UtcNow.AddDays(1).Ticks };
                    Array.Clear(entropy, 0, entropy.Length);
                }
                status.text = "Otváram učebnicu učiteľa…";
                JoinDesktopClass(ticket, remember && remember.isOn);
            });
            ApplyViewportLayout(true);
        }

        private void JoinDesktopClass(DesktopClassTicket ticket, bool keepOnDevice)
        {
            if (desktopJoinBusy || ticket.origin != DesktopClassOrigin) return;
            desktopJoinBusy = true;
            RememberDesktopTicket(ticket, keepOnDevice);
            StartCoroutine(Join());
            IEnumerator Join()
            {
                try
                {
                    yield return EnterNativeClass(ticket.code, ticket.alias, ticket.joinKey, ticket.token, token =>
                    {
                        if (!ReferenceEquals(desktopClassTicket, ticket) || ticket.origin != DesktopClassOrigin || string.IsNullOrEmpty(token)) return;
                        ticket.token = token;
                        RememberDesktopTicket(ticket, keepOnDevice);
                    });
                }
                finally { desktopJoinBusy = false; }
                // The network routine refreshes the shelf while the request is still in progress.
                // Restore its retry button once it has finished.
                if (liveClass == null && (FeaturePanel == "classroom" || FeaturePanel == "classroom-join")) ShowClassroomShelf();
            }
        }
    }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    internal static class DesktopClassProtection
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Blob { public int count; public IntPtr bytes; }

        [DllImport("crypt32.dll", ExactSpelling = true)]
        private static extern bool CryptProtectData(ref Blob input, IntPtr description, IntPtr entropy, IntPtr reserved, IntPtr prompt, int flags, out Blob output);
        [DllImport("crypt32.dll", ExactSpelling = true)]
        private static extern bool CryptUnprotectData(ref Blob input, IntPtr description, IntPtr entropy, IntPtr reserved, IntPtr prompt, int flags, out Blob output);
        [DllImport("kernel32.dll", ExactSpelling = true)]
        private static extern IntPtr LocalFree(IntPtr block);

        internal static byte[] Transform(byte[] value, bool protect)
        {
            var pinned = GCHandle.Alloc(value, GCHandleType.Pinned);
            var output = new Blob();
            try
            {
                var input = new Blob { count = value.Length, bytes = pinned.AddrOfPinnedObject() };
                const int forbidUserPrompt = 1;
                bool ok = protect
                    ? CryptProtectData(ref input, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, forbidUserPrompt, out output)
                    : CryptUnprotectData(ref input, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, forbidUserPrompt, out output);
                if (!ok || output.count <= 0 || output.count > 8192) return null;
                var result = new byte[output.count];
                Marshal.Copy(output.bytes, result, 0, result.Length);
                return result;
            }
            finally
            {
                if (output.bytes != IntPtr.Zero)
                {
                    if (!protect)
                        for (int i = 0; i < output.count; i++) Marshal.WriteByte(output.bytes, i, 0);
                    LocalFree(output.bytes);
                }
                pinned.Free();
            }
        }
    }
#endif
}
#endif
