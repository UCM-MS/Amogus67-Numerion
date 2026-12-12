using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private sealed class ShortcutMeshes
            {
                public Mesh Deck, Border, Chevrons;
            }

            private static readonly ShortcutMeshes[] shortcutMeshes = new ShortcutMeshes[RaceTracks.Count];
            private static readonly Color ShortcutGold = new Color32(243, 197, 110, 255);

            private void DrawRaceShortcuts(Transform parent, RaceTrack track)
            {
                var meshes = shortcutMeshes[track.Index] ??= BuildShortcutMeshes(track);
                Color deck = track.Index switch
                {
                    1 => new Color(.43f, .31f, .22f),
                    2 => new Color(.27f, .32f, .49f),
                    3 => new Color(.37f, .23f, .19f),
                    _ => new Color(.26f, .43f, .37f)
                };
                var frame = Color.Lerp(deck, ShortcutGold, .52f);
                string title = "Shortcut " + track.Index;
                RaceMesh(parent, "Shortcut driving deck", meshes.Deck, LumenMaterials.Get(title + " deck", deck, .06f, .32f));
                RaceMesh(parent, "Shortcut inset edge and joints", meshes.Border, LumenMaterials.Get(title + " border", frame, .12f, .45f));
                RaceMesh(parent, "Shortcut guide chevrons", meshes.Chevrons, LumenMaterials.Get("Shortcut gold", ShortcutGold, .08f, .52f, .34f));

                foreach (var route in track.Shortcuts)
                    PlaceShortcutDirection(parent, track, route, deck);
            }

            private static ShortcutMeshes BuildShortcutMeshes(RaceTrack track)
            {
                var deck = new CampusMeshDraft();
                var border = new CampusMeshDraft();
                var arrows = new CampusMeshDraft();
                Vector3 origin = track.Island;
                float merge = track.RoadHalfWidth * track.RoadHalfWidth * .42f;
                foreach (var route in track.Shortcuts)
                {
                    float width = route.HalfWidth;
                    for (int i = 0; i + 1 < route.Line.Count; i++)
                    {
                        var a = route.Line[i]; var b = route.Line[i + 1];
                        // The gold path disappears below main-course paint at both merges.
                        Ribbon(deck, origin, a, b, -width, width, .027f);
                        if (track.MainLineDistanceSquared(a.Position) < merge || track.MainLineDistanceSquared(b.Position) < merge)
                            continue;
                        Ribbon(border, origin, a, b, -width, -width + .13f, .044f);
                        Ribbon(border, origin, a, b, width - .13f, width, .044f);
                        if (i % 3 == 0) Tile(border, origin, a, -width + .13f, width - .13f, -.035f, .035f, .033f);
                        if (i % 5 != 0) continue;
                        arrows.Quad(At(origin, a, -.61f, -.32f, .061f), At(origin, a, -.61f, -.17f, .061f),
                            At(origin, a, 0, .23f, .061f), At(origin, a, 0, .06f, .061f));
                        arrows.Quad(At(origin, a, 0, .06f, .061f), At(origin, a, 0, .23f, .061f),
                            At(origin, a, .61f, -.17f, .061f), At(origin, a, .61f, -.32f, .061f));
                    }
                }
                return new ShortcutMeshes
                {
                    Deck = deck.ToMesh(track.Name + " shortcut road"),
                    Border = border.ToMesh(track.Name + " shortcut lane edging"),
                    Chevrons = arrows.ToMesh(track.Name + " shortcut arrows")
                };
            }

            private void PlaceShortcutDirection(Transform parent, RaceTrack track, RaceShortcut route, Color deck)
            {
                for (int i = 3; i < route.Line.Count / 2; i++)
                {
                    var branch = route.Line[i];
                    Vector3 side = branch.Right * (route.HalfWidth + .52f);
                    Vector3 first = branch.Position + side, second = branch.Position - side;
                    Vector3 candidate = track.MainLineDistanceSquared(first) > track.MainLineDistanceSquared(second)
                        ? first : second;
                    if (track.OnRoad(candidate) || track.NearShortcut(candidate, .18f)) continue;

                    var sign = new GameObject("Skratka · " + route.Name).transform;
                    sign.SetParent(parent, false);
                    sign.SetPositionAndRotation(candidate, Quaternion.LookRotation(branch.Forward));
                    Shape("Brass route post", PrimitiveType.Cube, sign, Vector3.up * .70f, new Vector3(.11f, 1.40f, .11f),
                        ShortcutGold, false, .31f);
                    Shape("Shortcut direction plaque", PrimitiveType.Cube, sign, Vector3.up * 1.49f, new Vector3(1.31f, .32f, .12f),
                        deck, false, .04f);
                    WorldLabels.Create(sign, "SKRATKA", new Vector3(0, 1.56f, -.075f), .22f, ShortcutGold);
                    return;
                }
            }
        }
    }
}
