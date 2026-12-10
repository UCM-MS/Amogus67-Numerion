using Lumen.Core;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        public bool CanWearAccessory(int accessory) => WardrobeCatalog.IsLookOwned(Save?.Purchases, accessory);

        /// <summary>Buying unlocks a look permanently; the character editor still owns its unsaved appearance draft.</summary>
        public bool BuyWardrobeItem(int accessory)
        {
            if (!WardrobeCatalog.TryPurchase(Save?.Profile?.Progress, Save?.Purchases, accessory, out string message))
            { Notify(message); return false; }
            ProfileStore.Save(Save);
            Notify(message);
            return true;
        }

        internal bool EquipAcademyWardrobe(int accessory)
        {
            var item = WardrobeCatalog.Find(accessory);
            var look = Profile?.Appearance;
            if (item == null || look == null || !WardrobeCatalog.IsOwned(Save.Purchases, accessory)) return false;
            int updated = WardrobeCatalog.WithSlot(look.Accessory, item.Slot, accessory);
            if (updated == look.Accessory || !CanWearAccessory(updated)) return false;
            look.Accessory = updated;
            RefreshCompanion();
            Session?.SendAppearance(Profile.DisplayName, NetworkLook());
            return true;
        }
    }
}
