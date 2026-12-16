#ifndef RUINS_SURFACE_DECAY
#define RUINS_SURFACE_DECAY

// Break up the nearest-cell boundary into narrow, irregular segments.
float Fractures(float2 p, float age, float grit, float patch)
{
    float2 q = p * float2(.57,.82) + .11 * CityNoise(p * 3.1) + .045 * grit;
    float2 cell = floor(q);
    float2 f = frac(q);
    float first = 8, second = 8;
    [unroll] for (int y = -1; y <= 1; ++y)
    [unroll] for (int x = -1; x <= 1; ++x)
    {
        float2 d = float2(x,y);
        float2 seed = cell + d;
        float2 v = d + .1 + .8 * float2(CityHash(seed),CityHash(seed + 17.4)) - f;
        float dist = dot(v,v);
        second = min(second, max(first,dist));
        first = min(first,dist);
    }
    float gap = sqrt(second) - sqrt(first);
    float aa = max(.004,length(fwidth(q)));
    float width = .007 + age * .022;
    float mask = (1 - smoothstep(width * .3, width + aa * .72,gap)) * saturate(width * 2 / aa);
    return mask * smoothstep(.73,1.07,patch + age * .49);
}

void WeatherSurface(float3 world, half3 normal, float2 facade, float4 decay, inout SurfaceData s)
{
    bool horizontal = abs(normal.y) > .5;
    bool glazing = _Finish == 4 || _Finish == 7;
    float age = glazing ? decay.z : (_Finish == 8 ? decay.w : decay.x);
    float2 p = horizontal ? world.xz : facade;
    float2 offset = horizontal ? 0 : float2(world.x + world.z, 0) * .17;
    float2 uv = p + offset;
    float large = CityNoise(uv * .34);
    float mid = CityNoise(uv * 1.87);
    float grit = CityNoise(uv * 11.3);
    float patch = large * .46 + mid * .32 + grit * .22;
    float foot = 1 - smoothstep(.18,2.8,world.y);
    float streaks = CityNoise(uv * float2(6.5,.29)) * .7 + grit * .3;
    float runoff = horizontal ? patch : streaks;
    float dirt = smoothstep(.26,.89,runoff + .18 * foot) * age;

    // Dust on exposed faces, runoff on vertical faces.
    float dust = (1.6 - 1.2 * _Moisture) * sqrt(age) * (.12 + .48 * saturate(normal.y)) * (.22 + patch);
    float gray = dot(s.albedo, float3(.2126,.7152,.0722));
    s.albedo = lerp(s.albedo, gray * float3(1.08,1.02,.92), age * .57);
    s.albedo = lerp(s.albedo, float3(.24,.195,.13), dust * .55);
    s.albedo *= 1 - dirt * .47;
    s.smoothness *= 1 - saturate(.29 * age + .18 * dirt);

    if (glazing)
    {
        float film = saturate(.85 * dirt + age * .36);
        s.emission *= 1 - film * .9;
        s.albedo = lerp(s.albedo, float3(.12,.112,.084), film * .6);
        s.metallic *= 1 - film;
        return;
    }

    if (_Finish == 6)
    {
        float corrosion = decay.y;
        float pits = mid * .38 + grit * .32 + runoff * .30;
        float rust = smoothstep(.78,1.08,pits + corrosion * .55 + .09 * foot) * saturate(corrosion * 4);
        float3 oxide = lerp(float3(.066,.022,.009),float3(.43,.135,.034),grit * mid);
        s.albedo = lerp(s.albedo, oxide, rust);
        s.smoothness = lerp(s.smoothness,.08,rust);
        return;
    }

    float cracks = 0;
    float trap = foot;
    if (_Finish < 3.5)
    {
        cracks = Fractures(uv,age,grit,patch) * age * (_Finish == 3 ? .62 : 1);
        if (_Finish < 1.5)
        {
            // Traffic paint erodes first where small islands of asphalt break through.
            if (_Finish == 1)
            {
                float worn = smoothstep(.55,.86,age * .85 + .65 * grit + .33 * mid);
                s.albedo = lerp(s.albedo, float3(.067,.064,.049), worn * age);
            }
            float curb = min(abs(world.x),abs(world.z));
            trap = smoothstep(6.2,8,curb) + cracks * .58;
        }
        else if (_Finish == 2)
        {
            float2 joints = abs(frac(uv / float2(1.2,.8) + .5) - .5);
            trap = .37 + .63 * (1 - smoothstep(.015,.11,min(joints.x,joints.y)));
        }
    }
    if (_Finish == 8)
        s.albedo *= lerp(1, .68 + .55 * CityNoise(uv * float2(1.8,28)), age);

    float water = _Moisture - .5;
    float damp = smoothstep(.48,.82,patch + .16 * trap + water * .37) * age;
    float moss = smoothstep(.78,1.07,patch + .24 * trap + .23 * age + water * .42) * age;
    s.albedo *= 1 - .29 * damp;
    s.albedo = lerp(s.albedo, float3(.084,.107,.028) * (.43 + grit), moss);
    s.albedo *= 1 - .83 * cracks;
    s.smoothness = lerp(s.smoothness,.49,damp * (1 - moss)) * (1 - .75 * cracks);
    s.occlusion *= 1 - .62 * cracks;
}
#endif
