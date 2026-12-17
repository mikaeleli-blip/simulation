using System.Collections.Generic;
using System.Threading.Tasks;
using Simulation.Settlements;
using UnityEngine;

namespace Simulation.Map
{
    /// <summary>
    /// Draws settlements on the map as icons and labels (settlements.md §10): which kinds show at which zoom,
    /// icon by tier and the culture's house shapes, tinted with the culture's colour, labels decluttered by
    /// importance. Until the real simulation creates settlements, it shows a placeholder preview set
    /// (<see cref="PreviewSettlements"/>). Hovering an icon shows the settlement in the inspector.
    /// </summary>
    public sealed class SettlementLayer : MonoBehaviour
    {
        public static SettlementLayer Instance { get; private set; }
        public static MapSettlement? Hovered { get; private set; }

        public bool ShowIcons = true, ShowNames = true;
        public bool Ready => settlements != null;
        public int Count => settlements?.Count ?? 0;

        List<MapSettlement> settlements;
        Task<List<MapSettlement>> loading;
        Texture2D atlas;
        GUIStyle labelStyle;
        readonly List<int> visible = new List<int>();
        readonly List<Rect> iconRects = new List<Rect>();
        readonly List<Rect> placedLabels = new List<Rect>();
        readonly List<int> labelOrder = new List<int>();
        Vector2[] screen = new Vector2[0];
        float[] sizes = new float[0];

        static readonly Color Ink = new Color(0.20f, 0.14f, 0.09f, 1f);
        static readonly Color Halo = new Color(0.99f, 0.96f, 0.87f, 0.92f);
        static readonly Color RuinFill = new Color(0.62f, 0.60f, 0.56f, 1f);

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; Hovered = null; }

        void Start()
        {
            atlas = Resources.Load<Texture2D>("Map/settlement_icons");
            if (atlas == null) Debug.LogWarning("[Settlements] Icon atlas Resources/Map/settlement_icons.png not found.");
            var w = WorldData.Current;
            if (w == null) { enabled = false; return; }
            loading = Task.Run(() => PreviewSettlements.Generate(w));
        }

        /// <summary>Replace what the map shows (the simulation will call this).</summary>
        public void SetSettlements(List<MapSettlement> list) { settlements = list; loading = null; }

        void Update()
        {
            if (loading != null && loading.IsCompleted)
            {
                if (loading.IsFaulted) Debug.LogException(loading.Exception);
                else
                {
                    settlements = loading.Result;
                    Debug.Log($"[Settlements] Icon preview: {settlements.Count} placeholder settlements.");
                }
                loading = null;
            }
            if (Input.GetKeyDown(KeyCode.L)) ShowNames = !ShowNames;
        }

        // ---------------------------------------------------------------- what shows at this zoom

        static bool Shows(in MapSettlement s, float dist)
        {
            if ((s.Flags & SFlags.Ruin) != 0) return dist < 60f;
            switch (s.Tier)
            {
                case Tier.City: return true;
                case Tier.Town: return dist < 800f || (dist < 2300f && s.Population >= 3000);
                case Tier.Village: return dist < 250f || (dist < 800f && (s.Inst & Inst.Market) != 0);
                case Tier.Hamlet: return dist < 60f;
                default: // camps
                    if (s.Camp == CampKind.NomadClan) return dist < 250f || (dist < 800f && s.Population >= 500) || s.Population >= 2000;
                    return dist < 250f;
            }
        }

        static bool Labelled(in MapSettlement s, float dist)
        {
            if ((s.Flags & SFlags.Ruin) != 0) return dist < 60f;
            switch (s.Tier)
            {
                case Tier.City: return true;
                case Tier.Town: return dist < 2300f;
                case Tier.Village: return dist < 250f;
                case Tier.Hamlet: return dist < 60f;
                default: return dist < 250f || s.Population >= 2000;
            }
        }

        static float BaseSize(MapIcon icon) => icon switch
        {
            MapIcon.Hamlet => 15f, MapIcon.Village => 19f, MapIcon.VillageMarket => 20f, MapIcon.Town => 25f,
            MapIcon.TownWalled => 27f, MapIcon.CitySmall => 31f, MapIcon.City => 35f, MapIcon.CityGreat => 41f,
            MapIcon.Ruin => 16f, _ => 21f
        };

        static float Priority(in MapSettlement s) =>
            (s.Flags & SFlags.Ruin) != 0 ? 0f : (int)s.Tier * 1e6f + (s.Tier == Tier.Camp ? 2e6f : 0f) + s.Population;

        static string TierWord(in MapSettlement s)
        {
            if ((s.Flags & SFlags.Ruin) != 0) return "Ruin";
            switch (s.Tier)
            {
                case Tier.City: return s.Population >= 50000 ? "Great city" : "City";
                case Tier.Town: return "Town";
                case Tier.Village: return (s.Inst & Inst.Market) != 0 ? "Market village" : "Village";
                case Tier.Hamlet: return "Hamlet";
                default:
                    return s.Camp switch
                    {
                        CampKind.NomadClan => "Nomad clan", CampKind.HunterBand => "Hunter band", CampKind.Miners => "Miners' camp",
                        CampKind.FoundingParty => "Founding party", _ => "Camp"
                    };
            }
        }

        /// <summary>One line for the inspector.</summary>
        public static string Describe(in MapSettlement s)
        {
            string what = TierWord(s);
            string people = (s.Flags & SFlags.Ruin) != 0 ? "abandoned" : $"{s.Population:N0} people";
            return $"<b>{s.Name}</b> — {what}, {people}" + (s.Placeholder ? "  <color=#bbaa88>(icon preview: placeholder)</color>" : "");
        }

        // ---------------------------------------------------------------- drawing

        void OnGUI()
        {
            if (settlements == null || atlas == null || !ShowIcons) { Hovered = null; return; }
            GUI.depth = 10;                        // behind the HUD panels
            var e = Event.current;
            if (e.type != EventType.Repaint) return;
            var cam = Camera.main;
            if (cam == null) return;
            var w = WorldData.Current;
            float dist = MapCamera.CurrentDistance;
            float ui = Mathf.Clamp(Screen.height / 1080f, 0.75f, 2f);
            float zoomBoost = 1f + 0.35f * Mathf.Clamp01((250f - dist) / 250f);
            float parch = MapView.Parchment;

            if (screen.Length < settlements.Count) { screen = new Vector2[settlements.Count]; sizes = new float[settlements.Count]; }
            visible.Clear();
            float margin = 60f * ui;
            for (int i = 0; i < settlements.Count; i++)
            {
                var s = settlements[i];
                if (!Shows(s, dist)) continue;
                float y = w.DisplayY(s.X, s.Z);
                var sp = cam.WorldToScreenPoint(new Vector3(s.X, y, s.Z));
                if (sp.z <= 0f) continue;
                float gx = sp.x, gy = Screen.height - sp.y;
                if (gx < -margin || gy < -margin || gx > Screen.width + margin || gy > Screen.height + margin) continue;
                screen[i] = new Vector2(gx, gy);
                float size = BaseSize(s.Icon) * ui * zoomBoost;
                if (s.Tier == Tier.Village && dist >= 250f) size *= 0.75f;      // market villages as small marks
                sizes[i] = size;
                visible.Add(i);
            }
            // draw far (higher on screen) first so nearer icons overlap them
            visible.Sort((a, b) => screen[a].y.CompareTo(screen[b].y));

            Hovered = null;
            Vector2 mouse = e.mousePosition;
            bool overHud = MapHUD.PointerOverHud(new Vector2(mouse.x, Screen.height - mouse.y));
            iconRects.Clear();
            var old = GUI.color;
            foreach (int i in visible)
            {
                var s = settlements[i];
                float size = sizes[i];
                // the icon's ground line is ~86 % down its cell
                var r = new Rect(screen[i].x - size * 0.5f, screen[i].y - size * 0.86f, size, size);
                iconRects.Add(r);
                var (col, row) = MapIcons.Cell(s.Icon, s.Sil);
                bool ruin = (s.Flags & SFlags.Ruin) != 0;
                Color fill = ruin ? RuinFill : Color.Lerp(s.Hue, new Color(0.80f, 0.70f, 0.52f), parch * 0.35f);
                Draw(r, 0, col, row, Halo);
                Draw(r, 1, col, row, fill);
                Draw(r, 2, col, row, ruin ? new Color(0.35f, 0.33f, 0.30f, 1f) : Ink);
                if (!overHud && r.Contains(mouse)) Hovered = s;
            }
            GUI.color = old;

            if (ShowNames) DrawLabels(dist, ui);
        }

        void Draw(Rect r, int section, int col, int row, Color c)
        {
            GUI.color = c;
            float cw = 1f / (MapIcons.Columns * MapIcons.Sections), ch = 1f / MapIcons.Rows;
            var uv = new Rect((section * MapIcons.Columns + col) * cw, 1f - (row + 1) * ch, cw, ch);
            GUI.DrawTextureWithTexCoords(r, atlas, uv, true);
        }

        void DrawLabels(float dist, float ui)
        {
            if (labelStyle == null)
                labelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, wordWrap = false, richText = false, clipping = TextClipping.Overflow };
            labelOrder.Clear();
            for (int k = 0; k < visible.Count; k++) if (Labelled(settlements[visible[k]], dist)) labelOrder.Add(k);
            labelOrder.Sort((a, b) => Priority(settlements[visible[b]]).CompareTo(Priority(settlements[visible[a]])));
            placedLabels.Clear();
            int maxLabels = 250;
            foreach (int k in labelOrder)
            {
                if (placedLabels.Count >= maxLabels) break;
                int i = visible[k];
                var s = settlements[i];
                bool ruin = (s.Flags & SFlags.Ruin) != 0;
                int px; FontStyle style; string text = s.Name;
                switch (s.Tier)
                {
                    case Tier.City: px = s.Population >= 50000 ? 21 : 18; style = FontStyle.Bold; text = text.ToUpperInvariant(); break;
                    case Tier.Town: px = dist < 800f ? 13 : 14; style = FontStyle.Bold; break;
                    case Tier.Village: px = 11; style = FontStyle.Normal; break;
                    case Tier.Hamlet: px = 9; style = FontStyle.Italic; break;
                    default: px = 11; style = FontStyle.Italic; break;
                }
                if (ruin) { px = 9; style = FontStyle.Italic; }
                labelStyle.fontSize = Mathf.RoundToInt(px * ui * 1.15f);
                labelStyle.fontStyle = style;
                var content = new GUIContent(text);
                var sz = labelStyle.CalcSize(content);
                var icon = iconRects[k];
                var r = new Rect(icon.center.x - sz.x * 0.5f, icon.yMax - 1f * ui, sz.x, sz.y);
                bool clash = false;
                foreach (var p in placedLabels) if (p.Overlaps(r)) { clash = true; break; }
                if (clash) continue;
                placedLabels.Add(r);
                // light halo, then ink
                labelStyle.normal.textColor = new Color(0.99f, 0.96f, 0.88f, 0.9f);
                for (int d = 0; d < 4; d++)
                {
                    var o = r; o.x += (d == 0 ? -1 : d == 1 ? 1 : 0) * ui; o.y += (d == 2 ? -1 : d == 3 ? 1 : 0) * ui;
                    GUI.Label(o, content, labelStyle);
                }
                labelStyle.normal.textColor = ruin ? new Color(0.40f, 0.38f, 0.35f) : Ink;
                GUI.Label(r, content, labelStyle);
            }
        }
    }
}
