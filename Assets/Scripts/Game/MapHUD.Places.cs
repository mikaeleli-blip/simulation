using System;
using System.Collections.Generic;
using Simulation.Settlements;
using UnityEngine;

namespace Simulation.Map
{
    public sealed partial class MapHUD
    {
        const string SearchName = "Place search";
        readonly List<MapSettlement> results = new List<MapSettlement>();
        static readonly string[] Filters = { "All", "Markets", "Hungry", "Clans", "Ruins", "Towns", "Cities", "Capitals" };
        int filter;
        string query = "";
        bool resultsDirty = true;
        float nextResults;
        int historyVersion = -1;
        string lastEntry;
        readonly List<ChronicleEntry> historyRows = new List<ChronicleEntry>();
        readonly List<float> offsets = new List<float>();
        Vector2 returnScroll;
        Pane returnTo;

        void FindPlaces()
        {
            results.Clear();
            var ss = SettlementSystem.Instance;
            if (ss == null || !ss.Ready) return;
            string term = query.Trim();
            bool Matches(string name) => name != null && name.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
            foreach (var s in ss.MapList)
            {
                bool ruin = (s.Flags & SFlags.Ruin) != 0;
                if (ruin != (filter == 4)) continue;
                if (filter == 1 && (s.Inst & Inst.Market) == 0) continue;
                if (filter == 2 && (s.Flags & SFlags.Starving) == 0) continue;
                if (filter == 3 && s.Camp != CampKind.NomadClan) continue;
                if (filter == 5 && s.Tier != Tier.Town) continue;
                if (filter == 6 && s.Tier != Tier.City) continue;
                if (filter == 7 && !ss.Sim.IsCapital(s.Id)) continue;
                if (term.Length > 0 && !Matches(s.Name) && !Matches(ss.Sim.CultureOf(s.Id)?.Name)) continue;
                results.Add(s);
            }
            results.Sort((a, b) => a.Population == b.Population ? a.Id.CompareTo(b.Id) : b.Population.CompareTo(a.Population));
            nextResults = Time.unscaledTime + 2;
            resultsDirty = false;
        }

        void DrawPlaces(Rect r)
        {
            var ss = SettlementSystem.Instance;
            if (ss == null || !ss.Ready) { Label(r, loading, center, Mist); return; }
            Rect search = SearchRect;
            var e = Event.current;
            if (Typing && e.type == EventType.KeyDown && (e.keyCode == KeyCode.Escape || e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter))
            {
                bool jump = e.keyCode != KeyCode.Escape;
                e.Use();
                GUI.FocusControl(null); Typing = false;
                if (jump && results.Count > 0) { Inspect(results[0], true); return; }
            }
            Fill(search, Typing ? Gold : Rule, 6);
            Fill(Inset(search, 1), Deep, 5);
            Icon(Glyph.Search, search.x + 18, search.center.y, 18, Mist);
            Rect text = new Rect(search.x + 26, search.y, search.width - 60, search.height);
            GUI.SetNextControlName(SearchName);
            string next = GUI.TextField(text, query, 48, field);
            if (focusSearch && e.type == EventType.Repaint) { GUI.FocusControl(SearchName); focusSearch = false; }
            Typing = GUI.GetNameOfFocusedControl() == SearchName;
            if (!Typing && query.Length == 0) Label(new Rect(text.x + 10, text.y, text.width - 10, text.height), "Search by place or culture", body, Mist);
            if (query.Length > 0)
            {
                var clear = new Rect(search.xMax - 34, search.y, 34, 38);
                Icon(Glyph.Close, clear.center.x, clear.center.y, 19, Paper);
                if (Hit(clear)) { next = ""; focusSearch = true; }
            }
            if (query != next) { query = next; resultsDirty = true; scroll = Vector2.zero; }
            float w = (r.width + 4) / 4;
            for (int i = 0; i < Filters.Length; i++)
                if (Button(new Rect(r.x + i % 4 * w, r.y + 48 + (i / 4) * 36, w - 4, 32), Filters[i], i == filter))
                {
                    filter = i; resultsDirty = true; scroll = Vector2.zero;
                }
            if (resultsDirty || (e.type == EventType.Repaint && Time.unscaledTime >= nextResults && !Input.GetMouseButton(0))) FindPlaces();
            Label(new Rect(r.x, r.y + 122, r.width, 24), $"{results.Count:N0} places   /   By population", sub, Mist);
            Rect list = new Rect(r.x, r.y + 152, r.width, r.height - 152);
            if (results.Count == 0)
            {
                Label(new Rect(list.x, list.y + 14, list.width, 48), query.Length == 0 ? "No places in this group yet." : "No matches. Try another name or filter.", paragraph, Mist);
                return;
            }
            // Only draw visible results. Keep IDs, never mutable indices into MapList.
            const float row = 56;
            float width = list.width - 19;
            scroll = GUI.BeginScrollView(list, scroll, new Rect(0, 0, width, results.Count * row));
            int first = Mathf.Max(0, (int)(scroll.y / row));
            int chosen = -1;
            for (int i = first; i < results.Count && i * row < scroll.y + list.height; ++i)
            {
                var s = results[i];
                Rect b = new Rect(0, i * row, width, row - 2);
                bool hungry = (s.Flags & SFlags.Starving) != 0;
                if (Hot(b)) Fill(b, Highlight, 4);
                Fill(new Rect(0, b.y + 12, 3, 29), hungry ? Warning : Color.Lerp(s.Hue, Paper, 0.35f));
                Label(new Rect(12, b.y + 5, width - 110, 23), s.Name, strong, Paper);
                Label(new Rect(12, b.y + 27, width - 90, 21), Role(s) + (hungry ? "   ·   Hungry" : ""), sub, hungry ? Warning : Mist);
                Label(new Rect(width - 94, b.y, 92, b.height), s.Population.ToString("N0"), center, Gold);
                Fill(new Rect(0, b.yMax, width, 1), Rule);
                if (Hit(b)) chosen = i;
            }
            GUI.EndScrollView();
            if (chosen >= 0) Inspect(results[chosen], true);
        }

        void DrawHistory(Rect r)
        {
            var source = SettlementSystem.Instance?.Sim?.Chronicle;
            if (source != null && (historyVersion < 0 || (Event.current.type == EventType.Repaint && !Input.GetMouseButton(0)
                && (source.Count != historyVersion || (source.Count > 0 && source[source.Count-1].Text != lastEntry)))))
            {
                historyRows.Clear();
                historyRows.AddRange(source);
            }
            var list = historyRows;
            if (list == null || list.Count == 0)
            {
                Label(new Rect(r.x, r.y, r.width, 100), "No events recorded yet. Start the clock to follow new towns, migrations, outbreaks and raids.", paragraph, Mist);
                return;
            }
            int count = list.Count;
            float width = r.width - 19;
            if (historyVersion != count || lastEntry != list[count - 1].Text)
            {
                offsets.Clear(); offsets.Add(0);
                for (int i = 0; i < count; ++i)
                {
                    float h = paragraph.CalcHeight(new GUIContent(list[count - i - 1].Text), width - 24);
                    offsets.Add(offsets[i] + h + 47);
                }
                historyVersion = count; lastEntry = list[count - 1].Text;
            }
            Label(new Rect(r.x, r.y, r.width, 22), "Newest first   /   Select an event to visit its location", sub, Mist);
            Rect view = new Rect(r.x, r.y + 30, r.width, r.height - 30);
            scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, width, offsets[count]));
            int chosen = -1;
            for (int i = 0; i < count && offsets[i] < scroll.y + view.height; ++i)
            {
                if (offsets[i+1] < scroll.y) continue;
                var entry = list[count - 1 - i];
                var b = new Rect(0, offsets[i], width, offsets[i+1] - offsets[i] - 2);
                if (Hot(b)) Fill(b, Highlight, 5);
                Label(new Rect(10, b.y + 6, width - 20, 20), $"YEAR {entry.Year} BE", caption, entry.Kind == 2 || entry.Kind == 3 ? Warning : Gold);
                Label(new Rect(10, b.y + 29, width - 24, b.height - 30), entry.Text, paragraph, Paper);
                Fill(new Rect(0, b.yMax, width, 1), Rule);
                if (Hit(b)) chosen = count - 1 - i;
            }
            GUI.EndScrollView();
            if (chosen < 0) return;
            var point = new Vector2(list[chosen].X, list[chosen].Z);
            mapCam.LookAt(point, 48);
            foreach (var s in SettlementSystem.Instance.MapList)
                if (s.X == point.x && s.Z == point.y) { Inspect(s, false); return; }
            InspectLand(point);
        }

        void StartInspect()
        {
            if (active != Pane.Inspect)
            {
                returnTo = active == Pane.Chronicle || active == Pane.Places ? active : Pane.None;
                returnScroll = scroll;
            }
            Open(Pane.Inspect);
        }

        void Back()
        {
            Open(returnTo);
            scroll = returnScroll;
        }
    }
}
