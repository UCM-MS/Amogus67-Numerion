using Lumen.Core;
using UnityEngine;

namespace Lumen.World
{
    public sealed partial class AvatarVisual
    {
        private Transform scarfTail;

        private void BuildWardrobe(Color outfit, Color dark, Color pale)
        {
            Color brass = new Color(.73f, .58f, .34f);
            Color enamel = new Color(.23f, .75f, .76f);
            int look = Appearance.Accessory;
            int jacketStyle = WardrobeCatalog.GetSlot(look, WardrobeSlot.Jacket);
            if (look == 0)
            {
                BuildHat(outfit, pale, LumenMaterials.Wrap(Appearance.Hat, 4));
                BuildBackpack(outfit, dark, LumenMaterials.Wrap(Appearance.Backpack, 4), jacketStyle);
            }

            switch (WardrobeCatalog.GetSlot(look, WardrobeSlot.Head))
            {
                case 1: BuildHat(outfit, pale, 1); break;
                case 3: BuildHat(outfit, pale, 2); break;
                case 6: AvatarCraftDetails.AddHeadset(head, dark, new Color(.42f, .47f, .49f), enamel); break;
                case 8: AvatarCraftDetails.AddHood(head, Color.Lerp(outfit, dark, .32f), pale); break;
                case 16: AvatarCraftDetails.AddAirshipCap(head); break;
                case 17: AvatarCraftDetails.AddSunwatchHelmet(head); break;
                case 28: AvatarCraftDetails.AddNavigatorHat(head); break;
            }
            switch (WardrobeCatalog.GetSlot(look, WardrobeSlot.Face))
            {
                case 4: AvatarCraftDetails.AddGlasses(head, brass); break;
                case 9: AvatarCraftDetails.AddGoggles(head, dark, brass); break;
                case 18: AvatarCraftDetails.AddSurveyVisor(head); break;
                case 19: AvatarCraftDetails.AddJadeMonocle(head); break;
                case 29: AvatarCraftDetails.AddMirrorGlasses(head); break;
            }
            switch (WardrobeCatalog.GetSlot(look, WardrobeSlot.Neck))
            {
                case 5: scarfTail = AvatarCraftDetails.AddScarf(model, Color.Lerp(outfit, new Color(.25f, .12f, .10f), .30f), pale); break;
                case 10: scarfTail = AvatarCraftDetails.AddBandana(model, Color.Lerp(outfit, new Color(.83f, .29f, .19f), .67f), pale); break;
                case 20: scarfTail = AvatarCraftDetails.AddWindBraid(model); break;
                case 21: AvatarCraftDetails.AddCompassPendant(model); break;
                case 30: scarfTail = AvatarCraftDetails.AddTidalKnot(model); break;
            }
            switch (WardrobeCatalog.GetSlot(look, WardrobeSlot.Back))
            {
                case 2: BuildBackpack(outfit, dark, 1, jacketStyle); break;
                case 7: capeHem = AvatarCraftDetails.AddExpeditionCape(model, Color.Lerp(outfit, new Color(.12f, .21f, .25f), .25f), brass); break;
                case 11: AvatarCraftDetails.AddTrailPack(model, Color.Lerp(outfit, dark, .5f), pale, jacketStyle); break;
                case 22: fieldPack = AvatarCraftDetails.AddSurveySatchel(model, jacketStyle); break;
                case 23: fieldPack = AvatarCraftDetails.AddExplorerAstrolabe(model, jacketStyle); break;
                case 31: fieldPack = AvatarCraftDetails.AddMirrorPrism(model, jacketStyle); break;
            }
        }

        private void AdvanceWardrobeCraft()
        {
            if (!scarfTail) return;
            float flutter = Mathf.Sin(craftClock * 2.1f + gait) * (.7f + locomotion * 3.1f);
            // Forward-hanging cloth lifts away from the jacket during a stride.
            scarfTail.localRotation = Quaternion.Euler(flutter - locomotion * 6,
                turnWeight * -5, Mathf.Sin(craftClock * 1.4f) * 1.2f + turnWeight * 2);
        }
    }
}
