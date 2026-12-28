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

// Surface coordinates are measured in region metres, including the rotated side streets.
half4 GrainMap(float2 uv)
{
    return SAMPLE_TEXTURE2D(_SurfaceGrain,sampler_SurfaceGrain,uv);
}

half3 ReliefNormal(half3 n, half2 slope)
{
    half3 offset = abs(n.y) > .5 ? half3(slope.x,0,slope.y) :
                   abs(n.x) > .5 ? half3(0,slope.y,slope.x) : half3(slope,0);
    return normalize(n + offset - n * dot(n,offset));
}

// Forward differences of the filtered relief, with derivatives in the same plane.
half2 GrainSlope(float2 uv, half centre, bool asphalt)
{
    float2 texel = _SurfaceGrain_TexelSize.xy;
    half2 u = GrainMap(uv + float2(texel.x,0)).rg;
    half2 v = GrainMap(uv + float2(0,texel.y)).rg;
    return centre - (asphalt ? half2(u.r,v.r) : half2(u.g,v.g));
}

void Aggregate(float2 p, float relief, inout SurfaceData s, inout half3 normal)
{
    float2 uv = p / 1.28;
    half4 chip = GrainMap(uv);
    half4 binder = GrainMap(mul(float2x2(.8,.6,-.6,.8), p) / .73);
    half exposed = smoothstep(.18,.79,chip.a + .36 * (binder.a - .5));
    half mineral = lerp(binder.b,chip.b,.33 + .54 * exposed) - .43;
    half trough = (1 - smoothstep(.21,.49,chip.r)) * exposed;
    half coarse = .55 * mineral + .16 * (chip.r - .5) + .25 * (binder.a - .5);
    s.albedo *= 1 + relief * (coarse + mineral * half3(.16,.11,.04) - .19 * trough);
    s.smoothness = saturate(s.smoothness + relief * (.14 * mineral - .076 * trough + .095 * (binder.a - .5)));
    s.occlusion *= 1 - .26 * trough * relief;
    half2 slope = lerp(GrainSlope(uv,chip.g,false), GrainSlope(uv,chip.r,true), exposed);
    normal = ReliefNormal(normal, slope * (.61 * relief));
}

void PaintedMetal(float2 p, inout SurfaceData s, inout half3 normal)
{
    float2 uv = p / .82;
    half4 paint = GrainMap(uv);
    half flow = GrainMap(p * float2(1.27,.146)).a;
    half powder = .48 * (paint.g - .52) + .29 * (paint.a - .5) + .22 * (flow - .5);
    s.albedo *= 1 + powder;
    s.smoothness = saturate(.31 + powder * .43 - .11 * saturate(normal.y));
    normal = ReliefNormal(normal,GrainSlope(uv,paint.g,false) * .23);
}

void Cement(float2 p, float strength, inout SurfaceData s, inout half3 normal)
{
    float2 uv = p / .96;
    half4 mixGrain = GrainMap(uv);
    half pores = 1 - smoothstep(.16,.43,mixGrain.g);
    half cloud = GrainMap(p.yx / 3.47 + .31).a - .5;
    half variation = (mixGrain.g - .52) * .89 + (mixGrain.a - .5) * .45 + cloud * .50;
    s.albedo *= max(.22, 1 + strength * (variation - .52 * pores));
    s.occlusion *= 1 - .57 * pores * strength;
    s.smoothness = saturate(s.smoothness + strength * (.13 * variation - .14 * pores));
    normal = ReliefNormal(normal, GrainSlope(uv,mixGrain.g,false) * (.8 * strength));
}

float AsphaltWork(float2 p, float2 axis, float patch, float grain, float grit,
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
    float2 radial = abs(p.x) > abs(p.y) ? delta : delta.yx;
    normal = normalize(normal + float3(radial.x,0,radial.y) * (cover * bands * .47));
    return (1 - cover) * (1 - .78 * saturate(tar * close));
}

float2 JointDistance(float2 uv, float2 size)
{
    return abs(frac(uv / size + .5) - .5) * size;
}

float Sidewalk(float2 p, inout SurfaceData s, inout half3 normal)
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
    Cement(p,1 - .84 * pad,s,normal);
    return (1 - smoothstep(.007,.085,min(d.x,d.y))) * close;
}

float Cladding(float2 uv, float height, inout SurfaceData s, inout half3 normal)
{
    bool horizontal = abs(normal.y) > .5;
    float2 plane = uv;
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
    float gap = _Detail == 1 ? .004 : .009;
    float joint = SoftBand(min(d.x,d.y),gap,aa) * close;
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
    float2 bevel = (1 - smoothstep(gap * .5,gap + .011,d)) * sign(frac(uv / size) - .5);
    normal = ReliefNormal(normal,bevel * .30 * (1 - smoothstep(.003,.016,aa)));
    Cement(plane,1 - .63 * joint,s,normal);
    return (1 - smoothstep(gap,gap * 6,min(d.x,d.y))) * close;
}

// Opaque proxy glazing. Project a recessed room and the opposite street in different planes.
#if defined(_REGION_SPACE)
    #define REGION_SUN mul((float3x3)_WorldToRegion, _MainLightPosition.xyz)
#else
    #define REGION_SUN _MainLightPosition.xyz
#endif

// Parallax comes from the mesh. All blocks share a single material and a floor rhythm in metres.
half3 DistantBlock(float3 world, float3 n, float3 uv, float wear)
{
    float2 id = floor((abs(world.xz) - 12.5) / 19);
    float type = CityHash(id + sign(world.xz) * 3.7);
    float2 p = float2(abs(n.x) > .5 ? world.z : world.x, world.y);
    float2 grid = float2(uv.x * uv.z, world.y / 3.2);
    float2 pane = abs(frac(grid) - .5);
    float2 blur = clamp(fwidth(grid) * .55, .002, .18);
    float2 extent = world.y < 3 ? float2(.44,.385) : type < .29 ? float2(.43,.26) :
        type < .63 ? float2(.242,.34) : float2(.325,.29);
    float2 opening = 1 - smoothstep(extent - blur, extent + blur, pane);
    float2 frame = 1 - smoothstep(extent + .022 - blur, extent + .022 + blur, pane);
    half3 stone = lerp(half3(.145,.18,.2), half3(.35,.273,.21), type);
    if (type > .29 && type < .63) stone = half3(.27,.202,.156);
    // Blank caps and rooftop equipment have no facade bays.
    float wall = step(.5,uv.z);
    opening *= wall;
    frame *= wall;
    float streak = CityNoise(float2(p.x * .8,p.y * .15) + type * 23);
    float deposit = smoothstep(.33,.88,streak) * wear;
    stone *= (1 - .37 * deposit) * lerp(.69,1,wall);
    float sun = saturate(dot(n,REGION_SUN));
    half3 light = half3(.31,.39,.51) + half3(1.35,.94,.59) * sun;
    float lit = CityHash(floor(grid) + type);
    half3 glass = lerp(half3(.041,.058,.069), half3(.16,.21,.27), lit * smoothstep(0,19,world.y));
    float blind = smoothstep(.91 - .49 * lit, .94 - .49 * lit, frac(grid.y)) * step(.54,lit);
    float mullion = 1 - smoothstep(.008,.017 + blur.x,pane.x);
    glass *= 1 - .5 * mullion - .37 * step(0.72 - blur.y,frac(grid.y)) + .53 * blind;
    glass *= 1 - .63 * smoothstep(lit,lit + .13,wear * .74);
    float reveal = smoothstep(.02,.15,frac(grid.y)) * (1 - smoothstep(.84,1,frac(grid.y)));
    stone *= (.83 + .17 * reveal + .07 * CityNoise(p * .87)) * (1 - .64 * frame.x * frame.y);
    half3 face = lerp(stone * light, glass, opening.x * opening.y);
    face = lerp(face, half3(.056,.071,.04), deposit * .48);
    face *= .44 + .56 * smoothstep(.1,11,world.y);
    // The same atmosphere as the playable buildings is applied once in the forward pass.
    return face;
}

float RoofHeight(int column, float2 offset)
{
    float4 axis = LOAD_TEXTURE2D(_StreetLightMap, int2(column,1));
    float bay = dot(offset, axis.xy) * axis.z + axis.w * .5;
    int row = 2 + (int)clamp(floor(bay), 0, max(0, axis.w - 1));
    return LOAD_TEXTURE2D(_StreetLightMap, int2(column,row)).r;
}

// A soft sky mask near the two buildings in this quadrant. Keep sun shadows separate
// from diffuse fill so that street level still picks up a little reflected pavement light.
half3 StreetBounce(float3 p, half3 n, half3 probe)
{
    int quadrant = p.x >= 0 ? (p.z >= 0 ? 0 : 1) : (p.z < 0 ? 2 : 3);
    float shelter = 0;
    [unroll] for (int j = 0; j < 2; j++)
    {
        int column = quadrant * 2 + j;
        float4 box = LOAD_TEXTURE2D(_StreetLightMap, int2(column,0));
        float2 delta = p.xz - box.xy;
        float2 gap = max(abs(delta) - box.zw, 0);
        float roof = RoofHeight(column, delta);
        float wall = saturate((roof - p.y) / (roof + 1));
        shelter = max(shelter, wall * wall * saturate(1 - length(gap) * .078));
    }
    half sky = .5 + .5 * n.y;
    half3 daylight = probe * half3(.71,.84,1.02) * (1 - .42 * shelter);
    half3 bounce = half3(.089,.059,.035) * (1 - sky) * (1 - .54 * shelter);
    return daylight + bounce;
}

// Intersect only the eight region footprints. A ray starting in its own facade
// skips that box. This is a silhouette approximation, not a second camera pass.
half3 StreetReflection(float3 world, float3 normal, float3 view)
{
    float3 r = reflect(-view, normal);
    float3 sun = REGION_SUN;
    half3 sky = MorningDome(r, sun, half3(.79,.648,.498), half3(.099,.29,.573));
    half3 ground = half3(.065,.069,.071) * (.78 + .22 * saturate(-r.y * 5));
    float ridge = .052 + .12 * CityNoise(r.xz * 35);
    half3 distant = half3(.153,.185,.22) + half3(.15,.085,.03) * pow(saturate(dot(r,sun)), 6);
    half3 environment = lerp(ground, distant, smoothstep(-.11,.01,r.y));
    environment = lerp(environment, sky, smoothstep(ridge - .015,ridge + .015,r.y));
    float2 inv = (step(0,r.xz) * 2 - 1) / max(.0001,abs(r.xz));
    float nearest = 110;
    float3 face = 0;
    float roofFade = 0;
    [loop] for (int column = 0; column < 8; column++)
    {
        float4 box = LOAD_TEXTURE2D(_StreetLightMap, int2(column,0));
        float2 centre = (box.xy - world.xz) * inv;
        float2 extent = box.zw * abs(inv);
        float2 enter = centre - extent, leave = centre + extent;
        float t = max(enter.x, enter.y);
        if (t <= .18 || t >= nearest || t >= min(leave.x,leave.y)) continue;
        float3 hit = world + t * r;
        float roof = RoofHeight(column, hit.xz - box.xy);
        if (hit.y < 0 || roof <= 0 || hit.y > roof + .18) continue;
        nearest = t;
        face = enter.x > enter.y ? float3(-sign(r.x),0,0) : float3(0,0,-sign(r.z));
        roofFade = smoothstep(-.18,.18,roof - hit.y);
    }
    float3 reflected = world + r * nearest;
    float2 bay = float2(abs(face.x) > .5 ? reflected.z : reflected.x, reflected.y - .45) / float2(2.85,3.2);
    float2 opening = abs(frac(bay) - .5);
    float variation = CityHash(floor(bay));
    float2 extent = reflected.y < 3.2 ? float2(.47,.37) : float2(.33,.29);
    float2 pane = 1 - smoothstep(extent - .04, extent + .04, opening);
    float mullion = 1 - smoothstep(.01,.05,opening.x);
    float shade = smoothstep(.82 - .45 * variation, .87 - .45 * variation, frac(bay.y));
    half3 wall = half3(.19,.223,.27) + half3(.46,.29,.14) * saturate(dot(face,sun));
    half3 glass = half3(.065,.086,.112) * (.73 + variation * .47) + wall * .38 * shade;
    wall = lerp(wall, glass * (1 - .47 * mullion), pane.x * pane.y);
    wall *= .24 + .76 * smoothstep(0,7,reflected.y);
    return lerp(environment, wall, roofFade);
}

void Glazing(float3 world, float3 n, float3 view, float3 pane, float2 facade, float age,
    inout SurfaceData s, inout half3 normal)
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
    // Slightly bowed panes break up the reflected roofline. Dirt gathers at the seal
    // and water carries narrow traces down from the top edge.
    float2 uv = facade + seed * 7.1;
    float grain = GrainMap(uv * .91).a;
    float tracks = GrainMap(uv * float2(1.65,.085)).a;
    float edge = 1 - smoothstep(.006,.054,min(rim.x,rim.y));
    float sill = 1 - smoothstep(.02,.22,pane.y);
    float film = saturate(.11 + 2.4 * sqrt(age));
    float dirt = saturate(.48 * edge + .42 * sill + .65 * smoothstep(.55,.81,tracks + .21 * (grain-.5)));
    float deposit = film * dirt;
    half2 bow = (pane.xy - .5) * (.006 + seed * .019);
    normal = ReliefNormal(n, bow + half2(tracks - .5,grain - .5) * (.004 + .021 * deposit));
    float3 street = StreetReflection(world, normal, view);
    float fresnel = .31 + .59 * pow(1-facing,3);
    s.albedo = frame * lerp(s.albedo * .20,float3(.21,.193,.158),deposit);
    s.emission = frame * (1 - deposit * .78) * lerp(interior,street,fresnel) * float3(.77,.92,1);
    s.smoothness = lerp(.63 + .09 * seed,.16,deposit);
    s.metallic = 0;
}
#endif
