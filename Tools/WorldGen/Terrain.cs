namespace WorldGen;

/// <summary>Array-backed binary min-heap of (key, value).</summary>
public sealed class MinHeap
{
    float[] k; int[] v; int n;
    public MinHeap(int cap) { k = new float[cap]; v = new int[cap]; }
    public int Count => n;
    public void Clear() => n = 0;
    public void Push(float key, int val)
    {
        if (n == k.Length) { Array.Resize(ref k, n * 2); Array.Resize(ref v, n * 2); }
        int i = n++;
        while (i > 0)
        {
            int p = (i - 1) >> 1;
            if (k[p] <= key) break;
            k[i] = k[p]; v[i] = v[p]; i = p;
        }
        k[i] = key; v[i] = val;
    }
    public (float key, int val) Pop()
    {
        float rk = k[0]; int rv = v[0];
        n--;
        if (n > 0)
        {
            float lk = k[n]; int lv = v[n];
            int i = 0;
            while (true)
            {
                int c = 2 * i + 1;
                if (c >= n) break;
                if (c + 1 < n && k[c + 1] < k[c]) c++;
                if (k[c] >= lk) break;
                k[i] = k[c]; v[i] = v[c]; i = c;
            }
            k[i] = lk; v[i] = lv;
        }
        return (rk, rv);
    }
}

/// <summary>
/// Drainage network on a grid: every land cell gets a receiver (downstream neighbour) such that all water reaches
/// an outlet (ocean or map edge). Depressions are routed through (priority flood), so the result is pit-free.
/// </summary>
public sealed class Drainage
{
    public int W, H;
    public int[] Rcv;      // receiver index (self for outlets)
    public int[] Order;    // land cells, outlet-first (downstream before upstream)
    public int Count;
    public float[] Dist;   // distance to receiver in cells (1 or sqrt2)

    static readonly int[] DX = { -1, 0, 1, -1, 1, -1, 0, 1 };
    static readonly int[] DY = { -1, -1, -1, 0, 0, 1, 1, 1 };

    public static Drainage Build(float[] h, bool[] outlet, int W, int H, MinHeap heap = null, float[] jitter = null)
    {
        int n = W * H;
        var d = new Drainage { W = W, H = H, Rcv = new int[n], Order = new int[n], Dist = new float[n] };
        var visited = new bool[n];
        heap ??= new MinHeap(1 << 20);
        heap.Clear();
        for (int i = 0; i < n; i++)
        {
            if (!outlet[i]) continue;
            visited[i] = true; d.Rcv[i] = i; d.Dist[i] = 1;
            // only outlets that touch a non-outlet cell need to seed the flood
            int x = i % W, y = i / W;
            bool edge = false;
            for (int k = 0; k < 8 && !edge; k++)
            {
                int nx = x + DX[k], ny = y + DY[k];
                if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
                if (!outlet[ny * W + nx]) edge = true;
            }
            if (edge) heap.Push(h[i], i);
        }
        int cnt = 0;
        const float eps = 1e-4f;
        while (heap.Count > 0)
        {
            var (key, c) = heap.Pop();
            if (!outlet[c]) d.Order[cnt++] = c;
            int x = c % W, y = c / W;
            for (int k = 0; k < 8; k++)
            {
                int nx = x + DX[k], ny = y + DY[k];
                if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
                int nb = ny * W + nx;
                if (visited[nb]) continue;
                visited[nb] = true;
                d.Rcv[nb] = c;
                d.Dist[nb] = (DX[k] != 0 && DY[k] != 0) ? 1.41421356f : 1f;
                heap.Push(MathF.Max(h[nb] + (jitter != null ? jitter[nb] : 0f), key + eps), nb);
            }
        }
        // unreachable land (should not happen) drains to itself
        for (int i = 0; i < n; i++) if (!visited[i]) { d.Rcv[i] = i; d.Dist[i] = 1; }
        d.Count = cnt;
        return d;
    }

    /// <summary>Upstream-accumulated sum of w (e.g. cell area × rainfall).</summary>
    public float[] Accumulate(float[] w)
    {
        var a = (float[])w.Clone();
        for (int i = Count - 1; i >= 0; i--)
        {
            int c = Order[i]; int r = Rcv[c];
            if (r != c) a[r] += a[c];
        }
        return a;
    }
}

public static class StreamPower
{
    /// <summary>
    /// Implicit stream-power (detachment-limited) erosion with tectonic uplift, iterated to steady state.
    /// h, U, K live on the same grid; outlets keep their height. cellKm is the cell size.
    /// </summary>
    public static Drainage Solve(Grid h, Grid U, Grid K, bool[] outlet, float cellKm, int iters, float m, float dt, float talus, float jitterM = 4f)
    {
        int n = h.W * h.H;
        var heap = new MinHeap(1 << 20);
        var w = new float[n];
        float cellArea = cellKm * cellKm;
        for (int i = 0; i < n; i++) w[i] = outlet[i] ? 0 : cellArea;
        Drainage d = null;
        var jit = new float[n];
        var rng = new Random(1234);
        for (int it = 0; it < iters; it++)
        {
            // random jitter breaks up D8 grid artefacts on flat ground (re-rolled every iteration, off on the last)
            bool last = it == iters - 1;
            for (int i = 0; i < n; i++) jit[i] = last ? 0f : (float)rng.NextDouble() * jitterM;
            d = Drainage.Build(h.D, outlet, h.W, h.H, heap, jit);
            var A = d.Accumulate(w);
            for (int i = 0; i < d.Count; i++)
            {
                int c = d.Order[i]; int r = d.Rcv[c];
                if (r == c) continue;
                float dist = d.Dist[c] * cellKm;
                float F = K.D[c] * dt * MathF.Pow(A[c], m) / dist;
                float hn = (h.D[c] + dt * U.D[c] + F * h.D[r]) / (1f + F);
                // thermal limit: no slope steeper than talus (height units per km)
                float lim = h.D[r] + talus * dist;
                h.D[c] = hn > lim ? lim : hn;
            }
        }
        return d;
    }
}
