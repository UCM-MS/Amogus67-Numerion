using System;
using System.Reflection;
using Lumen.Runtime;
using Lumen.World;
using UnityEngine;

namespace Lumen.Editor
{
    public static class PulseArenaGameplayValidation
    {
        public static void Run()
        {
            const BindingFlags methods = BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic;
            Type type = typeof(LumenGame);
            var hit = type.GetMethod("PulseBodyHit", methods);
            Vector3 feet = new Vector3(0, 0, 9);
            var onTarget = new Ray(Vector3.up * 1.1f, Vector3.forward);
            var misses = new Ray(new Vector3(1, 1.1f, 0), Vector3.forward);
            var shot = new object[] { onTarget, feet, 38f, 0f };
            Require((bool)hit.Invoke(null, shot) && (float)shot[3] > 8f && (float)shot[3] < 9f,
                "chest ray enters a bot before its centre");
            Require(!(bool)hit.Invoke(null, new object[] { misses, feet, 38f, 0f })
                && !(bool)hit.Invoke(null, new object[] { onTarget, feet, 7f, 0f }),
                "misses and nearer cover do not tag the bot");

            var fixture = new GameObject("Pulse gameplay validation");
            fixture.SetActive(false);
            try
            {
                var game = fixture.AddComponent<LumenGame>();
                var stage = AcademyWorld.BuildPulseArena(fixture.transform);
                ValidateContactTracing(stage);
                ValidateConfirmedContactSource(type, methods, stage.Center);
                type.GetField("pulseStage", methods).SetValue(game, stage);
                type.GetMethod("PreparePulsePaths", methods).Invoke(game, null);
                var choose = type.GetMethod("FindPulseWaypoint", methods);
                Vector3 start = stage.Center + Vector3.back * 4;
                Vector3 end = stage.Center + Vector3.forward * 5;
                var detour = (Vector3)choose.Invoke(game, new object[] { start, end });
                Require(stage.BlocksWalk(start, end) && (detour - start).sqrMagnitude > 1f
                    && !stage.BlocksWalk(start, detour), "bot chooses a reachable detour when a cover box separates it from the target");
                Require((Vector3)choose.Invoke(game, new object[] { start, start + Vector3.back * 3 }) == start + Vector3.back * 3,
                    "clear lanes take the direct route");

                type.GetField("headless", methods).SetValue(game, true);
                type.GetProperty("Save").SetValue(game, new GameSave());
                var player = new GameObject("Test explorer");
                player.transform.SetParent(fixture.transform, false);
                var body = player.AddComponent<CharacterController>();
                var avatar = AvatarFactory.Create("Test explorer");
                avatar.transform.SetParent(player.transform, false);
                type.GetField("offline", methods).SetValue(game, player);
                type.GetField("offlineController", methods).SetValue(game, body);
                type.GetField("offlineAvatar", methods).SetValue(game, avatar);
                type.GetMethod("BuildPulseFighters", methods).Invoke(game, null);

                var fighters = (Array)type.GetField("pulseFighters", methods).GetValue(game);
                object first = fighters.GetValue(0), rival = fighters.GetValue(1);
                var fighterType = first.GetType();
                var rivalActor = (Transform)fighterType.GetField("Actor").GetValue(rival);
                var fire = type.GetMethod("FirePulse", methods);
                var place = type.GetMethod("PlacePulseFighter", methods);
                var clock = type.GetField("pulseClock", methods);
                var shield = fighterType.GetField("Shield");
                clock.SetValue(game, 10f);
                foreach (var fighter in fighters) place.Invoke(game, new[] { fighter });
                var spawnHalo = (MeshRenderer)fighterType.GetField("SpawnHalo").GetValue(rival);
                var halo = type.GetMethod("ShowPulseSpawnHalo", methods);
                Require(spawnHalo.enabled && !spawnHalo.GetComponent<Collider>(),
                    "respawn advertises temporary protection without changing the hitbox");
                halo.Invoke(null, new object[] { spawnHalo, .15f, true });
                Require(spawnHalo.transform.localRotation == Quaternion.identity && spawnHalo.transform.localScale == Vector3.one,
                    "reduced motion holds the protective bands still");
                halo.Invoke(null, new object[] { spawnHalo, 0f, false });
                Require(!spawnHalo.enabled, "the visible protection ends with the simulation timer");
                player.transform.SetPositionAndRotation(start, Quaternion.identity);
                rivalActor.position = end;
                clock.SetValue(game, 12f);
                fire.Invoke(game, new[] { first, (object)new Ray(start + Vector3.up * 1.1f, Vector3.forward) });
                Require((int)shield.GetValue(rival) == 3, "cover blocks real pulse damage");
                var spark = stage.Root.transform.Find("Pulse contact 1").GetComponent<MeshRenderer>();
                Require(spark.enabled && spark.sharedMaterial.name.EndsWith("Surface") &&
                    Mathf.Abs(spark.transform.position.z - (stage.Center.z - 1.15f)) < .07f,
                    "a blocked shot puts a neutral spark on its physical cover");

                rivalActor.position = start + Vector3.forward * 2;
                for (int i = 0; i < 3; i++)
                {
                    clock.SetValue(game, 13f + i);
                    fire.Invoke(game, new[] { first, (object)new Ray(start + Vector3.up * 1.1f, Vector3.forward) });
                }
                var rivalBody = (CharacterController)fighterType.GetField("Body").GetValue(rival);
                Require(game.PulseArenaPlayerScore == 1 && (int)shield.GetValue(rival) == 0 && !rivalBody.enabled,
                    "three hits score once and leave no invisible body collider");
                Require(stage.Root.transform.Find("Pulse contact 2").GetComponent<MeshRenderer>().sharedMaterial.name.EndsWith("Shield") &&
                    stage.Root.transform.Find("Pulse contact 4").GetComponent<MeshRenderer>().sharedMaterial.name.EndsWith("Break"),
                    "a confirmed shield impact and a scored break get distinct effects");
                place.Invoke(game, new[] { rival });
                Require((int)shield.GetValue(rival) == 3 && rivalBody.enabled && game.PulseArenaPlayerScore == 1,
                    "respawn restores shield and collision while preserving the score");

                var weapon = fighterType.GetField("Weapon");
                weapon.SetValue(first, 1);
                place.Invoke(game, new[] { first });
                Require(game.PulseArenaCharge == 8, "Ozvena holds eight charges");
                weapon.SetValue(first, 2);
                place.Invoke(game, new[] { first });
                Require(game.PulseArenaCharge == 3, "Prizma holds three charges");
                player.transform.SetPositionAndRotation(start, Quaternion.identity);
                rivalActor.position = start + Vector3.forward * 2;
                clock.SetValue(game, 18f);
                fire.Invoke(game, new[] { first, (object)new Ray(start + Vector3.up * 1.1f, Vector3.forward) });
                Require((int)shield.GetValue(rival) == 1 && game.PulseArenaCharge == 2, "Prizma deals two shield damage");
                clock.SetValue(game, 18.2f);
                fire.Invoke(game, new[] { first, (object)new Ray(start + Vector3.up * 1.1f, Vector3.forward) });
                Require((int)shield.GetValue(rival) == 1 && game.PulseArenaCharge == 2, "Prizma cannot fire before its cadence gate");
                game.SelectPulseArenaBotDifficulty(2);
                Require(game.PulseArenaBotDifficulty == 2, "Veterán difficulty is selectable");
                var cover = type.GetMethod("TryPulseCover", methods);
                var search = new object[] { start, end + Vector3.up * 1.16f, Vector3.zero };
                Require((bool)cover.Invoke(game, search) && (Vector3)search[2] == start,
                    "a reloading bot keeps its position when the central wall already covers it");
                weapon.SetValue(first, 3);
                place.Invoke(game, new[] { first });
                Require(game.PulseArenaCharge == 6, "Vektor loads six charges");
                weapon.SetValue(first, 4);
                place.Invoke(game, new[] { first });
                place.Invoke(game, new[] { rival });
                Require(game.PulseArenaCharge == 4, "Kvazar loads four charges");
                player.transform.SetPositionAndRotation(start, Quaternion.identity);
                rivalActor.position = start + Vector3.forward * 2;
                clock.SetValue(game, 20f);
                fire.Invoke(game, new[] { first, (object)new Ray(start + Vector3.up * 1.1f, Vector3.forward) });
                Require((int)shield.GetValue(rival) == 1 && game.PulseArenaCharge == 3,
                    "Kvazar deals two shield damage at close range");
                var aim = type.GetMethod("PulseAimRay", methods);
                var firstPerson = (Ray)aim.Invoke(game, null);
                game.TogglePulseArenaView();
                var shoulder = (Ray)aim.Invoke(game, null);
                Require(!game.PulseArenaFirstPerson && firstPerson.origin == shoulder.origin && firstPerson.direction == shoulder.direction,
                    "both cameras use identical ballistic origin and direction");
                ValidateSoloTeamRules(game, type, methods, fighters, first, rival, place, clock, shield);
                ValidateOnlineMotion(type.Assembly);
                Debug.Log("NUMERION_PULSE_GAMEPLAY_PASSED: physical impacts, confirmed direction, cover, bot difficulty, hit and respawn, five loadouts, solo team rounds and shared camera aim.");
            }
            finally { UnityEngine.Object.DestroyImmediate(fixture); }
        }

        private static void ValidateContactTracing(PulseArenaStage stage)
        {
            Vector3 lane = stage.Center + new Vector3(0, 1.3f, -4f);
            Require(stage.TryPulseSurface(new Ray(lane, Vector3.forward), 30, out float surface, out Vector3 normal) &&
                Mathf.Abs(surface - 2.85f) < .01f && normal == Vector3.back,
                "the nearer face of the central cover owns the spark");
            Require(stage.TryPulseSurface(new Ray(lane, Vector3.back), 40, out surface, out normal) &&
                Mathf.Abs(surface - 14f) < .01f && normal == Vector3.forward,
                "the safety wall clips the back lane");
            Require(stage.TryPulseSurface(new Ray(lane, Vector3.down), 6, out surface, out normal) &&
                Mathf.Abs(surface - 1.3f) < .01f && normal == Vector3.up,
                "the floor gets a surface-facing pulse contact");
            Require(!stage.TryPulseSurface(new Ray(lane + Vector3.up * 4, Vector3.back), 40, out _, out _),
                "a high shot clears the visual safety wall without a fake contact");
        }

        private static void ValidateConfirmedContactSource(Type gameType, BindingFlags methods, Vector3 center)
        {
            var find = gameType.GetMethod("GetConfirmedPulseSource", methods);
            var target = new OnlineArenaPlayer { x = center.x, y = center.y, z = center.z, taggedAt = 2400, team = 0 };
            var source = new OnlineArenaPlayer { shotAt = 2400, hitAt = 2400, impactX = center.x,
                impactY = center.y + 1.2f, impactZ = center.z - .2f, team = 1 };
            var differentTarget = new OnlineArenaPlayer { shotAt = 2400, hitAt = 2400, impactX = center.x + 4,
                impactY = center.y + 1.2f, impactZ = center.z, team = 1 };
            var match = new OnlineArenaMatch { mode = 1, players = new[] { target, source, differentTarget } };
            object[] args = { match, target };
            Require(find.Invoke(null, args) == source, "matching timestamps and a nearby authoritative impact identify one source");
            differentTarget.impactX = center.x;
            Require(find.Invoke(null, args) == null, "same-frame ambiguous hits do not give a misleading direction");
            differentTarget.team = 0;
            Require(find.Invoke(null, args) == source, "teammate packets cannot impersonate the confirmed source");
            source.shotAt++;
            Require(find.Invoke(null, args) == null, "a newer shot cannot lend its impact to an older confirmed hit");
        }

        private static void ValidateSoloTeamRules(LumenGame game, Type gameType, BindingFlags flags, Array fighters,
            object first, object rival, MethodInfo place, FieldInfo clock, FieldInfo shield)
        {
            var roundsType = gameType.Assembly.GetType("Lumen.Runtime.PulseTeamRounds", true);
            object rounds = Activator.CreateInstance(roundsType, true);
            var update = roundsType.GetMethod("Update");
            string Advance(float now, int blue, int amber, int blueShield = 6, int amberShield = 6) =>
                update.Invoke(rounds, new object[] { now, blue, amber, blueShield, amberShield }).ToString();
            Require(Advance(-.1f, 2, 2) == "None" && Advance(0, 2, 2) == "Started",
                "the countdown precedes the live round");
            Require(Advance(59.9f, 2, 1) == "None" && Advance(60, 2, 1, 2, 3) == "Scored"
                && (int)roundsType.GetProperty("BlueScore").GetValue(rounds) == 1,
                "time-out rewards the team with more living fighters before comparing remaining shields");
            Require(Advance(62.9f, 2, 1) == "None" && Advance(63, 2, 1) == "NextRound"
                && Advance(65.4f, 2, 2) == "None" && Advance(65.5f, 2, 2) == "Started",
                "each new round has a distinct intermission and countdown");
            Require(Advance(125.5f, 2, 2, 4, 4) == "Scored"
                && (int)roundsType.GetProperty("RoundWinner").GetValue(rounds) == -1,
                "an equal time-out is a draw without an extra point");

            rounds = Activator.CreateInstance(roundsType, true);
            gameType.GetField("pulseSoloRounds", flags).SetValue(game, rounds);
            int online = game.PulseArenaMode;
            game.SelectPulseArenaSoloMode(1);
            Require(game.PulseArenaSoloMode == 1 && game.PulseArenaMode == online,
                "solo settings do not change the online room mode");
            clock.SetValue(game, 0f);
            foreach (var fighter in fighters) place.Invoke(game, new[] { fighter });
            clock.SetValue(game, 3f);
            Require(Advance(0, 2, 2) == "Started", "the injected team round is live");
            object ally = fighters.GetValue(2), otherRival = fighters.GetValue(3);
            var hit = gameType.GetMethod("ApplyPulseHit", flags);
            hit.Invoke(game, new[] { first, ally });
            Require((int)shield.GetValue(ally) == 3, "an ally can block a shot without taking damage");
            shield.SetValue(rival, 1);
            hit.Invoke(game, new[] { first, rival });
            var fighterType = first.GetType();
            Require((bool)fighterType.GetField("Eliminated").GetValue(rival)
                && (float)fighterType.GetField("RecoverAt").GetValue(rival) == 0 && game.PulseArenaTeamScore == 0,
                "one elimination does not end the round or schedule an instant respawn");
            shield.SetValue(otherRival, 1);
            hit.Invoke(game, new[] { first, otherRival });
            Require(game.PulseArenaTeamMode && game.PulseArenaTeamScore == 1 && game.PulseArenaOpponentTeamScore == 0,
                "eliminating both rivals scores one round for the team");
            var tick = gameType.GetMethod("UpdateSoloPulseRounds", flags);
            clock.SetValue(game, 6f);
            tick.Invoke(game, null);
            Require((int)shield.GetValue(rival) == 3 && !(bool)fighterType.GetField("Eliminated").GetValue(rival),
                "round reset returns eliminated teammates and restores shields");

            for (int win = 2; win <= 4; win++)
            {
                float started = 8.5f + (win - 2) * 7.5f;
                Require(Advance(started, 2, 2) == "Started", "round begins after its countdown");
                Require(Advance(started + 2, 2, 0) == (win == 4 ? "Finished" : "Scored"),
                    "the fourth earned round finishes the match");
                if (win < 4) Require(Advance(started + 5, 2, 0) == "NextRound", "intermission concludes");
            }
            Require((int)roundsType.GetProperty("Winner").GetValue(rounds) == 0 && game.PulseArenaTeamScore == 4,
                "the final match winner and score agree");
        }

        private static void ValidateOnlineMotion(Assembly runtime)
        {
            var type = runtime.GetType("Lumen.Runtime.OnlineMotionTrack", true);
            object track = Activator.CreateInstance(type, new object[] { 8f, 7f, 100 });
            var receive = type.GetMethod("Receive");
            var sample = type.GetMethod("Sample");
            bool Push(long at, float x, int spawn = 0) => (bool)receive.Invoke(track,
                new object[] { Vector3.right * x, Quaternion.identity, at, spawn });
            float Draw(long now)
            {
                var args = new object[] { now, 1f / 60, Vector3.zero, Quaternion.identity };
                sample.Invoke(track, args);
                return ((Vector3)args[2]).x;
            }
            Require(Push(1000, 0) && !Push(1090, .54f) && !Push(1210, 1.26f)
                && !Push(1190, -5) && !Push(1300, 1.80f), "motion accepts jittered ordered snapshots without rewinding to stale packets");
            float previous = Draw(1130);
            for (long now = 1146; now <= 1520; now += 16)
            {
                float next = Draw(now);
                Require(next >= previous && next <= 2.61f, "60 Hz motion should advance between packets with bounded prediction");
                previous = next;
            }
            Require(previous > 1.8f && Push(1570, -5, 1) && Draw(1586) == -5,
                "prediction bridges a gap and authoritative respawn snaps");

            track = Activator.CreateInstance(type, new object[] { 8f, 7f, 100 });
            int[] spacing = { 90, 180, 130, 210, 105, 85, 160 };
            int[] transit = { 54, 85, 120, 75, 55, 106, 69 };
            const float speed = 6f;
            long sentAt = 2000;
            int packets = 0, frames = 0;
            float totalLag = 0, lastDrawn = 0;
            for (int frame = 0; frame <= 360; frame++)
            {
                long now = 2000 + frame * 1000 / 60;
                while (sentAt + transit[packets % transit.Length] <= now)
                {
                    Push(sentAt, (sentAt - 2000) * (speed / 1000));
                    sentAt += spacing[packets++ % spacing.Length];
                }
                float drawn = Draw(now);
                if (frame > 60)
                {
                    float step = drawn - lastDrawn;
                    Require(step > .005f && step < .16f, "late packets must not hard-stop or skip the rendered racer");
                    totalLag += (now - 2000) - drawn * 1000 / speed;
                    frames++;
                }
                lastDrawn = drawn;
            }
            Require(totalLag / frames < 153f, "playback must stay closer to server time under mixed network delays");
        }

        private static void Require(bool condition, string scenario)
        {
            if (!condition) throw new InvalidOperationException("Pulse arena gameplay validation failed: " + scenario);
        }
    }
}
