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
        readonly List<Vector3> laneVerts = new List<Vector3>();      // village lanes: drawn only when villages show
        readonly List<Color> laneCols = new List<Color>();
        static readonly Color LaneCol = new Color(0.32f, 0.24f, 0.14f, 0.5f);
        static readonly Color CartCol = new Color(0.40f, 0.28f, 0.15f, 0.8f);
        static readonly Color PathCol = new Color(0.30f, 0.22f, 0.13f, 0.6f);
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
            if (!ShowRoads || mat == null || Event.current.type != EventType.Repaint) return;
            GUI.depth = 20;
            var cam = Camera.main;
            if (cam == null) return;
            mat.SetPass(0);
            GL.PushMatrix();   // OnGUI's own matrix: GUI coordinates, top-left origin (same as the icons)
            GL.Begin(GL.LINES);
            if (MapCamera.CurrentDistance < 250f) Draw(cam, laneVerts, laneCols);
            Draw(cam, verts, cols);
            GL.End();
            GL.PopMatrix();
        }

        static void Draw(Camera cam, List<Vector3> vs, List<Color> cs)
        {
            float w = Screen.width, h = Screen.height;
            for (int i = 0; i + 1 < vs.Count; i += 2)
            {
                var a = cam.WorldToScreenPoint(vs[i]); var b = cam.WorldToScreenPoint(vs[i + 1]);
                if (a.z <= 0f || b.z <= 0f) continue;
                if ((a.x < 0 && b.x < 0) || (a.y < 0 && b.y < 0) || (a.x > w && b.x > w) || (a.y > h && b.y > h)) continue;
                GL.Color(cs[i]);
                float ay = h - a.y, by = h - b.y;
                GL.Vertex3(a.x, ay, 0f); GL.Vertex3(b.x, by, 0f);
                if (cs[i].a >= 0.99f) { GL.Vertex3(a.x + 1f, ay, 0f); GL.Vertex3(b.x + 1f, by, 0f); }   // roads drawn 2 px wide
            }
        }

        static void Segment(WorldData w, List<Vector3> vs, List<Color> cs, float x0, float z0, float x1, float z1, Color c, float stepKm)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0)) / stepKm));
            for (int t = 0; t < steps; t++)
            {
                float fa = t / (float)steps, fb = (t + 1) / (float)steps;
                float xa = x0 + (x1 - x0) * fa, za = z0 + (z1 - z0) * fa, xb = x0 + (x1 - x0) * fb, zb = z0 + (z1 - z0) * fb;
                vs.Add(new Vector3(xa, w.DisplayY(xa, za), za)); cs.Add(c);
                vs.Add(new Vector3(xb, w.DisplayY(xb, zb), zb)); cs.Add(c);
            }
        }

        void Rebuild(SettlementSim sim)
        {
            var w = WorldData.Current;
            verts.Clear(); cols.Clear(); laneVerts.Clear(); laneCols.Clear();
            foreach (var l in sim.Roads.Values)
            {
                if (l.Water || l.Points == null) continue;
                Color c = l.Quality == RoadQuality.Paved ? PavedCol : l.Quality == RoadQuality.Road ? RoadCol : l.Quality == RoadQuality.Track ? TrackCol : PathCol;
                var p = l.Points;
                for (int k = 0; k + 3 < p.Length; k += 2) Segment(w, verts, cols, p[k], p[k + 1], p[k + 2], p[k + 3], c, 4f);
            }
            var st = sim.St; var to = sim.LaneTo; var q = sim.LaneQ;
            for (int s = 0; s < to.Length && s < st.Count; s++)
            {
                int t = to[s];
                if (t < 0 || t >= st.Count) continue;
                Segment(w, laneVerts, laneCols, st.X[s], st.Z[s], st.X[t], st.Z[t], q[s] > 0 ? CartCol : LaneCol, 3f);
            }
        }

        void OnDestroy() { if (mat != null) Destroy(mat); }
    }
}
