using System.Collections.Generic;
using UnityEngine;

namespace Lumen.World
{
    public sealed partial class CampusWildlife
    {
        internal const int DistrictCount = 10;
        private static readonly Color FeatherInk = new Color(.15f, .25f, .31f);
        private static readonly Bounds DistrictFlightBounds = new Bounds(new Vector3(0, 3.5f, 0), new Vector3(17, 9, 13));
        private readonly List<DistrictFlight> districts = new List<DistrictFlight>(DistrictCount);

        private enum Animal { Bird, Moth, Dragonfly, Beetle }

        private readonly struct DistrictHabitat
        {
            public readonly string Name;
            public readonly Color Accent;
            public readonly Animal High, Low;

            public DistrictHabitat(string name, Color accent, Animal high, Animal low)
            {
                Name = name;
                Accent = accent;
                High = high;
                Low = low;
            }
        }

        private static readonly DistrictHabitat[] SchoolHabitats =
        {
            new DistrictHabitat("Canal swallows and damselflies", new Color(.57f, .97f, .88f), Animal.Bird, Animal.Dragonfly),
            new DistrictHabitat("Copper-winged meadow moths", new Color(1f, .61f, .31f), Animal.Moth, Animal.Beetle),
            new DistrictHabitat("Amethyst garden damselflies", new Color(.78f, .68f, 1f), Animal.Dragonfly, Animal.Moth),
            new DistrictHabitat("Clay terrace swallows and ladybirds", new Color(1f, .42f, .35f), Animal.Bird, Animal.Beetle),
            new DistrictHabitat("Orchard butterflies and emerald beetles", new Color(.90f, 1f, .53f), Animal.Moth, Animal.Beetle),
            new DistrictHabitat("Cliffside swallows and blue skimmers", new Color(.57f, .80f, 1f), Animal.Bird, Animal.Dragonfly)
        };

        private static readonly DistrictHabitat[] ExpeditionHabitats =
        {
            new DistrictHabitat("Tidepool damselflies", new Color(.49f, .98f, .82f), Animal.Dragonfly, Animal.Moth),
            new DistrictHabitat("Ruin swallow and sandstone beetles", new Color(.98f, .59f, .33f), Animal.Bird, Animal.Beetle),
            new DistrictHabitat("Observatory moths", new Color(.84f, .71f, 1f), Animal.Moth, Animal.Moth)
        };

        private sealed class DistrictFlight
        {
            public readonly MeshRenderer SilhouetteRenderer, MarksRenderer;
            public readonly WildlifeMesh Silhouette, Marks;
            public readonly DistrictHabitat Habitat;
            public readonly float Seed;
            public readonly int Count;
            public bool Visible;

            public DistrictFlight(MeshRenderer silhouetteRenderer, MeshRenderer marksRenderer, WildlifeMesh silhouette,
                WildlifeMesh marks, DistrictHabitat habitat, float seed, int count)
            {
                SilhouetteRenderer = silhouetteRenderer;
                MarksRenderer = marksRenderer;
                Silhouette = silhouette;
                Marks = marks;
                Habitat = habitat;
                Seed = seed;
                Count = count;
            }

            public Animal Species(int index) => index == 0 || (Count == 4 && index == 2) ? Habitat.High : Habitat.Low;
        }

        private void InitializeDistrictFlights()
        {
            bool handheld = Application.isMobilePlatform || Application.platform == RuntimePlatform.WebGLPlayer;
            for (int index = 0; index < SchoolHabitats.Length; index++)
            {
                Vector3 position = AcademyWorld.SectionPositions[index];
                Vector3 inward = -position.normalized;
                Vector3 side = Vector3.Cross(Vector3.up, inward) * (index % 2 == 0 ? 1 : -1);
                // Fauna occupy the meadow shoulder beside the bridge approach, before the arcade.
                AddDistrict(SchoolHabitats[index], position + inward * 10.2f + side * 4.2f,
                    inward, index, handheld ? 3 : 4);
            }

            for (int index = 0; index < ExpeditionHabitats.Length; index++)
            {
                Vector3 centre = AcademyWorld.ExpeditionCenters[index];
                Vector3 arrivalSide = index == 2 ? Vector3.forward : Vector3.back;
                AddDistrict(ExpeditionHabitats[index], centre + arrivalSide * 3.35f + Vector3.left * 3.2f,
                    arrivalSide, index + SchoolHabitats.Length, handheld ? 2 : 3);
            }

            var grove = new DistrictHabitat("Companion grove amber butterflies", new Color(1f, .73f, .32f), Animal.Moth, Animal.Dragonfly);
            AddDistrict(grove, AcademyWorld.CompanionIsleCenter + new Vector3(3.15f, 0, -3.2f),
                Vector3.forward, DistrictCount - 1, handheld ? 3 : 4);
        }

        private void AddDistrict(DistrictHabitat habitat, Vector3 centre, Vector3 inward, int seed, int count)
        {
            int highCount = count == 4 ? 2 : 1;
            int lowCount = count - highCount;
            (int highShape, int highMarks) = TriangleCounts(habitat.High);
            (int lowShape, int lowMarks) = TriangleCounts(habitat.Low);
            var silhouette = new WildlifeMesh(habitat.Name, highShape * highCount + lowShape * lowCount, DistrictFlightBounds);
            var marks = new WildlifeMesh(habitat.Name + " colours", highMarks * highCount + lowMarks * lowCount, DistrictFlightBounds);
            var skin = Render("District fauna / " + habitat.Name, silhouette.Mesh, FeatherInk);
            var colour = Render("District markings / " + habitat.Name, marks.Mesh, habitat.Accent);
            Quaternion direction = Quaternion.LookRotation(inward, Vector3.up);
            skin.transform.SetLocalPositionAndRotation(centre, direction);
            colour.transform.SetLocalPositionAndRotation(centre, direction);
            skin.enabled = colour.enabled = false;
            var district = new DistrictFlight(skin, colour, silhouette, marks, habitat, seed * 1.79f, count);
            districts.Add(district);
            DrawDistrict(district, 0);
        }

        private void AdvanceDistrictFlights(Vector3? camera, bool moving)
        {
            if (!camera.HasValue) return;
            float time = (float)(clock / FlightCycleSeconds * Tau);
            foreach (var district in districts)
            {
                float range = district.Visible ? 38 : 34;
                bool near = (camera.Value - district.SilhouetteRenderer.transform.position).sqrMagnitude < range * range;
                if (district.Visible != near)
                {
                    district.Visible = near;
                    district.SilhouetteRenderer.enabled = district.MarksRenderer.enabled = near;
                }
                if (near && moving) DrawDistrict(district, time);
            }
        }

        private static void DrawDistrict(DistrictFlight district, float time)
        {
            var silhouette = district.Silhouette;
            var marks = district.Marks;
            silhouette.Begin();
            marks.Begin();
            for (int index = 0; index < district.Count; index++)
            {
                var species = district.Species(index);
                float phase = district.Seed + index * 2.13f;
                switch (species)
                {
                    case Animal.Bird:
                        DrawDistrictBird(silhouette, marks, time, phase, index);
                        break;
                    case Animal.Moth:
                        DrawMoth(silhouette, marks, time, phase, index);
                        break;
                    case Animal.Dragonfly:
                        DrawDragonfly(silhouette, marks, time, phase, index);
                        break;
                    case Animal.Beetle:
                        DrawBeetle(silhouette, marks, time, phase, index);
                        break;
                }
            }
            silhouette.Upload();
            marks.Upload();
        }

        private static (int Shape, int Marks) TriangleCounts(Animal species) => species switch
        {
            Animal.Bird => (32, 8),
            Animal.Moth => (16, 20),
            Animal.Dragonfly => (8, 20),
            Animal.Beetle => (36, 8),
            _ => throw new System.ArgumentOutOfRangeException(nameof(species))
        };

        private static void DrawDistrictBird(WildlifeMesh body, WildlifeMesh marks, float time, float phase, int index)
        {
            float orbit = time * 11 + phase;
            float swell = time * 19 + phase;
            float arc = time * 43 + phase;
            float burst = Mathf.SmoothStep(0, 1, (Mathf.Cos(arc) + .42f) / 1.12f);
            float flap = Mathf.Sin(time * 490 + phase);
            float bank = -18 + Mathf.Sin(swell) * 8;
            Vector3 centre = new Vector3(Mathf.Sin(orbit) * 4.7f, 4.3f + index * .46f + Mathf.Sin(swell) * .44f,
                Mathf.Cos(orbit) * 2.25f);
            Vector3 heading = new Vector3(Mathf.Cos(orbit) * 51.7f, Mathf.Cos(swell) * 8.36f, -Mathf.Sin(orbit) * 24.75f);
            var pose = new FlightPose(centre, Quaternion.LookRotation(heading) * Quaternion.Euler(0, 0, bank), .88f + index * .09f);
            DrawSwallow(body, marks, pose, bank, Mathf.Lerp(8, flap * 42 + 6, burst),
                Mathf.Lerp(-6, Mathf.Sin(time * 490 + phase - .7f) * 22, burst), burst, true);
        }

        private static void DrawMoth(WildlifeMesh body, WildlifeMesh marks, float time, float phase, int index)
        {
            float orbit = time * (12 + index) + phase;
            float glide = time * 26 + phase * 2;
            Vector3 centre = new Vector3(-1.1f + Mathf.Sin(orbit) * 1.72f + Mathf.Sin(glide) * .24f,
                1.03f + index * .13f + Mathf.Sin(glide) * .33f, Mathf.Cos(orbit) * 1.5f);
            Vector3 bearing = new Vector3(Mathf.Cos(orbit) * 19 + Mathf.Cos(glide) * 4, Mathf.Cos(glide) * 6, -Mathf.Sin(orbit) * 17);
            Quaternion rotation = Quaternion.LookRotation(bearing) * Quaternion.Euler(0, 0, Mathf.Sin(glide) * 17);
            var pose = new FlightPose(centre, rotation, .98f + .08f * index);
            body.Body(pose.At(0, .01f, .125f), pose.At(0, 0, -.136f), pose.At(0, .033f, .02f),
                pose.At(0, -.03f, 0), pose.At(-.033f, 0, .03f), pose.At(.033f, 0, .03f));
            float fold = 32 + Mathf.Sin(time * 684 + phase) * 43 + Mathf.Sin(time * 1368 + phase) * 8;
            for (int side = -1; side <= 1; side += 2)
            {
                var wing = new FlightPose(centre, rotation * Quaternion.AngleAxis(side * fold, Vector3.forward), pose.Scale);
                var leading = wing.At(side * .032f, 0, .08f);
                var tip = wing.At(side * .304f, .007f, .116f);
                var notch = wing.At(side * .252f, 0, -.052f);
                var hind = wing.At(side * .181f, .013f, -.172f);
                var trailing = wing.At(side * .035f, 0, -.112f);
                var blade = wing.At(side * .152f, .02f, -.017f);
                marks.TwoSided(leading, tip, blade);
                marks.TwoSided(tip, notch, blade);
                marks.TwoSided(notch, hind, blade);
                marks.TwoSided(hind, trailing, blade);
                marks.TwoSided(trailing, leading, blade);
                body.TwoSided(wing.At(side * .09f, .027f, -.015f), wing.At(side * .21f, .028f, .076f),
                    wing.At(side * .172f, .026f, -.09f));
                body.TwoSided(pose.At(side * .009f, .018f, .090f), pose.At(side * .026f, .025f, .12f),
                    pose.At(side * .069f, .067f, .191f));
            }
        }

        private static void DrawDragonfly(WildlifeMesh body, WildlifeMesh marks, float time, float phase, int index)
        {
            float turn = time * 13 + phase;
            float dart = time * 38 + phase;
            float track = turn + Mathf.Sin(dart) * .30f;
            float lift = time * 34 + phase * 1.2f;
            Vector3 centre = new Vector3(1.1f + Mathf.Sin(track) * 2.6f, 1.38f + Mathf.Sin(lift) * .27f + index * .13f,
                Mathf.Cos(track) * 2.05f + Mathf.Sin(dart) * .20f);
            Vector3 bearing = new Vector3(Mathf.Cos(track) * 2.6f, Mathf.Cos(lift) * .68f, -Mathf.Sin(track) * 2.05f);
            var pose = new FlightPose(centre, Quaternion.LookRotation(bearing) * Quaternion.Euler(0, 0, Mathf.Sin(dart) * 13),
                .94f + index * .11f);
            body.Body(pose.At(0, .036f, .158f), pose.At(0, -.012f, -.36f), pose.At(0, .046f, .057f),
                pose.At(0, -.035f, .054f), pose.At(-.040f, 0, .06f), pose.At(.040f, 0, .06f));
            for (int side = -1; side <= 1; side += 2)
            {
                marks.TwoSided(pose.At(0, .046f, .074f), pose.At(side * .06f, .025f, .132f), pose.At(0, .047f, .174f));
                for (int pair = 0; pair < 2; pair++)
                {
                    float flap = Mathf.Sin(time * 1054 + phase + pair * .91f) * 29;
                    float attachment = .062f - pair * .105f;
                    var wing = new FlightPose(pose.At(side * .025f, .019f, attachment),
                        pose.Rotation * Quaternion.AngleAxis(side * flap, Vector3.forward), pose.Scale);
                    marks.Quad(wing.At(0, 0, .035f), wing.At(side * (.365f - pair * .04f), .036f, -.034f - pair * .047f),
                        wing.At(side * .282f, .019f, -.10f - pair * .049f), wing.At(0, 0, -.032f));
                }
            }
        }

        private static void DrawBeetle(WildlifeMesh body, WildlifeMesh marks, float time, float phase, int index)
        {
            float route = time * 6 + phase;
            float step = time * 470 + phase;
            Vector3 ground = new Vector3((index % 2 == 0 ? -.9f : .9f) + Mathf.Sin(route) * .94f,
                .075f + Mathf.Abs(Mathf.Sin(step)) * .01f, Mathf.Cos(route) * .82f + 1.55f);
            Vector3 heading = new Vector3(Mathf.Cos(route) * .94f, 0, -Mathf.Sin(route) * .82f);
            var pose = new FlightPose(ground, Quaternion.LookRotation(heading), 1.05f + index * .055f);
            body.Body(pose.At(0, .01f, .23f), pose.At(0, .012f, -.21f), pose.At(0, .102f, -.02f),
                pose.At(0, -.012f, .01f), pose.At(-.105f, .012f, .012f), pose.At(.105f, .012f, .012f));
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 shellNose = pose.At(side * .013f, .049f, .126f);
                Vector3 edge = pose.At(side * .142f, .065f, -.035f);
                Vector3 crest = pose.At(side * .013f, .143f, -.035f);
                Vector3 rear = pose.At(side * .010f, .053f, -.215f);
                marks.TwoSided(shellNose, edge, crest);
                marks.TwoSided(crest, edge, rear);
                body.TwoSided(pose.At(side * .023f, .011f, .182f), pose.At(side * .055f, .024f, .224f),
                    pose.At(side * .097f, .072f, .277f));
                for (int pair = 0; pair < 3; pair++)
                {
                    float offset = Mathf.Sin(step + pair * Mathf.PI + side * Mathf.PI * .5f) * .038f;
                    float along = .096f - pair * .096f;
                    Vector3 root = pose.At(side * .084f, .028f, along);
                    Vector3 joint = pose.At(side * .15f, .045f, along - .014f + offset);
                    Vector3 toe = pose.At(side * .216f, -.034f, along - .07f + offset * 1.6f);
                    Vector3 thickness = pose.Rotation * Vector3.up * .017f;
                    body.TwoSided(root, joint, joint + thickness);
                    body.TwoSided(joint, toe, joint + thickness);
                }
            }
        }
    }
}
