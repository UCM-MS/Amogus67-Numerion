using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private static readonly string[] PulseMaps = { "Pulzná aréna", "Prílivová stanica", "Kryštálová baňa" };
        private static readonly string[] PulseMapDetails = {
            "Klasické ihrisko s centrálnym krytom.",
            "Pobrežný areál akadémie.",
            "Podzemné chodby kryštálovej bane."
        };
        private static readonly string[] PulseModes = { "Voľný zápas", "Tímový 2 na 2" };
        private static readonly string[] PulseModeDetails = {
            "2 až 4 hráči. Každý hrá za seba.",
            "Presne 4 hráči. Dva tímy bojujú o víťazné kolá."
        };
        private static readonly string[] PulseWeapons = { "Iskra", "Ozvena", "Prizma", "Vektor", "Kvazar" };
        private static readonly string[] PulseDifficulties = { "Rozcvička", "Štandard", "Veterán" };
        private static readonly string[] PulseDifficultyDetails = {
            "Pomalší súperi ti dajú viac času zamieriť.",
            "Súperi pri dobíjaní hľadajú kryt.",
            "Súperi rýchlejšie reagujú a strieľajú aj z väčšej diaľky."
        };
        private static readonly CultureInfo Slovak = CultureInfo.GetCultureInfo("sk-SK");
        private static int PulseChoiceIndex(int value, int count) => Mathf.Clamp(value, 0, count - 1);
        private static string PulseMapName(int index) => PulseMaps[PulseChoiceIndex(index, PulseMaps.Length)];
        private static string PulseModeName(int index) => PulseModes[PulseChoiceIndex(index, PulseModes.Length)];
        private static string PulseWeaponName(int index) => PulseWeapons[PulseChoiceIndex(index, PulseWeapons.Length)];
        private static string PulseDifficultyName(int index) => PulseDifficulties[PulseChoiceIndex(index, PulseDifficulties.Length)];
        private static string PulseTeamName(int team) => team == 0 ? "Modrý tím" : "Jantárový tím";

        private void ShowPulseArenaSetup(bool online)
        {
            Open("Nastavenia zápasu", "");
            FeaturePanel = "PULSE-SETUP";
            CompactButton(body, "Potvrdiť výber", online ? (Action)ShowPulseArenaOnline : ShowPulseArena, Lime, 18);
            BuildPulseChoice("Mapa", PulseMaps, index => PulseMapDetails[index], () => game.PulseArenaMapIndex, game.SelectPulseArenaMap);
            if (online)
                BuildPulseChoice("Režim", PulseModes, index => PulseModeDetails[index], () => game.PulseArenaMode, game.SelectPulseArenaMode);
            else
                BuildPulseChoice("Obtiažnosť", PulseDifficulties, index => PulseDifficultyDetails[index],
                    () => game.PulseArenaBotDifficulty, game.SelectPulseArenaBotDifficulty);
            int availableWeapons = online && game.Online?.Arena?.status == "lobby" && game.Online.LocalArenaPlayer != null
                ? game.Online.ArenaWeaponCount : PulseWeapons.Length;
            BuildPulseChoice("Vysielač", PulseWeapons, DescribePulseWeapon, () => game.PulseArenaWeaponIndex, game.SelectPulseArenaWeapon, availableWeapons);
            BuildPulseViewButton(body);
            ApplyViewportLayout(true);
        }

        private static string DescribePulseWeapon(int index)
        {
            var emitter = PulseEmitter.Get(index);
            return $"Zásobník {emitter.Capacity} · dosah {emitter.Range:0} m · sila zásahu {emitter.Damage}\n"
                + $"Prestávka medzi pulzmi {emitter.Cadence.ToString("0.##", Slovak)} s · dobitie {emitter.Reload.ToString("0.##", Slovak)} s";
        }

        private void BuildPulseChoice(string category, string[] names, Func<int, string> describe, Func<int> current, Action<int> select, int available = 0)
        {
            int count = available > 0 ? Mathf.Min(available, names.Length) : names.Length;
            var card = CompactCard(body, Mint);
            CompactLabel(card, category, 15, Brass);
            var name = CompactLabel(card, "", 21, Ink);
            var description = CompactLabel(card, "", 16, Muted);
            RefreshChoice();
            var buttons = CSSRow(card, MinimumTargetSize, true);
            CompactButton(buttons, "Predošlá voľba", () => ChangeChoice(-1), Lavender, 16);
            CompactButton(buttons, "Ďalšia voľba", () => ChangeChoice(1), Lavender, 16);

            void ChangeChoice(int direction)
            {
                select((PulseChoiceIndex(current(), count) + direction + count) % count);
                RefreshChoice();
            }

            void RefreshChoice()
            {
                int index = PulseChoiceIndex(current(), count);
                Put(name, $"{names[index]}  ·  {index + 1}/{count}");
                Put(description, describe(index));
            }
        }

        private void BuildPulseViewButton(Transform parent)
        {
            Button view = null;
            view = CompactButton(parent, PulseViewAction(), () => {
                game.TogglePulseArenaView();
                Put(ButtonText(view), PulseViewAction());
            }, Lavender, 16);
        }

        private string PulseViewAction() =>
            game.PulseArenaFirstPerson ? "Prepnúť na tretiu osobu" : "Prepnúť na prvú osobu";
    }
}
