Shader "Project Ruins/Street Surface"
{
    Properties
    {
        [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        _Smoothness ("Smoothness", Range(0,1)) = .23
        [Enum(ProjectRuins.WorldGeneration.StreetFinish)] _Finish ("Surface", Float) = 0
        [HideInInspector] _StreetImpact ("Street impact", Vector) = (0,0,0,0)
        [HideInInspector] _Moisture ("Climate moisture", Range(0,1)) = .5
        [HideInInspector] _Detail ("Construction", Float) = 0
        [HideInInspector] _GroundContact ("Local occlusion", 2D) = "black" {}
        [HideInInspector] _StreetLightMap ("Building silhouettes", 2D) = "black" {}
        [HideInInspector] _SurfaceGrain ("Aggregate, pores, mineral and deposits", 2D) = "gray" {}
        [HideInInspector] _DecayMap ("Surface state", 2D) = "black" {}
        [HideInInspector] _Cull ("Cull", Float) = 2
        [HideInInspector] _ZWrite ("Depth", Float) = 1
        [Toggle(_SEDAN)] _Sedan ("Vehicle PBR", Float) = 0
        _NormalMap ("Normal", 2D) = "bump" {}
        _RoughnessMap ("Roughness", 2D) = "white" {}
        _MetalMap ("Metallic", 2D) = "black" {}
        [HideInInspector] _BaseMap ("Base", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "Street"
            Cull [_Cull]
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _SEDAN
            #pragma multi_compile_local _ _REGION_SPACE
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            #include "CityNoise.hlsl"
            #include "MorningLight.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Smoothness;
                float _Finish;
                float _Detail;
                float _Moisture;
                float4 _StreetImpact;
                float4 _SurfaceGrain_TexelSize;
                float4x4 _WorldToRegion;
            CBUFFER_END
            TEXTURE2D(_DecayMap);
            TEXTURE2D(_StreetLightMap);
            TEXTURE2D(_SurfaceGrain);
            SAMPLER(sampler_SurfaceGrain);
            TEXTURE2D(_GroundContact);
            SAMPLER(sampler_GroundContact);
            #if defined(_SEDAN)
                TEXTURE2D(_BaseMap);
                SAMPLER(sampler_BaseMap);
                TEXTURE2D(_NormalMap);
                TEXTURE2D(_RoughnessMap);
                TEXTURE2D(_MetalMap);
            #endif

            #include "StreetDetail.hlsl"
            #include "SurfaceDecay.hlsl"

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float3 uv : TEXCOORD2;
                #if defined(_SEDAN)
                    half4 tangent : TEXCOORD4;
                #endif
                nointerpolation float4 decay : TEXCOORD3;
            };

            Varyings Vert(float3 vertex : POSITION, float3 normal : NORMAL, float3 uv : TEXCOORD0, float2 slot : TEXCOORD1, float4 tangent : TANGENT)
            {
                Varyings o;
                o.world = TransformObjectToWorld(vertex);
                float2 impact = _StreetImpact.xy;
                #if defined(_REGION_SPACE)
                    impact = mul(float3(impact.x, 0, impact.y), (float3x3)_WorldToRegion).xz;
                #endif
                #if defined(_SEDAN)
                    float2 offset = o.world.xz - TransformObjectToWorld(float3(0,0,0)).xz;
                    float exposure = saturate(.65 - dot(offset, impact) * .44);
                    o.world.y -= .52 * _StreetImpact.z * smoothstep(.72, 1.39, vertex.y) * exposure;
                #else
                    if ((_Finish == 5 || _Finish == 8) && _StreetImpact.z == 0)
                        o.world.xz += impact * (.32 * vertex.y * smoothstep(.25, 4, vertex.y));
                #endif
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normal);
                #if defined(_SEDAN)
                    o.tangent = half4(TransformObjectToWorldDir(tangent.xyz), tangent.w * GetOddNegativeScale());
                #endif
                o.uv = uv;
                #if defined(_SEDAN)
                    o.uv.z = slot.y;
                #endif
                o.decay = LOAD_TEXTURE2D(_DecayMap, int2(slot.x, 0));
                return o;
            }

            void Road(float2 p, inout SurfaceData s, inout half3 normal)
            {
                // One shared metric projection joins all four rotated road meshes at the junction.
                float2 axis = abs(p.x) > abs(p.y) ? p.xy : p.yx;
                float curb = abs(axis.y);
                float lane = abs(frac(axis.y * .25) * 4 - 2);
                float wheel = (1 - smoothstep(.1,.43,abs(lane - .76))) * smoothstep(7,11,abs(axis.x));
                float patch = CityNoise(p * .47) * .6 + CityNoise(p * 1.81) * .4;
                float grain = CityNoise(p * 19) - .5;
                float grit = CityNoise(p * 47 + 8.3) - .5;
                float fine = saturate(1.32 - length(fwidth(p)) * 9);
                float variation = .81 + .38 * patch + (grain * .19 + grit * .21) * fine;
                variation *= 1 - wheel * .22 - smoothstep(7.45,8,curb) * .27;
                s.albedo *= variation;
                s.smoothness = .152 + .15 * patch + .068 * wheel + grit * .034 * fine;
                float relief = 1;
                if (_Finish > .5)
                {
                    float coverage = smoothstep(.035,.31,patch + (grain * .41 + grit * .36) * fine);
                    s.albedo *= lerp(.14, .94, coverage);
                    s.smoothness *= .64;
                    relief = lerp(1,.39,coverage);
                }
                else relief = AsphaltWork(p, axis, patch, grain, grit, s, normal);
                Aggregate(p, relief, s, normal);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                LODFadeCrossFade(i.clip);
                InputData lighting = (InputData)0;
                lighting.positionWS = i.world;
                lighting.normalWS = normalize(i.normal);
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.world);
                lighting.shadowCoord = TransformWorldToShadowCoord(i.world, false);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clip);
                lighting.shadowMask = 1;
                lighting.preExposureMultiplier = GetPreExposureMultiplier();

                // Keep lighting and shadow coordinates in world space, surface patterns in the host's frame.
                float3 region = i.world;
                half3 regionNormal = i.normal;
                half3 regionView = lighting.viewDirectionWS;
                #if defined(_REGION_SPACE)
                    region = mul(_WorldToRegion, float4(i.world, 1)).xyz;
                    regionNormal = mul((float3x3)_WorldToRegion, i.normal);
                    regionView = mul((float3x3)_WorldToRegion, lighting.viewDirectionWS);
                #endif
                if (_Detail == 7)
                {
                    half3 block = DistantBlock(region, regionNormal, i.uv, i.decay.x);
                    return half4(ClampExposed(lighting.preExposureMultiplier * MorningAir(block, i.world, i.clip)), 1);
                }

                if (_Finish == 5)
                {
                    Light sun = GetMainLight(lighting.shadowCoord);
                    half3 n = lighting.normalWS;
                    half transmission = .23 + .71 * abs(dot(n, sun.direction));
                    half3 ambient = EvaluateAmbientProbe(half3(0, 1, 0)) + half3(.15,.18,.09);
                    half variation = .76 + .22 * n.x + .25 * saturate((region.y - 2) * .32);
                    half3 leaf = _BaseColor.rgb * variation *
                        (ambient + sun.color * transmission * sun.shadowAttenuation * .59);
                    leaf = lerp(leaf, ambient * half3(.42,.35,.26), .43 * _StreetImpact.w);
                    return half4(ClampExposed(lighting.preExposureMultiplier * MorningAir(leaf, i.world, i.clip)), 1);
                }

                SurfaceData s = (SurfaceData)0;
                s.alpha = 1;
                s.albedo = _BaseColor.rgb;
                s.smoothness = _Smoothness;
                s.occlusion = 1;
                s.normalTS = half3(0,0,1);
                float2 facade = float2(abs(regionNormal.x) > .5 ? region.z : region.x, region.y);
                half3 detailNormal = regionNormal;
                float joint = 0;
                if (_Finish < 1.5)
                    Road(region.xz, s, detailNormal);
                else if (_Finish < 2.5)
                    joint = Sidewalk(region.xz, s, detailNormal);
                else if (_Finish < 3.5)
                {
                    float2 uv = abs(regionNormal.y) > .5 ? region.xz : facade;
                    s.occlusion = .63 + .37 * smoothstep(.12,1.1,region.y);
                    joint = Cladding(uv, region.y, s, detailNormal);
                }
                else if (_Finish < 4.5)
                {
                    Glazing(region, regionNormal, regionView, i.uv, facade, i.decay.z, s, detailNormal);
                }
                #if !defined(_SEDAN)
                else if (_Finish == 6)
                    PaintedMetal(abs(regionNormal.y) > .5 ? region.xz : facade,s,detailNormal);
                #endif
                if (_Finish == 7)
                {
                    half grazing = 1 - saturate(dot(regionNormal, regionView));
                    s.emission = StreetReflection(region, regionNormal, regionView) * (.22 + .29 * grazing);
                }
                if (_Finish == 9)
                {
                    float power = 1 - smoothstep(0,.006,i.decay.x);
                    s.emission = s.albedo * 2.4 * power;
                    s.albedo *= lerp(.19,1,power);
                }
                #if defined(_SEDAN)
                    half3 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy).rgb;
                    half rough = SAMPLE_TEXTURE2D(_RoughnessMap, sampler_BaseMap, i.uv.xy).r;
                    half metal = SAMPLE_TEXTURE2D(_MetalMap, sampler_BaseMap, i.uv.xy).r;
                    half3 t = normalize(i.tangent.xyz);
                    half3 b = cross(lighting.normalWS, t) * i.tangent.w;
                    half3 n = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_BaseMap, i.uv.xy));
                    lighting.normalWS = normalize(t * n.x + b * n.y + lighting.normalWS * n.z);
                    // Tint bright neutral bodywork, retaining lamps and dark trim.
                    half3 tint = i.uv.z < .5 ? half3(1,1,1) :
                                 i.uv.z < 1.5 ? half3(.26,.42,.61) :
                                 i.uv.z < 2.5 ? half3(.29,.5,.45) :
                                 i.uv.z < 3.5 ? half3(.51,.48,.45) :
                                 i.uv.z < 4.5 ? half3(.66,.28,.21) : half3(.88,.73,.52);
                    half chroma = Max3(paint.r,paint.g,paint.b) - Min3(paint.r,paint.g,paint.b);
                    half body = smoothstep(.04,.18,Luminance(paint)) * (1 - smoothstep(.04,.14,chroma));
                    s.albedo = lerp(paint, paint * tint, body);
                    s.smoothness = saturate(1 - rough);
                    s.metallic = metal;
                    // The source is one atlas. Use dark upper panels as a glazing approximation.
                    half dark = 1 - smoothstep(.035, .14, Luminance(paint));
                    half glass = dark * smoothstep(.69, .88, region.y);
                    i.decay.y *= 1 - dark;
                    i.decay.x = lerp(i.decay.x, i.decay.z, glass);
                    half film = glass * i.decay.z;
                    half grazing = 1 - saturate(dot(regionNormal, regionView));
                    s.emission = StreetReflection(region, regionNormal, regionView)
                        * glass * (.16 + .33 * grazing * grazing) * (1 - .88 * film);
                    s.albedo = lerp(s.albedo, half3(.12,.112,.084), film * .55);
                    s.smoothness *= 1 - film * .8;
                #endif
                #if !defined(_SEDAN)
                if (_Finish < 1.5 && i.uv.z > 0)
                {
                    float distanceToJoint = i.uv.y - abs(i.uv.x);
                    float4 parent = LOAD_TEXTURE2D(_DecayMap, int2(round(i.uv.z), 0));
                    i.decay = lerp(parent, i.decay, smoothstep(0, 3, distanceToJoint));
                }
                #endif
                if (i.decay.x > 0)
                    WeatherSurface(region, regionNormal, facade, i.decay, joint, s, detailNormal);

                #if !defined(_SEDAN)
                    #if defined(_REGION_SPACE)
                        detailNormal = mul(detailNormal, (float3x3)_WorldToRegion);
                    #endif
                    lighting.normalWS = normalize(detailNormal);
                #endif

                if (_StreetImpact.z > 0 || _StreetImpact.w > 0)
                {
                    float2 surface = abs(regionNormal.y) > .5 ? region.xz : facade;
                    half grit = CityNoise(surface * 13.4);
                    half facing = saturate(.56 - dot(_StreetImpact.xy, regionNormal.xz) * .5 + .45 * regionNormal.y);
                    half damage = _StreetImpact.z * facing;
                    half dust = _StreetImpact.w * (.28 + .55 * grit) * facing;
                    half chip = smoothstep(.78, .92, grit) * saturate(damage * 2);
                    #if defined(_SEDAN)
                        half pane = glass;
                    #else
                        half pane = _Finish == 7 ? 1 : 0;
                    #endif
                    if (pane * damage > 0)
                    {
                        float2 delta = frac(facade * .79 + .13) - .5;
                        float ray = abs(sin(atan2(delta.y, delta.x + .00001) * 5 + grit * 1.4));
                        half crack = (1 - smoothstep(.05, .22, ray)) * (1 - smoothstep(.03,.42,length(delta)));
                        chip = max(chip, pane * crack * saturate(damage * 3));
                    }
                    s.albedo = lerp(s.albedo, half3(.52,.50,.44), chip);
                    s.albedo = lerp(s.albedo, half3(.35,.29,.22), dust);
                    s.smoothness *= 1 - saturate(chip + dust);
                    s.metallic *= 1 - saturate(chip + dust);
                }

                lighting.bakedGI = StreetBounce(region, regionNormal, EvaluateAmbientProbe(lighting.normalWS));
                half3 color = UniversalFragmentPBR(lighting, s, false, true, false, false, true, false, false).rgb;
                if (_Finish < 2.5)
                {
                    half contact = SAMPLE_TEXTURE2D(_GroundContact, sampler_GroundContact, region.xz / 88 + .5).r;
                    float outside = max(abs(region.x), abs(region.z));
                    color *= 1 - contact * (1 - smoothstep(43.6,44,outside));
                    color *= 1 - .24 * smoothstep(40,56,outside);
                }
                color = MorningAir(color, i.world, i.clip);
                float edge = max(abs(region.x),abs(region.z));
                if (_Finish < 2.5 && edge > 64)
                {
                    float distant = smoothstep(64,116,edge);
                    color = lerp(color, DistantAvenue(region.xz, MorningHorizon(-regionView, REGION_SUN)), distant);
                }
                return half4(ClampExposed(lighting.preExposureMultiplier * color),1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
