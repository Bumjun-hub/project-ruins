#ifndef RUINS_MORNING_LIGHT
#define RUINS_MORNING_LIGHT

// All directions point out from the observer. Use the same sky lobe for the lens and glass.
float3 MorningDome(float3 ray, float3 sun, float3 horizon, float3 zenith)
{
    float y = max(0, ray.y);
    float radius = length(sun - ray);
    float3 air = lerp(horizon, zenith * .69, 1 - exp2(-9 * y));
    float3 amber = float3(1, .53, .21);
    return air + amber * (.14 * exp2(-17 * y) + .59 * exp2(-6 * radius) + 1.85 * exp2(-36 * radius));
}

float3 MorningHorizon(float3 ray, float3 sun)
{
    return float3(.225,.29,.39) + float3(1,.53,.21) * (.58 * exp(-length(ray - sun) * 4.2));
}

#if defined(UNIVERSAL_DISTANCE_FOG_INCLUDED)
// Six stratified taps along the camera ray, using the existing directional shadow atlas.
// A fixed screen pattern keeps the result stable when a timeline sample is revisited.
float LitAir(float3 ray, float distanceWS, float2 pixel)
{
    if (MainLightShadowsAvailable() && !_MAIN_LIGHT_SHADOWS_SCREEN)
    {
        float reach = min(distanceWS, 44);
        float jitter = frac(52.982 * frac(dot(pixel, float2(.06711056, .00583715))));
        float sum = 0;
        [unroll] for (int k = 0; k < 6; k++)
        {
            float3 p = _WorldSpaceCameraPos + ray * (reach * ((k + jitter) / 6));
            float4 sc = TransformWorldToShadowCoord(p, false);
            float visibility = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, sc.xyz);
            sum += (BEYOND_SHADOW_FAR(sc)) ? 1 : visibility;
        }
        return sum / 6;
    }
    return 1;
}

half3 MorningAir(half3 color, float3 world, float4 clip)
{
    if (!DistanceFogAvailable()) return color;
    float3 delta = world - _WorldSpaceCameraPos;
    float range = max(.001, length(delta));
    float3 ray = delta / range;
    float toward = saturate(dot(ray, _MainLightPosition.xyz));
    float phase = pow(toward, 8);
    float low = exp2(-.055 * max(0, world.y + _WorldSpaceCameraPos.y));
    // Integrate over radial distance so that turning in place does not move the haze.
    float transmission = DistanceFogOcclusionFactor(range * (.68 + .32 * low));
    half3 horizon = unity_FogColor.rgb * half3(.61,.73,.92) + half3(.34,.176,.065) * phase;
    float scattered = (1 - exp2(-.016 * min(44,range))) * (.4 + .6 * low);
    float sunlight = LitAir(ray, range, clip.xy);
    half3 shafts = _MainLightColor.rgb * (.004 + .084 * phase) * scattered * sunlight;
    return lerp(horizon, color + shafts, transmission);
}
#endif
#endif
