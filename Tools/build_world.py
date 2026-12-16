"""
Regenerates the world and copies it into the Unity project.

    python Tools/build_world.py            (needs the .NET 8 SDK, Python 3 with numpy + pillow)

Steps: run Tools/WorldGen (C#) on Tools/WorldGen/source_map.png → encode the colour maps as JPG →
copy textures to Assets/Resources/World and raw data to Assets/StreamingAssets/World.
Painted climate regions live in Tools/WorldGen/regions (e.g. desert.png, white = desert).
"""
import os, shutil, subprocess, sys

root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
gen = os.path.join(root, "Tools", "WorldGen")
out = os.path.join(gen, "out")
seed = sys.argv[1] if len(sys.argv) > 1 else "1"

subprocess.check_call(["dotnet", "run", "-c", "Release", "--", "--source", "source_map.png", "--out", "out", "--seed", seed], cwd=gen)
subprocess.check_call([sys.executable, os.path.join(root, "Tools", "scripts", "encode_textures.py"), out])

tex_dst = os.path.join(root, "Assets", "Resources", "World")
raw_dst = os.path.join(root, "Assets", "StreamingAssets", "World")
os.makedirs(tex_dst, exist_ok=True); os.makedirs(raw_dst, exist_ok=True)
for name in ("albedo.jpg", "parchment.jpg", "splat.png", "lakedepth.png", "water.png"):
    shutil.copy2(os.path.join(out, "Textures", name), os.path.join(tex_dst, name))
for name in os.listdir(os.path.join(out, "StreamingAssets", "World")):
    shutil.copy2(os.path.join(out, "StreamingAssets", "World", name), os.path.join(raw_dst, name))
print("World copied into the Unity project.")
