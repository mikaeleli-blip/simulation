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
        Material mat;
        int builtVersion = -1;
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Color> cols = new List<Color>();
        static readonly Color PathCol = new Color(0.30f, 0.22f, 0.13f, 0.45f);
        static readonly Color TrackCol = new Color(0.45f, 0.32f, 0.18f, 0.85f);
        static readonly Color RoadCol = new Color(0.30f, 0.18f, 0.08f, 1f);
        static readonly Color PavedCol = new Color(0.92f, 0.88f, 0.80f, 1f);

        void Start()
        {
            mat = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave };
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_Cull", 0);
            mat.SetInt("_ZWrite", 0);
            mat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
        }

        void Update()
        {
            var sys = SettlementSystem.Instance;
            if (sys == null || sys.Sim == null || sys.Sim.RoadVersion == builtVersion) return;
            Rebuild(sys.Sim);
            builtVersion = sys.Sim.RoadVersion;
        }

        // drawn in screen space under the settlement icons (like them, so it works in any render pipeline)
        void OnGUI()
        {
            if (!ShowRoads || mat == null || verts.Count == 0 || Event.current.type != EventType.Repaint) return;
            GUI.depth = 20;
            var cam = Camera.main;
            if (cam == null) return;
            mat.SetPass(0);
            GL.PushMatrix();
            GL.LoadPixelMatrix();
            GL.Begin(GL.LINES);
            float w = Screen.width, h = Screen.height;
            for (int i = 0; i + 1 < verts.Count; i += 2)
            {
                var a = cam.WorldToScreenPoint(verts[i]); var b = cam.WorldToScreenPoint(verts[i + 1]);
                if (a.z <= 0f || b.z <= 0f) continue;
                if ((a.x < 0 && b.x < 0) || (a.y < 0 && b.y < 0) || (a.x > w && b.x > w) || (a.y > h && b.y > h)) continue;
                GL.Color(cols[i]);
                GL.Vertex3(a.x, a.y, 0f); GL.Vertex3(b.x, b.y, 0f);
                if (cols[i].a >= 0.99f) { GL.Vertex3(a.x + 1f, a.y, 0f); GL.Vertex3(b.x + 1f, b.y, 0f); }   // roads drawn 2 px wide
            }
            GL.End();
            GL.PopMatrix();
        }

        void Rebuild(SettlementSim sim)
        {
            var w = WorldData.Current;
            verts.Clear(); cols.Clear();
            foreach (var l in sim.Roads.Values)
            {
                if (l.Water || l.Points == null) continue;
                Color c = l.Quality == RoadQuality.Paved ? PavedCol : l.Quality == RoadQuality.Road ? RoadCol : l.Quality == RoadQuality.Track ? TrackCol : PathCol;
                var p = l.Points;
                for (int k = 0; k + 3 < p.Length; k += 2)
                {
                    float x0 = p[k], z0 = p[k + 1], x1 = p[k + 2], z1 = p[k + 3];
                    int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0)) / 4f));
                    for (int t = 0; t < steps; t++)
                    {
                        float fa = t / (float)steps, fb = (t + 1) / (float)steps;
                        float xa = x0 + (x1 - x0) * fa, za = z0 + (z1 - z0) * fa, xb = x0 + (x1 - x0) * fb, zb = z0 + (z1 - z0) * fb;
                        verts.Add(new Vector3(xa, w.DisplayY(xa, za), za)); cols.Add(c);
                        verts.Add(new Vector3(xb, w.DisplayY(xb, zb), zb)); cols.Add(c);
                    }
                }
            }
        }

        void OnDestroy() { if (mat != null) Destroy(mat); }
    }
}
