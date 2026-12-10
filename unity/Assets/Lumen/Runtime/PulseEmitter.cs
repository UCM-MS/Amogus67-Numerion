using UnityEngine;

namespace Lumen.Runtime
{
    internal readonly struct PulseEmitter
    {
        private static readonly PulseEmitter[] Catalog =
        {
            new PulseEmitter(5, 1, .290f, 1.120f, 38, new Color(.32f, .85f, 1)),
            new PulseEmitter(8, 1, .190f, 1.400f, 26, new Color(.53f, 1, .51f)),
            new PulseEmitter(3, 2, .600f, 1.580f, 40, new Color(.82f, .58f, 1)),
            new PulseEmitter(6, 1, .265f, .880f, 34, new Color(.26f, 1f, .84f)),
            new PulseEmitter(4, 2, .480f, 1.650f, 18, new Color(1f, .62f, .24f))
        };

        public readonly int Capacity, Damage;
        public readonly float Cadence, Reload, Range;
        public readonly Color Color;

        private PulseEmitter(int capacity, int damage, float cadence, float reload, float range, Color color)
        {
            Capacity = capacity;
            Damage = damage;
            Cadence = cadence;
            Reload = reload;
            Range = range;
            Color = color;
        }

        public static int Count => Catalog.Length;
        public static PulseEmitter Get(int index) => Catalog[Mathf.Clamp(index, 0, Count - 1)];
    }
}
