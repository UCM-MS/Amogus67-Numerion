using System.Collections.Generic;
using UnityEngine;

namespace Lumen.World
{
    /// <summary>Deterministic native academy. The same geometry builds server colliders without render resources.</summary>
    public static partial class AcademyWorld
    {
        internal static readonly Vector3 FountainPosition = new Vector3(0, .35f, -3.5f);
        internal const float FountainRadius = 2.6f;
        public static readonly string[] SubjectIds = { "math", "science", "nature", "history", "language", "technology" };
        public static readonly string[] SubjectNames = { "ČÍSLA A ZLOMKY", "PERCENTÁ A POMER", "VÝRAZY A ROVNICE", "GEOMETRIA", "DÁTA A NÁHODA", "MATEMATIKA V PRAXI" };
        public static readonly Vector3[] SectionPositions = {
            new Vector3(0, 0, 48), new Vector3(42, 0, 24), new Vector3(42, 0, -24),
            new Vector3(0, 0, -48), new Vector3(-42, 0, -24), new Vector3(-42, 0, 24)
        };
        // Keep the physical landmarks and their map symbols in the same colors.
        private static readonly Color[] CampusAccents = {
            new Color(.19f,.72f,.76f), new Color(.92f,.62f,.26f), new Color(.65f,.46f,.81f),
            new Color(.89f,.47f,.39f), new Color(.30f,.70f,.49f), new Color(.39f,.52f,.84f),
            new Color(.80f,.66f,.37f), new Color(.32f,.35f,.36f)
        };

        public static WorldLayout Build(bool headless = false) => new Builder(headless).Build();
        internal static Color SectionAccent(int index) => CampusAccents[index];

        private sealed partial class Builder
        {
            private readonly bool headless;
            private readonly WorldLayout layout = new WorldLayout();
            private readonly Dictionary<PrimitiveType, Mesh> meshes = new Dictionary<PrimitiveType, Mesh>();
            private static Mesh raisedDeckVisual;
            private Mesh cylinderCollisionMesh;
            private readonly Color cream = new Color(.94f, .91f, .83f);
            private readonly Color path = new Color(.77f, .71f, .61f);
            private readonly Color stone = new Color(.25f, .29f, .38f);
            private readonly Color grass = new Color(.32f, .57f, .39f);
            private readonly Color trunk = new Color(.32f, .26f, .21f);
            private Transform root;

            public Builder(bool headless) { this.headless = headless; }

            public WorldLayout Build()
            {
                layout.Root = new GameObject(headless ? "Academy / Server physics" : "NUMERION / Academy of discovery");
                root = layout.Root.transform;
                Island("Academy commons", Vector3.zero, AcademyMapGeometry.CommonsRadius, grass);
                Disc("Central plaza", root, new Vector3(0, 0.04f, 0), 12, 0.12f, path, true);
                Disc("Compass medallion", root, new Vector3(0, 0.18f, 0), 3.6f, 0.16f, cream, true);
                CampusMosaics();
                Fountain(FountainPosition);
                HubKiosks();
                AcademyEmoteShop();
                Station("pet-arena", "math", "arena", "Aréna spoločníkov", new Vector3(9, 0, -1), CampusAccents[0]);
                Station("study-library", "math", "study", "Matematická knižnica", new Vector3(-10, 0, -2), CampusAccents[1]);
                Station("artifact-workshop", "math", "artifacts", "Dielňa artefaktov", new Vector3(3, 0, -9), new Color(.9f, .67f, .31f));
                PetArenaExhibit();
                MathDiscoveryGarden();
                AcademyLandmark();
                CommonsGardens();
                AddCampusGardens();
                AcademyRestGarden();
                CampusWayfinding();
                AcademyChronicle();
                SchoolCampusDirectory();

                for (int i = 0; i < SectionPositions.Length; i++)
                {
                    Vector3 position = SectionPositions[i];
                    Color accent = CampusAccents[i];
                    Island(SubjectNames[i], position, AcademyMapGeometry.SectionRadius, Color.Lerp(grass, accent, 0.18f));
                    Bridge(Vector3.zero, position, accent, i);
                    BuildSection(i, position, accent);
                    Station("section-" + SubjectIds[i], SubjectIds[i], "quiz", "Preskúmať: " + SubjectNames[i], position + new Vector3(-3.4f, 0, 4), accent);
                    Station("challenge-" + SubjectIds[i], SubjectIds[i], "challenge", "Majstrovská skúška", position + new Vector3(3.4f, 0, 4), accent);
                    Collectible("beacon-" + i, position + new Vector3(0, 0, -8), true, i, accent);
                    for (int crystal = 0; crystal < 3; crystal++)
                    {
                        float angle = crystal * 2.1f + i;
                        Collectible("crystal-" + i + "-" + crystal, position + new Vector3(Mathf.Cos(angle) * 9, 0, Mathf.Sin(angle) * 9), false, i * 3 + crystal, accent);
                    }
                }

                Parkour();
                ExpeditionArchipelago();
                CompanionIsle();
                AcademyFieldMissions();
                foreach (var plot in CampusPlacementPlan.Trees) Tree(plot.Position, plot.Scale, plot.Style);
                foreach (var plot in CampusPlacementPlan.CommonsBenches) Bench(plot.Position, plot.Yaw);
                IslandAtmospheres();
                if (!headless)
                {
                    AcademyAtmosphere();
                    AddObservatoryHarborBackdrop(layout.Root);
                    AstralHarbor();
                    AddTideCourts();
                    StellarArrival();
                    AcademyPolish();
                    AcademySurveyorCraft();
                    AcademyLivingCampus();
                    AcademyWildlife();
                    CampusAtmosphere.Attach(root);
                }
                SyntyAcademyDecor.Attach(root, headless);
                return layout;
            }

            private void Island(string name, Vector3 center, float radius, Color tint)
            {
                var island = new GameObject(name);
                island.transform.SetParent(root, false);
                island.transform.localPosition = center;
                Disc("Meadow", island.transform, Vector3.zero, radius, 1.4f, tint, true);
                if (!headless) IslandStonework(island.transform, radius, tint);
            }

            private void Bridge(Vector3 from, Vector3 to, Color accent, int index)
            {
                AcademyMapGeometry.BridgeEndpoints(to - from, out Vector3 start, out Vector3 end);
                Vector3 direction = (end - start).normalized;
                float bridgeLength = Vector3.Distance(start, end);
                Vector3 midpoint = from + (start + end) * .5f;
                float angle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
                var group = new GameObject("Learning bridge " + index);
                group.transform.SetParent(root, false);
                group.transform.position = midpoint;
                group.transform.rotation = Quaternion.Euler(0, angle, 0);
                var deck = Shape("Walkable stone causeway", PrimitiveType.Cube, group.transform, new Vector3(0, -0.24f, 0), new Vector3(AcademyMapGeometry.BridgeWidth, 0.48f, bridgeLength), path, true);
                SeparateDeckFromMeadow(deck);
                for (int side = -1; side <= 1; side += 2)
                {
                    float edge = side * (AcademyMapGeometry.BridgeWidth * .5f + .1f);
                    Shape("Bridge safety rail", PrimitiveType.Cube, group.transform, new Vector3(edge, 0.65f, 0), new Vector3(0.24f, 1.3f, bridgeLength - 1), cream, true);
                    for (int post = -1; post <= 1; post++)
                        Shape("Bridge pier", PrimitiveType.Cube, group.transform, new Vector3(edge, 0.9f, post * bridgeLength * 0.42f), new Vector3(0.6f, 1.8f, 0.6f), cream, true);
                    if (!headless)
                        Shape("Rail trim", PrimitiveType.Cube, group.transform, new Vector3(edge, 1.33f, 0), new Vector3(0.34f, 0.15f, bridgeLength - 1), accent, false);
                }
                if (!headless) BridgeStonework(group.transform, bridgeLength, accent);
            }

            private void HubKiosks()
            {
                ExpeditionPortalHub();
                Station("companion-garden", "nature", "pets", "Záhrada spoločníkov", new Vector3(7, 0, -7), CampusAccents[3]);
                Station("style-studio", "language", "customize", "Tvoj objaviteľ", new Vector3(-7, 0, 7), CampusAccents[4]);
                Station("target-range", "technology", "target-range", "Pulzná aréna", new Vector3(7.5f, 0, 11), new Color(.29f, .76f, .83f));
            }

            private void BuildSection(int index, Vector3 center, Color accent)
            {
                var group = new GameObject(SubjectNames[index] + " / Pavilion");
                group.transform.SetParent(root, false);
                group.transform.localPosition = center;
                Disc("Learning plaza", group.transform, new Vector3(0, 0.04f, 0), 9.5f, 0.12f, path, true);
                // Open arcades are approachable from every bridge; no wall hides the subject exhibit.
                PavilionArchitecture(group.transform, accent);
                Shape("Exhibit plinth", PrimitiveType.Cylinder, group.transform, new Vector3(0, 0.65f, -1.2f), new Vector3(2.8f, 0.65f, 2.8f), cream, true);
                foreach (Vector3 offset in CampusPlacementPlan.SectionBenchOffsets) Bench(center + offset, 180);
                SchoolDistrict(group.transform, index, accent);
                if (headless) return;
                SubjectGarden(group.transform, index, accent);
                SubjectFacadeCrest(group.transform, index, accent);
                SubjectExhibit(group.transform, index, accent);
            }

            private void Station(string id, string subject, string mode, string prompt, Vector3 position, Color accent)
            {
                var station = new GameObject("Interactive / " + id);
                station.transform.SetParent(root, false);
                station.transform.position = position;
                var component = station.AddComponent<InteractiveStation>();
                component.Id = id; component.Subject = subject; component.Mode = mode; component.Prompt = prompt;
                layout.Stations.Add(component);
                Shape("Kiosk pedestal", PrimitiveType.Cube, station.transform, new Vector3(0, 0.6f, 0), new Vector3(1.1f, 1.2f, 0.8f), cream, true);
                if (headless) return;
                bool library = id == "study-library";
                if (library)
                    LibraryLectern(station.transform);
                else
                {
                    var screen = Shape("Interactive crystal", PrimitiveType.Cube, station.transform, new Vector3(0, 1.5f, 0), new Vector3(1.3f, 0.9f, 0.12f), accent, false, 0.25f, 0.7f, 0.15f);
                    screen.transform.localRotation = Quaternion.Euler(15, 0, 0);
                    WorldLabels.Create(station.transform, mode == "challenge" ? "VÝZVA" : mode == "quiz" ? "OBJAV" : prompt, new Vector3(0, 2.35f, 0), 0.5f, stone);
                }
                // All markers clear the 4 cm plaza; this keeps their edge whole on the plaza-to-grass seam.
                Disc("Interaction marker", station.transform, new Vector3(0, .069f, 1.25f), 0.65f, 0.02f, accent, false);
            }

            private void Collectible(string id, Vector3 position, bool beacon, int seed, Color tint)
            {
                var group = new GameObject((beacon ? "Team beacon / " : "Knowledge crystal / ") + id);
                group.transform.SetParent(root, false);
                group.transform.position = position;
                var collectible = group.AddComponent<WorldCollectible>();
                collectible.Id = id; collectible.IsBeacon = beacon; collectible.Value = beacon ? 5 : 1;
                layout.Collectibles.Add(collectible);
                if (beacon) Disc("Beacon footing", group.transform, new Vector3(0, 0.15f, 0), 1.4f, 0.3f, cream, true);
                if (headless) return;
                var crystal = Shape("Crystal", PrimitiveType.Cube, group.transform, new Vector3(0, beacon ? 1.6f : 0.9f, 0), Vector3.one * (beacon ? 0.95f : 0.55f), tint, false, 0.3f, 0.8f, 1.5f);
                crystal.transform.localRotation = Quaternion.Euler(35, 45, 20);
                collectible.Initialize(crystal.transform, seed);
                if (beacon)
                {
                    Ring(group.transform, new Vector3(0, 1.65f, 0), 1.15f, tint, new Vector3(75, 0, 0));
                    WorldLabels.Create(group.transform, "TÍMOVÝ MAJÁK", new Vector3(0, 3.1f, 0), 0.7f, cream);
                }
            }

            private void Parkour()
            {
                Vector3 start = new Vector3(14, 0, 14);
                Station("sky-course", "science", "parkour", "Nebeská dráha", start, CampusAccents[6]);
                // Short gaps and <=0.45m rises are compatible with the standard 1.8m character jump.
                for (int i = 0; i < 9; i++)
                {
                    Vector3 center = new Vector3(20 + (i % 3) * 2.7f, 0.3f + i * 0.4f, 22 + (i / 3) * 3.3f);
                    if (i / 3 == 1) center.x = 25.4f - (i % 3) * 2.7f;
                    Shape("Parkour checkpoint " + (i + 1), PrimitiveType.Cube, root, new Vector3(center.x, center.y * 0.5f, center.z), new Vector3(2.2f, center.y, 2.5f), i % 2 == 0 ? cream : CampusAccents[6], true);
                    layout.ParkourPlatforms.Add(center + Vector3.up * 0.1f);
                    if (!headless) WorldLabels.Create(root, (i + 1).ToString(), center + Vector3.up * 1.1f, 0.8f, stone);
                }
                // A narrow connecting ledge provides a consistent start above the void.
                var approach = Shape("Course approach", PrimitiveType.Cube, root, new Vector3(17, -0.2f, 18), new Vector3(3.2f, 0.4f, 10), path, true);
                approach.transform.rotation = Quaternion.Euler(0, 36.87f, 0);
                SeparateDeckFromMeadow(approach);
                if (!headless) WorldLabels.Create(root, "NEBESKÁ DRÁHA", new Vector3(23, 6, 29), 1.1f, cream);
            }

            private void SeparateDeckFromMeadow(GameObject deck)
            {
                if (headless) return;
                var filter = deck.GetComponent<MeshFilter>();
                if (!raisedDeckVisual)
                {
                    raisedDeckVisual = Object.Instantiate(filter.sharedMesh);
                    raisedDeckVisual.name = "Numerion / overlap-safe deck";
                    Vector3[] vertices = raisedDeckVisual.vertices;
                    // The solid footprint still overlaps each island at Y=0 for a seamless walk.
                    // Only the visual deck moves up (2.5–3 cm), so two surfaces no longer share depth.
                    for (int i = 0; i < vertices.Length; i++) vertices[i].y += .0625f;
                    raisedDeckVisual.vertices = vertices;
                    raisedDeckVisual.RecalculateBounds();
                }
                filter.sharedMesh = raisedDeckVisual;
            }

            private void Fountain(Vector3 position)
            {
                Disc("Fountain basin", root, position, FountainRadius, 0.35f, cream, true);
                Shape("Fountain stone pedestal", PrimitiveType.Cylinder, root, position + Vector3.up * 0.5f, new Vector3(0.65f, 0.5f, 0.65f), cream, true);
                Disc("Upper fountain bowl", root, position + Vector3.up * 1.1f, 1, 0.18f, cream, true);
                if (headless) return;
                Disc("Astrolabe upper pool", root, position + Vector3.up * 1.164f, .93f, .025f,
                    new Color(.19f, .68f, .73f), false, .16f, .9f);
                DressPlazaMonument(position);
            }

            private void Tree(Vector3 position, float scale, int style)
            {
                var group = new GameObject("Wind garden / Tree");
                group.transform.SetParent(root, false); group.transform.position = position; group.transform.localScale = Vector3.one * scale;
                var trunkObject = Shape("Tree trunk", PrimitiveType.Cylinder, group.transform, TreeTrunkCenter, TreeTrunkScale, trunk, true);
                if (!headless) BuildTreeArt(group.transform, trunkObject, LumenMaterials.Wrap(style, TreeFoliage.Length), position);
            }

            private void Bench(Vector3 position, float yaw)
            {
                var group = new GameObject("Rest / Bench"); group.transform.SetParent(root, false); group.transform.position = position; group.transform.rotation = Quaternion.Euler(0, yaw, 0);
                Shape("Bench seat", PrimitiveType.Cube, group.transform, new Vector3(0, 0.55f, 0), new Vector3(2.4f, 0.2f, 0.85f), cream, true);
                Shape("Bench back", PrimitiveType.Cube, group.transform, new Vector3(0, 1, -0.4f), new Vector3(2.4f, 0.8f, 0.14f), cream, true);
                for (int side = -1; side <= 1; side += 2) Shape("Bench foot", PrimitiveType.Cube, group.transform, new Vector3(side * 0.8f, 0.2f, 0), new Vector3(0.18f, 0.4f, 0.7f), stone, false);
            }

            private void Ring(Transform parent, Vector3 center, float radius, Color tint, Vector3 rotation)
            {
                if (headless) return;
                Torus("Orbit ring", parent, center, radius, 0.045f, tint, rotation);
            }

            private GameObject Shape(string name, PrimitiveType primitive, Transform parent, Vector3 position, Vector3 scale, Color tint, bool solid, float metal = 0, float smoothness = 0.4f, float glow = 0)
            {
                var obj = new GameObject(name); obj.transform.SetParent(parent, false); obj.transform.localPosition = position; obj.transform.localScale = scale;
                if (!headless)
                {
                    if (!meshes.TryGetValue(primitive, out var mesh))
                    {
                        var source = GameObject.CreatePrimitive(primitive); source.SetActive(false); mesh = source.GetComponent<MeshFilter>().sharedMesh;
                        if(Application.isPlaying)Object.Destroy(source);else Object.DestroyImmediate(source);
                        meshes[primitive] = mesh;
                    }
                    obj.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = obj.AddComponent<MeshRenderer>();
                    string key = ColorUtility.ToHtmlStringRGB(tint) + "/" + metal + "/" + smoothness + "/" + glow;
                    if (name == "Tree trunk" || name.StartsWith("Bench"))
                        renderer.sharedMaterial = LumenMaterials.GetSurface("wood", tint, Mathf.Max(scale.y, scale.x) * 0.5f);
                    else if (name.Contains("wall") || name.Contains("stone") || name.Contains("causeway") || name.Contains("column") || name == "Floating canopy" || name.Contains("checkpoint"))
                        renderer.sharedMaterial = LumenMaterials.GetSurface("stone", tint, Mathf.Max(scale.x, scale.z) * 0.4f);
                    else if (metal > 0 && glow == 0)
                        renderer.sharedMaterial = LumenMaterials.GetSurface("metal", tint, 1, metal, smoothness);
                    else renderer.sharedMaterial = LumenMaterials.Get(key, tint, metal, smoothness, glow);
                }
                if (solid)
                {
                    if (primitive == PrimitiveType.Cylinder)
                    {
                        // Unity's cylinder is a 20-sided, unit-diameter, two-unit-tall solid. A square envelope
                        // blocks invisible corners on columns and trunks; use the same static silhouette instead.
                        if (!cylinderCollisionMesh)
                        {
                            cylinderCollisionMesh = CylinderMesh(.5f, .5f, 2, 20);
                            var points = cylinderCollisionMesh.vertices;
                            for (int i = 0; i < points.Length; i++) points[i] += Vector3.up;
                            cylinderCollisionMesh.vertices = points;
                            cylinderCollisionMesh.RecalculateBounds();
                            cylinderCollisionMesh.name = "Numerion / shared unit cylinder collision";
                        }
                        obj.AddComponent<MeshCollider>().sharedMesh = cylinderCollisionMesh;
                    }
                    else obj.AddComponent<BoxCollider>().size = Vector3.one;
                }
                return obj;
            }

            private GameObject Disc(string name, Transform parent, Vector3 position, float radius, float height, Color tint, bool solid, float metal = 0, float smoothness = 0.4f)
            {
                var obj = new GameObject(name); obj.transform.SetParent(parent, false); obj.transform.localPosition = position;
                if (headless && !solid) return obj;
                Mesh mesh = CylinderMesh(radius, radius, height);
                if (solid) obj.AddComponent<MeshCollider>().sharedMesh = mesh;
                if (!headless)
                {
                    obj.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = obj.AddComponent<MeshRenderer>();
                    if (name == "Meadow") renderer.sharedMaterial = LumenMaterials.GetSurface("grass", tint, radius * 0.5f);
                    else if (solid) renderer.sharedMaterial = LumenMaterials.GetSurface("stone", tint, radius * 0.4f, metal, smoothness);
                    else renderer.sharedMaterial = LumenMaterials.Get(ColorUtility.ToHtmlStringRGB(tint) + "/" + metal + "/" + smoothness, tint, metal, smoothness);
                }
                return obj;
            }

            private void Cone(string name, Transform parent, Vector3 position, float top, float bottom, float height, Color tint)
            {
                if (headless) return;
                var obj = new GameObject(name); obj.transform.SetParent(parent, false); obj.transform.localPosition = position;
                obj.AddComponent<MeshFilter>().sharedMesh = CylinderMesh(top, bottom, height);
                obj.AddComponent<MeshRenderer>().sharedMaterial = LumenMaterials.Get(ColorUtility.ToHtmlStringRGB(tint), tint);
            }

            private static Mesh CylinderMesh(float topRadius, float bottomRadius, float height, int sides = 32)
            {
                int topStart = (sides + 1) * 2;
                int bottomStart = topStart + sides;
                int topCenter = bottomStart + sides;
                int bottomCenter = topCenter + 1;
                var vertices = new Vector3[bottomCenter + 1];
                var triangles = new int[sides * 12];
                var uv = new Vector2[vertices.Length];
                float sideHeight = height / (2 * Mathf.Max(topRadius, bottomRadius));
                for (int i = 0; i <= sides; i++)
                {
                    float angle = (i % sides) * Mathf.PI * 2 / sides;
                    Vector2 radial = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    var top = new Vector3(radial.x * topRadius, 0, radial.y * topRadius);
                    var bottom = new Vector3(radial.x * bottomRadius, -height, radial.y * bottomRadius);
                    vertices[i * 2] = top;
                    vertices[i * 2 + 1] = bottom;
                    // Caps and walls keep independent normals and UVs. The old cap UVs collapsed each wall face to a line.
                    float u = Mathf.PI * i / sides;
                    uv[i * 2] = new Vector2(u, sideHeight);
                    uv[i * 2 + 1] = new Vector2(u, 0);
                    if (i == sides) continue;
                    vertices[topStart + i] = top;
                    vertices[bottomStart + i] = bottom;
                    uv[topStart + i] = uv[bottomStart + i] = radial * .5f + Vector2.one * .5f;
                }
                vertices[topCenter] = Vector3.zero; vertices[bottomCenter] = Vector3.down * height;
                uv[topCenter] = uv[bottomCenter] = Vector2.one * 0.5f;
                for (int i = 0; i < sides; i++)
                {
                    int a = i * 2, b = a + 1, c = a + 2, d = a + 3, t = i * 12;
                    triangles[t] = a; triangles[t + 1] = c; triangles[t + 2] = b;
                    triangles[t + 3] = c; triangles[t + 4] = d; triangles[t + 5] = b;
                    int next = (i + 1) % sides;
                    triangles[t + 6] = topCenter; triangles[t + 7] = topStart + next; triangles[t + 8] = topStart + i;
                    triangles[t + 9] = bottomCenter; triangles[t + 10] = bottomStart + i; triangles[t + 11] = bottomStart + next;
                }
                var mesh = new Mesh { name = "Lumen deterministic island mesh", vertices = vertices, triangles = triangles, uv = uv };
                mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
