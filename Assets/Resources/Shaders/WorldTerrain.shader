// Realistic world terrain that fades into the parchment map at continental zoom.
// Heights, colours, climate and the parchment are global textures (see WorldData.BindGlobals).
Shader "Simulation/WorldTerrain"
{
    Properties
    {
        _DetailStrength ("Close-up detail", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _DetailStrength;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On ZTest LEqual

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "WorldCommon.hlsl"

            struct TerrainAttributes { float4 positionOS : POSITION; };
            struct TerrainVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            TerrainVaryings Vert(TerrainAttributes v)
            {
                TerrainVaryings o;
                float hM;
                o.positionWS = PatchWorld(v.positionOS.xyz, o.uv, hM);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            float3 WaterColor(float depth)
            {
                float3 c0 = SRGB(float3(0.36, 0.62, 0.62));
                float3 c1 = SRGB(float3(0.14, 0.36, 0.44));
                float3 c2 = SRGB(float3(0.07, 0.20, 0.31));
                float3 c3 = SRGB(float3(0.04, 0.11, 0.20));
                float3 c = lerp(c0, c1, saturate(depth / 35.0));
                c = lerp(c, c2, saturate((depth - 35.0) / 250.0));
                c = lerp(c, c3, saturate((depth - 250.0) / 2500.0));
                return c;
            }

            half4 Frag(TerrainVaryings i) : SV_Target
            {
                float2 uv = i.uv;
                float3 posWS = i.positionWS;
                float3 V = normalize(_WorldSpaceCameraPos - posWS);
                float viewDist = length(_WorldSpaceCameraPos - posWS);

                // ---- height and normal, filtered to the pixel footprint (no shimmer when far away)
                float2 tc = uv * _WorldHeightTexel.zw;
                float2 dx = ddx(tc), dy = ddy(tc);
                float lodF = max(0.0, 0.5 * log2(max(dot(dx, dx), dot(dy, dy))));
                float stepT = max(1.0, exp2(lodF));
                float2 o = _WorldHeightTexel.xy * stepT;
                float h  = HeightM(uv, lodF * 0.6);
                float hl = max(0.0, HeightM(uv - float2(o.x, 0), lodF));
                float hr = max(0.0, HeightM(uv + float2(o.x, 0), lodF));
                float hd = max(0.0, HeightM(uv - float2(0, o.y), lodF));
                float hu = max(0.0, HeightM(uv + float2(0, o.y), lodF));
                float kmStep = stepT * _WorldSize.x * _WorldHeightTexel.x;
                float ex = _HeightScale * 0.001 / (2.0 * kmStep);
                float3 n = normalize(float3(-(hr - hl) * ex, 1.0, -(hu - hd) * ex));
                float slope = length(float2(hr - hl, hu - hd)) / (2000.0 * kmStep);

                float4 splat = SAMPLE_TEXTURE2D(_WorldSplat, sampler_WorldSplat, uv);   // forest, rock, snow, sand seas
                float3 alb = SAMPLE_TEXTURE2D(_WorldAlbedo, sampler_WorldAlbedo, uv).rgb;

                // ---- close-up detail: canopy, meadow and rock texture finer than the 1 km colour map
                float detail = saturate(1.0 - viewDist / 160.0) * _DetailStrength;
                if (detail > 0.001)
                {
                    float2 km = posWS.xz;
                    float canopy = Fbm3(km * 9.0);
                    float meadow = Fbm3(km * 2.3 + 40.0);
                    float rockN = Fbm3(float2(km.x * 6.0, km.y * 2.5) + 7.0);
                    float forest = splat.r, rock = splat.g;
                    float k = 1.0;
                    k *= lerp(1.0, 0.62 + 0.75 * canopy, forest * detail);
                    k *= lerp(1.0, 0.88 + 0.24 * meadow, (1.0 - forest) * detail);
                    k *= lerp(1.0, 0.78 + 0.45 * rockN, rock * detail);
                    alb *= k;
                    // small dunes on the sand seas (the big linear dunes are in the heightmap)
                    float sandSea = splat.a;
                    float ripple = sin((km.x + km.y) * 6.0 + VNoise(km * 0.6) * 4.0) * 0.5 + 0.5;
                    alb *= lerp(1.0, 0.94 + 0.12 * ripple, sandSea * (1.0 - rock) * detail * 0.6);
                    // bump from the same noise so close terrain has relief inside each heightmap texel
                    float e = 0.02;
                    float b0 = Fbm3(km * 3.0), bx = Fbm3((km + float2(e, 0)) * 3.0), bz = Fbm3((km + float2(0, e)) * 3.0);
                    float bumpAmt = (0.05 + 0.25 * rock + 0.08 * forest) * detail;
                    n = normalize(n + float3(-(bx - b0) / e, 0, -(bz - b0) / e) * bumpAmt * 0.15);
                }

                Light sun = GetMainLight(TransformWorldToShadowCoord(posWS));
                float shadow = lerp(sun.shadowAttenuation, 1.0, _ParchmentBlend);

                // ---- seasons: temperature now (sea-level climate, lapse rate, seasonal swing)
                float tMean = SAMPLE_TEXTURE2D(_WorldClimT, sampler_WorldClimT, uv).r - 0.0065 * max(h, 0.0);
                float tAmp = SAMPLE_TEXTURE2D(_WorldClimA, sampler_WorldClimA, uv).r;
                float tNow = tMean + tAmp * SeasonalFactor();
                // dormant vegetation browns off in the cold season
                float dormant = saturate((7.0 - tNow) / 9.0) * (1.0 - splat.b);
                float3 brown = alb * float3(1.12, 0.96, 0.78);
                alb = lerp(alb, brown, dormant * lerp(0.55, 0.2, splat.r));

                float snowNow = saturate((0.5 - tNow) / 5.0);       // average-climate snow (until the weather is running)
                float rainNow = 0.0, cloudShade = 1.0;
                if (_WeatherOn > 0.5)
                {
                    float4 ws = SAMPLE_TEXTURE2D(_WeatherState, sampler_WeatherState, uv);   // snow, soil, thirst, land
                    float hc = SAMPLE_TEXTURE2D(_WeatherElev, sampler_WeatherElev, uv).r;
                    float dh = max(h, 0.0) - hc;                     // metres above this area's average land
                    // the real snowpack, thicker on high ground and thinner in the valleys of its 16 km cell ...
                    float snowW = saturate(ws.r * (1.0 + dh * (dh > 0.0 ? 0.002 : 0.0008)));
                    // ... plus peaks that stand far above the cell average and are cold enough to hold snow anyway
                    float tCell = tNow + 0.0065 * dh;
                    snowW = max(snowW, saturate(saturate((0.5 - tNow) / 5.0) - saturate((0.5 - tCell) / 5.0)));
                    snowNow = snowW;

                    // thirsty grass and fields go straw-coloured in a drought (forests hold their green longer)
                    float veg = saturate((alb.g - alb.r) * 14.0 + 0.15) * (1.0 - splat.a) * (1.0 - splat.g);
                    float thirst = ws.b * veg * (1.0 - 0.65 * splat.r) * (1.0 - dormant);
                    alb = lerp(alb, alb * float3(1.30, 1.04, 0.58), thirst * 0.6);

                    // clouds: their shadows drift over the land, and wet ground darkens under the rain
                    if (_CloudShadows > 0.5)
                    {
                        float2 sp = posWS.xz + sun.direction.xz / max(sun.direction.y, 0.25) * max(_CloudHeight - posWS.y, 0.0);
                        float4 cf = CloudField(WorldUV(sp));
                        float d = CloudDensity(sp, cf.r);
                        cloudShade = 1.0 - 0.6 * d * (1.0 - _ParchmentBlend);
                        rainNow = cf.g;
                    }
                }
                alb *= 1.0 - 0.2 * saturate(rainNow * 2.0) * (1.0 - snowNow);
                // seasonal snow cover (forest canopy still shows through, steep rock sheds snow)
                snowNow *= (1.0 - 0.55 * splat.r) * (1.0 - smoothstep(0.5, 1.0, slope));
                alb = lerp(alb, SRGB(float3(0.92, 0.94, 0.97)), snowNow);

                // ---- light (overcast skies: less sun, a little more sky light)
                shadow *= cloudShade;
                float ndl = saturate(dot(n, sun.direction));
                float3 amb = lerp(SRGB(float3(0.36, 0.33, 0.30)), SRGB(float3(0.60, 0.66, 0.76)), n.y * 0.5 + 0.5) * 0.55;
                amb *= 1.0 + 0.25 * (1.0 - cloudShade);
                float3 col = alb * (sun.color * ndl * shadow + amb);

                // ---- water: ocean below sea level, lakes from the depth map; crisp antialiased shores
                // shorelines come from smooth distance fields (km), with a little sub-km wiggle up close
                float2 shore = SAMPLE_TEXTURE2D(_WorldWater, sampler_WorldWater, uv).rg * 25.5 - 12.8;
                float nearF = saturate(1.0 - viewDist / 220.0);
                float shoreN = ((VNoise(posWS.xz * 6.0) - 0.5) * 0.25 + (VNoise(posWS.xz * 1.7 + 9.0) - 0.5) * 0.35) * nearF;
                float coastKm = shore.x + shoreN, lakeKm = shore.y - shoreN * 0.6;
                float oceanMask = saturate(0.5 - coastKm / max(fwidth(coastKm), 1e-4));
                float lakeMask = saturate(0.5 + lakeKm / max(fwidth(lakeKm), 1e-4));
                float lakeDepth = SAMPLE_TEXTURE2D(_WorldLake, sampler_WorldLake, uv).r * 510.0;
                float waterMask = max(oceanMask, lakeMask);
                // beaches: a thin smooth sand strip along low, gentle shores
                float beach = (1.0 - smoothstep(0.08, 0.45, coastKm)) * (1.0 - smoothstep(4.0, 25.0, h)) * (1.0 - smoothstep(0.03, 0.12, slope));
                col = lerp(col, SRGB(float3(0.84, 0.79, 0.64)) * (sun.color * ndl * shadow + amb), beach * 0.8 * (1.0 - waterMask));
                if (waterMask > 0.001)
                {
                    float depth = lakeMask > oceanMask ? max(lakeDepth, lakeKm * 8.0) : max(max(-h, 0.0), -coastKm * 2.5);
                    float3 body = WaterColor(depth);
                    // see the bottom in very shallow water
                    body = lerp(SRGB(float3(0.62, 0.60, 0.50)), body, saturate(depth / 5.0 + 0.4));
                    // waves: a few smooth directional wave trains (no noise grid, so no square glints)
                    float waveFade = saturate(1.0 - viewDist / 300.0);
                    float2 p2 = posWS.xz;
                    float t = _Time.y;
                    float2 slopeW = 0;
                    slopeW += float2(0.80, 0.60) * cos(dot(p2, float2(0.80, 0.60)) * 7.0  - t * 0.9 + 0.0) * 0.30;
                    slopeW += float2(-0.45, 0.89) * cos(dot(p2, float2(-0.45, 0.89)) * 11.0 - t * 1.2 + 1.7) * 0.22;
                    slopeW += float2(0.97, -0.24) * cos(dot(p2, float2(0.97, -0.24)) * 17.0 - t * 1.6 + 4.1) * 0.15;
                    slopeW += float2(-0.70, -0.71) * cos(dot(p2, float2(-0.70, -0.71)) * 4.0 - t * 0.6 + 2.3) * 0.25;
                    float3 wn = normalize(float3(-slopeW.x * 0.35 * waveFade, 1.0, -slopeW.y * 0.35 * waveFade));
                    float3 H = normalize(sun.direction + V);
                    float spec = pow(saturate(dot(wn, H)), 90.0) * 0.55 * shadow;
                    float fres = 0.02 + 0.98 * pow(1.0 - saturate(dot(wn, V)), 5.0);
                    float3 sky = SRGB(float3(0.62, 0.72, 0.84));
                    float3 wcol = body * (sun.color * (0.55 + 0.45 * saturate(dot(wn, sun.direction))) * shadow * 0.75 + amb * 0.6);
                    wcol = lerp(wcol, sky * 0.8, fres * 0.55) + sun.color * spec;
                    // lake ice in hard winters
                    float ice = lakeMask * saturate((-2.0 - tNow) / 4.0);
                    wcol = lerp(wcol, SRGB(float3(0.82, 0.88, 0.93)) * (sun.color * ndl * shadow + amb), ice);
                    // thin bright surf line at the shore
                    float surf = saturate(1.0 - depth / 1.5) * oceanMask * 0.12 * saturate(1.0 - viewDist / 250.0);
                    wcol += surf;
                    col = lerp(col, wcol, waterMask);
                }

                // ---- aerial perspective
                float haze = 1.0 - exp(-viewDist * _HazeDensity);
                col = lerp(col, SRGB(float3(0.64, 0.72, 0.80)), haze * 0.7);

                // ---- parchment map
                float3 paper = SAMPLE_TEXTURE2D(_WorldParchment, sampler_WorldParchment, uv).rgb;
                col = lerp(col, paper, _ParchmentBlend);

                // ---- realms: each realm's zone of control tinted in its colour (RealmLayer)
                if (_RealmStrength > 0.001)
                {
                    float4 rv = SAMPLE_TEXTURE2D(_RealmTex, sampler_RealmTex, uv);
                    float rrelief = lerp(0.8 + 0.3 * ndl, 1.0, _ParchmentBlend);
                    col = lerp(col, SRGB(rv.rgb) * rrelief, rv.a * _RealmStrength * (1.0 - waterMask));
                }

                // ---- map overlay (temperature, rain, crops …): flat colours, lightly shaded by the relief
                if (_OverlayStrength > 0.001 && _WeatherOn > 0.5)
                {
                    float4 ov = SAMPLE_TEXTURE2D(_WeatherOverlay, sampler_WeatherOverlay, uv);
                    float relief = lerp(0.72 + 0.4 * ndl, 1.0, _ParchmentBlend);
                    col = lerp(col, SRGB(ov.rgb) * relief, ov.a * _OverlayStrength * (1.0 - waterMask));
                }
                return half4(col, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            #include "WorldCommon.hlsl"

            float3 _LightDirection;

            struct TerrainAttributes { float4 positionOS : POSITION; };

            float4 ShadowVert(TerrainAttributes v) : SV_POSITION
            {
                float2 uv; float hM;
                float3 wp = PatchWorld(v.positionOS.xyz, uv, hM);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(wp, float3(0, 1, 0), _LightDirection));
                #if UNITY_REVERSED_Z
                    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return cs;
            }
            half4 ShadowFrag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #include "WorldCommon.hlsl"

            struct TerrainAttributes { float4 positionOS : POSITION; };

            float4 DepthVert(TerrainAttributes v) : SV_POSITION
            {
                float2 uv; float hM;
                return TransformWorldToHClip(PatchWorld(v.positionOS.xyz, uv, hM));
            }
            half4 DepthFrag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
