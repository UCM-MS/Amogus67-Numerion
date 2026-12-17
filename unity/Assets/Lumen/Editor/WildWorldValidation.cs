using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Lumen.Core;
using Lumen.Runtime;
using Lumen.World;
using UnityEngine;

namespace Lumen.Editor
{
    public static class WildWorldValidation
    {
        public static void Run()
        {
            ValidateSharedWildPose();
            ValidateFieldCapture();
            var catalog = ContentCatalog.CreateDefault();
            Require(WildWorldRules.Encounters.Count == 11
                && WildWorldRules.Encounters.Select(e => e.StationId).Distinct().Count() == WildWorldRules.Encounters.Count,
                "the complete Wilderness roster has eleven uniquely identified encounters");
            foreach (var encounter in WildWorldRules.Encounters)
            {
                Require(encounter.Species != null, "encounter uses a real companion species");
                for (int grade = 7; grade <= 9; grade++)
                {
                    var question = WildWorldRules.SelectQuestion(catalog, encounter, grade, 0);
                    var retry = WildWorldRules.SelectQuestion(catalog, encounter, grade, 1);
                    Require(question != null && retry != null && question.Id != retry.Id, "retry rotates the question");
                    Require(question.Grade == grade && question.Subject == encounter.Subject, "question matches the pupil's grade and habitat");

                    var collection = new CompanionCollection { Eggs = 2, HatchSequence = 5 };
                    Require(WildWorldRules.TryRecruit(collection, encounter, question, question.CorrectOption) == null,
                        "wild encounters preserve starter onboarding");
                    var starter = CompanionRules.ClaimStarter(collection, "ember");
                    CompanionRules.Equip(collection, starter.SpeciesId);
                    Require(WildWorldRules.TryRecruit(collection, encounter, question, (question.CorrectOption + 1) % 4) == null,
                        "a missed question does not add a companion");
                    var pet = WildWorldRules.TryRecruit(collection, encounter, question, question.CorrectOption);
                    Require(pet != null && pet.SpeciesId == encounter.SpeciesId && WildWorldRules.Owns(collection, encounter),
                        "a correct answer adds the actual species to the player collection");
                    Require(WildWorldRules.TryRecruit(collection, encounter, question, question.CorrectOption) == null
                        && collection.Owned.Count == 2 && collection.Equipped == starter
                        && collection.Eggs == 2 && collection.HatchSequence == 5 && pet.XP == 0,
                        "replay gives no duplicate, egg use, or equipment change");
                }
            }

            var fixture = new GameObject("Divočina fixture");
            try
            {
                var flags = BindingFlags.Static | BindingFlags.NonPublic;
                var world = typeof(AcademyWorld);
                var stage = world.GetMethod("BuildWildWorld", flags).Invoke(null, new object[] { fixture.transform });
                var root = (GameObject)stage.GetType().GetField("Root").GetValue(stage);
                var stations = (InteractiveStation[])stage.GetType().GetField("Stations").GetValue(stage);
                var arrival = (Vector3)world.GetField("WildWorldArrival", flags).GetValue(null);
                Require(!root.activeSelf && stations.Length == WildWorldRules.Encounters.Count + 1,
                    "lazy stage starts hidden with every encounter and its return portal");
                root.SetActive(true);
                Physics.SyncTransforms();
                Require(HasFloor(root.transform, arrival), "arrival has physical meadow beneath it");
                var welcome = root.transform.Cast<Transform>().SingleOrDefault(child => child.name == "Wild / Arrival guide");
                var returnArrow = root.transform.Find("Wild return direction arrow");
                var portal = stations.Single(station => station.Id == "wild-world-return");
                Require(welcome && returnArrow && !welcome.GetComponentInChildren<Collider>()
                    && Vector3.Dot(welcome.forward, arrival - welcome.position) < 0
                    && Vector3.Dot(returnArrow.forward, (portal.transform.position - returnArrow.position).normalized) > .99f,
                    "the arrival board faces the explorer and the ground marker points to the real return portal");
                Require(portal.GetComponentsInChildren<TextMesh>().Count(label => label.text == "NÁVRAT DO AKADÉMIE") == 2,
                    "the return portal has a readable nameplate on both sides");
                var rareStation = stations.Single(station => station.Id == WildWorldRules.Trail[2].Encounter.StationId);
                var revelation = rareStation.transform.Find("Prisma constellation");
                Require(revelation && !revelation.gameObject.activeSelf, "the rare habitat starts with a clue while its companion is hidden");
                var reveal = stage.GetType().GetMethod("RevealRareCompanion");
                reveal.Invoke(stage, new object[] { true });
                Require(revelation.gameObject.activeSelf && !revelation.GetComponentInChildren<Collider>(),
                    "unlocking the rare companion reveals its landmark without adding a path obstacle");
                reveal.Invoke(stage, new object[] { false });
                Require(!revelation.gameObject.activeSelf, "opening a profile without the findings leaves its rare reveal locked");
                CheckHabitatLife(root.transform, stage, stations, reveal, revelation);
                string[] approachTrails = { "Tide path", "Crystal path", "Amber path" };
                for (int i = 0; i < approachTrails.Length; i++)
                {
                    Transform prints = NamedChild(root.transform, approachTrails[i] + " / animal tracks");
                    Mesh mesh = prints.GetComponent<MeshFilter>().sharedMesh;
                    Vector3 habitat = stations[i + 1].transform.position;
                    Require(mesh.vertexCount >= 36 && mesh.normals.All(normal => normal.y > .99f)
                        && mesh.vertices.Any(v => (prints.TransformPoint(v) - habitat).sqrMagnitude < 1.7f)
                        && !prints.GetComponent<Collider>(),
                        "each starter species leaves upward-facing, walkable tracks all the way to its real habitat");
                }
                foreach (var station in stations)
                {
                    Vector3 target = station.transform.position;
                    Require(HasFloor(root.transform, target) && station.Mode == "wild-world", "every station stands on playable terrain");
                    Require(OnlineWildPose.IsValid(new OnlineWildPose { x = target.x, y = target.y, z = target.z }),
                        "all encounter and exit locations accept online movement");
                }
                var center = (Vector3)world.GetField("WildWorldCenter", flags).GetValue(null);
                var annex = (Vector3)world.GetField("WildAnnexCenter", flags).GetValue(null);
                var north = (Vector3)world.GetField("WildNorthCenter", flags).GetValue(null);
                for (int habitat = 1; habitat <= 3; habitat++) CheckRoute(root.transform, center, stations[habitat].transform.position);
                CheckRoute(root.transform, arrival, center, annex + Vector3.right * 2.2f);
                CheckRoute(root.transform, annex + Vector3.right * 2.2f, stations[4].transform.position,
                    annex + new Vector3(-4.8f, 0, 2.0f), annex + new Vector3(-4.9f, 0, -2.8f),
                    annex + new Vector3(-3.25f, 0, -4.45f), stations[5].transform.position, annex + Vector3.right * 2.2f);
                Require(!HasFloor(root.transform, new Vector3(-85.75f, .1f, 3.3f)), "the side of the crossing opens onto a real gap");
                CheckRoute(root.transform, center, north + new Vector3(0, 0, -5), north + new Vector3(0, 0, -.3f),
                    north + new Vector3(-3.7f, 0, -.7f), stations[6].transform.position, north + new Vector3(-3.8f, 0, 7.4f),
                    north + new Vector3(.9f, 0, 8.5f), north + new Vector3(4.2f, 0, 5.2f), north + new Vector3(5.3f, 0, 2.1f),
                    stations[7].transform.position, north + new Vector3(3.2f, 0, -4.3f), north + new Vector3(0, 0, -5));
                Require(!HasFloor(root.transform, new Vector3(-67.7f, .1f, 15f)), "the side of the northern bridge opens onto a real gap");
                CheckFrontierCrossings(root.transform, world, flags);
                CheckSceneryClearance(root.transform);
                CheckHabitatScenery(root.transform, stations);
                CheckCompanionApproaches(root.transform, stations);
                CheckFieldSites(root.transform, stage);
                var survey = (Array)stage.GetType().GetField("Survey").GetValue(stage);
                Require(survey.Length == 3, "three survey signals share the existing Wild world");
                foreach (var signal in survey)
                {
                    var station = (InteractiveStation)signal.GetType().GetField("Station").GetValue(signal);
                    Require(HasFloor(root.transform, station.transform.position) && !station.gameObject.activeSelf,
                        "survey signals stand on reachable terrain and stay hidden in solo play");
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(fixture); }

            Debug.Log("NUMERION_WILD_WORLD_PASSED: eleven habitats, linked regions and bridges, optional field trails, cooperative signals, shared pose bounds and grade-aware encounters.");
        }

        private static void ValidateFieldCapture()
        {
            var collection = new CompanionCollection { Eggs = 3, HatchSequence = 7 };
            var receipts = new List<string>();
            const string common = "zlomko", rare = "astra";
            float center = WildCaptureRules.WindowCenter(rare);
            Require(WildCaptureRules.IsOnTarget(rare, true, center)
                && !WildCaptureRules.IsOnTarget(rare, true, center + .15f)
                && WildCaptureRules.IsOnTarget(rare, false, center + .15f)
                && !WildCaptureRules.IsOnTarget(rare, false, float.NaN),
                "field timing requires the actual marker inside the correct rarity window");
            var caught = WildCaptureRules.TryCatch(collection, receipts, common);
            Require(caught != null && collection.StarterClaimed && collection.Equipped == caught
                && WildCaptureRules.HasCaught(receipts, common),
                "the first field capture creates and equips a starter and records its source");
            Require(WildCaptureRules.TryCatch(collection, receipts, common) == null
                && WildCaptureRules.TryCatch(collection, receipts, "absent-species") == null
                && collection.Owned.Count == 1 && receipts.Count == 1
                && collection.Eggs == 3 && collection.HatchSequence == 7,
                "capture receipts are idempotent and never consume eggs or replace a companion");
            var owned = new CompanionProgress { SpeciesId = rare, Nickname = "Sova", XP = 17 };
            collection.Owned.Add(owned);
            Require(WildCaptureRules.TryCatch(collection, receipts, rare) == owned
                && collection.Owned.Count == 2 && collection.Equipped == caught && owned.XP == 17
                && WildCaptureRules.HasCaught(receipts, rare),
                "an existing pet can be signed in the field without duplicates, data loss or changing gear");
        }

        private static void CheckHabitatLife(Transform world, object stage, InteractiveStation[] stations,
            MethodInfo reveal, Transform rare)
        {
            var advance = (Action<Vector3, float>)stage.GetType().GetMethod("AdvanceHabitatLife")
                .CreateDelegate(typeof(Action<Vector3, float>), stage);
            bool frozen = WorldAnimation.Frozen;
            try
            {
                WorldAnimation.Frozen = false;
                advance(rare.position, .1f);
                Require(!rare.GetComponentInChildren<CompanionModelMotion>() && rare.parent.GetComponentInChildren<TextMesh>(),
                    "approaching a locked rare site displays the clue without animating or exposing the species");
                reveal.Invoke(stage, new object[] { true });
                for (int index = 1; index < stations.Length; index++)
                {
                    Transform site = stations[index].transform;
                    string speciesId = WildWorldRules.Encounters[index - 1].SpeciesId;
                    var actor = site.GetComponentsInChildren<CompanionModelMotion>(true).First();
                    Require(actor.Style == CompanionRules.Find(speciesId).Visual,
                        speciesId + " uses its own animated visual in the real world");
                    var sign = site.GetComponentInChildren<TextMesh>(true);
                    Transform spark = NamedChild(actor.transform.parent, "Wild companion / Attention");
                    Vector3 initial = actor.transform.position;
                    float maxTravel = 0f;
                    for (int step = 0; step < 92; step++)
                    {
                        advance(site.position + Vector3.back * 6f, .1f);
                        Vector3 position = actor.transform.position;
                        maxTravel = Mathf.Max(maxTravel, Vector3.Distance(initial, position));
                        // The animated model's pivot height varies by species. Probe beneath its patrol.
                        Vector3 ground = new Vector3(position.x, site.position.y, position.z);
                        Require(Vector3.Distance(ground, site.position) < 1.75f && HasFloor(world, ground),
                            speciesId + " stays inside its grounded encounter habitat");
                    }
                    Require(maxTravel > .68f && !sign.gameObject.activeSelf && actor.gameObject.activeInHierarchy
                        && !actor.GetComponentInChildren<Collider>(),
                        speciesId + " roams visibly before the name appears, without blocking the player");

                    Vector3 origin = actor.transform.position;
                    Vector3 home = Vector3.ProjectOnPlane(site.position - origin, Vector3.up).normalized;
                    if (home.sqrMagnitude < .01f) home = Vector3.right;
                    bool shy = speciesId is "ratio" or "datax" or "iskrovec";
                    bool curious = speciesId is "zlomko" or "percenta" or "kvapka";
                    Vector3 approach = shy ? -home : home;
                    Vector3 observer = new Vector3(origin.x, site.position.y, origin.z) + approach * 2.4f;
                    advance(observer, .1f);
                    Require(spark.gameObject.activeSelf && sign.gameObject.activeSelf,
                        speciesId + " shows one attention cue when a player comes close");
                    for (int step = 0; step < 6; step++) advance(observer, .1f);
                    float towardExplorer = Vector3.Dot(actor.transform.position - origin, approach);
                    Require(shy ? towardExplorer < -.08f : curious ? towardExplorer > .08f : Mathf.Abs(towardExplorer) < .005f,
                        speciesId + " retreats, greets or keeps its ground according to its disposition");
                    Require(!spark.gameObject.activeSelf, speciesId + " clears the attention cue while the player remains nearby");
                    Vector3 restingPosition = actor.transform.position;
                    WorldAnimation.Frozen = true;
                    advance(observer, .1f);
                    Require(actor.transform.position == restingPosition, speciesId + " respects reduced-motion and photo freeze");
                    WorldAnimation.Frozen = false;
                }

                var firstHabitat = stations[1].transform;
                var young = NamedChild(firstHabitat, "Habitat companion / Young Zlomko");
                Require(young && young.GetComponent<CompanionModelMotion>() && !young.GetComponentInChildren<InteractiveStation>(true),
                    "the playful second Zlomko adds life without a duplicate encounter");
                advance(new Vector3(60f, .15f, 60f), .1f);
                Require(!young.gameObject.activeSelf && !firstHabitat.GetComponentInChildren<CompanionModelMotion>(),
                    "far habitats cull both models");
            }
            finally
            {
                WorldAnimation.Frozen = frozen;
                reveal.Invoke(stage, new object[] { false });
            }
        }

        private static void ValidateSharedWildPose()
        {
            const string serialized = "{\"id\":\"peer\",\"seenAt\":1000,\"x\":2,\"y\":0.15,\"z\":12,\"yaw\":15,\"wild\":{\"x\":-85,\"y\":0.15,\"z\":0,\"yaw\":180}}";
            var peer = JsonUtility.FromJson<OnlinePeer>(serialized);
            Require(OnlineWildPose.IsValid(peer.wild) && !OnlineWildPose.IsValid(new OnlineWildPose()),
                "a valid Wild pose is distinguished from an omitted or default DTO");

            var playback = new SharedPeerPlayback();
            Require(playback.TryReceive(peer, 0, true) && playback.TargetPosition == new Vector3(-85, .15f, 0),
                "Wild playback uses the separate island pose even beyond the academy square");
            peer.seenAt = 1150;
            peer.wild.x = -85.4f;
            Require(playback.TryReceive(peer, .15f, true) && playback.IsMoving(.15f),
                "valid Wild movement updates the timestamp-buffered gait");
            Require(OnlineWildPose.IsValid(new OnlineWildPose { x = -100.1f, z = -3.4f, y = .15f })
                && OnlineWildPose.IsValid(new OnlineWildPose { x = -85.75f, z = 1.4f, y = .15f })
                && !OnlineWildPose.IsValid(new OnlineWildPose { x = -85.75f, z = 3.6f, y = .15f }),
                "west terrace and bridge poses accepted with void off the crossing rejected");
            Require(OnlineWildPose.IsValid(new OnlineWildPose { x = -77.1f, z = 34.1f, y = .15f })
                && OnlineWildPose.IsValid(new OnlineWildPose { x = -72f, z = 15f, y = .15f })
                && !OnlineWildPose.IsValid(new OnlineWildPose { x = -68f, z = 15f, y = .15f }),
                "northern annex and the central bridge lane accept online movement");
            peer.seenAt = 1300;
            peer.wild.x = float.NaN;
            Require(!playback.TryReceive(peer, .3f, true) && playback.LastSeenAt == 1150,
                "invalid Wild coordinates cannot replace the last approved pose");
            peer.wild = null;
            Require(playback.TryReceive(peer, .3f, false) && playback.LastSampleTeleported && playback.PendingSnap
                && playback.TargetPosition == new Vector3(2, .15f, 12),
                "returning to the academy snaps to its preserved coordinates without interpolating between islands");
        }

        private static bool HasFloor(Transform root, Vector3 point) =>
            Physics.Raycast(point + Vector3.up * 2f, Vector3.down, out var hit, 2.5f)
            && hit.collider.transform.IsChildOf(root) && hit.normal.y > .8f;

        private static void CheckSceneryClearance(Transform root)
        {
            var north = NamedChild(root, "Divočina / Severné pobrežie");
            CheckTreeWaterClearance(root, NamedChild(root, "Zlomko / lily spring").Find("Pond stone rim"));
            CheckTreeWaterClearance(north, NamedChild(north, "Percenta / amber lagoon").Find("Lagoon sandstone bank"));
            CheckBridgeBeacons(NamedChild(root, "Wild bridge / North crossing"), "North bridge bronze lip");
            CheckBridgeBeacons(NamedChild(root, "Wild bridge / Western crossing"), "Copper rail cap");
        }

        private static void CheckCompanionApproaches(Transform root, InteractiveStation[] stations)
        {
            string[] paths = { "Moss clearing path", "Reed cove path", "Amber ledge path", "Crystal fragment path" };
            for (int i = 0; i < paths.Length; i++)
            {
                MeshFilter trail = root.GetComponentsInChildren<MeshFilter>().Single(filter => filter.name == paths[i]);
                Vector3[] verts = trail.sharedMesh.vertices;
                var centers = new List<Vector3> { trail.transform.TransformPoint((verts[0] + verts[1]) * .5f) };
                for (int q = 0; q < verts.Length; q += 6)
                    centers.Add(trail.transform.TransformPoint((verts[q + 2] + verts[q + 5]) * .5f));
                CheckRoute(root, centers.ToArray());
                Require((centers[centers.Count - 1] - stations[i + 8].transform.position).sqrMagnitude < .04f,
                    paths[i] + " finishes at the matching companion's actual interaction point.");
            }
        }

        private static void CheckHabitatScenery(Transform root, InteractiveStation[] stations)
        {
            var regions = new[]
            {
                NamedChild(root, "Habitat scenery / Fern meadows"),
                NamedChild(NamedChild(root, "Divočina / Severné pobrežie"), "Habitat scenery / Amber marsh"),
                NamedChild(NamedChild(root, "Divočina / Western terraces"), "Habitat scenery / Copper terraces")
            };
            foreach (var region in regions)
            {
                var foliage = NamedChild(region, "Layered wild foliage").GetComponent<MeshFilter>();
                var cliff = NamedChild(region, "Eroded headlands").GetComponent<MeshFilter>();
                Require(region.GetComponentsInChildren<MeshRenderer>().Length == 6
                    && !region.GetComponentInChildren<Collider>()
                    && foliage.sharedMesh.vertexCount >= 1000 && foliage.sharedMesh.bounds.max.y > .4f
                    && cliff.sharedMesh.bounds.max.y <= -.3f,
                    "each habitat has six scenery batches, dense plants and cliff faces below the walking surface");

                foreach (Vector3 vertex in foliage.sharedMesh.vertices)
                {
                    Vector3 position = foliage.transform.TransformPoint(vertex);
                    for (int i = 1; i < stations.Length; i++)
                    {
                        Vector3 offset = position - stations[i].transform.position;
                        Require(offset.x * offset.x + offset.z * offset.z >= 4f,
                            "wild foliage keeps a two-metre gap around the companion patrol");
                    }
                }
            }
        }

        private static void CheckFieldSites(Transform root, object stage)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            var stations = (InteractiveStation[])stage.GetType().GetField("FieldNotes").GetValue(stage);
            var catalog = ((System.Collections.IEnumerable)typeof(AcademyWorld).GetProperty("WildFieldSites", flags)
                .GetValue(null)).Cast<object>().ToArray();
            Require(stations.Length == 3 && stations.Length == catalog.Length &&
                stations.Select(station => station.Id).Distinct().Count() == stations.Length,
                "three uniquely identified optional discoveries are present");

            for (int i = 0; i < stations.Length; i++)
            {
                object site = catalog[i];
                Type siteType = site.GetType();
                var route = (System.Collections.Generic.IReadOnlyList<Vector2>)siteType.GetProperty("Route").GetValue(site);
                MethodInfo routePoint = siteType.GetMethod("RoutePoint");
                Vector3[] points = Enumerable.Range(0, route.Count)
                    .Select(index => (Vector3)routePoint.Invoke(site, new object[] { index })).ToArray();
                CheckRoute(root, points);
                foreach (Vector3 point in points)
                    Require(OnlineWildPose.IsValid(new OnlineWildPose { x = point.x, y = point.y, z = point.z }),
                        "optional trail legs stay in the shared region");

                var station = stations[i];
                Vector3 target = station.transform.position;
                Require(station.Id == (string)siteType.GetProperty("StationId").GetValue(site)
                    && target == (Vector3)siteType.GetProperty("Position").GetValue(site)
                    && HasFloor(root, target) && station.Mode == "wild-world"
                    && !station.GetComponentInChildren<Collider>()
                    && OnlineWildPose.IsValid(new OnlineWildPose { x = target.x, y = target.y, z = target.z }),
                    "notes are reachable without an invisible blocker or a separate network zone");
                Vector3 walkIn = points.OrderBy(point => (point - target).sqrMagnitude).First();
                CheckRoute(root, walkIn, target);

                Transform region = station.transform.parent;
                Transform landmark = NamedChild(region, "Panorama / " + siteType.GetProperty("Title").GetValue(site));
                Require(landmark && landmark.GetComponentsInChildren<Collider>().Length == 1
                    && landmark.GetComponentsInChildren<MeshRenderer>().Length >= 5
                    && Vector3.Distance(landmark.position, target) > 1.25f,
                    "each lookout silhouette stands clear of the interaction point");
                var trail = region.Find("Hand-laid coastal stepping stones").GetComponent<MeshFilter>().sharedMesh;
                Require(trail.vertexCount > 24 && trail.normals.All(normal => normal.y > .995f),
                    "coastal stepping stones render upward in the floor plane");
                Require(region.GetComponentsInChildren<MeshRenderer>().Length <= 15,
                    "each coastline branch fits the batched desktop and Web renderer budget");
            }
        }

        private static Transform NamedChild(Transform parent, string name) =>
            parent.Cast<Transform>().Single(child => child.name == name);

        private static void CheckTreeWaterClearance(Transform island, Transform rim)
        {
            Require(rim, "each pond keeps its authored bank");
            float radius = rim.GetComponent<MeshRenderer>().bounds.extents.x;
            var center = new Vector2(rim.position.x, rim.position.z);
            var trunks = island.Cast<Transform>().Where(child => child.name == "Companion isle tree")
                .Select(tree => tree.GetComponentInChildren<MeshCollider>().bounds).ToArray();
            Require(trunks.Length >= 6, "each pond is checked against its full adjacent grove");
            foreach (Bounds trunk in trunks)
            {
                Vector2 at = new Vector2(trunk.center.x, trunk.center.z);
                float trunkRadius = Mathf.Max(trunk.extents.x, trunk.extents.z);
                Require(Vector2.Distance(at, center) >= radius + trunkRadius + .25f,
                    "a tree trunk cannot cut through a pond bank");
            }
        }

        private static void CheckBridgeBeacons(Transform bridge, string railName)
        {
            var beacons = bridge.Cast<Transform>().Where(child => child.name == "Bridge rail beacon").ToArray();
            var rails = bridge.Cast<Transform>().Where(child => child.name == railName)
                .Select(rail => rail.GetComponent<MeshRenderer>().bounds).ToArray();
            Require(beacons.Length == 2 && rails.Length == 2, "both bridge rails keep one colored beacon");
            foreach (Transform beacon in beacons)
            {
                var position = beacon.position;
                Require(!beacon.GetComponentInChildren<Collider>() && beacon.GetComponentsInChildren<MeshRenderer>().Length == 4
                    && rails.Any(rail => position.x >= rail.min.x && position.x <= rail.max.x &&
                        position.z >= rail.min.z && position.z <= rail.max.z && Mathf.Abs(position.y - rail.max.y) < .002f),
                    "beacon seats on top of a cap without adding collision to the crossing");
            }
        }

        private static void CheckFrontierCrossings(Transform root, Type world, BindingFlags flags)
        {
            var crossings = ((Vector3 Start, Vector3 End, float Width)[])world.GetProperty("WildFrontierCrossings", flags).GetValue(null);
            Require(crossings.Length == 3, "forest and basin form a connected loop with three bridges");
            foreach (var crossing in crossings)
            {
                Vector3 side = Vector3.Cross(Vector3.up, (crossing.End - crossing.Start).normalized);
                for (int lane = -1; lane <= 1; lane++)
                {
                    Vector3 offset = side * lane * (crossing.Width * .5f - .85f);
                    CheckRoute(root, crossing.Start + offset, crossing.End + offset);
                }
                Vector3 water = (crossing.Start + crossing.End) * .5f + side * (crossing.Width * .5f + 3f);
                Require(!HasFloor(root, water), "frontier bridges keep real open water beside their guards");
                Vector3 middle = (crossing.Start + crossing.End) * .5f;
                Require(OnlineWildPose.IsValid(new OnlineWildPose { x = middle.x, y = .15f, z = middle.z }),
                    "the online world accepts positions on each bridge");
            }
            foreach (var site in new[] { new Vector3(-120, 0, -9), new Vector3(-132, 0, -18),
                new Vector3(-114, 0, 24), new Vector3(-111, 0, 27.8f), new Vector3(-126, 0, 35) })
            {
                Require(HasFloor(root, site) && !Physics.CheckCapsule(site + Vector3.up * .48f,
                    site + Vector3.up * 1.25f, .31f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && OnlineWildPose.IsValid(new OnlineWildPose { x = site.x, y = .15f, z = site.z }),
                    "new milestones and rare clearings stand on an open, online-reachable floor");
            }
        }

        private static void CheckRoute(Transform root, params Vector3[] points)
        {
            for (int point = 1; point < points.Length; point++)
            {
                int samples = Mathf.CeilToInt(Vector3.Distance(points[point - 1], points[point]) / .32f);
                for (int step = 0; step <= samples; step++)
                {
                    Vector3 position = Vector3.Lerp(points[point - 1], points[point], step / (float)samples);
                    Require(HasFloor(root, position) && !Physics.CheckCapsule(position + Vector3.up * .47f,
                        position + Vector3.up * 1.38f, .31f), "annex loop remains walkable with avatar clearance");
                }
            }
        }

        private static void Require(bool condition, string scenario)
        {
            if (!condition) throw new InvalidOperationException("Wild world validation failed: " + scenario);
        }
    }
}
