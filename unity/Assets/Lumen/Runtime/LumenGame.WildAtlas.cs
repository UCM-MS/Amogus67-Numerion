using Lumen.Core;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        private void RecordWildAtlasSighting(string speciesId)
        {
            if (!WildWorldActive || !WildAtlasRules.RecordSighting(Save.Purchases, speciesId)) return;
            ProfileStore.Save(Save);
        }
    }
}
