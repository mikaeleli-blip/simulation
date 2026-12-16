using System.IO.Compression;

namespace WorldGen;

/// <summary>Minimal PNG decoder: 8-bit gray/gray+alpha/RGB/RGBA/palette, non-interlaced. Returns RGBA, rows top-down.</summary>
public static class PngReader
{
    public static (byte[] rgba, int w, int h) Read(string path)
    {
        var data = File.ReadAllBytes(path);
        int p = 8;
        int w = 0, h = 0, depth = 0, ctype = 0, interlace = 0;
        byte[] palette = null, trns = null;
        using var idat = new MemoryStream();
        while (p < data.Length)
        {
            int len = (data[p] << 24) | (data[p + 1] << 16) | (data[p + 2] << 8) | data[p + 3];
            string type = System.Text.Encoding.ASCII.GetString(data, p + 4, 4);
            int o = p + 8;
            switch (type)
            {
                case "IHDR":
                    w = (data[o] << 24) | (data[o + 1] << 16) | (data[o + 2] << 8) | data[o + 3];
                    h = (data[o + 4] << 24) | (data[o + 5] << 16) | (data[o + 6] << 8) | data[o + 7];
                    depth = data[o + 8]; ctype = data[o + 9]; interlace = data[o + 12];
                    break;
                case "PLTE": palette = data[o..(o + len)]; break;
                case "tRNS": trns = data[o..(o + len)]; break;
                case "IDAT": idat.Write(data, o, len); break;
            }
            p += 12 + len;
            if (type == "IEND") break;
        }
        if (depth != 8 || interlace != 0) throw new NotSupportedException($"PNG depth {depth} interlace {interlace} not supported");
        int ch = ctype switch { 0 => 1, 2 => 3, 3 => 1, 4 => 2, 6 => 4, _ => throw new NotSupportedException() };
        int stride = w * ch;
        var raw = new byte[(stride + 1) * h];
        idat.Position = 0;
        using (var z = new ZLibStream(idat, CompressionMode.Decompress))
        {
            int read = 0;
            while (read < raw.Length) { int n = z.Read(raw, read, raw.Length - read); if (n == 0) break; read += n; }
        }
        var img = new byte[stride * h];
        var prev = new byte[stride];
        var cur = new byte[stride];
        for (int y = 0; y < h; y++)
        {
            int f = raw[y * (stride + 1)];
            int so = y * (stride + 1) + 1;
            for (int i = 0; i < stride; i++)
            {
                int x = raw[so + i];
                int a = i >= ch ? cur[i - ch] : 0;
                int b = prev[i];
                int c = i >= ch ? prev[i - ch] : 0;
                int v = f switch
                {
                    0 => x,
                    1 => x + a,
                    2 => x + b,
                    3 => x + ((a + b) >> 1),
                    4 => x + Paeth(a, b, c),
                    _ => x
                };
                cur[i] = (byte)v;
            }
            Array.Copy(cur, 0, img, y * stride, stride);
            (prev, cur) = (cur, prev);
        }
        var rgba = new byte[w * h * 4];
        for (int i = 0; i < w * h; i++)
        {
            byte r, g, b, al = 255;
            switch (ctype)
            {
                case 0: r = g = b = img[i]; break;
                case 4: r = g = b = img[i * 2]; al = img[i * 2 + 1]; break;
                case 2: r = img[i * 3]; g = img[i * 3 + 1]; b = img[i * 3 + 2]; break;
                case 3:
                    int idx = img[i];
                    r = palette[idx * 3]; g = palette[idx * 3 + 1]; b = palette[idx * 3 + 2];
                    if (trns != null && idx < trns.Length) al = trns[idx];
                    break;
                default: r = img[i * 4]; g = img[i * 4 + 1]; b = img[i * 4 + 2]; al = img[i * 4 + 3]; break;
            }
            rgba[i * 4] = r; rgba[i * 4 + 1] = g; rgba[i * 4 + 2] = b; rgba[i * 4 + 3] = al;
        }
        return (rgba, w, h);
    }

    static int Paeth(int a, int b, int c)
    {
        int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
    }
}
