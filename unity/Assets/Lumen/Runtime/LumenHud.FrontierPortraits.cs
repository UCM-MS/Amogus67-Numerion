using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private void DrawMachorPortrait(Transform art, LumenPetPortraitAtlas atlas, bool locked)
        {
            var bark = new Color32(83, 52, 36, 255);
            var horn = new Color32(203, 144, 72, 255);
            var tip = new Color32(252, 209, 128, 255);
            var jade = new Color32(47, 109, 83, 255);
            var lichen = new Color32(134, 168, 87, 255);
            var pale = new Color32(230, 210, 158, 255);
            Sprite oval = atlas.Circle, triangle = atlas.Triangle;

            PortraitShape(art, "Machor saddle", oval, 0, -22, 71, 53, jade, locked);
            PortraitShape(art, "Machor chest ruff", triangle, 0, -27, 55, 45, lichen, locked, 180);
            for (int side = -1; side <= 1; side += 2)
            {
                PortraitShape(art, "Amber antler stem", rounded, side * 34, 42, 9, 39, horn, locked, -side * 25);
                PortraitShape(art, "Tall antler tine", rounded, side * 39, 53, 5, 26, tip, locked, -side * 2);
                PortraitShape(art, "Antler fork", rounded, side * 48, 48, 5, 23, horn, locked, -side * 39);
                PortraitShape(art, "Inner antler tine", rounded, side * 31, 54, 5, 17, tip, locked, side * 19);
                PortraitShape(art, "Pointed velvet ear", oval, side * 36, 29, 34, 15, jade, locked, side * 25);
                PortraitShape(art, "Velvet ear lining", oval, side * 39, 30, 19, 6, horn, locked, side * 25);
                PortraitShape(art, "Machor hoof", rounded, side * 19, -44, 18, 13, bark, locked);
            }

            PortraitShape(art, "Machor moss face", oval, 0, 12, 69, 59, jade, locked);
            PortraitShape(art, "Leaf shaped forehead plate", triangle, 0, 27, 46, 30, lichen, locked, 180);
            PortraitShape(art, "Machor moss bud", oval, -13, 35, 13, 9, tip, locked, 19);
            PortraitShape(art, "Machor moss bud", oval, 12, 32, 10, 7, lichen, locked, -29);
            PortraitShape(art, "Machor tapered muzzle", oval, 0, -8, 47, 28, pale, locked);
            PortraitEyes(art, atlas, 19, 12, 11, 14, tip, locked);
            PortraitEyes(art, atlas, 18, 12, 6, 10, bark, locked);
            PortraitEyes(art, atlas, 17, 15, 3, 3, pale, locked);
            PortraitShape(art, "Machor bark nose", oval, 0, -3, 14, 8, bark, locked);
            PortraitShape(art, "Machor short smile", oval, 0, -13, 14, 6, bark, locked);
            PortraitShape(art, "Machor smile curve", oval, 0, -11, 13, 5, pale, locked);
        }

        private void DrawKvapkaPortrait(Transform art, LumenPetPortraitAtlas atlas, bool locked)
        {
            var deepBlue = new Color32(43, 113, 159, 255);
            var blue = new Color32(83, 183, 224, 255);
            var water = new Color32(149, 229, 238, 255);
            var coral = new Color32(225, 95, 125, 255);
            var blush = new Color32(250, 160, 164, 255);
            var dark = new Color32(29, 54, 86, 255);
            Sprite oval = atlas.Circle;

            PortraitShape(art, "Kvapka forked paddle tail", oval, 37, -25, 42, 15, deepBlue, locked, 26);
            PortraitShape(art, "Kvapka bright tail lobe", oval, 47, -16, 24, 9, water, locked, 39);
            PortraitShape(art, "Kvapka bright tail lobe", oval, 48, -25, 23, 9, blue, locked, 1);
            PortraitShape(art, "Kvapka belly", oval, 0, -25, 64, 41, deepBlue, locked);
            PortraitShape(art, "Kvapka pale bib", oval, -1, -26, 44, 35, water, locked);
            for (int side = -1; side <= 1; side += 2)
            {
                PortraitShape(art, "Webbed foot", oval, side * 27, -41, 23, 13, blue, locked, side * 15);
                PortraitShape(art, "Upper coral gill", oval, side * 39, 32, 39, 11, coral, locked, side * 43);
                PortraitShape(art, "Middle coral gill", oval, side * 46, 20, 41, 11, coral, locked, side * 17);
                PortraitShape(art, "Lower coral gill", oval, side * 45, 7, 32, 11, coral, locked, -side * 13);
                PortraitShape(art, "Pale upper gill tip", oval, side * 48, 42, 15, 6, blush, locked, side * 43);
                PortraitShape(art, "Pale mid gill tip", oval, side * 57, 25, 11, 6, blush, locked, side * 17);
            }

            PortraitShape(art, "Kvapka round face", oval, 0, 11, 83, 54, blue, locked);
            PortraitShape(art, "Kvapka pale muzzle", oval, 0, -2, 58, 24, water, locked);
            PortraitEyes(art, atlas, 19, 13, 11, 14, dark, locked);
            PortraitEyes(art, atlas, 17, 16, 3, 4, water, locked);
            PortraitShape(art, "Kvapka grin", oval, 0, -4, 21, 10, dark, locked);
            PortraitShape(art, "Kvapka smile curve", oval, 0, -2, 20, 9, water, locked);
            PortraitShape(art, "Left cheek freckles", oval, -24, -1, 7, 4, blush, locked);
            PortraitShape(art, "Right cheek freckles", oval, 24, -1, 7, 4, blush, locked);
        }

        private void DrawIskrovecPortrait(Transform art, LumenPetPortraitAtlas atlas, bool locked)
        {
            var dark = new Color32(67, 48, 52, 255);
            var copper = new Color32(163, 77, 35, 255);
            var ochre = new Color32(228, 143, 53, 255);
            var marigold = new Color32(255, 207, 97, 255);
            var glint = new Color32(255, 239, 147, 255);
            Sprite oval = atlas.Circle, triangle = atlas.Triangle;

            PortraitShape(art, "Iskrovec arched tail", oval, -33, -23, 48, 18, copper, locked, -22);
            PortraitShape(art, "Iskrovec tail tip", triangle, -49, -13, 20, 32, ochre, locked, 31);
            PortraitShape(art, "Iskrovec back shell", oval, -3, -23, 80, 48, copper, locked, 9);
            PortraitShape(art, "Iskrovec exposed belly", oval, 11, -28, 53, 33, marigold, locked, 7);
            PortraitShape(art, "Rock-scaled rear paw", rounded, -30, -39, 28, 11, dark, locked, 9);
            PortraitShape(art, "Rock-scaled forepaw", rounded, 22, -41, 23, 12, dark, locked, -11);

            // Alternating angles make a stepped crown even when the preview is small.
            PortraitShape(art, "Rear lightning spine", triangle, -34, 26, 27, 45, ochre, locked, 26);
            PortraitShape(art, "Tall lightning spine", triangle, -14, 41, 27, 52, marigold, locked, 16);
            PortraitShape(art, "Pale lightning spine ridge", triangle, -13, 48, 13, 28, glint, locked, 14);
            PortraitShape(art, "Forward lightning spine", triangle, 6, 32, 20, 40, ochre, locked, -15);
            PortraitShape(art, "Iskrovec copper face", oval, 9, 8, 74, 56, ochre, locked, -7);
            PortraitShape(art, "Iskrovec brow plate", triangle, -6, 27, 29, 24, copper, locked, 164);
            PortraitShape(art, "Iskrovec pale wedge muzzle", oval, 18, -5, 57, 23, marigold, locked, -6);
            PortraitShape(art, "Left smoky eye rim", oval, -13, 12, 16, 15, dark, locked, -17);
            PortraitShape(art, "Right smoky eye rim", oval, 23, 11, 14, 14, dark, locked, 13);
            PortraitShape(art, "Left spark eye", oval, -12, 12, 9, 9, glint, locked);
            PortraitShape(art, "Right spark eye", oval, 24, 11, 8, 9, glint, locked);
            PortraitShape(art, "Left spark pupil", oval, -11, 12, 3, 5, dark, locked, -10);
            PortraitShape(art, "Right spark pupil", oval, 25, 11, 3, 5, dark, locked, -10);
            PortraitShape(art, "Iskrovec copper nose", rounded, 17, -2, 13, 5, copper, locked, -7);
            PortraitShape(art, "Iskrovec smile", rounded, 8, -10, 16, 3, copper, locked, 11);
        }

        private void DrawKrysolitPortrait(Transform art, LumenPetPortraitAtlas atlas, bool locked)
        {
            var plum = new Color32(76, 55, 118, 255);
            var violet = new Color32(139, 104, 195, 255);
            var amethyst = new Color32(184, 151, 232, 255);
            var ice = new Color32(117, 218, 234, 255);
            var frost = new Color32(212, 243, 236, 255);
            var pupil = new Color32(32, 33, 74, 255);
            Sprite oval = atlas.Circle, triangle = atlas.Triangle;

            PortraitShape(art, "Krysolit curved tail", oval, -35, -27, 44, 15, plum, locked, -16);
            PortraitShape(art, "Krysolit tail blade", triangle, -51, -16, 17, 24, ice, locked, 28);
            PortraitShape(art, "Krysolit violet back", oval, 1, -24, 76, 46, plum, locked);
            PortraitShape(art, "Krysolit lower ruff", oval, 5, -29, 44, 34, amethyst, locked);
            for (int side = -1; side <= 1; side += 2)
            {
                PortraitShape(art, "Gecko toe pad", oval, side * 30, -41, 24, 12, violet, locked);
                PortraitShape(art, "Outer crystal horn", triangle, side * 29, 41, 27, 48, amethyst, locked, -side * 20);
                PortraitShape(art, "Horn refracted face", triangle, side * 32, 47, 14, 31, frost, locked, -side * 20);
                PortraitShape(art, "Side crystal fin", triangle, side * 39, 9, 30, 32, ice, locked, -side * 72);
            }

            PortraitShape(art, "Krysolit lavender gecko face", oval, 0, 10, 77, 57, violet, locked);
            PortraitShape(art, "Gecko pale lower face", oval, 0, -6, 52, 23, frost, locked);
            PortraitShape(art, "Broad central crystal facet", triangle, 0, 38, 29, 43, ice, locked);
            PortraitShape(art, "Narrow central crystal facet", triangle, 3, 41, 12, 30, frost, locked, 12);
            PortraitEyes(art, atlas, 19, 13, 12, 16, ice, locked);
            PortraitEyes(art, atlas, 18, 13, 5, 12, pupil, locked);
            PortraitShape(art, "Krysolit gecko nostril", oval, -8, 0, 4, 3, plum, locked);
            PortraitShape(art, "Krysolit gecko nostril", oval, 8, 0, 4, 3, plum, locked);
            PortraitShape(art, "Krysolit grin", oval, 0, -8, 17, 8, plum, locked);
            PortraitShape(art, "Krysolit smile curve", oval, 0, -6, 16, 7, frost, locked);
        }
    }
}
