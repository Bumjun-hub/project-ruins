Shader "Project Ruins/Morning Sky"
{
    Properties
    {
        [HDR] _Zenith ("Upper sky", Color) = (0.21,0.46,0.69,1)
        [HDR] _Horizon ("Haze", Color) = (1.0,0.82,0.63,1)
        _Coverage ("Cloud cover", Range(0,1)) = 0.48
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CityNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Zenith, _Horizon;
                float _Coverage;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float3 ray : TEXCOORD0; };
            Varyings Vert(float3 position : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(position);
                o.ray = position;
                return o;
            }

            float CloudField(float2 p)
            {
                float n = 0;
                float weight = .52;
                [unroll] for (int i = 0; i < 5; i++)
                {
                    n += CityNoise(p) * weight;
                    p = mul(float2x2(1.68, 1.21, -1.21, 1.68), p) + 13.7;
                    weight *= .49;
                }
                return n;
            }

            // Angular silhouettes are a background only, outside the interactive ground plan.
            float Skyline(float angle, float elevation, float frequency, float offset, float scale)
            {
                float column = angle * frequency + offset;
                float id = floor(column);
                float x = frac(column);
                float h = CityHash(float2(id, offset));
                float height = scale * (.07 + .92 * h*h*h);
                height += scale * .05 * step(.33, x) * step(x, .59);
                float facade = step(elevation, height) * step(.035, x) * step(.18,h);
                float windows = step(.57, frac(x * 8)) * step(.5, frac(elevation * 130));
                return facade * (.92 - .14 * windows - .15 * step(.72, x));
            }

            // Continue the perspective of the avenues into haze without adding playable lots.
            float3 Approach(float3 sky, float3 d, float3 haze)
            {
                float2 plane = _WorldSpaceCameraPos.xz + d.xz * max(.1, _WorldSpaceCameraPos.y) / max(.001, -d.y);
                float along = max(abs(plane.x),abs(plane.y));
                float fade = smoothstep(116, 154, along);
                return lerp(sky, lerp(DistantAvenue(plane), haze * .84,fade), smoothstep(.001,.009,-d.y));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.ray);
                float3 sun = normalize(_MainLightPosition.xyz + float3(0, .00001, 0));
                float radius = length(sun - d);
                float glow = exp(-radius * 4.2);
                float3 sky = lerp(_Horizon.rgb, _Zenith.rgb * float3(.52,.59,.78), 1 - exp(-max(0, d.y) * 8));
                float3 warm = float3(1, .51, .2);
                sky += warm * (glow * .39 + .29 * exp(-abs(d.y) * 12));
                if (d.y > 0)
                {
                    float2 uv = d.xz / (d.y + .065);
                    float f = CloudField(uv * float2(1.24, 2.25) + 4.57);
                    float cloud = smoothstep(.89 - _Coverage, 1.16 - _Coverage, f) * smoothstep(0,.15,d.y);
                    float3 lit = lerp(float3(1.23, 1.03, .80), float3(.37,.44,.55), smoothstep(.46,.8,f));
                    sky = lerp(sky, lit * .76 + warm * glow * .92, cloud * .82);
                    sky += warm * exp(-radius * 21) * 1.05;
                    sky += float3(4,2.8,1.52) * (1 - smoothstep(.011,.013,radius));
                }
                if (d.y < .17)
                {
                    float angle = atan2(d.x, d.z);
                    float3 haze = float3(.26,.32,.39) + warm * glow * .37;
                    float ridge = .02 + CityNoise(d.xz * 12) * .044 + CityNoise(d.xz * 56) * .012;
                    sky = lerp(sky, haze, .45 * smoothstep(-.006,.006,ridge-d.y));
                    sky = lerp(sky, haze, .76 * Skyline(angle,d.y,42,7,.113));
                    sky = lerp(sky, haze * .69, .84 * Skyline(angle,d.y,18,31,.071));
                    float trees = CityNoise(d.xz * 50) * .022 + CityNoise(d.xz * 180) * .009;
                    sky = lerp(sky, haze * .84, smoothstep(.014,.07,trees-d.y));
                    if (d.y < 0) sky = Approach(sky,d,haze);
                }
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
