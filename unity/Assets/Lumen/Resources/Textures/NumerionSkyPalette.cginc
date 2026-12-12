#ifndef NUMERION_SKY_PALETTE_INCLUDED
#define NUMERION_SKY_PALETTE_INCLUDED

float NumerionCloudHash(float2 cell)
{
    float3 p = frac(cell.xyx * 0.1031);
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

float NumerionCloudNoise(float2 p)
{
    float2 cell = floor(p), t = frac(p);
    t = t * t * (3.0 - 2.0 * t);
    float west = lerp(NumerionCloudHash(cell), NumerionCloudHash(cell + float2(0, 1)), t.y);
    float east = lerp(NumerionCloudHash(cell + float2(1, 0)), NumerionCloudHash(cell + 1), t.y);
    return lerp(west, east, t.x);
}

float3 NumerionSky(float3 direction, float phase)
{
    float3 ray = normalize(direction);
    float height = ray.y;
    float sunAngle = dot(ray, normalize(float3(-0.56, 0.25, -0.82)));
    float west = smoothstep(0.36, 0.99, sunAngle);
    float3 horizon = lerp(float3(0.47, 0.79, 0.83), float3(0.97, 0.78, 0.56), west);
    float3 shoulder = lerp(float3(0.21, 0.59, 0.74), float3(0.44, 0.56, 0.73), west);
    float3 zenith = float3(0.086, 0.31, 0.57);
    float3 abyss = lerp(float3(0.22, 0.43, 0.56), float3(0.38, 0.40, 0.55), west);
    float3 sky = lerp(horizon, shoulder, smoothstep(-0.06, 0.29, height));
    sky = lerp(sky, zenith, smoothstep(0.19, 0.90, height));
    sky = lerp(sky, abyss, smoothstep(0.01, 0.48, -height));

    // The airy upper bank and the coastal mist frame the sculpted cloud islands.
    if (height > -0.10)
    {
        float2 sheet = ray.xz / (0.68 + height);
        sheet = sheet * float2(6.4, 12.5) + float2(phase * 0.17, phase * -0.066);
        float loose = NumerionCloudNoise(sheet);
        float billow = NumerionCloudNoise(sheet * 2.07 + 18.4);
        float lip = NumerionCloudNoise(sheet * 4.27 - 6.5);
        float density = loose * 0.62 + billow * 0.27 + lip * 0.11;
        float band = smoothstep(-0.10, 0.035, height) * (1.0 - smoothstep(0.42, 0.86, height));
        float cloud = smoothstep(0.47, 0.74, density) * band;
        float3 cloudShade = lerp(float3(0.53, 0.72, 0.85), float3(0.82, 0.64, 0.69), west);
        float3 cloudLight = lerp(float3(0.87, 0.96, 1.0), float3(1.0, 0.89, 0.69), west);
        sky = lerp(sky, lerp(cloudShade, cloudLight, smoothstep(0.47, 0.76, density + billow * 0.10)), cloud * 0.78);
    }

    float mist = 1.0 - smoothstep(0.015, 0.14, abs(height + 0.065));
    sky = lerp(sky, lerp(float3(0.66, 0.84, 0.87), float3(1.0, 0.84, 0.66), west), mist * 0.34);
    float halo = smoothstep(0.94, 0.999, sunAngle);
    float disk = smoothstep(0.99938, 0.99956, sunAngle);
    sky = lerp(sky, float3(1.0, 0.80, 0.49), halo * 0.55);
    return lerp(sky, float3(1.0, 0.97, 0.79), disk);
}

#endif
