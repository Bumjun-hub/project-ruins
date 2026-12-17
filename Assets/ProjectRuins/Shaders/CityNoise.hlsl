#ifndef RUINS_CITY_NOISE
#define RUINS_CITY_NOISE

// Fixed spatial noise. No clock, texture dependencies or per-frame CPU updates.
float CityHash(float2 p)
{
    float3 h = frac(p.xyx * float3(.1031, .1030, .0973));
    h += dot(h, h.yzx + 33.33);
    return frac((h.x + h.y) * h.z);
}

float CityNoise(float2 p)
{
    float2 cell = floor(p);
    float2 f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(CityHash(cell), CityHash(cell + float2(1, 0)), f.x),
                lerp(CityHash(cell + float2(0, 1)), CityHash(cell + 1), f.x), f.y);
}

// Both the foreground mesh and the sky projection converge to this road at the block edge.
float3 DistantAvenue(float2 plane, float3 haze)
{
    float along = max(abs(plane.x),abs(plane.y));
    float across = min(abs(plane.x),abs(plane.y));
    float median = 1 - smoothstep(.05,.11,abs(across - .14));
    float stripe = (1 - smoothstep(.04,.11,abs(across-4))) * step(.48, frac((along + .3) * .2));
    float verge = smoothstep(7.88,8.12,across);
    float3 ground = lerp(float3(.235,.237,.235),float3(.37,.352,.315),verge);
    float row = CityNoise(plane * .075) + CityNoise(plane * .31) * .28;
    ground += (.034 * row + .095 * median * float3(1,.57,.18) + .07 * stripe) *
              (1 - smoothstep(52,92,along));
    ground = lerp(ground, float3(.21,.252,.27) * (.67 + .41 * row), smoothstep(9,15,across));
    return lerp(ground, haze, smoothstep(61,167,along));
}

#endif
