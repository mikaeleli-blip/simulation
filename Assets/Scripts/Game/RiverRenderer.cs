using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Simulation.Map
{
    /// <summary>Builds river ribbon meshes (one per 512 km tile) and draws them every frame.</summary>
    public sealed class RiverRenderer : MonoBehaviour
    {
        const float TileKm = 512f;
        readonly List<(Mesh mesh, Bounds bounds)> tiles = new List<(Mesh, Bounds)>();
        Material material;
        WorldData world;

        void Start()
        {
            world = WorldData.Current;
            var shader = Shader.Find("Simulation/WorldRiver");
            if (shader == null) { Debug.LogError("[World] Shader Simulation/WorldRiver not found."); enabled = false; return; }
            material = new Material(shader) { name = "WorldRiver" };
            Build();
        }

        void Build()
        {
            if (world == null || world.Rivers.Length == 0) return;
            int tx = Mathf.CeilToInt(world.Width / TileKm), tz = Mathf.CeilToInt(world.Height / TileKm);
            var buckets = new List<River>[tx * tz];
            foreach (var r in world.Rivers)
            {
                if (r.Points.Length < 2) continue;
                var mid = r.Points[r.Points.Length / 2];
                int ix = Mathf.Clamp((int)(mid.x / TileKm), 0, tx - 1), iz = Mathf.Clamp((int)(mid.y / TileKm), 0, tz - 1);
                (buckets[iz * tx + ix] ??= new List<River>()).Add(r);
            }
            var pos = new List<Vector3>(); var nrm = new List<Vector3>(); var uv0 = new List<Vector2>(); var uv1 = new List<Vector2>(); var idx = new List<int>();
            int vertsTotal = 0;
            foreach (var bucket in buckets)
            {
                if (bucket == null) continue;
                pos.Clear(); nrm.Clear(); uv0.Clear(); uv1.Clear(); idx.Clear();
                Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
                foreach (var r in bucket)
                {
                    var p = r.Points;
                    float along = 0;
                    int start = pos.Count;
                    for (int i = 0; i < p.Length; i++)
                    {
                        Vector2 a = p[Mathf.Max(0, i - 1)], b = p[Mathf.Min(p.Length - 1, i + 1)];
                        Vector2 t = (b - a).normalized;
                        Vector2 side = new Vector2(-t.y, t.x);
                        if (i > 0) along += Vector2.Distance(p[i - 1], p[i]);
                        float q = r.Discharge != null && i < r.Discharge.Length ? r.Discharge[i] : 50f;
                        float half = 0.0021f * Mathf.Sqrt(Mathf.Max(q, 1f));   // real width 4.2·√Q metres
                        for (int s = -1; s <= 1; s += 2)
                        {
                            pos.Add(new Vector3(p[i].x, 0f, p[i].y));
                            nrm.Add(new Vector3(side.x, 0f, side.y));
                            uv0.Add(new Vector2(s, half));
                            uv1.Add(new Vector2(q, along));
                        }
                        min = Vector2.Min(min, p[i]); max = Vector2.Max(max, p[i]);
                    }
                    for (int i = 0; i < p.Length - 1; i++)
                    {
                        int k = start + i * 2;
                        idx.Add(k); idx.Add(k + 2); idx.Add(k + 3);
                        idx.Add(k); idx.Add(k + 3); idx.Add(k + 1);
                    }
                }
                var mesh = new Mesh { name = "Rivers", indexFormat = pos.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(pos); mesh.SetNormals(nrm); mesh.SetUVs(0, uv0); mesh.SetUVs(1, uv1);
                mesh.SetTriangles(idx, 0, false);
                float top = world.MaxDisplayKm(10f) + 5f;
                var bounds = new Bounds();
                bounds.SetMinMax(new Vector3(min.x - 5, -1, min.y - 5), new Vector3(max.x + 5, top, max.y + 5));
                mesh.bounds = bounds;
                mesh.UploadMeshData(true);
                tiles.Add((mesh, bounds));
                vertsTotal += pos.Count;
            }
            Debug.Log($"[World] River meshes: {tiles.Count} tiles, {vertsTotal:N0} vertices");
        }

        void LateUpdate()
        {
            if (material == null || MapView.Parchment > 0.995f) return;
            foreach (var (mesh, bounds) in tiles)
            {
                var rp = new RenderParams(material) { worldBounds = bounds, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, layer = gameObject.layer };
                Graphics.RenderMesh(rp, mesh, 0, Matrix4x4.identity);
            }
        }
    }
}
