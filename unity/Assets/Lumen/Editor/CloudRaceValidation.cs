#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using Lumen.Networking;
using Lumen.Runtime;
using Lumen.World;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Editor
{
    public static class CloudRaceValidation
    {
        public static void Run()
        {
            RacePursuitValidation.Run();
            RaceSceneryValidation.Run();
            var fixture = new GameObject("Cloud Circuit regression");
            int checks = 0;
            void Require(bool condition, string why)
            {
                checks++;
                if (!condition) throw new InvalidOperationException("Cloud Circuit: " + why);
            }
            try
            {
                CloudRaceStage stage = AcademyWorld.BuildCloudRace(fixture.transform);
                var gate0 = CloudRaceCourse.Gates[0];
                var runner = new GameObject("Kart collision capsule"); runner.transform.SetParent(fixture.transform, false);
                runner.transform.position = gate0.Position + gate0.Forward * .75f + Vector3.up * .12f;
                var controller = runner.AddComponent<CharacterController>(); ExplorerPhysics.Configure(controller);
                string[] silhouette = { "Medené krídlo rear wing", "Poryv open frame", "Hrom armoured tub", "Blesk teardrop shell" };
                Require(KartCatalog.Count == silhouette.Length && KartCatalog.Get(-1).Index == 0 && KartCatalog.Get(KartCatalog.Count).Index == 0,
                    "the selection needs four valid entries and a safe fallback");
                Require(Enumerable.Range(0, KartCatalog.Count).Select(index => KartCatalog.Get(index).Name).Distinct().Count() == KartCatalog.Count,
                    "each kart must have a unique display name");
                for (int index = 0; index < KartCatalog.Count; index++)
                {
                    KartSpec spec = KartCatalog.Get(index);
                    Require(spec.Index == index && spec.BoostSpeed > spec.TopSpeed && spec.TopSpeed > spec.OffRoadSpeed
                        && spec.BoostDuration > 0 && spec.AccelerationScale > 0 && spec.SteeringScale > 0 && spec.DriftScale > 0,
                        spec.Name + " needs a valid drive profile");
                    var charge = new RaceDriftCharge();
                    foreach (float tick in new[] { 1f / 30, 1f / 60 })
                    {
                        float duration = .47f * spec.DriftScale;
                        int driftTicks = Mathf.CeilToInt(duration / tick);
                        charge.Begin(-.7f, duration);
                        for (int step = 1; step < driftTicks; step++)
                            Require(!charge.Advance(-.7f, tick, true, false), "a drift boosted before the turn ended");
                        Require(charge.Progress == 1 && charge.Advance(-.7f, tick, true, true)
                            && charge.Progress == 0 && !charge.Advance(-.7f, tick, true, true),
                            spec.Name + " needs one turbo from a complete clean drift");
                    }
                    Transform kart = AcademyWorld.BuildCloudKart(runner.transform, index);
                    var renderers = kart.GetComponentsInChildren<Renderer>();
                    Require(kart.Find(silhouette[index]) && renderers.Length >= 12
                        && renderers.Count(renderer => renderer.name == "Kart rubber tyre") == 4
                        && kart.GetComponentsInChildren<Collider>(true).Length == 0,
                        spec.Name + " needs a distinct silhouette, four tyres and no collision of its own");
                    var wake = kart.Find("Turbo wake");
                    var drift = kart.Find("Drift sparks");
                    Require(wake && drift && !wake.gameObject.activeSelf && !drift.gameObject.activeSelf,
                        spec.Name + " needs inactive, directly addressable effects");
                    kart.gameObject.SetActive(false);
                }
                Require(KartCatalog.Get(1).SteeringScale > KartCatalog.Get(0).SteeringScale
                    && KartCatalog.Get(2).TopSpeed > KartCatalog.Get(0).TopSpeed
                    && KartCatalog.Get(3).BoostDuration > KartCatalog.Get(0).BoostDuration,
                    "the lighter, heavier and electric karts need their advertised strengths");
                var brokenCharge = new RaceDriftCharge();
                brokenCharge.Begin(.7f, .47f);
                Require(!brokenCharge.Advance(.7f, .15f, true, true) && brokenCharge.Progress == 0,
                    "an incomplete drift must not release turbo");
                foreach (float interruptedSteering in new[] { -.7f, 0f, .7f })
                {
                    brokenCharge.Begin(.7f, .47f);
                    brokenCharge.Advance(.7f, .36f, true, false);
                    Require(!brokenCharge.Advance(interruptedSteering, .02f, interruptedSteering != .7f, false)
                        && brokenCharge.Progress == 0 && !brokenCharge.Advance(.7f, .12f, true, true),
                        "a reversed, straightened or disrupted drift must lose stored charge");
                }
                Physics.SyncTransforms();
                foreach (CloudRaceCourse.Mark mark in CloudRaceCourse.Line)
                {
                    Require(CloudRaceCourse.OnRoad(mark.Position), "a center line sample was treated as grass");
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 edge = mark.Position + mark.Right * side * (CloudRaceCourse.RoadHalfWidth + .35f);
                        Require(Physics.Raycast(edge + Vector3.up, Vector3.down, out var ground, 2, ~0, QueryTriggerInteraction.Ignore)
                            && ground.collider.transform.IsChildOf(stage.Root.transform), "a road edge lacks forgiving island floor");
                    }
                }
                Require(!CloudRaceCourse.OnRoad(CloudRaceCourse.Island), "the infield must reduce speed");
                foreach (CloudRaceCourse.Mark pad in CloudRaceCourse.Pads)
                    Require(CloudRaceCourse.OnRoad(pad.Position) && pad.OnPad(pad.Position) && !pad.OnPad(pad.Position + pad.Right * 1.05f),
                        "a boost is off the road or leaks beyond its visible deck");
                foreach (CloudRaceCourse.Mark gate in CloudRaceCourse.Gates)
                {
                    Vector3 before = gate.Position - gate.Forward * .25f, after = gate.Position + gate.Forward * .25f;
                    Require(gate.CrossedForward(before, after) && !gate.CrossedForward(after, before), "gate accepts reverse travel");
                    Vector3 outside = gate.Right * (CloudRaceCourse.RoadHalfWidth + .2f);
                    Require(!gate.CrossedForward(before + outside, after + outside), "gate accepts travel beyond the curb");
                }
                int nextGate = 1, laps = 0, steps = 0;
                var line = CloudRaceCourse.Line;
                for (int i = 2; i <= line.Length * CloudRaceCourse.LapCount + 2; i++)
                {
                    Vector3 to = line[i % line.Length].Position;
                    for (int step = 0; step < 32; step++)
                    {
                        Vector3 before = runner.transform.position;
                        Vector3 travel = to - before; travel.y = 0;
                        if (travel.sqrMagnitude < .0000001f) break;
                        var contacts = controller.Move(Vector3.ClampMagnitude(travel,.12f) + Vector3.down * .035f);
                        Vector3 after = runner.transform.position;
                        Require((contacts & CollisionFlags.Sides) == 0 && after.y > CloudRaceCourse.Island.y - .10f,
                            "kart capsule hit invisible geometry or left the floor");
                        if (CloudRaceCourse.Gates[nextGate].CrossedForward(before, after))
                        {
                            if (nextGate == 0) laps++;
                            nextGate = (nextGate + 1) % CloudRaceCourse.Gates.Length;
                        }
                        steps++;
                    }
                }
                Require(laps == CloudRaceCourse.LapCount && nextGate == 1, "the center line does not close a legal two-lap route");
                var road = stage.Root.GetComponentsInChildren<MeshFilter>().First(m => m.gameObject.name == "Sweep of the road");
                Require(road.sharedMesh.normals.All(n => n.y > .99f), "road mesh contains flipped surfaces");
                Require(RaceTracks.Count == 4, "all four courses are selectable");
                Require(RaceTracks.Get(0).Length > 140 && RaceTracks.Get(1).Length > 200 && RaceTracks.Get(2).Length > 200,
                    "each circuit has a substantially longer physical route");
                var canyon = RaceTracks.Get(3);
                Require(canyon.LayoutVersion == RaceTracks.CanyonLayoutVersion && canyon.Length > 305 && canyon.Length < 316,
                    "the distinct canyon route and its online layout are available");
                ValidateShortcutPaths(RaceTracks.Get(0), stage, Require);
                ValidateTrackFeatures(RaceTracks.Get(0), stage, Require);
                Require(Enumerable.Range(0, RaceTracks.Count).Sum(index => RaceTracks.Get(index).Shortcuts.Count) == 8,
                    "four courses contain eight optional routes");
                var populatePreview = typeof(RaceTrackPreview).GetMethod("OnPopulateMesh",
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                for (int index = 0; index < RaceTracks.Count; index++)
                {
                    var course = RaceTracks.Get(index);
                    for (int otherIndex = index + 1; otherIndex < RaceTracks.Count; otherIndex++)
                    {
                        var other = RaceTracks.Get(otherIndex);
                        Require(Vector3.Distance(course.Island, other.Island) > course.IslandRadius + other.IslandRadius,
                            "larger racing islands cannot overlap");
                    }
                    Require(!course.OnRoad(course.Island) && !course.HasFallenBelowIsland(course.Island),
                        "the kart can stay on the grassy infield indefinitely");
                    Require(!course.HasFallenBelowIsland(course.Island + Vector3.right * course.IslandRadius + Vector3.up)
                        && course.HasFallenBelowIsland(course.Island + Vector3.right * (course.IslandRadius + 2) + Vector3.down),
                        "a jump near the edge stays live while a fall below the island calls the drone");
                    var map = RaceTrackPreview.Create(fixture.transform, course, 108);
                    var graphic = map.GetComponent<RaceTrackPreview>();
                    Require(!graphic.raycastTarget, "the track diagram cannot swallow menu clicks");
                    foreach (float width in new[] { 240f, 490f })
                    {
                        map.sizeDelta = new Vector2(width, 108);
                        using var mesh = new VertexHelper();
                        populatePreview.Invoke(graphic, new object[] { mesh });
                        Require(mesh.currentVertCount > course.Line.Length * 8, "the preview includes the whole route and item markers");
                        UIVertex vertex = default;
                        int itemBorders = 0, itemFills = 0, shortcutVertices = 0;
                        for (int i = 0; i < mesh.currentVertCount; i++)
                        {
                            mesh.PopulateUIVertex(ref vertex, i);
                            Require(float.IsFinite(vertex.position.sqrMagnitude) && Mathf.Abs(vertex.position.x) <= width / 2 + .01f
                                && Mathf.Abs(vertex.position.y) <= 54.01f, "item map geometry stays in its allotted panel");
                            if (vertex.color.r == 255 && vertex.color.g == 203 && vertex.color.b == 102) itemBorders++;
                            if (vertex.color.r == 177 && vertex.color.g == 138 && vertex.color.b == 255) itemFills++;
                            if (vertex.color.r == 243 && vertex.color.g == 197 && vertex.color.b == 110) shortcutVertices++;
                        }
                        Require(itemBorders == course.Items.Length * 4 && itemFills == itemBorders,
                            "every pickup row uses the same mystery-box map glyph");
                        Require(shortcutVertices >= course.Shortcuts.Count * 4, "the preview marks every optional route");
                    }
                }
                var rescuePath = typeof(LumenGame).GetMethod("RaceRescuePath", BindingFlags.NonPublic | BindingFlags.Static);
                Vector3 dropped = gate0.Position + new Vector3(5, -.7f, 4);
                Vector3 respawn = gate0.Position + gate0.Forward * .75f + Vector3.up * .12f;
                Vector3 RescuePoint(float progress, bool reduced = false) =>
                    (Vector3)rescuePath.Invoke(null, new object[] { dropped, respawn, progress, reduced });
                Require(RescuePoint(0) == dropped && RescuePoint(1) == respawn, "rescue starts at the fallen kart and lands at the legal checkpoint");
                Require(RescuePoint(.5f).y > respawn.y + .65f && RescuePoint(.5f, true).y < RescuePoint(.5f).y,
                    "the full lift clears the floor and reduced motion uses a smaller arc");
                var droneFixture = new GameObject("Race rescue view fixture").transform;
                droneFixture.SetParent(fixture.transform, false);
                var buildDrone = typeof(AcademyWorld).GetMethod("BuildRaceRescueDrone", BindingFlags.NonPublic | BindingFlags.Static);
                var drone = buildDrone.Invoke(null, new object[] { droneFixture });
                var presentDrone = drone.GetType().GetMethod("Present");
                var hideDrone = drone.GetType().GetMethod("Hide");
                Require(droneFixture.GetComponentsInChildren<Renderer>().Length == 0, "the cached rescue starts hidden");
                presentDrone.Invoke(drone, new object[] { RescuePoint(.5f), Quaternion.identity, .5f, false });
                Require(droneFixture.GetComponentsInChildren<Renderer>().Length >= 10
                    && droneFixture.GetComponentsInChildren<Collider>(true).Length == 0 && droneFixture.GetComponentsInChildren<Light>(true).Length == 0,
                    "visible lift drone, beam and ring add no contacts or dynamic lights");
                hideDrone.Invoke(drone, null);
                Require(droneFixture.GetComponentsInChildren<Renderer>().Length == 0, "cleanup hides all rescue visuals");
                var playbackType = typeof(LumenGame).GetNestedType("RaceKartPlayback", BindingFlags.NonPublic);
                var remote = new GameObject("Remote race presentation fixture").transform;
                remote.SetParent(fixture.transform, false);
                object playback = Activator.CreateInstance(playbackType, remote, Vector3.zero, Quaternion.identity, 1000L, 0);
                var receive = playbackType.GetMethod("Receive");
                var draw = playbackType.GetMethod("Draw");
                receive.Invoke(playback, new object[] { Vector3.right, Quaternion.identity, 1100L, 0 });
                for (long now = 1125; now <= 1157; now += 16) draw.Invoke(playback, new object[] { now, 1f / 60 });
                Require(remote.position.x > .25f && remote.position.x < .75f, "race interpolation draws between two ordered poses at the delayed playhead");
                for (long now = 1173; now <= 1429; now += 16) draw.Invoke(playback, new object[] { now, 1f / 60 });
                float prediction = remote.position.x;
                Require(prediction > 1.8f && prediction <= 2.16f, "short race extrapolation stays bounded");
                for (long now = 1445; now <= 1701; now += 16) draw.Invoke(playback, new object[] { now, 1f / 60 });
                Require(remote.position.x >= prediction && remote.position.x <= 2.16f, "a stale race prediction settles without a backward pop");
                receive.Invoke(playback, new object[] { Vector3.right * 2, Quaternion.identity, 1180L, 1 });
                Require(Mathf.Abs(remote.position.x - 2f) < .01f, "recovery snaps without sliding between gates");
                var riderKart = AcademyWorld.BuildCloudKart(fixture.transform, 2);
                object crewPlayback = Activator.CreateInstance(playbackType, riderKart, Vector3.zero, Quaternion.identity, 1000L, 0);
                var fit = playbackType.GetMethod("FitRider");
                var matches = playbackType.GetMethod("HasRiderLook");
                var rider = new OnlinePeer { id = "crew-validation", name = "Nika", skin = 3, outfit = 2, hair = 1, pet = "ember", petGear = 2 };
                var riderLook = new AvatarAppearance { SkinIndex = 3, ColorIndex = 2, Hair = 1, Pet = 1, PetGear = 2 };
                fit.Invoke(crewPlayback, new object[] { rider, riderLook });
                var crew = riderKart.GetComponent<RacePassengers>();
                var driver = riderKart.GetComponentsInChildren<AvatarVisual>().Single();
                var companionSeat = riderKart.Find("Race cockpit/Companion side seat");
                Require(crew && driver.Appearance.SkinIndex == 3 && driver.Appearance.ColorIndex == 2 && driver.Appearance.Hair == 1
                    && !riderKart.Find("Kart pilot helmet").gameObject.activeSelf, "the profile driver replaces the default kart figure");
                Require(companionSeat.GetComponentInChildren<CompanionModelMotion>() && (bool)matches.Invoke(crewPlayback, new object[] { rider }),
                    "the equipped companion has its own seat and a stable appearance is reused");
                var noPet = new OnlinePeer { id = rider.id, skin = rider.skin, outfit = rider.outfit, hair = rider.hair, pet = "" };
                Require(!(bool)matches.Invoke(crewPlayback, new object[] { noPet }), "an unequipped pet invalidates the rendered rider look");
                riderLook.Pet = riderLook.PetGear = 0;
                fit.Invoke(crewPlayback, new object[] { noPet, riderLook });
                Require(riderKart.GetComponentsInChildren<AvatarVisual>().Single() == driver
                    && !companionSeat.GetComponentInChildren<CompanionModelMotion>()
                    && riderKart.GetComponentsInChildren<Collider>().Length == 0, "unequipping leaves the seat empty without duplicating the driver or adding collisions");
                string[] residentIds = { "npc-nela", "npc-klara", "npc-viktor" };
                string[] companionNames = { "Zlomko", "Astra", "Geora" };
                Require(LumenGame.RaceNpcCount == residentIds.Length, "solo races use the authored academy crew roster");
                var raceLogic = new GameObject("Race item regression");
                raceLogic.transform.SetParent(fixture.transform, false);
                raceLogic.SetActive(false);
                var itemGame = raceLogic.AddComponent<LumenGame>();
                BindingFlags privateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
                BindingFlags privateStatic = BindingFlags.NonPublic | BindingFlags.Static;
                typeof(LumenGame).GetField("raceStage", privateInstance).SetValue(itemGame, stage);
                var itemKind = typeof(LumenGame).GetNestedType("RaceItem", BindingFlags.NonPublic);
                var roll = typeof(LumenGame).GetMethod("RollRaceItem", privateStatic);
                var pulse = typeof(LumenGame).GetMethod("InRacePulse", privateStatic);
                Require((bool)pulse.Invoke(null, new object[] { Vector3.zero, Vector3.forward, new Vector3(1, .4f, 8), 0f })
                    && !(bool)pulse.Invoke(null, new object[] { Vector3.zero, Vector3.forward, new Vector3(1.2f, 0, 8), 0f })
                    && !(bool)pulse.Invoke(null, new object[] { Vector3.zero, Vector3.forward, Vector3.back * 4, 0f }),
                    "forward pulse excludes side lanes and riders behind the kart");
                var oldRandom = UnityEngine.Random.state;
                try
                {
                    UnityEngine.Random.InitState(65431);
                    int drops = 0;
                    for (int i = 0; i < 96; i++)
                        drops |= 1 << Convert.ToInt32(roll.Invoke(null, null));
                    Require(drops == 0b111111110, "all eight items drop from offline boxes");
                }
                finally { UnityEngine.Random.state = oldRandom; }
                var buildBot = typeof(LumenGame).GetMethod("BuildRaceBot", BindingFlags.NonPublic | BindingFlags.Static);
                var updateBotItems = typeof(LumenGame).GetMethod("UpdateRaceBotItems", privateInstance);
                var clearItems = typeof(LumenGame).GetMethod("ClearRaceItems", privateInstance);
                for (int index = 0; index < LumenGame.RaceNpcCount; index++)
                {
                    var roster = LumenGame.GetRaceNpc(index);
                    var resident = CampusResidents.Find(residentIds[index]);
                    Require(roster.Name == resident.Name && roster.PetName == companionNames[index], "roster names match residents and their campus companions");
                    var bot = buildBot.Invoke(null, new object[] { fixture.transform, roster });
                    var npcKart = (Transform)bot.GetType().GetField("Kart").GetValue(bot);
                    var npcDriver = npcKart.GetComponentInChildren<AvatarVisual>();
                    Require(npcDriver && npcDriver.PlayerName == resident.Name && npcDriver.Appearance.Hair == resident.Appearance.Hair
                        && npcDriver.Appearance.ColorIndex == resident.Appearance.ColorIndex && !npcKart.Find("Kart pilot helmet").gameObject.activeSelf,
                        "the real academy avatar replaces the template driver");
                    Require(npcKart.Find("Race cockpit/Companion side seat").GetComponentInChildren<CompanionModelMotion>()
                        && npcKart.GetComponentsInChildren<Collider>().Length == 0, "the campus pet rides in a collision-free side seat");
                    var botType = bot.GetType();
                    var held = botType.GetField("HeldItem");
                    for (int item = 1; item <= 5; item++)
                    {
                        held.SetValue(bot, Enum.ToObject(itemKind, item));
                        botType.GetField("HeldFor").SetValue(bot, 5f);
                        updateBotItems.Invoke(itemGame, new object[] { bot, index, .02f, 18f, gate0.Position, gate0.Forward });
                        Require(Convert.ToInt32(held.GetValue(bot)) == 0 && (float)botType.GetField("ItemPulse").GetValue(bot) > 0,
                            "each academy crew spends all five items and cues its companion animation");
                    }
                }
                var canyonBot = buildBot.Invoke(null, new object[] { fixture.transform, LumenGame.GetRaceNpc(0) });
                var botSlots = (Array)typeof(LumenGame).GetField("raceBots", privateInstance).GetValue(itemGame);
                var trackSlot = typeof(LumenGame).GetField("selectedTrack", privateInstance);
                var canyonBotType = canyonBot.GetType();
                var heldItem = canyonBotType.GetField("HeldItem");
                var botShield = canyonBotType.GetField("Shield");
                var useMagnet = typeof(LumenGame).GetMethod("FireRaceMagnet", privateInstance);
                botSlots.SetValue(canyonBot, 0);
                trackSlot.SetValue(itemGame, canyon.Index);
                canyonBotType.GetField("Distance").SetValue(canyonBot, 4f);
                heldItem.SetValue(canyonBot, Enum.ToObject(itemKind, 2));
                botShield.SetValue(canyonBot, 2f);
                var shot = new object[] { -1, canyon.Gates[0].Position, canyon.Gates[0].Forward, false };
                Require(Convert.ToInt32(useMagnet.Invoke(itemGame, shot)) == 0 && Convert.ToInt32(heldItem.GetValue(canyonBot)) == 2,
                    "a shield protects an offline bot's held item");
                botShield.SetValue(canyonBot, 0f);
                Require(Convert.ToInt32(useMagnet.Invoke(itemGame, shot)) == 2 && Convert.ToInt32(heldItem.GetValue(canyonBot)) == 0
                    && Convert.ToInt32(useMagnet.Invoke(itemGame, shot)) == 0, "the offline magnet transfers the item exactly once");
                botSlots.SetValue(null, 0);
                trackSlot.SetValue(itemGame, 0);
                clearItems.Invoke(itemGame, null);
                var baseTrack = RaceTracks.Get(0);
                var takeBox = typeof(LumenGame).GetMethod("TryTakeRaceBox", privateInstance);
                int TakeBox(CloudRaceCourse.Mark box, float lateral = 0)
                {
                    Vector3 center = box.Position + box.Right * lateral + Vector3.up * .1f;
                    return Convert.ToInt32(takeBox.Invoke(itemGame,
                        new object[] { 0, center - box.Forward, center + box.Forward }));
                }
                Require(TakeBox(baseTrack.ItemBox(0)) > 0 && TakeBox(baseTrack.ItemBox(0)) == 0
                    && TakeBox(baseTrack.ItemBox(1), .7f) == 0 && TakeBox(baseTrack.ItemBox(1)) > 0,
                    "only the exact box that was crossed is consumed and the gap cannot grant an item");
                var dropTrap = typeof(LumenGame).GetMethod("DropRaceTrap", privateInstance);
                var stepItems = typeof(LumenGame).GetMethod("StepRaceItems", privateInstance);
                var resolveTrap = typeof(LumenGame).GetMethod("ResolveRaceTrap", privateInstance);
                Vector3 place = gate0.Position + gate0.Forward * 1.35f;
                Vector3 entry = gate0.Position - gate0.Forward * 1.6f, exit = gate0.Position + gate0.Forward * 1.6f;
                dropTrap.Invoke(itemGame, new object[] { 0, place, gate0.Forward });
                Require(!(bool)resolveTrap.Invoke(itemGame, new object[] { -1, entry, exit, 0f }),
                    "crossing a trap during its arming delay causes no hit");
                stepItems.Invoke(itemGame, new object[] { .5f });
                Require(!(bool)resolveTrap.Invoke(itemGame, new object[] { 0, entry, exit, 0f }), "a trap cannot hit its owner");
                var shielded = new object[] { -1, entry, exit, 2f };
                Require(!(bool)resolveTrap.Invoke(itemGame, shielded) && (float)shielded[3] == 0f
                    && !(bool)resolveTrap.Invoke(itemGame, new object[] { -1, entry, exit, 0f }),
                    "a shield absorbs one trap and consumes both effects");
                dropTrap.Invoke(itemGame, new object[] { 0, place, gate0.Forward });
                stepItems.Invoke(itemGame, new object[] { .5f });
                Vector3 outsideTrap = gate0.Right * 1.4f;
                Require(!(bool)resolveTrap.Invoke(itemGame, new object[] { -1, entry + outsideTrap, exit + outsideTrap, 0f })
                    && (bool)resolveTrap.Invoke(itemGame, new object[] { -1, entry, exit, 0f }),
                    "only a rider crossing the armed trap radius receives a hit");
                dropTrap.Invoke(itemGame, new object[] { 0, place, gate0.Forward });
                stepItems.Invoke(itemGame, new object[] { 12.1f });
                Require(!(bool)resolveTrap.Invoke(itemGame, new object[] { -1, entry, exit, 0f })
                    && !stage.Root.transform.Find("Sticky trap"), "expired traps leave no hazard or scene marker");
                Require(TakeBox(baseTrack.ItemBox(0)) > 0, "an individual box can be picked up after its own cooldown");
                var chargesField = typeof(LumenGame).GetField("raceShieldCharges", privateInstance);
                var shieldField = typeof(LumenGame).GetField("raceShield", privateInstance);
                chargesField.SetValue(itemGame, 2);
                shieldField.SetValue(itemGame, 2f);
                for (int charge = 1; charge >= 0; charge--)
                {
                    dropTrap.Invoke(itemGame, new object[] { 0, place, gate0.Forward });
                    stepItems.Invoke(itemGame, new object[] { .5f });
                    var protectedRider = new object[] { -1, entry, exit, 2f };
                    Require(!(bool)resolveTrap.Invoke(itemGame, protectedRider)
                        && (int)chargesField.GetValue(itemGame) == charge && ((float)protectedRider[3] > 0) == (charge > 0),
                        "double shield consumes exactly one charge per attack");
                }
                for (int index = 1; index < RaceTracks.Count; index++)
                {
                    var track = RaceTracks.Get(index);
                    var alternate = AcademyWorld.BuildCloudRace(fixture.transform, index);
                    Physics.SyncTransforms();
                    ValidateShortcutPaths(track, alternate, Require);
                    ValidateTrackFeatures(track, alternate, Require);
                    Require(track.Length > RaceTracks.Get(0).Length * 1.35f && track.Gates.Length == 4 && track.Items.Length == 2,
                        "alternate track must be longer and have the full gate/item layout");
                    for (int item = 0; item < track.Items.Length; item++)
                        Require(Vector3.Distance(track.Items[item].Position, track.Gates[item + 1].Position) < .01f,
                            "local item must match the shared race placement");
                    for (int sample = 0; sample < 72; sample++)
                    {
                        float metres = track.Length * sample / 72f;
                        var point = track.SampleDistance(metres);
                        Require(track.OnRoad(point.Position + point.Right * 1.85f) && track.OnRoad(point.Position - point.Right * 1.85f),
                            "every racing line has room for passing bots");
                        for (int side = -1; side <= 1; side += 2)
                            Require(Physics.Raycast(point.Position + point.Right * side * (track.RoadHalfWidth + .20f) + Vector3.up,
                                Vector3.down, out var hit, 2f, ~0, QueryTriggerInteraction.Ignore)
                                && hit.collider.transform.IsChildOf(alternate.Root.transform), "alternate course edge lacks physical floor");
                    }
                }
                Debug.Log($"NUMERION_CLOUD_RACE_PASSED: {checks} checks / {steps} actual capsule steps; mystery drops, academy pet use, traps, shields, magnet, four tracks, eight grounded shortcuts, eight ramps, four distinct hazards and two directed laps.");
            }
            finally { UnityEngine.Object.DestroyImmediate(fixture); }
        }

        private static void ValidateTrackFeatures(RaceTrack track, CloudRaceStage stage, Action<bool, string> require)
        {
            require(track.Ramps.Count == 2 && track.Ramps.Count(ramp => ramp.Boost) == 1
                && track.Ramps.Any(ramp => ramp.ShortcutIndex == 0), track.Name + " has a boost ramp and a shortcut jump");
            require(track.Obstacles.Count == 1 && (int)track.Obstacles[0].Kind == track.Index,
                track.Name + " has its own obstacle");
            foreach (var ramp in track.Ramps)
            {
                var mark = ramp.Mark;
                require(ramp.CrossedForward(mark.Position - mark.Forward, mark.Position + mark.Forward)
                    && !ramp.CrossedForward(mark.Position + mark.Forward, mark.Position - mark.Forward),
                    ramp.Name + " only launches forward");
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 approach = mark.Position - mark.Forward * ramp.Length + mark.Right * side * ramp.HalfWidth;
                    require(track.OnRoad(approach) && Physics.Raycast(approach + Vector3.up, Vector3.down,
                        out var hit, 2, ~0, QueryTriggerInteraction.Ignore) && hit.collider.transform.IsChildOf(stage.Root.transform),
                        ramp.Name + " keeps the entire approach above driveable floor");
                }
                foreach (float step in new[] { .01f, .02f, .033f })
                {
                    var flight = new RaceJumpMotion();
                    flight.Begin(ramp.LaunchSpeed, ramp.DeckHeight);
                    float peak = 0;
                    bool landed = false;
                    for (int tick = 0; tick < Mathf.CeilToInt(.7f / step) && flight.Airborne; tick++)
                    {
                        landed = flight.Advance(step);
                        peak = Mathf.Max(peak, flight.Height);
                    }
                    require(landed && peak > .82f && peak < 1f && flight.Height == 0,
                        ramp.Name + " lands inside the shared race floor and height envelope");
                }
            }

            var obstacle = track.Obstacles[0];
            var center = obstacle.PositionAt(1.2f);
            Vector3 before = center - obstacle.Mark.Forward * 2, after = center + obstacle.Mark.Forward;
            require(obstacle.Crossed(before, after, 1.2f)
                && !obstacle.Crossed(before + Vector3.up * .6f, after + Vector3.up * .6f, 1.2f),
                obstacle.Name + " can be jumped over");
            var sideStep = obstacle.Mark.Right * (obstacle.HalfWidth + .4f);
            require(!obstacle.Crossed(before + sideStep, after + sideStep, 1.2f),
                obstacle.Name + " has a clear adjacent lane");
        }

        private static void ValidateShortcutPaths(RaceTrack course, CloudRaceStage stage, Action<bool, string> require)
        {
            var deck = stage.Root.transform.Find("Shortcut driving deck");
            require(deck && deck.GetComponent<MeshFilter>().sharedMesh.normals.All(normal => normal.y > .99f),
                course.Name + " builds visible top-facing shortcut surfaces");
            var gantry = stage.Root.transform.Find("Race gate 0/Forged gantry");
            require(gantry && gantry.GetComponentsInChildren<MeshRenderer>().Length > 0, course.Name + " has its visible starting gantry");
            var signal = stage.Root.transform.Find("Start marshal signal");
            var grid = course.Gates[0];
            var lamps = signal.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Countdown lamp ", StringComparison.Ordinal)).ToArray();
            require(lamps.Length == 5 && !signal.GetComponentInChildren<Collider>()
                && !course.NearShortcut(signal.position, 1.6f),
                course.Name + " has five physical countdown lights clear of the racing line");
            foreach (var lamp in lamps)
            {
                Vector3 toLight = Vector3.ProjectOnPlane(lamp.bounds.center - grid.Position, Vector3.up);
                require(Vector3.Dot(toLight, grid.Forward) > 6f && Vector3.Dot(signal.forward, toLight.normalized) > .95f
                    && !course.OnRoad(lamp.bounds.center), course.Name + " start signal faces the front row from ahead of the grid");
            }
            foreach (var route in course.Shortcuts)
            {
                require(route.SavedDistance > 4 && route.HalfWidth < course.RoadHalfWidth * .56f,
                    route.Name + " offers a meaningful gain at a smaller lane width");
                float progressBefore = route.EntryDistance - .02f;
                for (int i = 0; i < route.Line.Count; i++)
                {
                    var mark = route.Line[i];
                    float progress = course.DistanceAlong(mark.Position, route.NextGate);
                    require(progress >= progressBefore - .02f && progress <= route.ExitDistance + .02f,
                        route.Name + " ranks consistently within its gate sector");
                    progressBefore = progress;
                    if (i > 0)
                        require(!course.Gates.Any(gate => gate.CrossedForward(route.Line[i - 1].Position, mark.Position)),
                            route.Name + " stays between mandatory gates");
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 point = mark.Position + mark.Right * side * route.HalfWidth * .8f;
                        require(course.OnRoad(point) && Physics.Raycast(point + Vector3.up, Vector3.down, out var hit, 2,
                            ~0, QueryTriggerInteraction.Ignore) && hit.collider.transform.IsChildOf(stage.Root.transform),
                            route.Name + " has a grounded surface across its marked lane");
                    }
                }
            }
        }
    }
}
#endif
