using UnityEngine;

namespace Simulation.Map
{
    public sealed partial class MapHUD
    {
        // Draw the whole overlay in logical pixels. Keep landscape layouts usable in a small Game view.
        static float Scale => Mathf.Clamp(Mathf.Min(Screen.width / 1260f, Screen.height / 850f), 0.85f, 2f);
        static float W => Screen.width / Scale;
        static float H => Screen.height / Scale;
        const float Pad = 14, BarH = 66;
        static bool Stacked => W < 1030;
        static float Top => Pad + BarH + (Stacked ? BarH + 6 : 0) + 10;
        static Rect TimeBar => new Rect(Pad, Pad, Mathf.Min(502, W - Pad * 2), BarH);
        static Rect Tools => new Rect(W - Pad - Mathf.Min(468, W - Pad * 2), Pad + (Stacked ? BarH + 6 : 0), Mathf.Min(468, W - Pad * 2), BarH);
        static Rect Drawer => new Rect(W - Pad - Mathf.Min(388, W - Pad * 2), Top, Mathf.Min(388, W - Pad * 2), H - Top - Pad);
        static Rect SearchRect => new Rect(Drawer.x + 16, Drawer.y + 65, Drawer.width - 32, 38);
        static Rect Totals => new Rect(Pad, H - Pad - 84, Mathf.Min(482, W - Pad * 2), 84);
        bool FitsLeft => active == Pane.None || Totals.xMax + 12 < Drawer.x;
        static bool HasLegend => WeatherSystem.Instance != null && WeatherSystem.Instance.Ready && WeatherSystem.Instance.Overlay != WeatherOverlay.None;
        static Rect Legend => new Rect(Pad, Totals.y - 88, Totals.width, 78);

        static readonly Color Ink = new Color32(17, 32, 38, 250);
        static readonly Color Deep = new Color32(10, 23, 29, 255);
        static readonly Color Surface = new Color32(34, 54, 61, 255);
        static readonly Color Highlight = new Color32(48, 76, 82, 255);
        static readonly Color Rim = new Color32(161, 144, 103, 255);
        static readonly Color Rule = new Color32(63, 81, 85, 255);
        static readonly Color Gold = new Color32(244, 203, 127, 255);
        static readonly Color Paper = new Color32(251, 245, 225, 255);
        static readonly Color Mist = new Color32(181, 202, 203, 255);
        static readonly Color Mint = new Color32(137, 222, 191, 255);
        static readonly Color Warning = new Color32(255, 164, 121, 255);
        GUIStyle body, sub, head, strong, paragraph, center, caption, field;
        Font serif;
        string tip;

        void Styles()
        {
            if (body != null) return;
            GUIStyle Text(int size, bool bold = false, TextAnchor anchor = TextAnchor.MiddleLeft)
            {
                return new GUIStyle
                {
                    font = GUI.skin.label.font, fontSize = size, alignment = anchor,
                    fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                    clipping = TextClipping.Clip, richText = true, normal = { textColor = Color.white }
                };
            }
            body = Text(15);
            sub = Text(13);
            caption = Text(12, true);
            strong = Text(15, true);
            center = Text(14, true, TextAnchor.MiddleCenter);
            head = Text(22, true);
            serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Palatino Linotype", "Times New Roman", "Liberation Serif", "DejaVu Serif" }, 22);
            if (serif != null) head.font = serif;
            paragraph = Text(15, false, TextAnchor.UpperLeft);
            paragraph.wordWrap = true;
            field = new GUIStyle(body) { richText = false, padding = new RectOffset(10, 8, 0, 0) };
            CreateSymbols();
        }

        static Rect Inset(Rect r, float d) => new Rect(r.x + d, r.y + d, r.width - d * 2, r.height - d * 2);
        static void Fill(Rect r, Color colour, float radius = 0)
        {
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, colour, 0, radius);
        }

        static void Panel(Rect r)
        {
            Fill(new Rect(r.x - 1, r.y + 3, r.width + 2, r.height + 1), new Color(0, 0, 0, 0.28f), 10);
            Fill(r, Rim, 9);
            Fill(Inset(r, 1), Ink, 8);
        }

        static void Label(Rect r, string text, GUIStyle style, Color colour)
        {
            var old = GUI.contentColor;
            GUI.contentColor = colour;
            GUI.Label(r, text, style);
            GUI.contentColor = old;
        }

        static bool Hot(Rect r) => GUI.enabled && r.Contains(Event.current.mousePosition);
        bool Hit(Rect r, string hint = null)
        {
            if (Hot(r))
            {
                if (hint != null) tip = hint;
            }
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        bool Button(Rect r, string text, bool selected = false, string hint = null)
        {
            Fill(r, selected ? Gold : Hot(r) ? Highlight : Surface, 5);
            Label(r, text, center, selected ? Deep : Paper);
            return Hit(r, hint);
        }

        void Tooltip()
        {
            if (tip == null || Event.current.type != EventType.Repaint) return;
            float width = sub.CalcSize(new GUIContent(tip)).x + 24;
            var p = Event.current.mousePosition;
            var rect = new Rect(Mathf.Clamp(p.x - width / 2, 6, W - width - 6), p.y + 42 < H ? p.y + 16 : p.y - 38, width, 29);
            Fill(rect, Deep, 4);
            Label(new Rect(rect.x + 12, rect.y, width - 20, 29), tip, sub, Paper);
        }

        // Small, original line symbols. Rasterise once at 3x and tint at draw time.
        enum Glyph { Compass, Places, Layers, Ruler, Book, View, Help, Close, Pin, Search, Play, Pause }
        readonly Texture2D[] symbols = new Texture2D[12];

        void CreateSymbols()
        {
            const int side = 72;
            var pixels = new Color32[side * side];
            void Stroke(float x1, float y1, float x2, float y2, float width = 1.7f)
            {
                Vector2 a = new Vector2(x1, y1), d = new Vector2(x2, y2) - a;
                for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    var p = new Vector2((x + 0.5f) / 3, (y + 0.5f) / 3) - a;
                    var delta = p - d * Mathf.Clamp01(Vector2.Dot(p, d) / d.sqrMagnitude);
                    if (delta.sqrMagnitude <= width * width * 0.25f)
                        pixels[(side - 1 - y) * side + x] = new Color32(255, 255, 255, 255);
                }
            }
            void Path(params float[] pts)
            {
                for (int i = 2; i < pts.Length; i += 2) Stroke(pts[i - 2], pts[i - 1], pts[i], pts[i + 1]);
            }
            void Circle(float x, float y, float r)
            {
                for (int i = 0; i < 24; ++i)
                {
                    float a = i * Mathf.PI / 12, b = (i + 1) * Mathf.PI / 12;
                    Stroke(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, x + Mathf.Cos(b) * r, y + Mathf.Sin(b) * r, 1.3f);
                }
            }
            void Save(Glyph g)
            {
                var t = new Texture2D(side, side, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                t.SetPixels32(pixels);
                t.Apply(true, true);
                symbols[(int)g] = t;
                System.Array.Clear(pixels, 0, pixels.Length);
            }
            Circle(12,12,8);
            Path(12,1,15,12,12,23,9,12,12,1); Stroke(12,2,12,12,2.5f);
            Stroke(1,12,23,12,0.8f); Save(Glyph.Compass);
            Path(2,11,9,4,16,11,16,20,3,20,3,10); Path(7,20,7,14,11,14,11,20);
            Path(14,7,16,5,22,11,21,11,21,20,16,20); Save(Glyph.Places);
            Path(2,8,12,3,22,8,12,13,2,8); Path(2,12,12,17,22,12); Path(2,16,12,21,22,16); Save(Glyph.Layers);
            Path(2,15,15,2,22,9,9,22,2,15);
            for (int i = 0; i < 3; i++) Stroke(6+i*3,11-i*3,8+i*3,13-i*3);
            Save(Glyph.Ruler);
            Path(2,5,7,5,12,7,17,5,22,5,22,18,17,18,12,20,7,18,2,18,2,5); Stroke(12,7,12,20); Save(Glyph.Book);
            for (int i = 0; i < 3; i++)
            {
                int x = i == 1 ? 16 : 8, y = 5 + 7*i;
                Stroke(3,y,x-2,y); Stroke(x+2,y,21,y); Circle(x,y,2);
            }
            Save(Glyph.View);
            Circle(12,12,9.5f); Path(9,9,10,7,13,7,15,9,14,11,12,12,12,13); Stroke(12,16,12,16.5f,2); Save(Glyph.Help);
            Stroke(6,6,18,18); Stroke(6,18,18,6); Save(Glyph.Close);
            Circle(12,12,7); Stroke(12,1,12,7); Stroke(12,17,12,23); Stroke(1,12,7,12); Stroke(17,12,23,12); Save(Glyph.Pin);
            Circle(10,10,6.5f); Stroke(15,15,21,21,2); Save(Glyph.Search);
            for (int i = 0; i < 13; i++) Stroke(6+i,4+i*0.6f,6+i,20-i*0.6f);
            Save(Glyph.Play);
            Stroke(8,5,8,19,4); Stroke(16,5,16,19,4); Save(Glyph.Pause);
        }

        void Icon(Glyph symbol, float x, float y, float size, Color colour)
        {
            var old = GUI.color;
            GUI.color = colour;
            GUI.DrawTexture(new Rect(x - size/2, y - size/2, size, size), symbols[(int)symbol]);
            GUI.color = old;
        }

        void OnDestroy()
        {
            foreach (var t in symbols) if (t != null) Destroy(t);
            if (serif != null) Destroy(serif);
        }
    }
}
