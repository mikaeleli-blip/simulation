// River ribbons draped on the terrain. Width is the real river width, but never thinner than ~1.5 screen pixels,
// and small rivers fade out as you zoom out (like a good map).
Shader "Simulation/WorldRiver"
{
    Properties { }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" }
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Unused;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "River"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "WorldCommon.hlsl"

            struct RiverAttributes
            {
                float4 positionOS : POSITION;   // centre line (km), y unused
                float3 normalOS : NORMAL;       // sideways direction in xz
                float2 uv0 : TEXCOORD0;         // x = side (-1/+1), y = real half width (km)
                float2 uv1 : TEXCOORD1;         // x = discharge (m3/s), y = distance along (km)
            };
            struct RiverVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 data : TEXCOORD1;        // side, alpha, along
            };

            RiverVaryings Vert(RiverAttributes v)
            {
                RiverVaryings o;
                float3 c = float3(v.positionOS.x, 0, v.positionOS.z);
                float2 uv = WorldUV(c.xz);
                c.y = DisplayY(HeightM(uv, 0));
                float dist = max(0.01, length(_WorldSpaceCameraPos - c));
                float pix = dist * _PixelAngle;                   // km per screen pixel here
                float q = v.uv1.x;
                // rivers appear by size as you zoom in: a 1 km pixel shows rivers above ~60 m3/s
                float qMin = pix * 55.0;
                float vis = saturate((q - qMin) / max(qMin, 1.0)) * (1.0 - _ParchmentBlend);
                float minHalf = pix * lerp(0.6, 1.1, saturate(log10(max(q, 1.0)) / 3.8));
                float hw = max(v.uv0.y, minHalf);
                float3 p = c + float3(v.normalOS.x, 0, v.normalOS.z) * v.uv0.x * hw;
                p.y = DisplayY(HeightM(WorldUV(p.xz), 0));
                p.y = max(p.y, c.y) + dist * 0.0015 + 0.002;      // float just above the carved channel
                o.positionWS = p;
                o.positionCS = TransformWorldToHClip(p);
                o.data = float3(v.uv0.x, vis, v.uv1.y);
                return o;
            }

            half4 Frag(RiverVaryings i) : SV_Target
            {
                float edge = 1.0 - smoothstep(0.55, 1.0, abs(i.data.x));
                float a = edge * i.data.y;
                clip(a - 0.004);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float3 body = SRGB(float3(0.20, 0.36, 0.42));
                float3 V = normalize(_WorldSpaceCameraPos - i.positionWS);
                float fres = 0.04 + 0.96 * pow(1.0 - saturate(V.y), 5.0);
                float3 col = body * (sun.color * 0.55 * lerp(1.0, sun.shadowAttenuation, 0.7) + 0.25);
                col = lerp(col, SRGB(float3(0.62, 0.72, 0.84)) * 0.8, fres * 0.5);
                float haze = 1.0 - exp(-length(_WorldSpaceCameraPos - i.positionWS) * _HazeDensity);
                col = lerp(col, SRGB(float3(0.64, 0.72, 0.80)), haze * 0.85);
                return half4(col, a * 0.92);
            }
            ENDHLSL
        }
    }
}
