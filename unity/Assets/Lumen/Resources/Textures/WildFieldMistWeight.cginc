#ifndef NUMERION_WILD_FIELD_MIST_INCLUDED
#define NUMERION_WILD_FIELD_MIST_INCLUDED
half WildMistWeight(float2 uv, float drift)
{
    float2 local = uv * 2.0 - 1.0;
    float edge = 1.0 - smoothstep(0.14, 1.0, dot(local, local));
    float current = local.x * 5.4 + local.y * 0.68 + drift;
    float fold = sin(current) * 0.26 + sin(current * 2.08 + local.y * 2.5 - drift) * 0.16;
    float thin = 1.0 - smoothstep(0.03, 0.69, abs(local.y + fold));
    return edge * thin * (0.65 + 0.35 * cos(current * 0.60 + 1.8));
}
#endif
