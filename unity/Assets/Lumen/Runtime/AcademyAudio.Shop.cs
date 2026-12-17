using UnityEngine;

namespace Lumen.Runtime
{
    internal enum AcademyShopCue { Leaf, Fitting, Commission, LowBell, MiddleBell, HighBell }

    public sealed partial class AcademyAudio
    {
        private static readonly string[] ShopCuePaths = {
            "Audio/shop-leaf", "Audio/shop-fitting", "Audio/shop-commission",
            "Audio/market-bell-low", "Audio/market-bell-middle", "Audio/market-bell-high"
        };

        private readonly AudioClip[] shopCues = new AudioClip[ShopCuePaths.Length];
        private float nextShopLeaf;

        internal void ShopCue(AcademyShopCue kind)
        {
            if (!Application.isPlaying || !Application.isFocused || !effects || effects.volume <= 0
                || AudioListener.volume <= 0) return;
            if (kind == AcademyShopCue.Leaf)
            {
                if (Time.unscaledTime < nextShopLeaf) return;
                nextShopLeaf = Time.unscaledTime + .09f;
            }

            int index = (int)kind;
            if (!shopCues[index]) shopCues[index] = Resources.Load<AudioClip>(ShopCuePaths[index]);
            float gain = kind switch
            {
                AcademyShopCue.Leaf => .25f,
                AcademyShopCue.Fitting => .29f,
                _ => .36f
            };
            PlayGameplayCue(shopCues[index] ? shopCues[index] : click, gain);
        }
    }
}
