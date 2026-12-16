// The cloud sheet: drawn over the whole world at cloud height from the live weather (WeatherSystem).
// Cover comes from the storms on a 32 km grid; the detail is noise that drifts with the prevailing winds.
Shader "Simulation/WorldClouds"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+50" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off ZTest LEqual Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "WorldCommon.hlsl"

            struct CloudAttributes { float4 positionOS : POSITION; };
            struct CloudVaryings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            CloudVaryings Vert(CloudAttributes v)
            {
                CloudVaryings o;
                float3 wp = TransformObjectToWorld(v.positionOS.xyz);
                wp.y = _CloudHeight;
                o.positionWS = wp;
                o.positionCS = TransformWorldToHClip(wp);
                return o;
            }

            half4 Frag(CloudVaryings i) : SV_Target
            {
                float2 xz = i.positionWS.xz;
                float4 f = CloudField(WorldUV(xz));          // r cover, g rain, b snowy
                float d = CloudDensity(xz, f.r);
                clip(d - 0.004);

                Light sun = GetMainLight();
                float2 toSun = sun.direction.xz / max(length(sun.direction.xz), 1e-4);
                // denser cloud towards the sun puts this side in shade: cheap self-shadowing
                float dSun = CloudDensity(xz + toSun * 18.0, f.r);
                float shade = saturate(1.0 - (dSun - d) * 1.6);
                float thick = saturate(d * (0.5 + 0.9 * f.r));
                float3 bright = lerp(float3(1.0, 1.0, 1.0), SRGB(float3(0.94, 0.96, 1.0)), f.b);
                float3 dark = lerp(SRGB(float3(0.70, 0.72, 0.76)), SRGB(float3(0.45, 0.47, 0.52)), saturate(f.g * 1.4));
                float3 c = lerp(bright, dark, saturate(thick * 0.55 + f.g * 0.9));
                c *= (0.70 + 0.30 * shade) * sun.color;

                float viewDist = length(_WorldSpaceCameraPos - i.positionWS);
                float haze = 1.0 - exp(-viewDist * _HazeDensity);
                c = lerp(c, SRGB(float3(0.64, 0.72, 0.80)), haze * 0.45);

                // keep it a light veil, so the land underneath still reads
                float alpha = d * (0.55 + 0.35 * f.r) * _CloudLayer;
                return half4(c, alpha);
            }
            ENDHLSL
        }
    }
}
