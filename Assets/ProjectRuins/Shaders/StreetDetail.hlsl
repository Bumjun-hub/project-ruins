#ifndef RUINS_STREET_DETAIL
#define RUINS_STREET_DETAIL

// The cuts, patch seals and paving are already present at year zero.
float SoftBand(float distanceToEdge, float radius, float aa)
{
    return 1 - smoothstep(radius - aa, radius + aa, distanceToEdge);
}

float RectDistance(float2 p, float2 halfSize)
{
    float2 q = abs(p) - halfSize;
    return min(max(q.x,q.y),0) + length(max(q,0));
}

void AsphaltWork(float2 p, float2 axis, float patch, float grain, float grit,
    inout SurfaceData s, inout half3 normal)
{
    float aa = max(.002, length(fwidth(p)) * .36);
    float close = 1 - smoothstep(.036,.17,aa);
    float lateral = abs(axis.y);
    float along = abs(axis.x);
    float edge = smoothstep(7.68,7.77,lateral);
    float seamNoise = grain * .029 + (patch - .5) * .077;
    float seam = abs(lateral - 3.92 + seamNoise);
    float border = abs(lateral - 7.74 + seamNoise * .26);
    // One utility cut per short block, plus a larger resurfaced lane section.
    float2 shifted = p + float2(1.15, -1.5);
    float2 segment = floor(shifted / float2(9,7));
    float2 local = shifted - (segment + .5) * float2(9,7);
    float seed = CityHash(segment + 17.3);
    float activeCut = smoothstep(.41,.47,seed);
    float cut = RectDistance(local - float2(seed - .5, CityHash(segment) - .5) * 2,
        float2(.45 + seed * 1.07,.36 + CityHash(segment - 5) * .61)) + seamNoise;
    float laneCut = RectDistance(float2(along - 15, axis.y - 5.8),float2(3.5,.58)) + seamNoise;
    float dist = min(lerp(5,cut,activeCut),laneCut);
    float repair = SoftBand(dist,0,aa);
    float tar = SoftBand(abs(dist),.023,aa) + SoftBand(seam,.014,aa) * smoothstep(7.8,10,along);
    float joint = SoftBand(border,.018,aa);
    s.albedo *= lerp(1,.61 + .22 * patch,repair);
    s.albedo = lerp(s.albedo,float3(.102,.096,.082) * (.76 + .47 * patch + .24 * grain),edge);
    s.albedo *= 1 - close * saturate(tar * .54 + joint * .81);
    s.smoothness = lerp(s.smoothness,.24 + .052 * grit,repair);
    s.smoothness += close * tar * .065;
    s.smoothness *= 1 - edge * .42;
    // Recessed cast covers and concentric ridges. Filter the fine hatch at distance.
    float direction = abs(p.x) > abs(p.y) ? sign(p.x) : -sign(p.y);
    float2 delta = axis - float2(sign(axis.x) * 12.74,direction * 5.76);
    float r = length(delta);
    float cover = SoftBand(r,.355,aa) * close;
    float bands = SoftBand(abs(r-.317),.009,aa) + SoftBand(abs(r-.245),.007,aa);
    float2 diamond = abs(frac(float2(delta.x+delta.y,delta.x-delta.y)*20) - .5);
    float ridge = smoothstep(.29,.41,max(diamond.x,diamond.y)) * (1-smoothstep(.006,.026,aa));
    float slots = SoftBand(length(float2(abs(delta.x)-.275,delta.y)),.018,aa);
    float iron = (.071 + .037 * ridge + grit * .035) * (1 - .83 * saturate(bands + slots));
    s.albedo = lerp(s.albedo,iron * float3(.93,.83,.72),cover);
    s.smoothness = lerp(s.smoothness,.31,cover);
    normal = normalize(normal + float3(delta.x,0,delta.y) * (cover * bands * .47));
}

float2 JointDistance(float2 uv, float2 size)
{
    return abs(frac(uv / size + .5) - .5) * size;
}

void Sidewalk(float2 p, inout SurfaceData s, inout half3 normal)
{
    float2 size = float2(1.2,.8);
    float2 d = JointDistance(p,size);
    float aa = max(.001,length(fwidth(p)) * .38);
    float close = 1 - smoothstep(.024,.103,aa);
    float tone = CityHash(floor(p/size));
    float rough = CityNoise(p * 18.7);
    float joint = SoftBand(min(d.x,d.y) + (rough - .5) * .006,.009,aa) * close;
    float2 bevel = (1 - smoothstep(.004,.026,d)) * sign(frac(p / size) - .5);
    s.albedo *= (.76 + .24 * tone + .19 * rough) * (1 - .69 * joint);
    normal = normalize(normal + float3(bevel.x,0,bevel.y) * close * .14 * (1 - smoothstep(.005,.022,aa)));
    s.smoothness = .16 + .08 * tone;
    // Short warning strips at the ends of each crossing, outside the corner posts.
    float2 a = float2(max(abs(p.x),abs(p.y)), min(abs(p.x),abs(p.y))) - float2(9.5,8.4);
    float pad = SoftBand(RectDistance(a - float2(1.2,.3),float2(1.2,.3)),0,aa);
    float2 dots = frac(a / .06) - .5;
    float bump = SoftBand(length(dots) * .06,.015,aa);
    float2 tile = JointDistance(a,.3);
    float gap = SoftBand(min(tile.x,tile.y),.003,aa);
    float relief = (.14 * bump + .28 * dots.x * bump - .41 * gap) * close;
    s.albedo = lerp(s.albedo,float3(.63,.355,.051) * (.83 + relief + .2 * rough),pad);
    float2 dir = (abs(p.x) > abs(p.y) ? dots : dots.yx) * sign(p);
    normal = normalize(normal + float3(dir.x,0,dir.y) * pad * bump * (1 - smoothstep(.003,.018,aa)));
}

void Cladding(float2 uv, float height, bool horizontal, inout SurfaceData s)
{
    float aa = max(.001, length(fwidth(uv)) * .4);
    float grain = lerp(.5, CityNoise(uv * 23.7), 1 - smoothstep(.012,.055,aa));
    float tone = CityNoise(uv * .39);
    float close = 1 - smoothstep(.027,.15,aa);
    float2 size = float2(2.8,1.6);
    if (_Detail == 1)
    {
        size = float2(.255,.091);
        uv.x += frac(floor(uv.y / size.y) * .5) * size.x;
    }
    else if (_Detail == 2) size = float2(1.1,.55);
    else if (_Detail == 3) size = float2(2.85,3.2);
    else if (_Detail == 4) size = float2(1,1);
    float2 panel = floor(uv / size);
    float2 d = JointDistance(uv,size);
    float joint = SoftBand(min(d.x,d.y),_Detail == 1 ? .004 : .009,aa) * close;
    float tileTone = CityHash(panel + 4.1) - .5;
    s.albedo *= .78 + tone * .22 + grain * .21 + tileTone * (_Detail == 1 ? .29 : .096);
    if (_Detail == 1)
        s.albedo = lerp(s.albedo, float3(.24,.201,.17), joint * .75);
    else
        s.albedo *= 1 - joint * .51;
    if (!horizontal)
    {
        float streak = CityNoise(uv * float2(3.15,.18));
        s.albedo *= 1 - (.09 + streak * .19) * (1 - smoothstep(.12,1.4,height));
    }
    s.smoothness = .13 + grain * .06;
}

// Opaque proxy glazing. Project a recessed room and the opposite street in different planes.
#if defined(_REGION_SPACE)
    #define REGION_SUN mul((float3x3)_WorldToRegion, _MainLightPosition.xyz)
#else
    #define REGION_SUN _MainLightPosition.xyz
#endif

// Parallax comes from the mesh. All blocks share a single material and a floor rhythm in metres.
half3 DistantBlock(float3 world, float3 n, float3 uv)
{
    float2 p = float2(abs(n.x) > .5 ? world.z : world.x, world.y);
    float2 grid = float2(uv.x * uv.z, world.y / 3.2);
    float2 pane = abs(frac(grid) - .5);
    float2 blur = clamp(fwidth(grid) * .55, .002, .18);
    float2 extent = world.y < 3 ? float2(.44,.385) : float2(.325,.29);
    float2 opening = 1 - smoothstep(extent - blur, extent + blur, pane);
    float2 frame = 1 - smoothstep(extent + .022 - blur, extent + .022 + blur, pane);
    float2 id = floor((abs(world.xz) - 12.5) / 19);
    float type = CityHash(id + sign(world.xz) * 3.7);
    half3 stone = lerp(half3(.22,.235,.24), half3(.34,.274,.21), type);
    float sun = saturate(dot(n,REGION_SUN));
    half3 light = half3(.42,.49,.58) + half3(1.35,.94,.59) * sun;
    float lit = CityHash(floor(grid) + type);
    half3 glass = lerp(half3(.041,.058,.069), half3(.16,.21,.27), lit * smoothstep(0,19,world.y));
    float blind = smoothstep(.91 - .49 * lit, .94 - .49 * lit, frac(grid.y)) * step(.54,lit);
    float mullion = 1 - smoothstep(.008,.017 + blur.x,pane.x);
    glass *= 1 - .5 * mullion - .37 * step(0.72 - blur.y,frac(grid.y)) + .53 * blind;
    float reveal = smoothstep(.02,.15,frac(grid.y)) * (1 - smoothstep(.84,1,frac(grid.y)));
    stone *= (.83 + .17 * reveal + .07 * CityNoise(p * .87)) * (1 - .64 * frame.x * frame.y);
    half3 face = lerp(stone * light, glass, opening.x * opening.y);
    face *= .54 + .46 * smoothstep(.1,4,world.y);
    // The far band converges to the same aerial perspective in every camera.
    float3 eye = _WorldSpaceCameraPos;
    #if defined(_REGION_SPACE)
        eye = mul(_WorldToRegion, float4(eye,1)).xyz;
    #endif
    return lerp(face, half3(.255,.29,.325), .065 + .84 * smoothstep(42,114,distance(world,eye)));
}

// Reflect a common street and sky in panes, vehicle glazing and bus shelters.
half3 StreetReflection(float3 world, float3 normal, float3 view)
{
    float3 r = reflect(-view, normal);
    float3 farPoint = world + r * (25 / max(.49, max(abs(r.x), abs(r.z))));
    float2 facade = float2(abs(r.x) > abs(r.z) ? farPoint.z : farPoint.x, farPoint.y);
    float2 bay = facade / float2(2.85,3.2);
    float2 opening = abs(frac(bay) - .5);
    float windows = 1 - smoothstep(.23,.31,max(opening.x, opening.y));
    float roof = 10 + CityHash(float2(floor(facade.x / 15),9)) * 12;
    float sky = smoothstep(roof - .54, roof + .54, facade.y);
    half3 street = half3(.145,.16,.167) * (1 - windows * .54);
    street *= .27 + .73 * smoothstep(-.6,3.8,facade.y);
    float cloud = CityNoise(r.xz * 6 / (.32 + abs(r.y)));
    half3 horizon = lerp(half3(.59,.57,.51),half3(.18,.32,.49),saturate(r.y * 1.35));
    horizon += .13 * cloud + half3(.61,.38,.2) * pow(saturate(dot(r,REGION_SUN)),32);
    return lerp(street,horizon,sky);
}

void Glazing(float3 world, float3 n, float3 view, float3 pane, float2 facade, inout SurfaceData s)
{
    float2 rim = min(pane.xy,1-pane.xy);
    float frame = smoothstep(.006,.027,min(rim.x,rim.y));
    float facing = saturate(dot(n,view));
    float2 slope = float2(dot(view,float3(n.z,0,-n.x)),view.y) / max(facing,.28);
    float seed = frac(pane.z + CityHash(sign(world.xz)) * .37);
    float2 inside = pane.xy - slope * float2(.32,.41);
    float2 back = saturate(inside);
    float inset = smoothstep(0,.08,min(min(back.x,1-back.x),min(back.y,1-back.y)));
    float3 interior = lerp(float3(.015,.021,.023),float3(.108,.083,.056),seed) * (.38 + inset * .62);
    if (_Detail >= 5)
    {
        float2 room = facade - float2(slope.x * (n.x - n.z), slope.y) * 1.24;
        float2 rack = frac(room * float2(.84,2.65));
        float display = step(.19,room.y) * step(room.y,1.04 + seed * .87) * (1 - step(5.5,_Detail));
        float shelf = step(.89,rack.y) + step(.965,rack.x);
        float stock = CityHash(floor(room * float2(6.5,2.65)));
        float goods = step(rack.y,stock*.59+.1) * step(.22,stock)
            * smoothstep(.03,.16,frac(room.x*6.5)) * (1-smoothstep(.86,.98,frac(room.x*6.5)));
        float lamp = (1 - smoothstep(.02,.05,abs(room.y-2.39))) * step(.23,rack.x);
        float3 label = lerp(float3(.041,.078,.073),float3(.124,.068,.031),frac(stock * 8));
        float shade = .73 + .27 * seed;
        interior = float3(.015,.023,.027) * shade + display * (label * goods * stock +
            float3(.041,.037,.032) * shelf) + float3(.117,.086,.055) * lamp;
        if (_Detail == 6)
            interior += float3(.065,.054,.04) * (1 - smoothstep(.34,.92,room.y)) * .32;
    }
    else
    {
        float blinds = smoothstep(.14,.155,pane.y - seed * .94) * step(.32,seed);
        float slat = sin(pane.y * 147) * saturate(1 - fwidth(pane.y)*28);
        float drape = 1 - smoothstep(.11,.14,rim.x + .09 * seed);
        interior = lerp(interior,float3(.16,.137,.105) * (.65 + .2 * slat),blinds);
        interior += drape * float3(.043,.035,.026) * (1 + .3 * sin(pane.x * 45));
    }
    float3 street = StreetReflection(world, n, view);
    float fresnel = .31 + .55 * pow(1-facing,3);
    float film = .86 + .14 * CityNoise(facade * float2(9,.77));
    s.albedo *= .23 * frame;
    s.emission = frame * film * lerp(interior,street,fresnel) * float3(.77,.92,1);
    s.smoothness = .42 + .07 * seed;
    s.metallic = .12;
}
#endif
