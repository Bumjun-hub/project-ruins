Shader "Project Ruins/Slab Impact"
{
    Properties
    {
        [HideInInspector] _Elapsed ("Elapsed", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "Concrete dust"
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
            #include "../CityNoise.hlsl"
            #include "../MorningLight.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Elapsed;
            CBUFFER_END

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
                nointerpolation float4 state : TEXCOORD1;
                float3 world : TEXCOORD2;
            };

            Varyings Vert(float3 centre : POSITION, float4 corner : TEXCOORD0,
                          float4 pulse : TEXCOORD1, float4 motion : TEXCOORD2)
            {
                Varyings o = (Varyings)0;
                float age = _Elapsed - pulse.x;
                float t = age / pulse.y;
                // Degenerate inactive primitives before rasterization.
                if (t <= 0 || t >= 1)
                {
                    o.clip = float4(0,0,0,1);
                    return o;
                }
                float seed = pulse.w;
                float alpha = motion.w * (1 - smoothstep(7.48,8,_Elapsed));
                if (corner.w > .5)
                {
                    float3 axis = normalize(float3(.4 + seed,1.2 - seed,.55));
                    float angle = age * (7 + seed * 11) + 23 * seed;
                    float3 local = corner.xyz * pulse.z;
                    float3 spun = local * cos(angle) + cross(axis,local) * sin(angle)
                                + axis * dot(axis,local) * (1 - cos(angle));
                    centre += motion.xyz * age;
                    centre.y -= 6.4 * age * age;
                    o.world = TransformObjectToWorld(centre + spun);
                    alpha *= 1 - smoothstep(.68,1,t);
                }
                else
                {
                    float expansion = 1 - (1 - t) * (1 - t) * (1 - t);
                    centre.xz += motion.xz * expansion;
                    centre.y += motion.y * (motion.y < 0 ? t * t : t);
                    float2 radius = corner.xy * pulse.z * (.13 + .87 * expansion) * float2(1,.82);
                    o.world = TransformObjectToWorld(centre) + mul((float3x3)UNITY_MATRIX_I_V, float3(radius,0));
                    alpha *= smoothstep(0,.09,t) * (1 - smoothstep(.14,1,t));
                }
                o.clip = TransformWorldToHClip(o.world);
                o.uv = corner.xy;
                o.state = float4(t,seed,alpha,corner.w);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = i.state.x, seed = i.state.y;
                half opacity = i.state.z;
                half3 albedo;
                if (i.state.w > .5)
                {
                    float3 n = normalize(cross(ddx(i.world), ddy(i.world)));
                    albedo = half3(.32,.28,.23) * (.46 + seed * .38 + .63 * abs(n.y));
                }
                else
                {
                    float2 p = i.uv * 2.6 + seed * 77 + float2(.32,-.91) * t;
                    float grain = .54 * CityNoise(p) + .27 * CityNoise(p * 2.7 + t)
                                + .13 * CityNoise(p * 6.4) + .06 * CityNoise(p * 13.1);
                    float density = 1 - dot(i.uv,i.uv) + (grain - .5) * 1.38;
                    opacity *= smoothstep(.14,1.04,density) * (.25 + grain);
                    albedo = half3(.396,.36,.318) * (.43 + .53 * grain + .28 * i.uv.y + .31 * seed);
                }
                Light sun = GetMainLight();
                half3 ambient = EvaluateAmbientProbe(half3(0,1,0));
                half3 color = albedo * (ambient + half3(.16,.16,.16) + sun.color * .32);
                return half4(ClampExposed(GetPreExposureMultiplier() * MorningAir(color,i.world,i.clip)), opacity);
            }
            ENDHLSL
        }
    }
}
