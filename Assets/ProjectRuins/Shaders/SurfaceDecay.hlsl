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

void WeatherSurface(float3 world, half3 normal, float2 facade, float4 decay, float joint,
    inout SurfaceData s, inout half3 detailNormal)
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
        float4 scale = GrainMap(p / .84);
        float flow = GrainMap(p * float2(2.47,.24)).a;
        float seep = horizontal ? patch : .64 * flow + .36 * streaks;
        float pits = .27 * mid + .19 * grit + .24 * seep + .30 * scale.a;
        float exposure = pits + decay.y * .49 + .096 * foot + .042 * saturate(normal.y);
        float chipped = smoothstep(.79,.9,exposure) * saturate(decay.y * 5);
        float rust = smoothstep(.84,.94,exposure) * chipped;
        float stain = smoothstep(.64,.88,exposure) * saturate(decay.y * 2) * seep;
        float3 oxide = lerp(float3(.041,.012,.006),float3(.39,.093,.021),
            saturate(.64 * scale.b + .82 * grit - .24));
        s.albedo *= 1 - stain * float3(.12,.53,.72);
        s.albedo = lerp(s.albedo, float3(.184,.159,.124), chipped);
        s.albedo = lerp(s.albedo, oxide, rust);
        s.metallic = lerp(s.metallic,.58,chipped) * (1 - rust);
        s.smoothness = lerp(s.smoothness,.065 + .08 * scale.b,rust);
        s.occlusion *= 1 - .32 * rust * (1 - scale.r);
        detailNormal = ReliefNormal(detailNormal, GrainSlope(p / .84,scale.r,true) * (.62 * rust));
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
                float losePaint = GrainMap(p / 1.28).b;
                float worn = smoothstep(.63,.91,age * .85 + .49 * grit + .33 * mid + .35 * (losePaint - .43));
                s.albedo = lerp(s.albedo, float3(.067,.064,.049) * (.68 + .74 * losePaint), worn * age);
            }
            float curb = min(abs(world.x),abs(world.z));
            trap = smoothstep(6.2,8,curb) + cracks * .9;
        }
        else if (_Finish == 2)
        {
            trap = .16 + joint + .53 * cracks;
        }
        else trap = .72 * foot + .52 * joint + .65 * cracks + .21 * runoff;
    }
    if (_Finish == 8)
        s.albedo *= lerp(1, .68 + .55 * CityNoise(uv * float2(1.8,28)), age);

    float water = _Moisture - .5;
    float4 growth = GrainMap(p / 1.67);
    float wet = patch + .29 * (growth.a - .5) + water * .47;
    float damp = smoothstep(.47,.89,wet + .22 * trap) * sqrt(age);
    float spores = wet + .31 * trap + .19 * age + .18 * (growth.b - .42);
    float moss = smoothstep(.80,1.055,spores) * saturate(age * 2.1) * smoothstep(.09,.45,_Moisture);
    s.albedo *= (1 - .37 * damp) * (1 - .83 * cracks);
    float3 leaf = lerp(float3(.025,.033,.012),float3(.132,.16,.044),saturate(.66 * grit + .59 * growth.b));
    s.albedo = lerp(s.albedo,leaf,moss);
    s.smoothness = lerp(lerp(s.smoothness,.44,damp) * (1 - .75 * cracks),.095,moss);
    s.occlusion *= 1 - .62 * cracks * (1 - .68 * moss);
    detailNormal = ReliefNormal(detailNormal, GrainSlope(p / 1.67,growth.r,true) * (.57 * moss));
}
#endif
