using System;
using Lumen.Core;
using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        public const string CompanionIsleName = "Ostrov spoločníkov";
        public const string CompanionIslePortalId = "companion-isle-portal";
        public const string CompanionIsleReturnId = "companion-isle-return";
        public const string CompanionIsleTrainerPrefix = "companion-isle-trainer-";
        public const float CompanionIsleRadius = 12;
        public static readonly Vector3 CompanionIsleCenter = new Vector3(-44, 0, 69);
        public static readonly Vector3 CompanionIsleHubPortal = new Vector3(-9, .04f, 11.1f);
        public static readonly Vector3 CompanionIsleHubArrival = new Vector3(-9, .15f, 13.6f);
        public static readonly Vector3 CompanionIsleArrival = CompanionIsleCenter + new Vector3(0, .15f, -7.9f);
        public static readonly Vector3 CompanionIsleReturn = CompanionIsleCenter + new Vector3(-4.1f, 0, -7.1f);
        internal static readonly Color CompanionIsleAccent = new Color(.34f, .73f, .61f);

        internal static OfflineTrainer TrainerForCompanionIsleStation(string stationId)
        {
            if (stationId == null || !stationId.StartsWith(CompanionIsleTrainerPrefix, StringComparison.Ordinal)) return null;
            return OfflineTrainerRules.Find(stationId.Substring(CompanionIsleTrainerPrefix.Length));
        }

        private sealed partial class Builder
        {
            private void CompanionIsle()
            {
                var island = MathGroup("Companion isle / trainer grove", root, CompanionIsleCenter);
                Disc("Companion isle meadow", island, Vector3.zero, CompanionIsleRadius, 1.45f, new Color(.38f, .60f, .47f), true);
                CompanionIslePortal(root, CompanionIsleHubPortal, CompanionIslePortalId, CompanionIsleName);
                CompanionIslePortal(island, CompanionIsleReturn - CompanionIsleCenter, CompanionIsleReturnId, "Návrat do akadémie");
                for (int i = 0; i < OfflineTrainerRules.Trainers.Count; i++)
                    CompanionIsleTrainer(island, OfflineTrainerRules.Trainers[i], i);
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 3; i++)
                        CompanionIsleTree(island, new Vector3(side * (i == 2 ? 6.8f : 8.9f), 0, -3.3f + i * 4.7f),
                            .56f + i * .08f, side < 0 ? 2 : 0);
                if (headless) return;

                IslandStonework(island, CompanionIsleRadius, CompanionIsleAccent);
                WorldLabels.Create(island, "OSTROV SPOLOČNÍKOV", new Vector3(0, 3.4f, 5.3f), .92f, cream);
                WorldLabels.Create(island, "Správne riešenie posilní tvoj ťah", new Vector3(0, 2.65f, 5.3f), .45f, cream);
                var arena = MathGroup("Companion isle / practice circle", island, new Vector3(0, 0, 5.5f));
                Disc("Pale arena paving", arena, Vector3.up * .042f, 3.15f, .04f, cream, false);
                Disc("Arena teal center", arena, Vector3.up * .063f, 2.82f, .018f, new Color(.18f, .44f, .42f), false);
                Torus("Bronze arena border", arena, Vector3.up * .078f, 2.71f, .035f, brass, Vector3.zero);
                Torus("Arena compass ring", arena, Vector3.up * .078f, .72f, .038f, cream, Vector3.zero);
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * Mathf.PI / 4;
                    Vector3 radial = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    var inlay = Shape("Arena compass point", PrimitiveType.Cube, arena, radial * 1.62f + Vector3.up * .08f,
                        new Vector3(.10f, .022f, i % 2 == 0 ? .77f : .38f), brass, false);
                    inlay.transform.localRotation = Quaternion.Euler(0, i * 45, 0);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 position = new Vector3(side * (.48f + i * .08f), .038f, -6.7f + i * 1.1f);
                        Disc("Lantern path marker", island, position, .13f, .03f, brass, false);
                    }
                    var marker = MathGroup("Crystal lantern", arena, new Vector3(side * 3.4f, 0, 0));
                    Shape("Crystal lantern stone base", PrimitiveType.Cube, marker, Vector3.up * .22f,
                        new Vector3(.48f, .44f, .48f), stone, false);
                    Shape("Crystal lantern glowing stone", PrimitiveType.Cube, marker, Vector3.up * .62f,
                        Vector3.one * .32f, CompanionIsleAccent, false, .12f, .6f, .7f).transform.localRotation = Quaternion.Euler(25, 45, 20);
                }
            }

            private void CompanionIsleTree(Transform island, Vector3 position, float scale, int style)
            {
                var tree = MathGroup("Companion isle tree", island, position);
                tree.localScale = Vector3.one * scale;
                var trunkObject = Shape("Companion grove trunk", PrimitiveType.Cylinder, tree, TreeTrunkCenter, TreeTrunkScale, trunk, true);
                if (!headless)
                {
                    trunkObject.GetComponent<MeshRenderer>().sharedMaterial = LumenMaterials.GetSurface("wood", trunk);
                    BuildTreeArt(tree, trunkObject, style, tree.position);
                }
            }

            private void CompanionIslePortal(Transform parent, Vector3 position, string id, string prompt)
            {
                var portal = MathGroup(prompt, parent, position);
                CompanionIsleStation(portal, id, prompt, 2.85f);
                for (int side = -1; side <= 1; side += 2)
                {
                    Shape("Companion portal stone pier", PrimitiveType.Cube, portal, new Vector3(side * 1.22f, 1.5f, 0),
                        new Vector3(.42f, 3f, .54f), cream, true);
                    if (!headless)
                        Shape("Companion portal bronze inset", PrimitiveType.Cube, portal, new Vector3(side * 1.22f, 1.52f, .29f),
                            new Vector3(.13f, 2.38f, .05f), brass, false, .55f);
                }
                Shape("Companion portal stone lintel", PrimitiveType.Cube, portal, new Vector3(0, 3.08f, 0),
                    new Vector3(2.96f, .36f, .62f), cream, true);
                if (headless) return;
                Disc("Companion portal mosaic", portal, Vector3.up * .065f, 1.01f, .025f, new Color(.19f, .39f, .40f), false);
                Torus("Companion portal verdigris halo", portal, Vector3.up * 1.54f, .97f, .071f, CompanionIsleAccent, new Vector3(90, 0, 0));
                WorldLabels.Create(portal, prompt, Vector3.up * 3.59f, .67f, cream);
            }

            private void CompanionIsleTrainer(Transform island, OfflineTrainer trainer, int index)
            {
                var position = index == 0 ? new Vector3(0, 0, -.2f) : new Vector3(index == 1 ? -5.25f : 5.25f, 0, 1.8f);
                string id = CompanionIsleTrainerPrefix + trainer.Id;
                Transform holder;
                if (headless) holder = MathGroup("Companion isle trainer / " + trainer.Name, island, position);
                else
                {
                    AvatarAppearance appearance = trainer.Id switch
                    {
                        "tobi" => new AvatarAppearance { ColorIndex = 4, SkinIndex = 3, Backpack = 0 },
                        "klara" => CampusResidents.Find("npc-klara").Appearance.Copy(),
                        _ => new AvatarAppearance { ColorIndex = 0, SkinIndex = 2, Hair = 1, Hat = 1, Backpack = 2 }
                    };
                    var avatar = AvatarFactory.Create(trainer.Name, appearance);
                    holder = avatar.transform;
                    holder.SetParent(island, false);
                    holder.localPosition = position;
                    Vector3 towardArrival = CompanionIsleArrival - CompanionIsleCenter - position;
                    towardArrival.y = 0;
                    holder.localRotation = Quaternion.LookRotation(towardArrival);
                    var species = CompanionRules.Find(trainer.LeadSpecies);
                    WorldLabels.Create(holder, species.Name + " · " + CurriculumLabels.SubjectName(trainer.Topic),
                        Vector3.up * 2.8f, .42f, cream);
                    var mentor = holder.gameObject.AddComponent<NpcMentorMotion>();
                    mentor.Initialize(avatar, id);
                    holder.gameObject.AddComponent<ResidentCompanion>().Initialize(mentor, species.Visual);
                    Disc("Trainer meeting marker", island, position + Vector3.up * .033f, 1.12f, .02f, CompanionIsleAccent, false);
                }
                CompanionIsleStation(holder, id, "Vyzvať: " + trainer.Name, 2.8f);
            }

            private void CompanionIsleStation(Transform node, string id, string prompt, float radius)
            {
                var station = node.gameObject.AddComponent<InteractiveStation>();
                station.Id = id;
                station.Subject = "math";
                station.Mode = "companion-isle";
                station.Prompt = prompt;
                station.InteractionRadius = radius;
                layout.Stations.Add(station);
            }
        }
    }
}
