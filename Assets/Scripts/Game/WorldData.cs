using System;
using System.IO;
using UnityEngine;

namespace Simulation.Map
{
    [Serializable] class HeightmapInfo { public int width = 8192, height = 4096, bands = 4; public float minMetres = -6000, maxMetres = 7000; public string rowOrder; }
    [Serializable] class ClimateInfo { public int width = 1024, height = 512; }
    [Serializable] class WorldInfo
    {
        public int widthKm = 8192, heightKm = 4096;
        public HeightmapInfo heightmap = new HeightmapInfo();
        public float latitudeNorth = 67, latitudeSouth = 30;
        public int seed;
        public ClimateInfo climateGrid = new ClimateInfo();
        public float[] lakes;
    }
    [Serializable] class RiverJson { public float[] p; public float[] q; }
    [Serializable] class RiverFile { public string units; public RiverJson[] rivers; }

    public sealed class River
    {
        public Vector2[] Points;   // km, x east, y = z north
        public float[] Discharge;  // m³/s
    }

    /// <summary>
    /// The baked world: 8192 × 4096 km, 1 km per heightmap texel. World units in Unity are kilometres
    /// (x east, z north, y up). Loads the generator output from StreamingAssets/World and Resources/World.
    /// </summary>
    public sealed class WorldData
    {
        public static WorldData Current { get; private set; }

        public int Width, Height;                 // km (== heightmap texels)
        public float MinH, MaxH;                  // metres encoded by the 16-bit heightmap
        public float LatNorth, LatSouth;
        public ushort[] Heights;                  // rows south-first
        public byte[] LakeDepth;                  // 2 m units, rows south-first, 8K
        public float[] TSea, TAmp, Precip;        // 1024 × 512, rows south-first
        public float[] Ocean, Monsoon, PCos, PSin;// maritime influence, monsoon share, rainy season vector (1024 × 512)
        public float[] StormCalibration;          // 12 × 256 × 128 long-term storm statistics (weather_sbar.f32)
        public int ClimW = 1024, ClimH = 512;
        public byte[] Biomes;                     // 4096 × 2048, rows south-first
        public int BiomeW = 4096, BiomeH = 2048;
        public River[] Rivers = Array.Empty<River>();
        public Texture2D HeightTex, ClimTSeaTex, ClimTAmpTex, Albedo, Parchment, Splat, Lake, Water;

        public float MaxDisplayKm(float heightScale) => MaxH * 0.001f * heightScale;

        static string Dir => Path.Combine(Application.streamingAssetsPath, "World");

        public static WorldData Load()
        {
            var t0 = Time.realtimeSinceStartup;
            var w = new WorldData();
            string infoPath = Path.Combine(Dir, "world.json");
            if (!File.Exists(infoPath)) throw new FileNotFoundException("World data missing. Expected " + infoPath);
            var info = JsonUtility.FromJson<WorldInfo>(File.ReadAllText(infoPath));
            w.Width = info.heightmap.width; w.Height = info.heightmap.height;
            w.MinH = info.heightmap.minMetres; w.MaxH = info.heightmap.maxMetres;
            w.LatNorth = info.latitudeNorth; w.LatSouth = info.latitudeSouth;
            if (info.climateGrid != null) { w.ClimW = info.climateGrid.width; w.ClimH = info.climateGrid.height; }

            // ---- heightmap bands
            w.Heights = new ushort[w.Width * w.Height];
            int bandRows = w.Height / Math.Max(1, info.heightmap.bands);
            for (int b = 0; b < info.heightmap.bands; b++)
            {
                var bytes = File.ReadAllBytes(Path.Combine(Dir, $"height_{b}.r16"));
                Buffer.BlockCopy(bytes, 0, w.Heights, b * bandRows * w.Width * 2, bytes.Length);
            }
            w.HeightTex = BuildHeightTexture(w.Heights, w.Width, w.Height);

            // ---- climate grids (for seasons and the inspector)
            w.TSea = ReadFloats("climate_tsea.f32", w.ClimW * w.ClimH);
            w.TAmp = ReadFloats("climate_tamp.f32", w.ClimW * w.ClimH);
            w.Precip = ReadFloats("climate_precip.f32", w.ClimW * w.ClimH);
            w.Ocean = ReadFloats("climate_ocean.f32", w.ClimW * w.ClimH);
            w.Monsoon = ReadFloats("climate_monsoon.f32", w.ClimW * w.ClimH);
            w.PCos = ReadFloats("climate_pcos.f32", w.ClimW * w.ClimH);
            w.PSin = ReadFloats("climate_psin.f32", w.ClimW * w.ClimH);
            if (File.Exists(Path.Combine(Dir, "weather_sbar.f32"))) w.StormCalibration = ReadFloats("weather_sbar.f32", 12 * 256 * 128);
            w.ClimTSeaTex = FloatTexture(w.TSea, w.ClimW, w.ClimH, "ClimateTSea");
            w.ClimTAmpTex = FloatTexture(w.TAmp, w.ClimW, w.ClimH, "ClimateTAmp");

            string biomePath = Path.Combine(Dir, "biome.u8");
            if (File.Exists(biomePath)) w.Biomes = File.ReadAllBytes(biomePath);

            // ---- imported textures
            w.Albedo = Resources.Load<Texture2D>("World/albedo");
            w.Parchment = Resources.Load<Texture2D>("World/parchment");
            w.Splat = Resources.Load<Texture2D>("World/splat");
            w.Lake = Resources.Load<Texture2D>("World/lakedepth");
            w.Water = Resources.Load<Texture2D>("World/water");
            if (w.Albedo == null || w.Parchment == null || w.Splat == null || w.Lake == null || w.Water == null)
                Debug.LogError("[World] Missing textures in Assets/Resources/World (albedo, parchment, splat, lakedepth, water).");
            w.LakeDepth = ReadLake(w.Lake, w.Width, w.Height);

            // ---- rivers
            string riverPath = Path.Combine(Dir, "rivers.json");
            if (File.Exists(riverPath))
            {
                var rf = JsonUtility.FromJson<RiverFile>(File.ReadAllText(riverPath));
                if (rf?.rivers != null)
                {
                    w.Rivers = new River[rf.rivers.Length];
                    for (int i = 0; i < rf.rivers.Length; i++)
                    {
                        var r = rf.rivers[i];
                        int n = r.p.Length / 2;
                        var pts = new Vector2[n];
                        for (int k = 0; k < n; k++) pts[k] = new Vector2(r.p[k * 2], r.p[k * 2 + 1]);
                        w.Rivers[i] = new River { Points = pts, Discharge = r.q };
                    }
                }
            }
            Current = w;
            Debug.Log($"[World] Loaded {w.Width}×{w.Height} km world, {w.Rivers.Length} rivers, in {Time.realtimeSinceStartup - t0:0.0} s");
            return w;
        }

        static float[] ReadFloats(string name, int count)
        {
            var path = Path.Combine(Dir, name);
            var f = new float[count];
            if (!File.Exists(path)) { Debug.LogWarning("[World] missing " + name); return f; }
            var bytes = File.ReadAllBytes(path);
            Buffer.BlockCopy(bytes, 0, f, 0, Math.Min(bytes.Length, count * 4));
            return f;
        }

        static Texture2D FloatTexture(float[] data, int w, int h, string name)
        {
            var t = new Texture2D(w, h, TextureFormat.RFloat, false, true) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            t.SetPixelData(data, 0);
            t.Apply(false, true);
            return t;
        }

        /// <summary>16-bit height texture with a hand-built (box-filtered) mip chain for distant patches.</summary>
        static Texture2D BuildHeightTexture(ushort[] h, int w, int hh)
        {
            var tex = new Texture2D(w, hh, TextureFormat.R16, true, true)
            { name = "WorldHeight", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 0 };
            tex.SetPixelData(h, 0);
            var cur = h; int cw = w, ch = hh;
            for (int m = 1; m < tex.mipmapCount; m++)
            {
                int nw = Math.Max(1, cw / 2), nh = Math.Max(1, ch / 2);
                var next = new ushort[nw * nh];
                for (int y = 0; y < nh; y++)
                {
                    int y0 = Math.Min(y * 2, ch - 1), y1 = Math.Min(y * 2 + 1, ch - 1);
                    for (int x = 0; x < nw; x++)
                    {
                        int x0 = Math.Min(x * 2, cw - 1), x1 = Math.Min(x * 2 + 1, cw - 1);
                        next[y * nw + x] = (ushort)((cur[y0 * cw + x0] + cur[y0 * cw + x1] + cur[y1 * cw + x0] + cur[y1 * cw + x1] + 2) >> 2);
                    }
                }
                tex.SetPixelData(next, m);
                cur = next; cw = nw; ch = nh;
            }
            tex.Apply(false, true);
            return tex;
        }

        static byte[] ReadLake(Texture2D t, int w, int h)
        {
            if (t == null) return new byte[w * h];
            try
            {
                if (t.width == w && t.height == h && (t.format == TextureFormat.R8 || t.format == TextureFormat.Alpha8))
                    return t.GetPixelData<byte>(0).ToArray();
                var px = t.GetPixels32(0);
                var outB = new byte[w * h];
                if (t.width == w && t.height == h)
                    for (int i = 0; i < outB.Length; i++) outB[i] = Math.Max(px[i].r, px[i].a == 255 ? (byte)0 : px[i].a);
                return outB;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[World] lake texture not readable (" + e.Message + "); lakes will not show in the inspector.");
                return new byte[w * h];
            }
        }

        /// <summary>Push every world texture and constant to shaders as globals.</summary>
        public void BindGlobals()
        {
            Shader.SetGlobalTexture("_WorldHeight", HeightTex);
            Shader.SetGlobalTexture("_WorldAlbedo", Albedo);
            Shader.SetGlobalTexture("_WorldParchment", Parchment);
            Shader.SetGlobalTexture("_WorldSplat", Splat);
            Shader.SetGlobalTexture("_WorldLake", Lake);
            Shader.SetGlobalTexture("_WorldWater", Water);
            Shader.SetGlobalTexture("_WorldClimT", ClimTSeaTex);
            Shader.SetGlobalTexture("_WorldClimA", ClimTAmpTex);
            Shader.SetGlobalVector("_WorldSize", new Vector4(Width, Height, 1f / Width, 1f / Height));
            Shader.SetGlobalVector("_WorldHeightTexel", new Vector4(1f / Width, 1f / Height, Width, Height));
            Shader.SetGlobalVector("_WorldHeightRange", new Vector4(MinH, MaxH, 0, 0));
        }

        // ================================================================ queries (x east, z north, km)

        public float HeightAt(float x, float z)
        {
            float px = x - 0.5f, pz = z - 0.5f;
            int x0 = Mathf.FloorToInt(px), z0 = Mathf.FloorToInt(pz);
            float fx = px - x0, fz = pz - z0;
            float a = Raw(x0, z0), b = Raw(x0 + 1, z0), c = Raw(x0, z0 + 1), d = Raw(x0 + 1, z0 + 1);
            float v = Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fz);
            return MinH + v / 65535f * (MaxH - MinH);
        }

        float Raw(int x, int z)
        {
            x = Mathf.Clamp(x, 0, Width - 1); z = Mathf.Clamp(z, 0, Height - 1);
            return Heights[z * Width + x];
        }

        public float LakeDepthAt(float x, float z)
        {
            int ix = Mathf.Clamp((int)x, 0, Width - 1), iz = Mathf.Clamp((int)z, 0, Height - 1);
            return LakeDepth[iz * Width + ix] * 2f;
        }

        public bool IsWater(float x, float z) => HeightAt(x, z) < 0f || LakeDepthAt(x, z) > 0.5f;

        public bool InBounds(float x, float z) => x >= 0 && z >= 0 && x < Width && z < Height;

        public Biome BiomeAt(float x, float z)
        {
            if (Biomes == null) return IsWater(x, z) ? Biome.Ocean : Biome.Grassland;
            int bx = Mathf.Clamp((int)(x / Width * BiomeW), 0, BiomeW - 1);
            int bz = Mathf.Clamp((int)(z / Height * BiomeH), 0, BiomeH - 1);
            return (Biome)Biomes[bz * BiomeW + bx];
        }

        float Clim(float[] g, float x, float z)
        {
            float px = x / Width * ClimW - 0.5f, pz = z / Height * ClimH - 0.5f;
            int x0 = Mathf.Clamp(Mathf.FloorToInt(px), 0, ClimW - 1), z0 = Mathf.Clamp(Mathf.FloorToInt(pz), 0, ClimH - 1);
            int x1 = Mathf.Min(x0 + 1, ClimW - 1), z1 = Mathf.Min(z0 + 1, ClimH - 1);
            float fx = Mathf.Clamp01(px - x0), fz = Mathf.Clamp01(pz - z0);
            return Mathf.Lerp(Mathf.Lerp(g[z0 * ClimW + x0], g[z0 * ClimW + x1], fx), Mathf.Lerp(g[z1 * ClimW + x0], g[z1 * ClimW + x1], fx), fz);
        }

        public float MeanTemperatureAt(float x, float z) => Clim(TSea, x, z) - 0.0065f * Mathf.Max(0f, HeightAt(x, z));
        public float SeasonalRangeAt(float x, float z) => Clim(TAmp, x, z);
        public float PrecipitationAt(float x, float z) => Clim(Precip, x, z);
        public float TemperatureNow(float x, float z, float dayOfYear) =>
            MeanTemperatureAt(x, z) + SeasonalRangeAt(x, z) * WorldClock.SeasonalFactor(dayOfYear);

        public float LatitudeAt(float z) => Mathf.Lerp(LatSouth, LatNorth, z / Height);

        /// <summary>Terrain slope (rise / run) from the heightmap.</summary>
        public float SlopeAt(float x, float z)
        {
            float dx = (Mathf.Max(0, HeightAt(x + 1, z)) - Mathf.Max(0, HeightAt(x - 1, z))) / 2000f;
            float dz = (Mathf.Max(0, HeightAt(x, z + 1)) - Mathf.Max(0, HeightAt(x, z - 1))) / 2000f;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Height of the rendered surface in world units (km), matching the terrain shader.</summary>
        public float DisplayY(float x, float z) =>
            Mathf.Max(0f, HeightAt(x, z)) * 0.001f * MapView.HeightScale * (1f - MapView.Parchment);

        /// <summary>March a ray against the displayed terrain. Returns false if it never hits.</summary>
        public bool Raycast(Ray ray, out Vector3 hit, float maxDistance = 30000f)
        {
            hit = default;
            float t = 0f;
            Vector3 o = ray.origin, d = ray.direction;
            float top = MaxDisplayKm(MapView.HeightScale) + 1f;
            // jump to the top of the terrain slab
            if (o.y > top)
            {
                if (d.y >= 0) return false;
                t = (o.y - top) / -d.y;
            }
            float prevT = t;
            for (int i = 0; i < 6000 && t < maxDistance; i++)
            {
                Vector3 p = o + d * t;
                float gap = p.y - DisplayY(p.x, p.z);
                if (gap <= 0f)
                {
                    float a = prevT, b = t;
                    for (int k = 0; k < 24; k++)
                    {
                        float m = 0.5f * (a + b);
                        Vector3 q = o + d * m;
                        if (q.y - DisplayY(q.x, q.z) > 0) a = m; else b = m;
                    }
                    hit = o + d * b;
                    return true;
                }
                if (p.y < -1f) break;
                prevT = t;
                t += Mathf.Max(0.02f + t * 0.0005f, gap * 0.45f);
            }
            // fall back to the sea-level plane
            if (d.y < 0)
            {
                float tp = -o.y / d.y;
                hit = o + d * tp;
                return true;
            }
            return false;
        }
    }

    /// <summary>View settings shared by the renderer, camera and queries.</summary>
    public static class MapView
    {
        /// <summary>Vertical exaggeration of the 3D terrain (1 = true scale).</summary>
        public static float HeightScale = 4f;
        /// <summary>0 = realistic terrain, 1 = flat parchment map.</summary>
        public static float Parchment;
    }
}
