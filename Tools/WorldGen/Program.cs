using WorldGen;

string source = "source_map.png", outDir = "out";
int seed = 1;
string stage = "all";
for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--source": source = args[++i]; break;
        case "--out": outDir = args[++i]; break;
        case "--seed": seed = int.Parse(args[++i]); break;
        case "--stage": stage = args[++i]; break;
    }
}
Directory.CreateDirectory(outDir);
Log.Info($"WorldGen: source={source} out={outDir} seed={seed}");

if (stage == "weather" || stage == "validate")
{
    if (stage == "weather") WeatherCalib.Run(outDir, seed);
    WeatherCalib.Validate(outDir, seed);
    return;
}

var src = SourceMap.Load(source);
var coast = Coast.Build(src, seed);
string cache = Path.Combine(outDir, "cache_macro.f32");
Grid macro;
if (stage != "detail" || !File.Exists(cache))
{
    var (h, d, outlet) = Relief.Macro(coast, src, seed);
    macro = h;
    IO.WriteFloats(cache, macro);
}
else macro = IO.ReadFloats(cache, 4096, 2048);
Debug.Hillshade(Path.Combine(outDir, "debug_macro.png"), macro, 2f);
if (stage == "macro") return;

// optional painted climate regions (white = inside), world-aligned images of any size
Grid desert = null;
string desertPath = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(source)) ?? ".", "regions", "desert.png");
if (File.Exists(desertPath))
{
    var (rgba, dw, dh) = PngReader.Read(desertPath);
    desert = new Grid(dw, dh);
    for (int i = 0; i < dw * dh; i++) desert.D[i] = rgba[i * 4] / 255f;
    Log.Info($"Desert region mask {dw}x{dh}");
}
var world = World.Build(src, coast, macro, seed, outDir, desert);
world.Export(outDir, seed);
Bake.Run(world, outDir, seed);
WeatherCalib.Run(outDir, seed);
Log.Info("Done.");
