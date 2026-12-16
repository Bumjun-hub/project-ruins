Shader "Project Ruins/Street Surface"
{
    Properties
    {
        [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        _Smoothness ("Smoothness", Range(0,1)) = .23
        [Enum(Asphalt,0,Paint,1,Paving,2,Facade,3,Window,4,Canopy,5,Metal,6,Glass,7,Wood,8,Lamp,9)] _Finish ("Surface", Float) = 0
        [HideInInspector] _DecayMap ("Surface state", 2D) = "black" {}
        [HideInInspector] _Cull ("Cull", Float) = 2
        [HideInInspector] _ZWrite ("Depth", Float) = 1
        [HideInInspector] _BaseMap ("Base", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "Street"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
            #include "CityNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Smoothness;
                float _Finish;
            CBUFFER_END
            TEXTURE2D(_DecayMap);

            #include "SurfaceDecay.hlsl"

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float3 uv : TEXCOORD2;
                nointerpolation float4 decay : TEXCOORD3;
            };

            Varyings Vert(float3 vertex : POSITION, float3 normal : NORMAL, float3 uv : TEXCOORD0, float2 slot : TEXCOORD1)
            {
                Varyings o;
                o.world = TransformObjectToWorld(vertex);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normal);
                o.uv = uv;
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
                float variation = .76 + .50 * patch + (grain * .33 + grit * .39) * fine;
                variation *= 1 - wheel * .22 - smoothstep(7.45,8,curb) * .27;
                s.albedo *= variation;
                s.smoothness = .23 + .22 * patch + .065 * wheel + grit * .06 * fine;
                normal = normalize(normal + float3(grain,0,grit) * .074 * fine);
                if (_Finish > .5)
                {
                    float coverage = smoothstep(.06,.33,patch + (grain * .49 + grit * .42) * fine);
                    s.albedo *= lerp(.14, .94, coverage);
                    s.smoothness *= .64;
                }
            }

            void Paving(float2 p, inout SurfaceData s)
            {
                float2 cell = p / float2(1.2,.8);
                float2 dist = abs(frac(cell + .5) - .5);
                float2 edge = smoothstep(0, max(.012, fwidth(cell)), dist);
                float joints = min(edge.x,edge.y);
                float grain = CityNoise(p * 17);
                float tone = CityHash(floor(cell));
                s.albedo *= (.77 + .19 * tone + grain * .2) * (.62 + .38 * joints);
                s.smoothness = .19 + tone * .1;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                InputData lighting = (InputData)0;
                lighting.positionWS = i.world;
                lighting.normalWS = normalize(i.normal);
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.world);
                lighting.shadowCoord = TransformWorldToShadowCoord(i.world, false);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clip);
                lighting.shadowMask = 1;
                lighting.preExposureMultiplier = GetPreExposureMultiplier();

                SurfaceData s = (SurfaceData)0;
                s.alpha = 1;
                s.albedo = _BaseColor.rgb;
                s.smoothness = _Smoothness;
                s.occlusion = 1;
                s.normalTS = half3(0,0,1);
                float2 facade = float2(abs(i.normal.x) > .5 ? i.world.z : i.world.x, i.world.y);
                if (_Finish < 1.5)
                    Road(i.world.xz, s, lighting.normalWS);
                else if (_Finish < 2.5)
                    Paving(i.world.xz, s);
                else if (_Finish < 3.5)
                {
                    float2 uv = abs(i.normal.y) > .5 ? i.world.xz : facade;
                    float mottling = CityNoise(uv * .7) + CityNoise(uv * 6) * .6;
                    s.albedo *= .81 + mottling * .23;
                    s.occlusion = .63 + .37 * smoothstep(.12,1.1,i.world.y);
                }
                else if (_Finish < 4.5)
                {
                    // Per-pane blinds, framing and a sky reflection on opaque proxy windows.
                    float2 border = min(i.uv.xy,1-i.uv.xy);
                    float frame = smoothstep(.01,.045,min(border.x,border.y));
                    float room = i.uv.z;
                    float blind = smoothstep(.26,.29,i.uv.y - room * .88)
                        * (.74 + .23 * sin(i.uv.y * 100) * saturate(1 - fwidth(i.uv.y) * 22));
                    float curtain = step(room,.35) * step(border.x,.16) * (.7 + .2 * sin(i.uv.x * 47));
                    float3 reflected = reflect(-lighting.viewDirectionWS, lighting.normalWS);
                    float skyline = CityHash(floor(float2(reflected.x + reflected.z, .6) * 19)) * .23;
                    float sky = smoothstep(skyline - .04, skyline + .02, reflected.y + .13);
                    s.albedo *= frame * (.33 + .45 * CityNoise(facade * 2));
                    s.emission = frame * (lerp(float3(.007,.013,.018),float3(.11,.18,.23),sky)
                        * (.35 + room * .8) + max(blind,curtain) * float3(.11,.082,.055));
                    s.smoothness = .76;
                    s.metallic = .3;
                }
                else if (_Finish < 5.5)
                {
                    float3 weights = i.normal * i.normal;
                    float clump = dot(weights, float3(CityNoise(i.world.yz * 6.1),
                        CityNoise(i.world.xz * 5.7), CityNoise(i.world.xy * 6.6)));
                    clump = .64 * clump + .36 * CityNoise((i.world.xy + i.world.z * float2(.83,.74)) * 19);
                    float light = saturate(.42 + lighting.normalWS.y * .45 + clump * .69 - .34);
                    s.albedo *= .56 + .8 * clump;
                    s.emission = s.albedo * light * float3(.65,.61,.35);
                    s.smoothness = .07;
                }

                if (_Finish == 9)
                {
                    float power = 1 - smoothstep(0,.006,i.decay.x);
                    s.emission = s.albedo * 2.4 * power;
                    s.albedo *= lerp(.19,1,power);
                }
                if (i.decay.x > 0)
                    WeatherSurface(i.world, i.normal, facade, i.decay, s);

                lighting.bakedGI = EvaluateAmbientProbe(lighting.normalWS);
                half3 color = UniversalFragmentPBR(lighting, s, false, true, false, false, true, false, false).rgb;
                color = BlendDistanceFog(color, i.clip);
                float edge = max(abs(i.world.x),abs(i.world.z));
                if (_Finish < 2.5 && edge > 37)
                {
                    float distant = smoothstep(37,44,edge) * smoothstep(32,60,distance(i.world,_WorldSpaceCameraPos));
                    color = lerp(color, DistantAvenue(i.world.xz), distant);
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
