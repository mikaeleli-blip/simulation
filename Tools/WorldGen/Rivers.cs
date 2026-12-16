using System.Globalization;
using System.Text;

namespace WorldGen;

public sealed class River
{
    public List<float> X = new(), Y = new(), Q = new();   // km (image coords: x east, y south), discharge m³/s
}

/// <summary>Rivers from the macro drainage network, weighted by rainfall runoff.</summary>
public static class Rivers
{
    public const float MinQ = 22f;   // m³/s needed to be drawn as a river

    public static (List<River> rivers, float[] Q) Extract(Grid macro, Drainage d, bool[] outlet, Climate cl, Coast coast)
    {
        int W = macro.W, H = macro.H;
        float km = (float)Cfg.W / W;
        float areaM2 = km * km * 1e6f;
        var w = new float[W * H];
        var arid = new float[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                if (outlet[i]) continue;
                float cx = (x + 0.5f) * km / cl.Km, cy = (y + 0.5f) * km / cl.Km;
                float p = cl.Precip.Bilinear(cx, cy);
                float t = cl.TSea.Bilinear(cx, cy) - 0.0065f * macro.D[i];
                float pet = MathF.Max(150f, 380f + 42f * t);
                // Fu–Budyko: evapotranspiration takes almost everything in dry climates
                float phi = pet / MathF.Max(p, 1f);
                float et = p * (1f + phi - MathF.Pow(1f + MathF.Pow(phi, 2.6f), 1f / 2.6f));
                float runoff = MathF.Max(0f, p - et);                          // mm/yr that reaches streams
                w[i] = runoff / 1000f * areaM2 / 3.156e7f;                     // m³/s
                arid[i] = M.Clamp01(1f - p / pet);
            }
        // accumulate downstream; rivers crossing dry land lose water to seepage and evaporation (like the Nile)
        var Q = (float[])w.Clone();
        for (int k = d.Count - 1; k >= 0; k--)
        {
            int c = d.Order[k]; int r = d.Rcv[c];
            if (r == c) continue;
            float loss = MathF.Exp(-0.0009f * d.Dist[c] * km * arid[c] * arid[c]);
            Q[c] *= loss;
            Q[r] += Q[c];
        }

        // is this 2 km cell a lake? (majority of its 8K pixels)
        int f = Cfg.W / W;
        var lake = new bool[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int s = 0;
                for (int j = 0; j < f; j++) for (int i = 0; i < f; i++) if (coast.Lake[(y * f + j) * Cfg.W + x * f + i] != 0) s++;
                lake[y * W + x] = s * 2 > f * f;
            }

        var bigDonor = new bool[W * H];
        for (int i = 0; i < W * H; i++)
        {
            int r = d.Rcv[i];
            if (r != i && Q[i] >= MinQ) bigDonor[r] = true;
        }
        var visited = new bool[W * H];
        var heads = new List<int>();
        for (int i = 0; i < W * H; i++) if (!outlet[i] && Q[i] >= MinQ && !bigDonor[i]) heads.Add(i);
        // trace the biggest rivers first so main stems stay continuous
        heads.Sort((a, b) => Q[b].CompareTo(Q[a]));
        var rivers = new List<River>();
        foreach (int h0 in heads)
        {
            var cur = new River();
            int c = h0;
            while (true)
            {
                bool inLake = lake[c];
                bool seen = visited[c];
                if (!inLake) Add(cur, c);
                else if (cur.X.Count > 0) { Add(cur, c); Finish(cur); cur = new River(); }
                if (seen) break;
                visited[c] = true;
                int r = d.Rcv[c];
                if (r == c) break;
                if (outlet[r]) { Add(cur, r); break; }
                c = r;
            }
            Finish(cur);
        }
        void Add(River rv, int c) { rv.X.Add((c % W + 0.5f) * km); rv.Y.Add((c / W + 0.5f) * km); rv.Q.Add(Q[c]); }
        void Finish(River rv) { if (rv.X.Count >= 2) rivers.Add(Smooth(rv)); }

        float total = 0; foreach (var r in rivers) for (int i = 1; i < r.X.Count; i++) total += MathF.Sqrt(Sq(r.X[i] - r.X[i - 1]) + Sq(r.Y[i] - r.Y[i - 1]));
        float qmax = 0; foreach (var q in Q) qmax = MathF.Max(qmax, q);
        Log.Info($"Rivers: {rivers.Count} reaches, {total:N0} km total, largest discharge {qmax:N0} m³/s");
        return (rivers, Q);
    }

    static float Sq(float v) => v * v;

    /// <summary>Chaikin corner cutting (endpoints fixed) to turn grid steps into natural curves.</summary>
    static River Smooth(River r)
    {
        for (int pass = 0; pass < 4; pass++)
        {
            var n = new River();
            n.X.Add(r.X[0]); n.Y.Add(r.Y[0]); n.Q.Add(r.Q[0]);
            for (int i = 0; i < r.X.Count - 1; i++)
            {
                n.X.Add(0.75f * r.X[i] + 0.25f * r.X[i + 1]); n.Y.Add(0.75f * r.Y[i] + 0.25f * r.Y[i + 1]); n.Q.Add(r.Q[i]);
                n.X.Add(0.25f * r.X[i] + 0.75f * r.X[i + 1]); n.Y.Add(0.25f * r.Y[i] + 0.75f * r.Y[i + 1]); n.Q.Add(r.Q[i + 1]);
            }
            n.X.Add(r.X[^1]); n.Y.Add(r.Y[^1]); n.Q.Add(r.Q[^1]);
            r = n;
        }
        // drop points closer than 0.4 km to keep files small
        var o = new River();
        for (int i = 0; i < r.X.Count; i++)
        {
            if (o.X.Count > 0 && i < r.X.Count - 1 && MathF.Sqrt(Sq(r.X[i] - o.X[^1]) + Sq(r.Y[i] - o.Y[^1])) < 0.4f) continue;
            o.X.Add(r.X[i]); o.Y.Add(r.Y[i]); o.Q.Add(r.Q[i]);
        }
        return o;
    }

    /// <summary>Move river points from macro space into the warped 8K space; extend mouths to the sea.</summary>
    public static void ToWorld(List<River> rivers, Coast coast)
    {
        Parallel.ForEach(rivers, r =>
        {
            for (int i = 0; i < r.X.Count; i++)
            {
                float px = r.X[i], py = r.Y[i], qx = px, qy = py;
                for (int k = 0; k < 4; k++) { var (wx, wy) = World.Warp(qx, qy); qx = px - wx; qy = py - wy; }
                r.X[i] = qx; r.Y[i] = qy;
            }
            var mn = new Noise(777);
            float along = 0;
            var ox = r.X.ToArray(); var oy = r.Y.ToArray();
            for (int i = 1; i < r.X.Count - 1; i++)
            {
                along += MathF.Sqrt(Sq(ox[i] - ox[i - 1]) + Sq(oy[i] - oy[i - 1]));
                float tx = ox[i + 1] - ox[i - 1], ty = oy[i + 1] - oy[i - 1];
                float tl = MathF.Sqrt(tx * tx + ty * ty) + 1e-6f;
                float amp = 0.25f + 0.9f * M.Smooth(30f, 3000f, r.Q[i]);
                float off = amp * mn.Fbm(along / 7f + ox[0] * 0.37f, oy[0] * 0.21f, 2);
                // keep the ends fixed so confluences and mouths still join
                float endFade = M.Smooth(0f, 3f, along) * M.Smooth(0f, 3f, (r.X.Count - 1 - i) * 0.5f);
                r.X[i] = ox[i] - ty / tl * off * endFade;
                r.Y[i] = oy[i] + tx / tl * off * endFade;
            }
            int n = r.X.Count;
            // a mouth that stops just short of the sea gets a short final reach to the shore
            if (n >= 2 && coast.Sdf.Bilinear(r.X[n - 1], r.Y[n - 1]) > 0 && coast.Sdf.Bilinear(r.X[n - 1], r.Y[n - 1]) < 6f)
            {
                float dx = r.X[n - 1] - r.X[n - 2], dy = r.Y[n - 1] - r.Y[n - 2];
                float l = MathF.Sqrt(dx * dx + dy * dy);
                if (l > 1e-3f)
                {
                    dx /= l; dy /= l;
                    float x = r.X[n - 1], y = r.Y[n - 1], q = r.Q[n - 1];
                    for (int s = 0; s < 16; s++)
                    {
                        x += dx * 0.5f; y += dy * 0.5f;
                        if (x < 0 || y < 0 || x >= Cfg.W || y >= Cfg.H) break;
                        if (coast.Sdf.Bilinear(x, y) < -0.3f) { r.X.Add(x); r.Y.Add(y); r.Q.Add(q); break; }
                    }
                }
            }
        });
        int before = rivers.Count;
        var pieces = new System.Collections.Concurrent.ConcurrentBag<River>();
        Parallel.ForEach(rivers, r => { foreach (var p in SplitToLand(r, coast)) if (p.X.Count >= 2 && Length(p) >= 3f) pieces.Add(p); });
        rivers.Clear();
        rivers.AddRange(pieces.OrderByDescending(p => p.Q.Count > 0 ? p.Q[^1] : 0f));
        Log.Info($"Rivers clipped to the shore: {before} reaches → {rivers.Count} land stretches");
    }

    static float Length(River r)
    {
        float l = 0;
        for (int i = 1; i < r.X.Count; i++) l += MathF.Sqrt(Sq(r.X[i] - r.X[i - 1]) + Sq(r.Y[i] - r.Y[i - 1]));
        return l;
    }

    static bool Wet(Coast c, float x, float y)
    {
        if (c.Sdf.Bilinear(x, y) < 0) return true;
        int ix = Math.Clamp((int)x, 0, Cfg.W - 1), iy = Math.Clamp((int)y, 0, Cfg.H - 1);
        return c.Lake[iy * Cfg.W + ix] != 0;
    }

    /// <summary>
    /// Split a river into its stretches over land. Each stretch that meets water ends (or starts) exactly on the
    /// shoreline, so no ribbon is ever drawn out over a lake or the sea.
    /// </summary>
    static List<River> SplitToLand(River r, Coast c)
    {
        var res = new List<River>();
        int n = r.X.Count;
        var wet = new bool[n];
        for (int i = 0; i < n; i++) wet[i] = Wet(c, r.X[i], r.Y[i]);
        int k = 0;
        while (k < n)
        {
            while (k < n && wet[k]) k++;
            if (k >= n) break;
            int s0 = k;
            while (k < n && !wet[k]) k++;
            int e = k;                       // first wet index after the run (or n)
            var p = new River();
            if (s0 > 0)
            {
                var (px, py) = Shore(c, r.X[s0], r.Y[s0], r.X[s0 - 1], r.Y[s0 - 1]);
                p.X.Add(px); p.Y.Add(py); p.Q.Add(r.Q[s0]);
            }
            for (int i = s0; i < e; i++) { p.X.Add(r.X[i]); p.Y.Add(r.Y[i]); p.Q.Add(r.Q[i]); }
            if (e < n)
            {
                var (px, py) = Shore(c, r.X[e - 1], r.Y[e - 1], r.X[e], r.Y[e]);
                p.X.Add(px); p.Y.Add(py); p.Q.Add(r.Q[e - 1]);
            }
            res.Add(p);
        }
        return res;
    }

    /// <summary>Point on the segment land→water where the shore is crossed (bisection).</summary>
    static (float, float) Shore(Coast c, float lx, float ly, float wx, float wy)
    {
        float a = 0, b = 1;
        for (int k = 0; k < 16; k++)
        {
            float m = 0.5f * (a + b);
            if (Wet(c, lx + (wx - lx) * m, ly + (wy - ly) * m)) b = m; else a = m;
        }
        float t = 0.5f * (a + b) + 0.02f;   // a hair past the shore so the ribbon meets the water
        return (lx + (wx - lx) * t, ly + (wy - ly) * t);
    }

    /// <summary>River width in metres from discharge (hydraulic geometry).</summary>
    public static float WidthM(float q) => 4.2f * MathF.Sqrt(q);

    /// <summary>Carve channels + floodplains into the 8K height so rivers sit in their valleys; returns river coverage (0..1).</summary>
    public static Grid Carve(Grid h8, List<River> rivers, byte[] lake8)
    {
        int W = h8.W, H = h8.H;
        var cover = new Grid(W, H);
        var orig = h8.Clone();
        foreach (var r in rivers)
        {
            // walk downstream in 0.35 km steps; bed never rises downstream
            float bed = float.MaxValue;
            for (int i = 0; i < r.X.Count - 1; i++)
            {
                float x0 = r.X[i], y0 = r.Y[i], x1 = r.X[i + 1], y1 = r.Y[i + 1];
                float len = MathF.Sqrt(Sq(x1 - x0) + Sq(y1 - y0));
                int steps = Math.Max(1, (int)(len / 0.35f));
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps;
                    float x = x0 + (x1 - x0) * t, y = y0 + (y1 - y0) * t;
                    float q = r.Q[i] + (r.Q[i + 1] - r.Q[i]) * t;
                    float g = orig.Bilinear(x, y);
                    if (g < bed) bed = g;
                    float wkm = WidthM(q) / 1000f;
                    float depth = 2f + 0.9f * MathF.Sqrt(q) / 6f;
                    float target = MathF.Max(0.3f, bed - depth);
                    float rin = 0.45f + wkm * 0.5f;                     // channel
                    float rout = rin + 1.2f + 0.05f * MathF.Sqrt(q);     // floodplain
                    int xa = (int)MathF.Floor(x - rout), xb = (int)MathF.Ceiling(x + rout);
                    int ya = (int)MathF.Floor(y - rout), yb = (int)MathF.Ceiling(y + rout);
                    float vis = MathF.Max(wkm * 0.5f, 0.18f + 0.0015f * MathF.Sqrt(q) * 10f);   // drawn half-width (km)
                    for (int py = Math.Max(0, ya); py <= Math.Min(H - 1, yb); py++)
                        for (int px = Math.Max(0, xa); px <= Math.Min(W - 1, xb); px++)
                        {
                            int k = py * W + px;
                            if (lake8[k] != 0) continue;
                            float dx = px + 0.5f - x, dy = py + 0.5f - y;
                            float dist = MathF.Sqrt(dx * dx + dy * dy);
                            if (dist > rout) continue;
                            float tt = M.Smooth(rin * 0.4f, rout, dist);
                            float nh = target + (h8.D[k] - target) * tt;
                            if (nh < h8.D[k] && h8.D[k] > 0) h8.D[k] = MathF.Max(0.3f, nh);
                            float cv = M.Clamp01(vis + 0.5f - dist);           // ~1 px antialiased line
                            cv *= M.Clamp01(vis * 2f + 0.15f);
                            if (cv > cover.D[k]) cover.D[k] = cv;
                        }
                }
            }
        }
        return cover;
    }

    public static void WriteJson(string path, List<River> rivers)
    {
        var sb = new StringBuilder();
        var ci = CultureInfo.InvariantCulture;
        sb.Append("{\"units\":\"km, x east, z north; q = discharge m3/s\",\"rivers\":[\n");
        for (int r = 0; r < rivers.Count; r++)
        {
            var rv = rivers[r];
            sb.Append("{\"p\":[");
            for (int i = 0; i < rv.X.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(rv.X[i].ToString("F2", ci)).Append(',').Append((Cfg.H - rv.Y[i]).ToString("F2", ci));
            }
            sb.Append("],\"q\":[");
            for (int i = 0; i < rv.Q.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(rv.Q[i].ToString("F0", ci));
            }
            sb.Append("]}");
            if (r < rivers.Count - 1) sb.Append(",\n");
        }
        sb.Append("\n]}\n");
        File.WriteAllText(path, sb.ToString());
    }
}
