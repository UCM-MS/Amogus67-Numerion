using System;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class AcademyAudio
    {
        private const float LocalGestureGain = .54f;
        private const float RemoteGestureGain = .34f;
        private const float RemoteGestureRange = 16f;
        private const float PreviewGestureGain = .48f;
        private const float ChatSoundInterval = .68f;

        private sealed class GestureVoice
        {
            public AudioSource Source;
            public Transform Anchor;
            public AvatarVisual Visual;
            public Vector3 Origin;
            public string EmoteId;
            public bool FollowVisual;
            public float Level;
            public bool Fading;

            public void Stop()
            {
                if (Source)
                {
                    Source.Stop();
                    Source.clip = null;
                }
                Anchor = null;
                Visual = null;
                EmoteId = null;
            }
        }

        private readonly GestureVoice localGesture = new GestureVoice();
        private readonly GestureVoice[] remoteGestures = { new GestureVoice(), new GestureVoice(), new GestureVoice() };
        private AudioSource gesturePreview, chatVoice;
        private AudioClip[] gestureSounds;
        private AudioClip chatIncoming, chatDelivered;
        private float nextChatSound, gestureMusicGain = 1;

        private bool CanPlaySocialAudio => Application.isPlaying && Application.isFocused && effects
            && effects.volume > 0 && AudioListener.volume > 0;

        private void InitializeSocialAudio()
        {
            gestureSounds = new AudioClip[LumenEmotes.Ids.Length];
            for (int index = 0; index < gestureSounds.Length; index++)
                gestureSounds[index] = Resources.Load<AudioClip>("Audio/emote-" + LumenEmotes.Ids[index]);
            chatIncoming = Resources.Load<AudioClip>("Audio/chat-incoming");
            chatDelivered = Resources.Load<AudioClip>("Audio/chat-delivered");
        }

        public void PlayEmote(string id, Transform anchor, AvatarVisual visual, bool local, Vector3 listenerPosition)
        {
            if (!CanPlaySocialAudio || !anchor || !TryGetGestureClip(id, out AudioClip clip)) return;
            GestureVoice voice = local ? localGesture : TakeRemoteGesture(anchor, listenerPosition);
            if (voice == null) return;

            if (!voice.Source) voice.Source = CreateSocialSource(local ? "Own gesture" : "Nearby gesture", !local);
            voice.Stop();
            voice.Anchor = anchor;
            voice.Visual = visual;
            voice.FollowVisual = visual;
            voice.Origin = anchor.position;
            voice.EmoteId = id;
            voice.Level = 1;
            voice.Fading = false;
            voice.Source.clip = clip;
            voice.Source.volume = effects.volume * (local ? LocalGestureGain : RemoteGestureGain);
            if (!local) voice.Source.transform.position = anchor.position + Vector3.up;
            voice.Source.Play();
        }

        private GestureVoice TakeRemoteGesture(Transform anchor, Vector3 listenerPosition)
        {
            if ((anchor.position - listenerPosition).sqrMagnitude > RemoteGestureRange * RemoteGestureRange) return null;
            GestureVoice available = null;
            foreach (var voice in remoteGestures)
            {
                if (voice.Anchor == anchor) return voice;
                if (!voice.Source || !voice.Source.isPlaying) available ??= voice;
            }
            return available;
        }

        public void PreviewEmote(string id)
        {
            if (!CanPlaySocialAudio || !TryGetGestureClip(id, out AudioClip clip)) return;
            if (!gesturePreview) gesturePreview = CreateSocialSource("Gesture preview", false);
            StopEmotePreview();
            gesturePreview.clip = clip;
            gesturePreview.volume = effects.volume * PreviewGestureGain;
            gesturePreview.Play();
        }

        public void StopEmotePreview()
        {
            if (!gesturePreview) return;
            gesturePreview.Stop();
            gesturePreview.clip = null;
        }

        public void ChatMessage(bool delivered)
        {
            if (!CanPlaySocialAudio || Time.unscaledTime < nextChatSound) return;
            var clip = delivered ? chatDelivered : chatIncoming;
            if (!clip) return;
            if (!chatVoice) chatVoice = CreateSocialSource("Chat feedback", false);
            chatVoice.clip = clip;
            chatVoice.volume = effects.volume * .30f;
            chatVoice.Play();
            nextChatSound = Time.unscaledTime + ChatSoundInterval;
        }

        public void StopRoomSocialAudio()
        {
            localGesture.Stop();
            foreach (var voice in remoteGestures) voice.Stop();
            if (chatVoice) chatVoice.Stop();
            nextChatSound = 0;
        }

        private void ReleaseSocialAudio()
        {
            StopRoomSocialAudio();
            StopEmotePreview();
            ReleaseSocialSource(localGesture.Source);
            foreach (var voice in remoteGestures) ReleaseSocialSource(voice.Source);
            ReleaseSocialSource(gesturePreview);
            ReleaseSocialSource(chatVoice);
        }

        private static void ReleaseSocialSource(AudioSource source)
        {
            if (!source) return;
            if (Application.isPlaying) Destroy(source.gameObject);
            else DestroyImmediate(source.gameObject);
        }

        private bool TryGetGestureClip(string id, out AudioClip clip)
        {
            int index = Array.IndexOf(LumenEmotes.Ids, id);
            clip = index >= 0 && gestureSounds != null ? gestureSounds[index] : null;
            return clip;
        }

        private AudioSource CreateSocialSource(string title, bool spatial)
        {
            var holder = new GameObject("Numerion audio / " + title);
            holder.transform.SetParent(transform, false);
            var source = holder.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.priority = spatial ? 154 : 88;
            source.spatialBlend = spatial ? 1 : 0;
            source.dopplerLevel = 0;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 3;
            source.maxDistance = RemoteGestureRange;
            source.reverbZoneMix = 0;
            return source;
        }

        private void TickGestureDucking(float step)
        {
            bool foregroundGesture = (localGesture.Source && localGesture.Source.isPlaying)
                || (gesturePreview && gesturePreview.isPlaying);
            gestureMusicGain = Mathf.MoveTowards(gestureMusicGain, foregroundGesture ? .72f : 1,
                step * (foregroundGesture ? 4f : 1.3f));
        }

        private void LateUpdate()
        {
            TickGestureVoice(localGesture, false);
            foreach (var voice in remoteGestures) TickGestureVoice(voice, true);
            if (gesturePreview && gesturePreview.isPlaying)
            {
                if (!CanPlaySocialAudio) StopEmotePreview();
                else gesturePreview.volume = effects.volume * PreviewGestureGain;
            }
            if (chatVoice && chatVoice.isPlaying)
            {
                if (!CanPlaySocialAudio) chatVoice.Stop();
                else chatVoice.volume = effects.volume * .30f;
            }
        }

        private void TickGestureVoice(GestureVoice voice, bool spatial)
        {
            if (!voice.Source || voice.EmoteId == null) return;
            if (!CanPlaySocialAudio || !voice.Source.isPlaying)
            {
                voice.Stop();
                return;
            }

            bool interrupted = !voice.Anchor || !voice.Anchor.gameObject.activeInHierarchy || (voice.FollowVisual
                ? !voice.Visual || !voice.Visual.isActiveAndEnabled || voice.Visual.ActiveEmote != voice.EmoteId || WorldAnimation.Frozen
                : (voice.Anchor.position - voice.Origin).sqrMagnitude > .4f * .4f);
            voice.Fading |= interrupted;
            if (voice.Fading) voice.Level = Mathf.MoveTowards(voice.Level, 0, Time.unscaledDeltaTime * 20);
            if (voice.Level <= 0)
            {
                voice.Stop();
                return;
            }
            voice.Source.volume = effects.volume * voice.Level * (spatial ? RemoteGestureGain : LocalGestureGain);
            if (spatial && voice.Anchor) voice.Source.transform.position = voice.Anchor.position + Vector3.up;
        }
    }
}
