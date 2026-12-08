#if UNITY_EDITOR
using System;
using System.Linq;
using Lumen.Core;
using Lumen.Runtime;
using Lumen.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Lumen.Editor
{
    /// <summary>Real rule submissions drive the actual pooled renderer. No fabricated actions, damage or rewards.</summary>
    public static class BattleEffectsValidation
    {
        private static int checks;
        [MenuItem("Numerion/Validate Actual Battle Effects")]
        public static void Run()
        {
            checks = 0; GameObject root = null; bool frozen = WorldAnimation.Frozen;
            try
            {
                WorldAnimation.Frozen = false;
                root = new GameObject("Actual battle effects validation", typeof(RectTransform));
                var view = root.AddComponent<RawImage>(); view.rectTransform.sizeDelta = new Vector2(768, 256);
                var stage = root.AddComponent<LumenBattlePresentation>(); var state = Battle("effects-live");
                int sounds = 0; BattleVisualCue[] audioCues = new BattleVisualCue[2];
                stage.BattleCuePresented += (cue, side) => { sounds++; audioCues[side] |= cue; };
                stage.Bind(view, null, null, state, 0, false); var fx = stage.Effects;
                Check(fx != null && fx.PoolSize == 52 && fx.OwnedMeshCount == 3 && fx.MeshVertexCount <= 512,
                    "Exactly52 preallocated mesh slots share3 meshes with no more than512 source vertices.");
                Check(fx.ActiveCount == 0 && sounds == 0, "Initial snapshots never invent a historical action or sound.");
                var filters = fx.Root.GetComponentsInChildren<MeshFilter>(true);
                Mesh[] owned = filters.Select(f => f.sharedMesh).Distinct().ToArray();
                var nodes = fx.Root.GetComponentsInChildren<Transform>(true);
                Transform[] identity = nodes;
                Check(owned.Length == 3 && filters.Length == 52, "The real pool shares mesh instances rather than cloning one per particle.");
                Check(filters.All(f => f.gameObject.layer == LumenBattlePresentation.PreviewLayer), "All FX remain on the isolated preview layer.");
                Check(fx.Root.GetComponentsInChildren<Renderer>(true).Select(r => r.sharedMaterial).Distinct().Count() == 1,
                    "One shared material plus property blocks supplies every particle, with no per-frame material instances.");
                Check(fx.Root.GetComponentsInChildren<Collider>(true).Length == 0 && fx.Root.GetComponentsInChildren<Light>(true).Length == 0,
                    "Visual effects cannot change physics or add realtime lights.");
                string initial = Snapshot(state); int round = state.Round;
                Check(PetBattleRules.Submit(state, 0, round, Command(state, 0, PetBattleActionKind.Strike)).Accepted, "Actual pending strike is accepted.");
                stage.Observe(state); Check(sounds == 0 && fx.ActiveCount == 0, "Pending commands cannot trigger effects or sound before resolution.");
                Check(PetBattleRules.Submit(state, 1, round, Command(state, 1, PetBattleActionKind.Guard)).RoundResolved, "Actual guard resolves the strike.");
                string actual = Snapshot(state); WorldAnimation.Frozen = true; stage.Bind(view, null, null, state, 0, false);
                Check(sounds == 0 && stage.EffectClock == 0, "A confirmed round arriving during global freeze queues no audible playback or animation advance.");
                WorldAnimation.Frozen = false; stage.Advance(0);
                Check(sounds == 1 && Has(audioCues[1], BattleVisualCue.Guard) && !Has(audioCues[0], BattleVisualCue.Strike) && !Has(audioCues[1], BattleVisualCue.Hit),
                    "On resume only the actual support cue sounds; release and contact remain queued for their own visual phases.");
                Step(stage, 1); // Actual .05s anticipation, before a projectile has been released.
                Check(sounds == 1, "Anticipation cannot play the release or contact sound early.");
                Check(Enabled(fx, 0, 0, 5) == 0 && Enabled(fx, 0, 16, 6) == 3 && Enabled(fx, 0, 13, 3) == 1,
                    "A confirmed attack has a bounded planted charge cue before any travelling projectile appears.");
                Check(Enabled(fx, 1, 5, 8) == 0, "A confirmed HP loss does not create impact geometry during anticipation.");
                Step(stage, 3); // Actual .20s projectile travel, with opponent's confirmed shield.
                Check(sounds == 2 && Has(audioCues[0], BattleVisualCue.Strike) && !Has(audioCues[1], BattleVisualCue.Hit),
                    "The confirmed attack sound dispatches once at release while the hit sound still waits for contact.");
                Check(Enabled(fx, 0, 0, 5) > 0 && Enabled(fx, 1, 13, 3) == 3,
                    "A real strike has visible pooled projectile/trail geometry while the actual guard displays its3-ring shell.");
                Check(Enabled(fx, 1, 5, 8) == 0, "Impact shards wait for the projectile's arrival phase.");
                Check(fx.Tint(0) == LumenBattleEffects.SpeciesTint("ember") && fx.Tint(0) != fx.Tint(1), "Actual species/math affinity controls projectile mineral colors.");
                AssertFiniteAndBudget(fx);
                Step(stage, 5); // .45s arrival.
                Check(sounds == 3 && Has(audioCues[1], BattleVisualCue.Hit), "Confirmed contact dispatches its hit sound once at the same phase as visible impact.");
                Check(Enabled(fx, 0, 0, 5) == 0 && Enabled(fx, 1, 5, 8) == 8, "Projectile retires and8 bounded impact shards illustrate the actual HP loss.");
                Check(Snapshot(state) == actual, "Rendering does not alter actual HP, PP, energy, pending actions, logs or rewards.");
                int presentations = fx.PresentationCount; float clock = stage.EffectClock;
                for (int i = 0; i < 40; i++) stage.Bind(view, null, null, Restore(actual), i % 2, false);
                Check(sounds == 3 && fx.PresentationCount == presentations && stage.EffectClock == clock,
                    "Forty equivalent deserialized polls/viewer changes cannot retrigger sound or restart a visual event.");
                stage.Bind(view, null, null, Restore(initial), 0, false);
                Check(sounds == 3 && stage.EffectClock == clock && fx.Cue(0) == stage.Tracker.Cue(0), "A stale poll cannot rewind FX or its timer.");
                stage.Bind(view, null, null, state, 0, false);
                var transforms = nodes.Select(t => t.localToWorldMatrix).ToArray();
                bool[] visible = filters.Select(f => f.GetComponent<MeshRenderer>().enabled).ToArray();
                var actorNodes=stage.Stage.GetComponentsInChildren<CompanionModelMotion>().SelectMany(m=>m.GetComponentsInChildren<Transform>(true)).ToArray();
                var actorTransforms=actorNodes.Select(t=>t.localToWorldMatrix).ToArray();
                WorldAnimation.Frozen = true; Step(stage, 4);
                Check(actorNodes.Select((t,i)=>t.localToWorldMatrix==actorTransforms[i]).All(x=>x),
                    "Photo freeze holds whole actual fighter roots and every articulated battle joint, rather than snapping them to idle/home.");
                Check(nodes.Select((t, i) => t.localToWorldMatrix == transforms[i]).All(x => x)
                    && filters.Select((f, i) => f.GetComponent<MeshRenderer>().enabled == visible[i]).All(x => x),
                    "Global freeze preserves every pooled particle's actual transform and visibility.");
                WorldAnimation.Frozen = false;
                stage.Bind(view, null, null, state, 0, true);
                Check(Enabled(fx, 0, 0, 5) == 0 && Enabled(fx, 1, 5, 8) == 0 && fx.ActiveCount == 1,
                    "Reduced motion replaces moving attacks/impact with one quiet confirmed support symbol.");
                stage.Bind(view, null, null, state, 0, false);
                Round(state, PetBattleActionKind.Guard, PetBattleActionKind.Heal); stage.Bind(view, null, null, state, 0, false); Step(stage, 5);
                Check(Has(fx.Cue(1), BattleVisualCue.Heal) && Enabled(fx, 1, 22, 4) == 4,
                    "A real, legal restoration spends PP and produces4 visible restoration runes.");
                Round(state, PetBattleActionKind.Focus, PetBattleActionKind.Guard); stage.Bind(view, null, null, state, 0, false); Step(stage, 4);
                Check(Has(fx.Cue(0), BattleVisualCue.Focus) && Enabled(fx, 0, 16, 6) == 6, "Actual spent focus PP creates exactly6 pooled focus motes.");
                Round(state, PetBattleActionKind.Switch, PetBattleActionKind.Guard, 1); stage.Bind(view, null, null, state, 0, false); Step(stage, 4);
                Check(stage.Tracker.Species(0) == "bolt" && Has(fx.Cue(0), BattleVisualCue.Switch) && fx.ActiveCount > 0,
                    "A real switch illustrates the actual replacement species with no fake heal or damage.");
                Check(stage.Stage.GetComponentsInChildren<CompanionModelMotion>().Any(m => m.Style == CompanionRules.Find("bolt").Visual),
                    "Switch FX accompany the real replacement model.");
                state.Teams[1].Fighter.HP = 8; stage.Observe(state);
                Round(state, PetBattleActionKind.QuickStrike, PetBattleActionKind.Guard, 0, false); stage.Bind(view, null, null, state, 0, false); Step(stage, 5);
                Check(Has(fx.Cue(1), BattleVisualCue.Defeat) && Has(fx.Cue(1), BattleVisualCue.Switch) && stage.Tracker.CurrentHP(1) > 0,
                    "Actual knockout/replacement cues do not claim that the newly switched-in pet is defeated.");
                Check(Enabled(fx, 1, 5, 8) == 0 && stage.Tracker.HPBeforeRound(1) == stage.Tracker.CurrentHP(1),
                    "The healthy incoming replacement receives no outgoing pet's impact shards or fabricated HP drain.");
                Step(stage, 30); Check(fx.ActiveCount == 0, "Every animated effect expires; there is no immortal accumulating particle.");
                for (int i = 0; i < 100; i++) stage.Advance(.05f);
                Check(fx.Root.GetComponentsInChildren<Transform>(true).SequenceEqual(identity),
                    "Repeated rendering and species switches never instantiate or reorder the fixed FX pool.");
                Check(filters.Select(f => f.sharedMesh).Distinct().SequenceEqual(owned), "Repeated rendering never replaces shared meshes.");
                clock = stage.EffectClock; stage.Advance(float.NaN); stage.Advance(float.PositiveInfinity); stage.Advance(-1);
                Check(stage.EffectClock == clock, "Invalid frame deltas cannot corrupt the stage clock or pooled transforms.");
                AssertFiniteAndBudget(fx);
                var skipped = Battle("effects-skipped"); stage.Bind(view, null, null, skipped, 0, false);
                Round(skipped, PetBattleActionKind.QuickStrike, PetBattleActionKind.QuickStrike);
                Round(skipped, PetBattleActionKind.QuickStrike, PetBattleActionKind.QuickStrike);
                stage.Bind(view, null, null, skipped, 0, false); Step(stage, 4); fx = stage.Effects;
                Check(!Has(fx.Cue(0), BattleVisualCue.Strike) && Enabled(fx, 0, 0, 5) == 0 && Enabled(fx, 1, 0, 5) == 0,
                    "Skipped rounds retain their actual net HP reaction without inventing unseen projectiles.");
                Step(stage, 5); Check(Enabled(fx, 0, 5, 8) == 8 && Enabled(fx, 1, 5, 8) == 8,
                    "Skipped rounds can still show the confirmed net loss on both actual fighters.");
                var forfeit = Battle("effects-forfeit"); stage.Bind(view, null, null, forfeit, 0, false);
                Check(PetBattleRules.Forfeit(forfeit, 1, forfeit.Round), "Actual healthy forfeit resolves.");
                stage.Bind(view, null, null, forfeit, 0, false); Step(stage, 5);
                Check(stage.Effects.ActiveCount == 0 && !Has(stage.Effects.Cue(1), BattleVisualCue.Defeat),
                    "Healthy forfeits do not fabricate KO dust, damage or attack effects.");
                Mesh[] finalMeshes = stage.Effects.Root.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh).Distinct().ToArray();
                Transform fxRoot = stage.Effects.Root; stage.ReleaseStage();
                Check(stage.Effects == null && !fxRoot && finalMeshes.All(m => !m) && owned.All(m => !m),
                    "Leaving/replacing the battle destroys all owned pools and meshes, including those from earlier battle IDs.");
                stage.ReleaseStage(); Check(stage.Effects == null, "Repeated release is harmless.");
                CheckAudioWithoutPreview(stage);
                CheckResolutionAudio(stage);
                CheckExpandedCueAssets();
                CheckAttackProfiles(stage, view);
                CheckShieldContact(stage, view);
                CheckRestingGrounding(stage, view);
                Debug.Log("NUMERION_BATTLE_EFFECTS_PASSED: " + checks + " checks; actual pending/resolved strike/guard/heal/focus/switch/KO/skipped/forfeit rounds, deduplicated audio hook,52 fixed slots/3 shared meshes, freeze/reduced motion, finite transforms, no extra lights/physics and exact ownership cleanup.");
            }
            finally { WorldAnimation.Frozen = frozen; if (root) Object.DestroyImmediate(root); }
        }
        private static void CheckAudioWithoutPreview(LumenBattlePresentation stage)
        {
            var state = Battle("audio-without-3D"); int calls = 0; BattleVisualCue heard = BattleVisualCue.None;
            void Hear(BattleVisualCue cue, int side) { calls++; heard |= cue; }
            stage.BattleCuePresented += Hear;
            try
            {
                stage.Observe(state, 1, false);
                Round(state, PetBattleActionKind.Strike, PetBattleActionKind.Guard);
                stage.Observe(state, 1, false); stage.Advance(.05f);
                Check(!stage.HasStage && calls == 1 && Has(heard, BattleVisualCue.Guard) && !Has(heard, BattleVisualCue.Strike),
                    "A real compact/mobile battle without a3Dstage still presents only its support audio during anticipation.");
                WorldAnimation.Frozen = true; Step(stage, 10);
                Check(calls == 1 && stage.EffectClock == .05f, "Freezing a non-3D battle also pauses queued release/contact audio.");
                WorldAnimation.Frozen = false; Step(stage, 8);
                Check(calls == 3 && Has(heard, BattleVisualCue.Strike) && Has(heard, BattleVisualCue.Hit) && stage.ViewerSide == 1,
                    "Resuming the compact view dispatches actual release/contact once with the configured viewer side.");
                for (int i = 0; i < 12; i++) { stage.Observe(state, i % 2, false); stage.Advance(.05f); }
                Check(calls == 3, "Repeated compact-view polls cannot replay already dispatched audio.");
                var quiet = Battle("audio-reduced"); stage.Observe(quiet, 0, true);
                Round(quiet, PetBattleActionKind.Strike, PetBattleActionKind.Guard); stage.Observe(quiet, 0, true); stage.Advance(0);
                Check(calls == 5 && stage.EffectClock == 0, "Reduced motion conveys each side's confirmed cue once immediately without waiting on its frozen visual clock.");
                for (int i = 0; i < 12; i++) { stage.Observe(quiet, 0, true); stage.Advance(.05f); }
                Check(calls == 5, "Reduced-motion polling never queues repeated attack or hit sounds.");
                var leave = Battle("audio-leave"); stage.Observe(leave, 0, false);
                Round(leave, PetBattleActionKind.Strike, PetBattleActionKind.Guard); stage.Observe(leave, 0, false);
                stage.ReleaseStage(); Step(stage, 12);
                stage.Observe(leave, 0, false); stage.Advance(0);
                Check(calls == 5, "Leaving cancels unreleased cues; rebinding the same resolved event cannot replay cancelled audio.");
            }
            finally { WorldAnimation.Frozen = false; stage.BattleCuePresented -= Hear; stage.ReleaseStage(); }
        }

        private static void CheckResolutionAudio(LumenBattlePresentation stage)
        {
            int finishes = 0, defeats = 0, finishSide = -1;
            void Hear(BattleVisualCue cue, int side)
            {
                if (Has(cue, BattleVisualCue.Defeat)) defeats++;
                if (Has(cue, BattleVisualCue.Finish)) { finishes++; finishSide = side; }
            }
            stage.BattleCuePresented += Hear;
            try
            {
                var match = PetBattleRules.Create("audio-knockout", new[] { "ember" }, new[] { "bolt" }, 17);
                match.Teams[1].Fighter.HP = 8;
                stage.Observe(match, 1, false);
                Round(match, PetBattleActionKind.QuickStrike, PetBattleActionKind.Guard, rightCorrect: false);
                Check(match.Complete && match.Winner == 0, "Knockout fixture uses actual final damage.");
                stage.Observe(match, 1, false);
                Step(stage, 4);
                Check(defeats == 0 && finishes == 0, "Defeat and result never sound before contact.");
                Step(stage, 5);
                Check(defeats == 1 && finishes == 0, "Knockout sounds once at the real contact phase.");
                Step(stage, 10);
                Check(finishes == 1 && finishSide == 1, "The result sounds once at recovery for the viewer.");
                for (int i = 0; i < 5; i++) { stage.Observe(match, 0, false); Step(stage, 3); }
                Check(finishes == 1 && defeats == 1, "Repeated finished snapshots do not replay the knockout or result.");

                var forfeit = Battle("audio-forfeit-reduced");
                stage.Observe(forfeit, 0, true);
                Check(PetBattleRules.Forfeit(forfeit, 1, forfeit.Round), "Actual healthy forfeit resolves.");
                stage.Observe(forfeit, 0, true); stage.Advance(0);
                Check(finishes == 2 && finishSide == 0 && defeats == 1, "Reduced motion presents one immediate result and no fabricated knockout.");
            }
            finally { stage.BattleCuePresented -= Hear; stage.ReleaseStage(); }
        }

        private static void CheckExpandedCueAssets()
        {
            var names = new[] { "pulse", "orbit", "block", "break", "focus", "switch", "defeat", "finish" };
            foreach (string name in names)
            {
                var clip = Resources.Load<AudioClip>("Audio/battle-" + name);
                Check(clip && clip.channels == 1 && clip.frequency == 44100 && clip.length >= .28f && clip.length < 1,
                    "New battle cue is a bounded, pannable mono clip: " + name);
                clip.LoadAudioData();
                var samples = new float[clip.samples];
                Check(clip.GetData(samples, 0), "New battle cue exposes imported PCM: " + name);
                float peak = 0;
                double mean = 0;
                foreach (float sample in samples) { peak = Mathf.Max(peak, Mathf.Abs(sample)); mean += sample; }
                Check(float.IsFinite(peak) && peak > .3f && peak <= .6f && Math.Abs(mean / samples.Length) < .002
                    && Mathf.Abs(samples[0]) < .001f && Mathf.Abs(samples[samples.Length - 1]) < .001f,
                    "New battle cue has useful headroom and silent edges: " + name);
            }
        }

        private static void CheckAttackProfiles(LumenBattlePresentation stage, RawImage view)
        {
            float cinderHeight = 0, pulseHeight = 0, orbitHeight = 0;
            foreach (var species in CompanionRules.Species)
            {
                string opponent = species.Id == "bolt" ? "ember" : "bolt";
                var state = PetBattleRules.Create("actual-attack-profile-" + species.Id, new[] { species.Id }, new[] { opponent }, 17);
                stage.Bind(view, null, null, state, 0, false);
                var fx = stage.Effects; var nodes = fx.Root.GetComponentsInChildren<Transform>(true);
                var meshes = fx.Root.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh).Distinct().ToArray();
                Round(state, PetBattleActionKind.Strike, PetBattleActionKind.Guard); stage.Bind(view, null, null, state, 0, false); Step(stage, 5);
                var lead = fx.Root.GetComponentsInChildren<MeshRenderer>(true).Single(r => r.name == "Battle FX side 0 / 0");
                Check(lead.enabled && fx.AttackStyle(0) == LumenBattleEffects.AttackStyleFor(species.Id), "A real resolved signature uses the actual species' attack profile: " + species.Id);
                var actualMotion=stage.Stage.GetComponentsInChildren<CompanionModelMotion>().Single(m=>m.Style==species.Visual);
                Check(actualMotion.BattleSwing>0&&actualMotion.BattleRecoil==0,"The actual signature profile also drives that real species' retained body/limb/head release, not only detached particles: "+species.Id);
                Check(lead.GetComponent<MeshFilter>().sharedMesh.name.Contains(species.BattleAffinity == 2 ? "ring" : "crystal"),
                    "Spatial signatures use outlined orbit geometry while count/algebra use their bounded shard/pulse geometry: " + species.Id);
                if (species.Id == "ember") cinderHeight = lead.transform.localPosition.y;
                if (species.Id == "bolt") pulseHeight = lead.transform.localPosition.y;
                if (species.Id == "astra") orbitHeight = lead.transform.localPosition.y;
                AssertFiniteAndBudget(fx);
                for (int i = 0; i < 12; i++) stage.Bind(view, null, null, Restore(Snapshot(state)), 0, false);
                Check(fx.Root.GetComponentsInChildren<Transform>(true).SequenceEqual(nodes)
                    && fx.Root.GetComponentsInChildren<MeshFilter>(true).All(f => meshes.Contains(f.sharedMesh)),
                    "Species profiles retain exactly the original pool and its three meshes during duplicate polls: " + species.Id);
            }
            Check(Mathf.Abs(cinderHeight - pulseHeight) > .05f && Mathf.Abs(orbitHeight - pulseHeight) > .05f && Mathf.Abs(cinderHeight - orbitHeight) > .05f,
                "Actual rendered lead transforms distinguish a lobbed cinder, measured algebraic pulse and spatial orbit at the same real-round phase.");
            stage.ReleaseStage();
        }
        private static void CheckShieldContact(LumenBattlePresentation stage, RawImage view)
        {
            var result = new GameObject("Actual guard result", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            result.transform.SetParent(view.transform, false);
            var block = Battle("actual-shield-full-block"); stage.Bind(view, null, result, block, 0, false);
            Round(block, PetBattleActionKind.QuickStrike, PetBattleActionKind.Guard); stage.Bind(view, null, result, block, 0, false); Step(stage, 4);
            var fx = stage.Effects;
            var ring = fx.Root.GetComponentsInChildren<MeshRenderer>(true).Single(r => r.name == "Battle FX side 1 / 13");
            Check(result.text == "", "A block label cannot reveal the result before visual contact.");
            float readyWidth = ring.transform.localScale.x; Step(stage, 6);
            Check(Has(fx.Cue(1), BattleVisualCue.ShieldBlock) && !Has(fx.Cue(1), BattleVisualCue.ShieldBreak) && !Has(fx.Cue(1), BattleVisualCue.Hit)
                && stage.Tracker.HPDelta(1) == 0 && Enabled(fx, 1, 5, 8) == 0,
                "A real guard fully blocking a real quick strike emits a block cue with no invented damage, impact shards or pierced shield.");
            Check(ring.enabled && ring.transform.localScale.x < readyWidth, "The actual intact shield visibly compresses at confirmed contact instead of breaking.");
            var palette = new MaterialPropertyBlock(); ring.GetPropertyBlock(palette);
            Color shieldColor = palette.GetColor("_BaseColor");
            Check(result.text == "BLOK" && result.color.b > result.color.r && shieldColor.b > shieldColor.r,
                "Full guard uses a visible block label and matching blue shield, without a fake HP number.");
            Check(Enabled(fx,1,16,6)==3,"A confirmed complete block deflects exactly three reused contact motes, without damage shards or extra pooled objects.");
            var pierced = Battle("actual-shield-pierced"); stage.Bind(view, null, null, pierced, 0, false);
            Round(pierced, PetBattleActionKind.Strike, PetBattleActionKind.Guard); stage.Bind(view, null, null, pierced, 0, false); Step(stage, 9); fx = stage.Effects;
            Check(Has(fx.Cue(1), BattleVisualCue.ShieldBreak) && !Has(fx.Cue(1), BattleVisualCue.ShieldBlock) && stage.Tracker.HPDelta(1) < 0,
                "A real signature piercing a guard is distinguished only by its confirmed remaining HP loss.");
            Step(stage, 7);
            Check(Enabled(fx, 1, 13, 3) == 0, "A truly pierced shield has retired its three opening rings instead of displaying an intact shell after impact.");
            stage.ReleaseStage();
            Object.DestroyImmediate(result.gameObject);
        }

        private static int Enabled(LumenBattleEffects fx, int side, int offset, int count)
        {
            int visible = 0;
            for (int i = offset; i < offset + count; i++)
                if (fx.Root.GetComponentsInChildren<MeshRenderer>(true).Single(r => r.name == "Battle FX side " + side + " / " + i).enabled) visible++;
            return visible;
        }
        private static void CheckRestingGrounding(LumenBattlePresentation stage, RawImage view)
        {
            foreach (var species in CompanionRules.Species)
            {
                string opponent = species.Id == "astra" ? "ember" : "astra";
                var state = PetBattleRules.Create("resting-contact-" + species.Id, new[] { species.Id }, new[] { opponent }, 17);
                for (int viewer = 0; viewer < 2; viewer++)
                {
                    stage.Bind(view, null, null, state, viewer, true);
                    var actual = stage.Stage.GetComponentsInChildren<CompanionModelMotion>().Single(m => m.Style == species.Visual);
                    var renderers = actual.GetComponentsInChildren<MeshRenderer>();
                    float minimum = renderers.Min(r => r.bounds.min.y) - stage.Stage.transform.position.y;
                    float expected = LumenBattlePresentation.RestGroundY + (species.Visual == 8 ? .16f : 0);
                    Check(Mathf.Abs(minimum - expected) <= .006f,
                        "Actual resting feet/body meet the contact plane for" + species.Id + "/viewer" + viewer + "/minY=" + minimum
                        + "; only flying Prizma keeps an intentional16cm hover.");
                    Check(actual.transform.localPosition.y > 0 && float.IsFinite(actual.transform.localPosition.y), "Measured resting actor height is finite and positive: " + species.Id);
                    foreach (var renderer in renderers)
                        Check(float.IsFinite(renderer.bounds.center.x + renderer.bounds.center.y + renderer.bounds.center.z + renderer.bounds.size.sqrMagnitude)
                            && renderer.bounds.size.sqrMagnitude > 0, "Every actual grounded resting model bounds remains finite and nonempty: " + species.Id);
                    Bounds wholeModel = renderers[0].bounds;
                    foreach (var renderer in renderers) wholeModel.Encapsulate(renderer.bounds);
                    foreach (Vector2 dimensions in new[] { new Vector2(480, 164), new Vector2(768, 256), new Vector2(900, 164) })
                    {
                        view.rectTransform.sizeDelta = dimensions; stage.RefreshTarget();
                        for (int corner = 0; corner < 8; corner++)
                        {
                            Vector3 point = wholeModel.center + Vector3.Scale(wholeModel.extents,
                                new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                            Vector3 projected = stage.PreviewCamera.WorldToViewportPoint(point);
                            Check(projected.x >= .025f && projected.x <= .975f && projected.y >= .025f && projected.y <= .975f
                                && projected.z >= stage.PreviewCamera.nearClipPlane && projected.z <= stage.PreviewCamera.farClipPlane,
                                "The entire real" + species.Id + " resting silhouette, including antlers/wings/ears, fits the actual camera at" + dimensions + "/viewer" + viewer + ":" + projected);
                        }
                    }
                    view.rectTransform.sizeDelta = new Vector2(768, 256); stage.RefreshTarget();
                    Vector3 screen = stage.PreviewCamera.WorldToViewportPoint(actual.transform.position);
                    Check(viewer == 0 ? screen.x < .5f : screen.x > .5f, "Ground-height correction preserves canonical owner/opponent screen halves: " + species.Id);
                    Vector3 position = actual.transform.localPosition; stage.Bind(view, null, null, state, viewer, true);
                    Check(actual.transform.localPosition == position, "Duplicate same-species binds retain the cached resting height: " + species.Id);
                }
            }
            stage.ReleaseStage();
        }
        private static void AssertFiniteAndBudget(LumenBattleEffects fx)
        {
            int activeVertices = 0;
            foreach (var renderer in fx.Root.GetComponentsInChildren<MeshRenderer>(true))
            {
                Transform t = renderer.transform; Vector3 p = t.localPosition, s = t.localScale;
                Check(float.IsFinite(p.x + p.y + p.z + s.x + s.y + s.z) && p.magnitude < 6 && s.x >= 0 && s.y >= 0 && s.z >= 0,
                    "Actual particle transform remains finite, bounded and nonnegative: " + t.name);
                if (renderer.enabled) activeVertices += renderer.GetComponent<MeshFilter>().sharedMesh.vertexCount;
            }
            Check(fx.ActiveCount <= LumenBattleEffects.MaximumRenderers && activeVertices < 4500, "Visible geometry remains within the fixed mobile FX budget.");
        }
        private static PetBattleState Battle(string id) => PetBattleRules.Create(id, new[] { "ember", "bolt" }, new[] { "astra", "zlomko" }, 17);
        private static PetBattleCommand Command(PetBattleState state, int side, PetBattleActionKind kind, int slot = 0, bool correct = true)
            => new PetBattleCommand { Kind = kind, Correct = correct, TargetSlot = slot, Topic = -1, ActionId = PetBattleRules.ActionId(state, side) };
        private static void Round(PetBattleState state, PetBattleActionKind left, PetBattleActionKind right, int slot = 0, bool rightCorrect = true)
        {
            int round = state.Round;
            Check(PetBattleRules.Submit(state, 0, round, Command(state, 0, left, slot)).Accepted, "Actual first action accepted: " + left);
            Check(PetBattleRules.Submit(state, 1, round, Command(state, 1, right, 0, rightCorrect)).RoundResolved, "Actual second action resolves: " + right);
        }
        private static void Step(LumenBattlePresentation stage, int frames) { for (int i = 0; i < frames; i++) stage.Advance(.05f); }
        private static bool Has(BattleVisualCue actual, BattleVisualCue cue) => (actual & cue) != 0;
        private static string Snapshot(PetBattleState state) { try { return JsonUtility.ToJson(state); } finally { SaveNormalization.NormalizeBattleState(state); } }
        private static PetBattleState Restore(string value) => SaveNormalization.NormalizeBattleState(JsonUtility.FromJson<PetBattleState>(value));
        private static void Check(bool value, string reason) { checks++; if (!value) throw new InvalidOperationException("Battle FX validation: " + reason); }
    }
}
#endif
