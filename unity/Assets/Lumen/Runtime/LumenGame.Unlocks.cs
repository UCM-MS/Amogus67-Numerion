using Lumen.Core;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        public bool CanPerformEmote(string id) => LumenEmotes.IsValid(id) &&
            (AcademyUnlocks.FindEmote(id) == null || AcademyUnlocks.OwnsEmote(Save?.Purchases, id));

        internal bool BuyAcademyEmote(string id)
        {
            if (id == AcademyUnlocks.GalleryExclusiveEmote && !IsAtAcademyShop) return false;
            if (!AcademyUnlocks.TryBuyEmote(Save?.Profile?.Progress, Save?.Purchases, id)) return false;
            ProfileStore.Save(Save);
            return true;
        }

        internal bool IsAtAcademyShop
        {
            get
            {
                if ((!offline && !Connected) || RaceActive || PulseArenaActive || WildWorldActive) return false;
                Vector3 feet = PlayerPosition;
                Vector3 entrance = AcademyWorld.EmoteShopEntrance;
                return Mathf.Abs(feet.y - entrance.y) < 2f &&
                    AcademyNavigation.Distance(feet, entrance) < AcademyWorld.EmoteShopInteractionRadius;
            }
        }

        internal bool ClaimAcademyAccessory(int accessory)
        {
            if (!AcademyUnlocks.TryClaimAccessory(Save?.Profile?.Progress, Save?.Purchases, accessory)) return false;
            ProfileStore.Save(Save);
            return true;
        }

        internal void PreviewShopEmoteSound(string id) => Audio?.PreviewEmote(id);
        internal void StopShopEmoteSound() => Audio?.StopEmotePreview();
    }
}
