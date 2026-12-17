Shader "Project Ruins/Vegetation"
{
    Properties
    {
        [HideInInspector] _Cull ("Cull", Float) = 0
        [HideInInspector] _ZWrite ("Depth", Float) = 1
        [HideInInspector] _BaseColor ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _BaseMap ("Base", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            Name "Leaves"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
            #include "../MorningLight.hlsl"

            struct Attributes
            {
                float3 vertex : POSITION;
                half3 normal : NORMAL;
                half4 tint : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 tint : COLOR;
                half3 normal : TEXCOORD1;
            };

            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                o.world = TransformObjectToWorld(v.vertex);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                float3 anchor = TransformObjectToWorld(float3(0,0,0));
                float warm = .5 + .5 * sin(dot(anchor.xz,float2(1.24,.73)));
                o.tint = v.tint.rgb * lerp(half3(.67,.91,.91),half3(1.32,1.07,.84),warm);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world, false));
                half3 n = normalize(i.normal);
                half through = .17 + .53 * abs(dot(n,sun.direction));
                half3 ambient = EvaluateAmbientProbe(half3(0,.85,0)) * 1.38 + half3(.15,.18,.12);
                half3 color = i.tint * (ambient + sun.color * through * sun.shadowAttenuation * .57);
                return half4(ClampExposed(GetPreExposureMultiplier() * MorningAir(color,i.world,i.clip)),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
