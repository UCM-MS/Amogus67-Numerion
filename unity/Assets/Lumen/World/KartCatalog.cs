using UnityEngine;

namespace Lumen.World
{
    public readonly struct KartSpec
    {
        public readonly int Index;
        public readonly string Name, Role, Description, EngineNote;
        public readonly Color Paint, Trim;
        public readonly float TopSpeed, BoostSpeed, OffRoadSpeed;
        public readonly float AccelerationScale, SteeringScale, DriftScale, BoostDuration;

        internal KartSpec(int index, string name, string role, string description, string engineNote, Color paint, Color trim,
            float topSpeed, float boostSpeed, float offRoadSpeed, float accelerationScale, float steeringScale,
            float driftScale, float boostDuration)
        {
            Index = index;
            Name = name;
            Role = role;
            Description = description;
            EngineNote = engineNote;
            Paint = paint;
            Trim = trim;
            TopSpeed = topSpeed;
            BoostSpeed = boostSpeed;
            OffRoadSpeed = offRoadSpeed;
            AccelerationScale = accelerationScale;
            SteeringScale = steeringScale;
            DriftScale = driftScale;
            BoostDuration = boostDuration;
        }
    }

    /// <summary>Selectable local race profiles. Speeds are in m/s and boost durations are in seconds.</summary>
    public static class KartCatalog
    {
        private static readonly KartSpec[] All =
        {
            new KartSpec(0, "Medené krídlo", "Vyvážená jazda", "Isté riadenie a rovnomerné zrýchlenie.",
                "Pravidelný dvojvalcový pulz", new Color(.96f, .57f, .25f), new Color(1f, .83f, .46f),
                topSpeed: 12.3f, boostSpeed: 17.3f, offRoadSpeed: 4.6f, accelerationScale: 1f,
                steeringScale: 1f, driftScale: 1f, boostDuration: 1.65f),
            new KartSpec(1, "Poryv", "Ľahká motokára", "Rýchlo sa rozbieha a ľahko zatočí. Turbo vydrží kratšie.",
                "Ostrý tón ľahkého jednovalca", new Color(.19f, .80f, .70f), new Color(.67f, .97f, .62f),
                topSpeed: 11.9f, boostSpeed: 16.7f, offRoadSpeed: 4.4f, accelerationScale: 1.15f,
                steeringScale: 1.13f, driftScale: 1.08f, boostDuration: 1.42f),
            new KartSpec(2, "Hrom", "Ťažká motokára", "Najrýchlejší na rovinke bez turba. Do zákruty treba brzdiť skôr.",
                "Hlboký dunivý motor", new Color(.38f, .49f, .69f), new Color(1f, .49f, .33f),
                topSpeed: 12.9f, boostSpeed: 17f, offRoadSpeed: 5.2f, accelerationScale: .89f,
                steeringScale: .91f, driftScale: .95f, boostDuration: 1.67f),
            new KartSpec(3, "Blesk", "Elektrická motokára", "Najsilnejšie a najdlhšie turbo. Oplatí sa triafať modré pásy.",
                "Plynulý tón elektromotora", new Color(.62f, .46f, .96f), new Color(.34f, .92f, 1f),
                topSpeed: 11.7f, boostSpeed: 18.5f, offRoadSpeed: 4.6f, accelerationScale: .98f,
                steeringScale: 1.03f, driftScale: 1f, boostDuration: 2.05f)
        };

        public static int Count => All.Length;
        public static KartSpec Get(int index) => All[index >= 0 && index < All.Length ? index : 0];
    }
}
