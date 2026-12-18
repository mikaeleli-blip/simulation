using System.Collections.Generic;
using Simulation.Settlements;
using UnityEngine;

namespace Simulation.Map
{
    /// <summary>
    /// Zones of control (polities.md §9): every realm's land tinted in its colour on the terrain and the parchment (a 4 km
    /// texture the terrain shader blends in), with ink borders between realms and fainter ones between a realm's vassals.
    /// Free land and wild land stay untinted. Rebuilt when the simulation's territory changes. B toggles it.
    /// </summary>
    public sealed class RealmLayer : MonoBehaviour
    {
        public static bool ShowRealms = true;
        Texture2D tex; Color32[] px;
        int builtVersion = -1;
        Material mat;
        readonly List<Vector3> topVerts = new List<Vector3>(), vasVerts = new List<Vector3>();
        static readonly Color TopInk = new Color(0.22f, 0.14f, 0.08f, 0.9f);
        static readonly Color VasInk = new Color(0.22f, 0.14f, 0.08f, 0.35f);

        void Start()
        {
            mat = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave };
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_Cull", 0);
            mat.SetInt("_ZWrite", 0);
            mat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
            Shader.SetGlobalFloat("_RealmStrength", 0f);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.B) && GUIUtility.keyboardControl == 0) ShowRealms = !ShowRealms;
            var sys = SettlementSystem.Instance;
            var sim = sys != null ? sys.Sim : null;
            bool ready = sim != null && sim.Territory.Length > 0;
            Shader.SetGlobalFloat("_RealmStrength", ShowRealms && ready ? 0.42f : 0f);
            if (!ready || sim.TerritoryVersion == builtVersion) return;
            Rebuild(sim);
            builtVersion = sim.TerritoryVersion;
        }

        int TopId(SettlementSim sim, int o) => o < 0 ? o : sim.TopOf(sim.Polities[o]).Id;

        void Rebuild(SettlementSim sim)
        {
            int W = sim.TerritoryW, H = sim.TerritoryH; float km = sim.TerritoryKm;
            if (tex == null || tex.width != W || tex.height != H)
            {
                tex = new Texture2D(W, H, TextureFormat.RGBA32, false, false) { name = "Realms", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                px = new Color32[W * H];
                Shader.SetGlobalTexture("_RealmTex", tex);
            }
            var terr = sim.Territory;
            var top = new int[terr.Length];
            for (int k = 0; k < terr.Length; k++) top[k] = TopId(sim, terr[k]);
            // fill: the top realm's colour; a vassal's land a shade darker
            for (int k = 0; k < terr.Length; k++)
            {
                int o = terr[k];
                if (o < 0) { px[k] = new Color32(0, 0, 0, 0); continue; }
                var t = sim.Polities[top[k]];
                float v = o == t.Id ? t.Val : t.Val * 0.86f;
                Color c = Color.HSVToRGB(t.Hue, t.Sat, v);
                px[k] = new Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), 255);
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            BuildBorders(sim, terr, top, W, H, km);
        }

        // ---- borders: lattice edges between cells of different realms, smoothed (degree-2 vertices averaged)

        void BuildBorders(SettlementSim sim, int[] terr, int[] top, int W, int H, float km)
        {
            var w = WorldData.Current;
            topVerts.Clear(); vasVerts.Clear();
            var topEdges = new List<(int a, int b)>(); var vasEdges = new List<(int a, int b)>();
            int VW = W + 1;
            for (int j = 0; j < H; j++)
                for (int i = 0; i < W; i++)
                {
                    int k = j * W + i;
                    if (i + 1 < W) Classify(k, k + 1, (j * VW) + i + 1, ((j + 1) * VW) + i + 1);
                    if (j + 1 < H) Classify(k, k + W, ((j + 1) * VW) + i, ((j + 1) * VW) + i + 1);
                }
            void Classify(int c1, int c2, int va, int vb)
            {
                int t1 = top[c1], t2 = top[c2];
                if (t1 < 0 && t2 < 0) return;
                if (t1 != t2) topEdges.Add((va, vb));
                else if (terr[c1] != terr[c2]) vasEdges.Add((va, vb));
            }
            Emit(topEdges, topVerts, w, VW, km);
            Emit(vasEdges, vasVerts, w, VW, km);
        }

        static void Emit(List<(int a, int b)> edges, List<Vector3> into, WorldData w, int VW, float km)
        {
            var adj = new Dictionary<int, List<int>>();
            void Link(int a, int b) { if (!adj.TryGetValue(a, out var l)) adj[a] = l = new List<int>(2); l.Add(b); }
            foreach (var e in edges) { Link(e.a, e.b); Link(e.b, e.a); }
            var pos = new Dictionary<int, Vector2>(adj.Count);
            foreach (var v in adj.Keys) pos[v] = new Vector2((v % VW) * km, (v / VW) * km);
            for (int it = 0; it < 3; it++)
            {
                var next = new Dictionary<int, Vector2>(pos.Count);
                foreach (var kv in adj)
                {
                    var p = pos[kv.Key];
                    next[kv.Key] = kv.Value.Count == 2 ? 0.5f * p + 0.25f * (pos[kv.Value[0]] + pos[kv.Value[1]]) : p;
                }
                pos = next;
            }
            foreach (var e in edges)
            {
                var a = pos[e.a]; var b = pos[e.b];
                into.Add(new Vector3(a.x, w != null ? w.DisplayY(a.x, a.y) : 0f, a.y));
                into.Add(new Vector3(b.x, w != null ? w.DisplayY(b.x, b.y) : 0f, b.y));
            }
        }

        // drawn in screen space, under the roads and the settlement icons
        void OnGUI()
        {
            if (!ShowRealms || mat == null || Event.current.type != EventType.Repaint || topVerts.Count == 0 && vasVerts.Count == 0) return;
            GUI.depth = 22;
            var cam = Camera.main;
            if (cam == null) return;
            mat.SetPass(0);
            GL.PushMatrix();
            GL.Begin(GL.LINES);
            if (MapCamera.CurrentDistance < 1500f) Draw(cam, vasVerts, VasInk, false);
            Draw(cam, topVerts, TopInk, true);
            GL.End();
            GL.PopMatrix();
        }

        static void Draw(Camera cam, List<Vector3> vs, Color c, bool thick)
        {
            float w = Screen.width, h = Screen.height;
            GL.Color(c);
            for (int i = 0; i + 1 < vs.Count; i += 2)
            {
                var a = cam.WorldToScreenPoint(vs[i]); var b = cam.WorldToScreenPoint(vs[i + 1]);
                if (a.z <= 0f || b.z <= 0f) continue;
                if ((a.x < 0 && b.x < 0) || (a.y < 0 && b.y < 0) || (a.x > w && b.x > w) || (a.y > h && b.y > h)) continue;
                float ay = h - a.y, by = h - b.y;
                GL.Vertex3(a.x, ay, 0f); GL.Vertex3(b.x, by, 0f);
                if (thick) { GL.Vertex3(a.x + 1f, ay, 0f); GL.Vertex3(b.x + 1f, by, 0f); GL.Vertex3(a.x, ay + 1f, 0f); GL.Vertex3(b.x, by + 1f, 0f); }
            }
        }

        void OnDestroy() { if (mat != null) Destroy(mat); if (tex != null) Destroy(tex); }
    }
}
