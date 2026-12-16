namespace WorldGen;

/// <summary>
/// Reads the hand-drawn parchment map: land vs water, ocean vs enclosed lakes, and the inked mountain glyphs.
/// Works in source pixels (the source image may be any size; the world is always 8192 x 4096 km).
/// </summary>
public sealed class SourceMap
{
    public int W, H;
    public bool[] Land;          // true = land (coast outline counts as land)
    public int[] LakeId;         // 0 = not a lake, 1..LakeCount = enclosed water body
    public int LakeCount;
    public int[] LakeArea;       // source pixels per lake (index = id)
    public Grid Glyph;           // 0..1 density of inked mountain symbols (blurred)

    public static SourceMap Load(string path)
    {
        var (rgba, w, h) = PngReader.Read(path);
        var s = new SourceMap { W = w, H = h };
        int n = w * h;
        s.Land = new bool[n];
        var lum = new Grid(w, h);
        for (int i = 0; i < n; i++)
        {
            int r = rgba[i * 4], g = rgba[i * 4 + 1], b = rgba[i * 4 + 2];
            s.Land[i] = r > b + 8;
            lum.D[i] = (r + g + b) / 3f;
        }
        s.FindWaterBodies();
        s.FindGlyphs(lum);
        return s;
    }

    void FindWaterBodies()
    {
        int n = W * H;
        var comp = new int[n];
        var areas = new List<int> { 0 };
        var touches = new List<bool> { false };
        var stack = new Stack<int>();
        int id = 0;
        for (int start = 0; start < n; start++)
        {
            if (Land[start] || comp[start] != 0) continue;
            id++;
            int area = 0; bool border = false;
            comp[start] = id; stack.Push(start);
            while (stack.Count > 0)
            {
                int c = stack.Pop(); area++;
                int x = c % W, y = c / W;
                if (x == 0 || y == 0 || x == W - 1 || y == H - 1) border = true;
                if (x > 0) Visit(c - 1); if (x < W - 1) Visit(c + 1);
                if (y > 0) Visit(c - W); if (y < H - 1) Visit(c + W);
            }
            areas.Add(area); touches.Add(border);
        }
        void Visit(int c) { if (!Land[c] && comp[c] == 0) { comp[c] = id; stack.Push(c); } }

        // ocean = anything touching the map border; everything else is a lake.
        // Lakes are renumbered by size (largest first), capped at 250 (tiny leftovers become land).
        var lakeComps = Enumerable.Range(1, id).Where(c => !touches[c]).OrderByDescending(c => areas[c]).ToList();
        var remap = new int[id + 1];
        int lakeIdx = 0;
        var la = new List<int> { 0 };
        foreach (var c in lakeComps)
        {
            if (lakeIdx >= 250 || areas[c] < 3) { remap[c] = -1; continue; }
            remap[c] = ++lakeIdx; la.Add(areas[c]);
        }
        LakeId = new int[n];
        for (int i = 0; i < n; i++)
        {
            int c = comp[i];
            if (c == 0 || touches[c]) continue;
            if (remap[c] > 0) LakeId[i] = remap[c];
            else Land[i] = true; // too small to keep
        }
        LakeCount = lakeIdx;
        LakeArea = la.ToArray();
        Log.Info($"Source {W}x{H}: {id} water bodies, ocean + {LakeCount} lakes");
    }

    void FindGlyphs(Grid lum)
    {
        int n = W * H;
        // mean brightness of nearby land (ignores water) — glyph strokes are darker than the paper around them
        var landF = new Grid(W, H);
        var lumLand = new Grid(W, H);
        for (int i = 0; i < n; i++) { bool l = Land[i] && LakeId[i] == 0; landF.D[i] = l ? 1 : 0; lumLand.D[i] = l ? lum.D[i] : 0; }
        var mL = lumLand.Blur(15, 1);
        var mF = landF.Blur(15, 1);
        var water = new bool[n];
        for (int i = 0; i < n; i++) water[i] = !Land[i] || LakeId[i] != 0;
        var distW = Edt.DistanceTo(water, W, H);
        var dark = new Grid(W, H);
        for (int i = 0; i < n; i++)
        {
            if (water[i] || distW.D[i] < 6 || mF.D[i] < 0.5f) continue;
            float mean = mL.D[i] / mF.D[i];
            if (mean - lum.D[i] > 28) dark.D[i] = 1;
        }
        // density of dark strokes; paper speckle is sparse, glyph clusters are dense
        var dens = dark.GaussBlur(5f);
        var core = new Grid(W, H);
        for (int i = 0; i < n; i++) core.D[i] = M.Smooth(0.05f, 0.14f, dens.D[i]);
        Glyph = core;
        float sum = 0; foreach (var v in core.D) sum += v;
        Log.Info($"Mountain glyph coverage: {sum / n * 100:F2}% of map");
    }
}
