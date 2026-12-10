using System;
using System.Linq;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        public bool ChatMuted { get; private set; }
        private string emoteRoom = "";
        private long emoteCursor;
        private bool emoteHistoryPrimed;
        private float nextLocalEmote;

        public void PerformEmote(string id)
        {
            if (!CanPerformEmote(id) || PhotoMode || Time.unscaledTime < nextLocalEmote) return;
            if (VR != null && VR.OwnsCamera) { Notify("Gestá si môžeš pozrieť pri hraní na obrazovke."); return; }
            if (SharedConnected)
            {
                if (Online.ChatSending || ChatMuted) return;
                Online.SendEmote(id); nextLocalEmote = Time.unscaledTime + 3;
            }
            else
            {
                Transform actor = Connected ? Session.LocalPlayer.transform : offline ? offline.transform : null;
                if (!actor) return;
                PresentAvatarEmote(actor, id, true); nextLocalEmote = Time.unscaledTime + 3;
            }
            Hud?.CloseModal();
        }
        private void PresentAvatarEmote(Transform actor, string id, bool local)
        {
            LumenEmoteBubble.Show(actor, id, Save.Options.ReduceMotion);
            var visual = Save.Options.ReduceMotion ? null : actor.GetComponentInChildren<AvatarVisual>();
            if (visual && !visual.PlayEmote(id)) visual = null;
            if (!PhotoMode) Audio?.PlayEmote(id, actor, visual, local, PlayerPosition);
        }

        public void SetChatMuted(bool muted)
        {
            ChatMuted = muted;
            if (!muted) return;
            Audio?.StopRoomSocialAudio();
            Hud?.ClearRoomChatUnread();
            if (offline)
            {
                offline.GetComponentInChildren<AvatarVisual>()?.CancelEmote();
                LumenEmoteBubble.Clear(offline.transform);
            }
            foreach (var avatar in sharedAvatars.Values)
                if (avatar) { avatar.CancelEmote(); LumenEmoteBubble.Clear(avatar.transform); }
        }

        private void ResetRoomChatContext(OnlineRoom room)
        {
            string code = room?.code ?? "";
            if (code == emoteRoom) return;
            emoteRoom = code; emoteCursor = 0; emoteHistoryPrimed = false;
            Audio?.StopRoomSocialAudio();
            Hud?.ClearRoomChatUnread();
            if (offline) LumenEmoteBubble.Clear(offline.transform);
            Hud?.RefreshChat();
        }

        private void ReceiveRoomChat(OnlineRoomMessage[] messages)
        {
            ResetRoomChatContext(Online?.Room);
            Hud?.RefreshChat();
            if (!SharedConnected || !Online.ChatHistoryReady) return;
            messages ??= Array.Empty<OnlineRoomMessage>();
            long newest = messages.Length == 0 ? 0 : messages.Max(message => message.id);
            // Joining a room loads its transcript without replaying other people's old reactions.
            if (!emoteHistoryPrimed)
            {
                emoteHistoryPrimed = true; emoteCursor = newest; return;
            }
            int incoming = 0;
            bool delivered = false;
            long since = Online.ChatServerTime - 5000;
            foreach (var message in messages.Where(message => message.id > emoteCursor).OrderBy(message => message.id))
            {
                if (ChatMuted) continue;
                bool local = message.authorId == Online.IdentityId;
                if (LumenEmotes.IsValid(message.emoteId))
                {
                    Transform actor = null;
                    if (local)
                        actor = Connected ? Session.LocalPlayer.transform : offline != null ? offline.transform : null;
                    else if (sharedAvatars.TryGetValue(message.authorId, out var avatar) && avatar)
                        actor = avatar.transform;
                    // Resuming after a connection pause can add old rows to the transcript in one batch.
                    if (actor && message.createdAt >= since)
                        PresentAvatarEmote(actor, message.emoteId, local);
                }
                else if (!string.IsNullOrEmpty(message.text))
                {
                    if (local) delivered = true;
                    else incoming++;
                }
            }
            emoteCursor = Math.Max(emoteCursor, newest);
            if (incoming > 0) Hud?.MarkRoomChatUnread(incoming);
            bool chatOpen = Hud != null && Hud.ModalOpen && Hud.FeaturePanel == "CHAT";
            if (!PhotoMode && (delivered && chatOpen || incoming > 0 && (chatOpen || !ModalOpen && !RaceActive && !PulseArenaActive)))
                Audio?.ChatMessage(delivered && chatOpen);
        }
    }
}
