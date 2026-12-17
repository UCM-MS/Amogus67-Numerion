using System;
using System.Collections;
using Lumen.Core;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        private sealed class FieldCapture
        {
            public readonly string SpeciesId;
            public readonly string Habitat;
            public readonly Transform Creature;
            public readonly Func<bool> IsNear;
            public readonly Action OnCaught;
            public readonly Action Reopen;
            public readonly bool Rare;

            public FieldCapture(string speciesId, string habitat, Transform creature, Func<bool> isNear,
                Action onCaught, bool rare, Action reopen = null)
            {
                SpeciesId = speciesId;
                Habitat = habitat;
                Creature = creature;
                IsNear = isNear;
                OnCaught = onCaught;
                Rare = rare;
                Reopen = reopen;
            }
        }

        internal const string WildCapturePanel = "WILD-CAPTURE";
        private bool capsuleInFlight;
        private Transform aimedCreature, flyingCapsuleTarget;

        internal void BeginOrdinaryWildCatch(WildEncounter encounter) => OpenWildCapture(OrdinaryWildCapture(encounter));

        private FieldCapture OrdinaryWildCapture(WildEncounter encounter)
        {
            int index = EncounterIndex(encounter);
            if (!NearWildEncounter(index)) return null;

            var habitat = wildWorld;
            return new FieldCapture(encounter.SpeciesId, encounter.Habitat, habitat.CaptureTarget(index),
                () => wildWorld == habitat && NearWildEncounter(index),
                () => habitat.PlayCapturedRetreat(index), rare: encounter.SpeciesId == "prizma",
                reopen: () => BeginWildEncounter(encounter));
        }

        internal bool CanFieldCatch(string speciesId) => !WildCaptureRules.HasCaught(Save.Purchases, speciesId);

        internal bool WildCaptureTargetVisible(WildEncounter encounter)
        {
            int index = EncounterIndex(encounter);
            if (index < 0 || !WildWorldActive) return false;
            Transform creature = wildWorld.CaptureTarget(index);
            return creature && creature.gameObject.activeInHierarchy;
        }

        internal void ShowWildFieldEncounter(string speciesId, string habitat, Transform creature,
            Func<bool> stillNear, Action onCaught = null, bool rare = false)
        {
            var encounter = new FieldCapture(speciesId, habitat, creature, stillNear, onCaught, rare);
            if (capsuleInFlight || !CanThrowWildCapsule(encounter) || !CanFieldCatch(speciesId)) return;
            RecordWildAtlasSighting(speciesId);
            ShowWildFieldMenu(encounter);
        }

        private void ShowWildFieldMenu(FieldCapture encounter)
        {
            var species = CompanionRules.Find(encounter.SpeciesId);
            if (species == null) return;
            Hud.ShowWildFieldMenu(species, encounter.Habitat, encounter.Rare,
                () => OpenWildCapture(encounter), () => BeginWildBattle(encounter));
        }

        private void OpenWildCapture(FieldCapture encounter)
        {
            if (encounter == null || capsuleInFlight || !CanFieldCatch(encounter.SpeciesId)) return;
            var species = CompanionRules.Find(encounter.SpeciesId);
            if (species == null) return;
            if (!CanThrowWildCapsule(encounter))
            {
                Hud.CloseModal();
                Notify("Priblíž sa k spoločníkovi a skús to znova.");
                return;
            }

            pendingWildEncounter = null;
            pendingWildQuestion = null;
            bool weakened = encounter.Creature == weakenedCreature;
            aimedCreature = encounter.Creature;
            Hud.ShowWildCatch(species, encounter.Habitat, encounter.Rare, aim => ThrowWildCapsule(encounter, aim, weakened),
                weakened);
        }

        private bool CanThrowWildCapsule(FieldCapture encounter) =>
            encounter != null && WildWorldActive && !RaceActive && !PulseArenaActive && !PhotoMode
                && !Connected && (!SharedConnected || SharedWildWorldActive)
                && encounter.Creature && encounter.Creature.gameObject.activeInHierarchy
                && (encounter.Creature.position - PlayerPosition).sqrMagnitude <= 4.5f * 4.5f
                && encounter.IsNear?.Invoke() == true;

        private void ThrowWildCapsule(FieldCapture encounter, float aim, bool weakened)
        {
            if (Hud.FeaturePanel != WildCapturePanel || capsuleInFlight) return;
            Hud.CloseModal();
            if (!CanFieldCatch(encounter.SpeciesId) || !CanThrowWildCapsule(encounter))
            {
                Notify("Spoločník sa vzdialil. Priblíž sa a skús to znova.");
                return;
            }

            capsuleInFlight = true;
            flyingCapsuleTarget = encounter.Creature;
            bool onTarget = WildCaptureRules.IsOnTarget(encounter.SpeciesId, encounter.Rare, aim, weakened);
            Audio?.ThrowCapsule();
            StartCoroutine(FlyWildCapsule(encounter, onTarget));
        }

        private IEnumerator FlyWildCapsule(FieldCapture encounter, bool onTarget)
        {
            var arm = Quaternion.Euler(0f, PlayerYaw, 0f) * (Vector3.right * .32f);
            Vector3 start = PlayerPosition + Vector3.up * 1.24f + arm;
            Vector3 miss = onTarget ? Vector3.zero : (encounter.Creature.position - start).normalized * 1.1f;
            bool reducedMotion = Save.Options.ReduceMotion;
            var effect = WildCaptureEffects.Create(wildWorld.Root.transform, reducedMotion);
            try
            {
                float elapsed = 0f;
                float duration = reducedMotion ? .17f : .59f;
                while (elapsed < duration && CanThrowWildCapsule(encounter))
                {
                    float time = Mathf.Clamp01(elapsed / duration);
                    effect.Fly(start, encounter.Creature.position + Vector3.up * .60f + miss, time);
                    yield return null;
                    elapsed += Time.unscaledDeltaTime;
                }

                if (!CanThrowWildCapsule(encounter))
                {
                    if (WildWorldActive) Notify("Spoločník sa vzdialil. Môžeš to skúsiť znova.");
                    yield break;
                }

                var species = CompanionRules.Find(encounter.SpeciesId);
                Vector3 impact = encounter.Creature.position + Vector3.up * .56f + miss;
                var pet = onTarget ? WildCaptureRules.TryCatch(Save.Companions, Save.Purchases, species.Id) : null;
                if (pet != null)
                {
                    flyingCapsuleTarget = null;
                    if (weakenedCreature == encounter.Creature) weakenedCreature = null;
                    Save.Tutorial.ClaimedPet = true;
                    Save.Tutorial.EquippedPet |= Save.Companions.Equipped != null;
                    RefreshCompanion();
                    CheckTutorialCompletion();
                    RefreshWildStations();
                    encounter.OnCaught?.Invoke();
                    Audio?.ResolveCapsule(true);
                    Notify(species.Name + " je v tvojej zbierke!");
                }
                else
                {
                    Audio?.ResolveCapsule(false);
                    Notify("Kapsula minula cieľ. Hoď, keď je značka v zóne.");
                }

                float resultDuration = reducedMotion ? .24f : pet != null ? .76f : .54f;
                float settle = 0f;
                while (settle < resultDuration && effect && WildWorldActive)
                {
                    effect.Impact(impact, pet != null, settle / resultDuration);
                    yield return null;
                    settle += Time.unscaledDeltaTime;
                }
            }
            finally
            {
                if (effect) Destroy(effect.gameObject);
                flyingCapsuleTarget = null;
                capsuleInFlight = false;
            }
        }
    }
}
