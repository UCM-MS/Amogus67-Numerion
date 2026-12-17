using UnityEngine;

namespace Lumen.Runtime
{
    internal readonly struct MiraLine
    {
        public readonly string Id, Text;
        public MiraLine(string id, string text) { Id = id; Text = text; }
    }

    internal static class MiraDialogue
    {
        public static readonly MiraLine Compass = new("compass", "Ten kompas patrí Akadémii. Keď pri ňom zosilnel Iskrin plameň, niečo sa v bráne pohlo.");
        public static readonly MiraLine Defend = new("defend", "Strážca zbiera energiu na výboj. Štít zníži zásah. Rýchly výpad udrie hneď, aj bez príkladu.");
        public static readonly MiraLine Guard = new("guard", "Štít stlmil výboj. Potrebujem, aby si vypočítal energiu v kompase.");
        public static readonly MiraLine Strike = new("strike", "Iskra zasiahla. Teraz vyrieš príklad a kompas zosilní jej útok.");
        public static readonly MiraLine Solved = new("solved", "Presne polovica. Iskra trafila Strážcu a priechod je voľný. Bež!");
        public static readonly MiraLine Retry = new("retry", "V kompase zostala polovica. Pozri postup. Iskra nám získala dosť času na únik.");
        public static readonly MiraLine Escape = new("escape", "Iskru mám. Cez bránu! Na námestí ti ukážem, kde nájdeš spoločníka a ako sa pripravíš na ďalší súboj.");
        public static readonly MiraLine Partner = new("partner", "Kompas nás dovedie späť k Strážcovi. Najprv si vezmi pomocníka a po ceste si vyskúšame učebnicu, obchod aj ostrov.");
        public static readonly MiraLine Guide = new("guide", "Chceš po stopách kompasu? Ukážem ti ďalší krok.");
        public static readonly MiraLine Library = new("library", "V knižnici správne vyrieš jedno cvičenie. Po chybe môžeš skúsiť znova.");
        public static readonly MiraLine Market = new("market", "Pri pulte ťa čaká ukážka zadarmo.");
        public static readonly MiraLine Island = new("island", "Použi portál na námestí a preskúmaj ostrov.");
        public static readonly MiraLine MarkerA = new("marker-a", "Na ostrove Príliv zlomkov preskúmaj zápis pri bode A.");
        public static readonly MiraLine MarkerB = new("marker-b", "Použi informácie z trasy a vyrieš terénnu otázku.");
        public static readonly MiraLine Return = new("return", "Po vyriešení prejdi návratovým portálom.");
        public static readonly MiraLine Chronicle = new("chronicle", "Príbeh nájdeš v Kronike na námestí.");
    }

    public sealed partial class AcademyAudio
    {
        private AudioSource miraVoice;
        private string lastMiraLine;
        private bool miraMuted;

        internal void SpeakMira(MiraLine line)
        {
            if (lastMiraLine == line.Id || string.IsNullOrEmpty(line.Id)) return;
            StopMira();
            if (miraMuted || !Application.isPlaying || !effects || effects.volume <= 0 || AudioListener.volume <= 0) return;
            if (!miraVoice)
            {
                miraVoice = gameObject.AddComponent<AudioSource>();
                miraVoice.playOnAwake = false;
                miraVoice.priority = 20;
                miraVoice.spatialBlend = 0;
            }
            lastMiraLine = line.Id;
            ReadBookStep(miraVoice, "Audio/mira-guide-" + line.Id);
        }

        internal void StopMira()
        {
            if (miraVoice && lastMiraLine != null) miraVoice.Stop();
            lastMiraLine = null;
        }
    }
}
