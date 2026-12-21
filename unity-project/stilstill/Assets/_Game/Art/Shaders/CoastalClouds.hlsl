#ifndef COASTAL_CLOUDS_INCLUDED
#define COASTAL_CLOUDS_INCLUDED
#include "ShoreNoise.hlsl"

// One cloud ceiling for the moving ship, the cabin dome and the shore skybox.
half3 CoastalClouds(float3 ray, half3 horizon, half3 zenith, float drift, float contrast)
{
    float2 uv = ray.xz * (2.1 / (.25 + max(ray.y, 0))) + float2(drift, 0);
    float bank = fbm(uv);
    float cover = .68 * bank + .32 * fbm(uv * 2.7 + bank * 1.35);
    float height = smoothstep(-.042, .424, ray.y + (cover - .5) * .38);
    float fade = smoothstep(0, .2, ray.y);
    return lerp(horizon, zenith, height) * (1 + (cover - .5) * contrast * fade);
}
#endif
