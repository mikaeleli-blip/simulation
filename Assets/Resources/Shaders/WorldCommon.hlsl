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

// ---------------------------------------------------------------- weather (set by WeatherSystem)
// _WeatherOn stays 0 until the weather model has warmed up; shaders then fall back to the average climate.
TEXTURE2D(_WeatherState);   SAMPLER(sampler_WeatherState);    // snow cover, soil water, thirst, land  (16 km)
TEXTURE2D(_WeatherElev);    SAMPLER(sampler_WeatherElev);     // average land height of each 16 km cell, metres
TEXTURE2D(_WeatherOverlay); SAMPLER(sampler_WeatherOverlay);  // map overlay colours (sRGB) + alpha
TEXTURE2D(_WeatherCloudA);  SAMPLER(sampler_WeatherCloudA);   // cloud cover, rain, snowiness (32 km), two moments
TEXTURE2D(_WeatherCloudB);
float _WeatherOn;
float _WeatherCloudLerp;
float _OverlayStrength;
// ---------------------------------------------------------------- realms (set by RealmLayer): zones of control, 4 km
TEXTURE2D(_RealmTex);       SAMPLER(sampler_RealmTex);        // top realm colour (sRGB) + alpha
float _RealmStrength;
float _CloudLayer;          // 0..1 visibility of the cloud sheet
float _CloudShadows;        // 0/1
float _CloudHeight;         // display height of the cloud sheet (km)
float4 _CloudDrift;         // noise-space x shifts: westerlies, trade winds, and slower copies of both
float4 _WorldLat;           // latitude at the south and north edges

float4 CloudField(float2 uv)
{
    float4 a = SAMPLE_TEXTURE2D_LOD(_WeatherCloudA, sampler_WeatherCloudA, uv, 0);
    float4 b = SAMPLE_TEXTURE2D_LOD(_WeatherCloudB, sampler_WeatherCloudA, uv, 0);
    return lerp(a, b, _WeatherCloudLerp);
}

// value-noise fbm whose octaves are exact powers of two, so it repeats every 289 units (the drift wraps there)
float CloudNoise(float2 p)
{
    return (VNoise(p) * 0.5 + VNoise(p * 2.0 + 17.0) * 0.25 + VNoise(p * 4.0 + 53.0) * 0.125 + VNoise(p * 8.0 + 101.0) * 0.0625) / 0.9375;
}

float DriftNoise(float2 p, float drift, float drift2)
{
    float2 p1 = p + float2(drift, 0.0);
    float2 p2 = p + float2(drift2 + 41.0, 13.0);
    float warp = VNoise(p1 * 2.0 + 7.0) - 0.5;
    return 0.6 * CloudNoise(p1 + warp * 0.35) + 0.4 * CloudNoise(p2);
}

// cloud density 0..1 at a place, given the smooth weather cover there: the detail drifts with the winds
// (westerlies north of ~37°N, trade winds south of it) and the cover decides how much of it is cloud
float CloudDensity(float2 xz, float cover)
{
    if (cover < 0.01) return 0.0;
    float lat = lerp(_WorldLat.x, _WorldLat.y, xz.y * _WorldSize.w);
    float w = smoothstep(34.0, 40.0, lat);
    float2 p = xz / 90.0;
    float n;
    if (w > 0.999) n = DriftNoise(p, _CloudDrift.x, _CloudDrift.z);
    else if (w < 0.001) n = DriftNoise(p, _CloudDrift.y, _CloudDrift.w);
    else n = lerp(DriftNoise(p, _CloudDrift.y, _CloudDrift.w), DriftNoise(p, _CloudDrift.x, _CloudDrift.z), w);
    float thr = lerp(0.74, 0.34, cover);
    return smoothstep(thr, thr + 0.09, n) * saturate(cover * 5.0);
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
