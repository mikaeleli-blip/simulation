#ifndef SIM_WORLD_COMMON_INCLUDED
#define SIM_WORLD_COMMON_INCLUDED

// World textures and constants are set once as globals by WorldData.BindGlobals / MapCamera.
TEXTURE2D(_WorldHeight);    SAMPLER(sampler_WorldHeight);
TEXTURE2D(_WorldAlbedo);    SAMPLER(sampler_WorldAlbedo);
TEXTURE2D(_WorldParchment); SAMPLER(sampler_WorldParchment);
TEXTURE2D(_WorldSplat);     SAMPLER(sampler_WorldSplat);
TEXTURE2D(_WorldLake);      SAMPLER(sampler_WorldLake);
TEXTURE2D(_WorldWater);     SAMPLER(sampler_WorldWater);
TEXTURE2D(_WorldClimT);     SAMPLER(sampler_WorldClimT);
TEXTURE2D(_WorldClimA);     SAMPLER(sampler_WorldClimA);

float4 _WorldSize;          // width km, height km, 1/width, 1/height
float4 _WorldHeightTexel;   // 1/texW, 1/texH, texW, texH
float4 _WorldHeightRange;   // min metres, max metres
float _HeightScale;         // vertical exaggeration
float _ParchmentBlend;      // 0 terrain .. 1 parchment
float _DayOfYear;           // 0..365
float _PatchQuads;          // quads per patch edge
float _HazeDensity;
float _PixelAngle;          // world size of one screen pixel per km of distance
float _CamDistance;

float2 WorldUV(float2 xz) { return xz * _WorldSize.zw; }

float HeightM(float2 uv, float lod)
{
    float v = SAMPLE_TEXTURE2D_LOD(_WorldHeight, sampler_WorldHeight, uv, lod).r;
    return lerp(_WorldHeightRange.x, _WorldHeightRange.y, v);
}

// rendered surface height in world units (km): sea is flat at 0, lakes are stored as their surface
float DisplayY(float hM) { return max(hM, 0.0) * 0.001 * _HeightScale * (1.0 - _ParchmentBlend); }

// -1 at the coldest point of the year, +1 at the warmest (matches WorldClock.SeasonalFactor)
float SeasonalFactor() { return -cos(6.2831853 * (_DayOfYear - 15.0) / 365.0); }

float3 SRGB(float3 c) { return pow(abs(c), 2.2); }

// --- small procedural noises for close-up detail (domain wrapped to keep float precision)
float Hash21(float2 p)
{
    p = p - 289.0 * floor(p / 289.0);
    float3 p3 = frac(float3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float VNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);
    float a = Hash21(i), b = Hash21(i + float2(1, 0)), c = Hash21(i + float2(0, 1)), d = Hash21(i + float2(1, 1));
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

float Fbm3(float2 p)
{
    return VNoise(p) * 0.55 + VNoise(p * 2.13 + 17.1) * 0.3 + VNoise(p * 4.37 - 5.3) * 0.15;
}

// Patch vertex → displaced world position. posOS.xz in 0..1, posOS.y = skirt flag.
float3 PatchWorld(float3 posOS, out float2 uv, out float hM)
{
    float skirt = posOS.y;
    posOS.y = 0;
    float4x4 m = GetObjectToWorldMatrix();
    float3 wp = mul(m, float4(posOS, 1.0)).xyz;
    float patchKm = m._m00;
    float kmPerTexel = _WorldSize.x * _WorldHeightTexel.x;
    float lod = max(0.0, log2(patchKm / _PatchQuads / kmPerTexel));
    uv = WorldUV(wp.xz);
    hM = HeightM(uv, lod);
    wp.y = DisplayY(hM) - skirt * max(0.3, patchKm * 0.03);
    return wp;
}

#endif
