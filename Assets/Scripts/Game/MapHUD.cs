using System.Collections.Generic;
using Simulation.Settlements;
using Simulation.Weather;
using UnityEngine;

namespace Simulation.Map
{
    /// <summary>World atlas. Owns the map's input modes and the layout shared by all panels.</summary>
    public sealed partial class MapHUD : MonoBehaviour
    {
        enum Pane { None, Places, Layers, Ruler, Chronicle, View, Help, Inspect }
        static readonly string[] ToolsText = { "Places", "Layers", "Ruler", "History", "View", "Help" };
        static readonly string[] Shortcuts = { "Find a settlement  /  F", "Weather and map details  /  O", "Measure travel  /  M", "Chronicle  /  H", "Camera and terrain", "Controls  /  F1" };

        static MapHUD instance;
        public static bool Typing { get; private set; }
        Pane active;
        MapCamera mapCam;
        WorldData world;
        GameClock clock;
        TerrainRenderer terrain;
        Vector2 scroll;
        bool hoverValid, mapPress;
        Vector3 hover;
        MapSettlement? underPointer;
        bool releaseFocus, focusSearch;
        float refreshAt;
        string loading;
        int villages, hamlets, towns, cities, markets, clans;
        string moreTotals = "";
        string population = "…";

        void OnEnable() { instance = this; }
        void OnDisable()
        {
            if (instance == this) { instance = null; Typing = false; }
        }

        void Start()
        {
            world = WorldData.Current;
            mapCam = FindAnyObjectByType<MapCamera>();
            clock = GameClock.Instance;
            terrain = GetComponent<TerrainRenderer>();
        }

        // Hit testing uses the current layout, even before the first repaint after a resize.
        public static bool PointerOverHud(Vector2 screen)
        {
            if (instance == null || instance.world == null) return false;
            var p = new Vector2(screen.x, Screen.height - screen.y) / Scale;
            if (TimeBar.Contains(p) || Tools.Contains(p)) return true;
            if (instance.active != Pane.None && Drawer.Contains(p)) return true;
            return instance.FitsLeft && (Totals.Contains(p) || (HasLegend && Legend.Contains(p)));
        }

        void Open(Pane next)
        {
            active = next;
            Typing = false;
            releaseFocus = true;
            focusSearch = false;
            scroll = Vector2.zero;
            if (next == Pane.Places) resultsDirty = true;
            if (next == Pane.Ruler) { rulerStage = 0; rulerLines.Clear(); }
            if (next == Pane.Chronicle) historyVersion = -1;
        }

        void Toggle(Pane target) => Open(target == active ? Pane.None : target);

        void Update()
        {
            if (world == null || mapCam == null) return;
            if (Time.unscaledTime >= refreshAt)
            {
                RefreshTotals();
                refreshAt = Time.unscaledTime + 0.4f;
            }
            bool over = PointerOverHud(Input.mousePosition);
            hoverValid = !over && mapCam.MouseGround(out hover) && world.InBounds(hover.x, hover.z);
            var mouse = Input.mousePosition;
            underPointer = over ? null : SettlementLayer.Instance?.Pick(new Vector2(mouse.x, Screen.height - mouse.y));

            if (!Typing)
            {
                if (Input.GetKeyDown(KeyCode.F1)) Toggle(Pane.Help);
                if (Input.GetKeyDown(KeyCode.H)) Toggle(Pane.Chronicle);
                if (Input.GetKeyDown(KeyCode.M)) Toggle(Pane.Ruler);
                if (Input.GetKeyDown(KeyCode.F)) { Open(Pane.Places); focusSearch = true; }
                if (Input.GetKeyDown(KeyCode.Escape)) Open(Pane.None);
            }
            // A press belongs either to the map or to a control, never both.
            if (Input.GetMouseButtonDown(0)) mapPress = !over;
            bool clicked = Input.GetMouseButtonUp(0) && mapPress;
            if (Input.GetMouseButtonUp(0)) mapPress = false;
            if (over) return;
            if (active == Pane.Ruler)
            {
                if (!hoverValid) return;
                var p = new Vector2(hover.x, hover.z);
                if (clicked)
                {
                    if (rulerStage == 1) { rulerB = p; rulerStage = 2; Measure(); }
                    else { rulerA = rulerB = lastComputedB = p; rulerStage = 1; rulerLines.Clear(); }
                }
                else if (rulerStage == 1)
                {
                    rulerB = p;
                    if ((rulerB - lastComputedB).sqrMagnitude > 0.25f) Measure();
                }
            }
            else if (clicked)
            {
                if (underPointer is MapSettlement s) Inspect(s, false);
                else if (hoverValid) InspectLand(new Vector2(hover.x, hover.z));
                else Open(Pane.None);
                var gui = new Vector2(mouse.x, Screen.height - mouse.y) / Scale;
                if (active == Pane.Inspect && Inset(Drawer, -24).Contains(gui))
                    mapCam.LookAt(location, mapCam.Distance);
            }
        }

        void RefreshTotals()
        {
            var ss = SettlementSystem.Instance;
            var ws = WeatherSystem.Instance;
            loading = ws != null && !string.IsNullOrEmpty(ws.Status) ? ws.Status : ss != null ? ss.Status : "";
            if (ss == null || !ss.Ready) return;
            villages = hamlets = towns = cities = markets = clans = 0;
            double people = 0;
            foreach (var place in ss.MapList)
            {
                if ((place.Flags & SFlags.Ruin) != 0) continue;
                people += ss.Sim.Pop.Pop[place.Id];
                if (place.Camp == CampKind.NomadClan) { clans++; continue; }
                if ((place.Inst & Inst.Market) != 0) markets++;
                if (place.Tier == Tier.Hamlet) hamlets++;
                if (place.Tier == Tier.Village) villages++;
                if (place.Tier == Tier.Town) towns++;
                if (place.Tier == Tier.City) cities++;
            }
            population = people.ToString("N0");
            moreTotals = $"{hamlets:N0} hamlets    ·    {cities:N0} cities    ·    {clans:N0} clans    ·    {ss.Sim.FoundingsThisYear:N0} new villages this year";
        }

        void OnGUI()
        {
            if (world == null || clock == null || mapCam == null) return;
            GUI.depth = -100;
            Styles();
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
            tip = null;
            if (releaseFocus || (Typing && Event.current.type == EventType.MouseDown && !SearchRect.Contains(Event.current.mousePosition)))
            {
                GUI.FocusControl(null);
                Typing = false;
                releaseFocus = false;
            }
            if (active == Pane.Ruler) DrawMeasurement();
            if (active == Pane.Inspect) DrawMarker();
            DrawTime();
            DrawTools();
            if (FitsLeft)
            {
                DrawTotals();
                if (HasLegend) DrawLegend();
                DrawScaleBar();
            }
            if (active == Pane.None) DrawHover();
            else DrawPane();
            Tooltip();
            GUI.matrix = previous;
        }

        void DrawTime()
        {
            var r = TimeBar;
            Panel(r);
            var c = clock.Clock;
            float x = r.x + 8, y = r.y;
            var dial = new Rect(x, y + 10, 42, 46);
            var matrix = GUI.matrix;
            GUI.matrix = matrix * Matrix4x4.TRS(dial.center, Quaternion.Euler(0, 0, -mapCam.Yaw), Vector3.one);
            Icon(Glyph.Compass, 0, 0, 40, Hot(dial) ? Paper : Gold);
            GUI.matrix = matrix;
            if (Hit(dial, "Face north  /  R")) mapCam.Yaw = 0;
            x += 47;
            Label(new Rect(x, y + 7, 150, 27), $"Year {c.Year} {WorldClock.EraName}", head, Paper);
            var (month, day) = c.MonthDay;
            Label(new Rect(x, y + 33, 164, 23), $"{c.Season}   ·   {day:00}/{month+1:00}   ·   {c.HourOfDay:00}:00", sub, Mist);
            x = r.xMax - 267;
            Fill(new Rect(x - 13, y + 13, 1, 40), Rule);
            Rect play = new Rect(x, y + 11, 45, 44);
            Fill(play, Hot(play) ? Paper : Gold, 7);
            Icon(c.Paused ? Glyph.Play : Glyph.Pause, play.center.x, play.center.y, 22, Deep);
            if (Hit(play, c.Paused ? "Resume time  /  Space" : "Pause time  /  Space")) c.TogglePause();
            x += 56;
            Label(new Rect(x, y + 5, 190, 18), c.Paused ? "PAUSED" : WorldClock.SpeedLabels[c.Speed] + "   ·   Running", caption, c.Paused ? Gold : Mint);
            for (int i = 1; i <= 5; ++i)
                if (Button(new Rect(x + 40 * (i - 1), y + 26, 36, 31), i.ToString(), c.Speed == i, WorldClock.SpeedLabels[i] + "  /  " + i))
                    c.SetSpeed(i);
        }

        void DrawTools()
        {
            var r = Tools;
            Panel(r);
            float width = (r.width - 12) / ToolsText.Length;
            for (int i = 0; i < ToolsText.Length; ++i)
            {
                var tool = (Pane)(i + 1);
                Rect b = new Rect(r.x + 7 + width * i, r.y + 6, width - 2, r.height - 12);
                bool selected = active == tool;
                if (selected || Hot(b)) Fill(b, selected ? Highlight : Surface, 5);
                Icon((Glyph)(i + 1), b.center.x, b.y + 16, 22, selected ? Paper : Gold);
                Label(new Rect(b.x, b.y + 29, b.width, 20), ToolsText[i], center, selected ? Gold : Paper);
                if (selected) Fill(new Rect(b.center.x - 12, b.yMax - 2, 24, 2), Gold);
                if (Hit(b, Shortcuts[i])) Toggle(tool);
            }
        }

        void DrawTotals()
        {
            var r = Totals;
            Panel(r);
            if (!string.IsNullOrEmpty(loading))
            {
                Label(Inset(r, 12), loading, strong, Gold);
                return;
            }
            if (Hot(r)) Fill(Inset(r, 2), Surface, 7);
            void Stat(float x, string name, string number)
            {
                Label(new Rect(x, r.y + 8, 120, 17), name, caption, Mist);
                Label(new Rect(x, r.y + 24, 120, 30), number, head, Paper);
            }
            Stat(r.x + 17, "POPULATION", population);
            Stat(r.x + 155, "VILLAGES", villages.ToString("N0"));
            Stat(r.x + 263, "TOWNS", towns.ToString("N0"));
            Stat(r.x + 363, "MARKETS", markets.ToString("N0"));
            Label(new Rect(r.x + 17, r.y + 55, r.width - 24, 21), moreTotals, sub, Mist);
            Icon(Glyph.Search, r.xMax - 23, r.center.y, 19, Gold);
            if (Hit(r, "Browse settlements  /  F")) Toggle(Pane.Places);
        }

        void DrawPane()
        {
            Rect r = Drawer;
            Panel(r);
            string name = active == Pane.Inspect ? SelectedTitle() : active == Pane.Chronicle ? "Chronicle" : ToolsText[(int)active - 1];
            Label(new Rect(r.x + 18, r.y + 9, r.width - 72, 34), name, head, Paper);
            Rect close = new Rect(r.xMax - 46, r.y + 9, 34, 34);
            Fill(close, Hot(close) ? Highlight : Surface, 5);
            Icon(Glyph.Close, close.center.x, close.center.y, 21, Paper);
            if (Hit(close, "Close  /  Esc")) { Open(Pane.None); return; }
            Fill(new Rect(r.x + 16, r.y + 52, r.width - 32, 1), Rule);
            var inner = new Rect(r.x + 16, r.y + 65, r.width - 32, r.height - 80);
            switch (active)
            {
                case Pane.Places: DrawPlaces(inner); break;
                case Pane.Inspect: DrawInspector(inner); break;
                case Pane.Chronicle: DrawHistory(inner); break;
                case Pane.Layers: DrawLayers(inner); break;
                case Pane.View: DrawView(inner); break;
                case Pane.Help: DrawHelp(inner); break;
                case Pane.Ruler: DrawRuler(inner); break;
            }
        }
    }
}
