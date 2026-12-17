using System.Collections.Generic;
using Simulation.Settlements;
using UnityEngine;

namespace Simulation.Map
{
    /// <summary>
    /// Draws the land routes between markets as lines that follow the terrain: faint paths, tracks, roads and paved
    /// roads as traffic makes the towns build them. Sea and river lanes are not drawn. Rebuilt when the network changes.
    /// </summary>
    public sealed class RoadLayer : MonoBehaviour
    {
        public static bool ShowRoads = true;
        Mesh mesh;
        Material mat;
        int builtVersion = -1;
        static readonly Color PathCol = new Color(0.55f, 0.45f, 0.32f, 0.35f);
        static readonly Color TrackCol = new Color(0.58f, 0.45f, 0.30f, 0.85f);
        static readonly Color RoadCol = new Color(0.40f, 0.27f, 0.15f, 0.95f);
        static readonly Color PavedCol = new Color(0.90f, 0.86f, 0.78f, 1f);

        void Start()
        {
            mat = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave };
            mat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
            mat.SetInt("_ZWrite", 0);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_Cull", 0);
            mat.renderQueue = 3100;
            mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            var mf = gameObject.AddComponent<MeshFilter>(); mf.sharedMesh = mesh;
            var mr = gameObject.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
        }

        void Update()
        {
            var sys = SettlementSystem.Instance;
            var mr = GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = ShowRoads;
            if (sys == null || sys.Sim == null || sys.Sim.RoadVersion == builtVersion) return;
            Rebuild(sys.Sim);
            builtVersion = sys.Sim.RoadVersion;
        }

        void Rebuild(SettlementSim sim)
        {
            var w = WorldData.Current;
            var verts = new List<Vector3>(); var cols = new List<Color>(); var idx = new List<int>();
            foreach (var l in sim.Roads.Values)
            {
                if (l.Water || l.Points == null) continue;
                Color c = l.Quality == RoadQuality.Paved ? PavedCol : l.Quality == RoadQuality.Road ? RoadCol : l.Quality == RoadQuality.Track ? TrackCol : PathCol;
                var p = l.Points;
                for (int k = 0; k + 3 < p.Length; k += 2)
                {
                    float x0 = p[k], z0 = p[k + 1], x1 = p[k + 2], z1 = p[k + 3];
                    int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0)) / 2f));
                    for (int t = 0; t < steps; t++)
                    {
                        float a = t / (float)steps, b = (t + 1) / (float)steps;
                        float xa = x0 + (x1 - x0) * a, za = z0 + (z1 - z0) * a, xb = x0 + (x1 - x0) * b, zb = z0 + (z1 - z0) * b;
                        idx.Add(verts.Count); verts.Add(new Vector3(xa, w.DisplayY(xa, za) + 0.05f, za)); cols.Add(c);
                        idx.Add(verts.Count); verts.Add(new Vector3(xb, w.DisplayY(xb, zb) + 0.05f, zb)); cols.Add(c);
                    }
                }
            }
            mesh.Clear();
            mesh.SetVertices(verts); mesh.SetColors(cols);
            mesh.SetIndices(idx, MeshTopology.Lines, 0);
            mesh.RecalculateBounds();
        }

        void OnDestroy() { if (mat != null) Destroy(mat); }
    }
}
