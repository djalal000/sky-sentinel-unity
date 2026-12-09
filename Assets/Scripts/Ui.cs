using System.Collections.Generic;
using UnityEngine;

namespace SkySentinel
{
    /// <summary>
    /// Small immediate-mode UI kit on top of IMGUI: virtual 720-pixel-high layout inside the safe area,
    /// Inter font, panels, round buttons, icons, and multi-touch taps (works with fingers and mouse).
    /// </summary>
    public static class Ui
    {
        public static readonly Color Amber = new Color(1f, 0.70f, 0.28f);      // #ffb347
        public static readonly Color Gold = new Color(1f, 0.80f, 0.25f);
        public static readonly Color Panel = new Color(0.07f, 0.08f, 0.08f, 0.86f);
        public static readonly Color Line = new Color(1f, 1f, 1f, 0.28f);
        public static readonly Color Dim = new Color(1f, 1f, 1f, 0.6f);
        public static readonly Color Green = new Color(0.36f, 0.85f, 0.4f);
        public static readonly Color Red = new Color(1f, 0.35f, 0.3f);

        // ---------- layout
        public static float S = 1f;     // pixels per virtual unit
        public static Rect Safe;        // safe area in GUI coordinates
        public static float W => Safe.width / S;   // virtual width
        public static float H => Safe.height / S;  // virtual height (about 720)

        public static void BeginFrame()
        {
            Rect sa = Screen.safeArea;
            Safe = new Rect(sa.x, Screen.height - sa.yMax, sa.width, sa.height);
            S = Mathf.Max(0.5f, Safe.height / 720f);
        }

        public static Rect R(float x, float y, float w, float h) => new Rect(Safe.x + x * S, Safe.y + y * S, w * S, h * S);
        public static Vector2 ToVirtual(Vector2 gui) => new Vector2((gui.x - Safe.x) / S, (gui.y - Safe.y) / S);

        // ---------- fonts & styles
        static Font bold, black, medium;
        static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
        public enum F { Bold, Black, Medium }

        static Font Fnt(F f)
        {
            if (!bold)
            {
                bold = Resources.Load<Font>("Fonts/Inter-Bold");
                black = Resources.Load<Font>("Fonts/Inter-ExtraBold");
                medium = Resources.Load<Font>("Fonts/Inter-Medium");
            }
            var r = f == F.Black ? black : f == F.Medium ? medium : bold;
            return r ? r : GUI.skin.font;
        }

        public static GUIStyle Style(float size, TextAnchor anchor, F f = F.Bold, bool wrap = false)
        {
            int px = Mathf.Max(6, Mathf.RoundToInt(size * S));
            int key = px * 1000 + (int)anchor * 10 + (int)f + (wrap ? 500000000 : 0);
            if (styles.TryGetValue(key, out var st)) return st;
            st = new GUIStyle(GUI.skin.label)
            {
                font = Fnt(f), fontSize = px, alignment = anchor, wordWrap = wrap, richText = false, clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0)
            };
            st.normal.textColor = Color.white;
            styles[key] = st;
            return st;
        }

        /// <summary>Letter-spaced caps like the web CSS (hair spaces between letters).</summary>
        public static string Sp(string s, int n = 1)
        {
            var sb = new System.Text.StringBuilder(s.Length * (n + 1));
            string gap = new string(' ', n);
            for (int i = 0; i < s.Length; i++) { sb.Append(s[i]); if (i < s.Length - 1) sb.Append(gap); }
            return sb.ToString();
        }

        // ---------- drawing (all rects are virtual)
        public static void Fill(float x, float y, float w, float h, Color c) => FillPx(R(x, y, w, h), c);
        public static void FillPx(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, Mats.White); GUI.color = o; }

        public static void Frame(float x, float y, float w, float h, Color c, float t = 1.5f)
        {
            float tp = Mathf.Max(1f, t * S) / S;
            Fill(x, y, w, tp, c); Fill(x, y + h - tp, w, tp, c); Fill(x, y, tp, h, c); Fill(x + w - tp, y, tp, h, c);
        }

        public static void Gradient(float x, float y, float w, float h, Color left, Color right)
        {
            var o = GUI.color;
            int steps = 24;
            for (int i = 0; i < steps; i++)
            {
                GUI.color = Color.Lerp(left, right, i / (steps - 1f));
                GUI.DrawTexture(R(x + w * i / steps, y, w / steps + 0.5f, h), Mats.White);
            }
            GUI.color = o;
        }

        public static void VGradient(float x, float y, float w, float h, Color top, Color bottom)
        {
            var o = GUI.color;
            int steps = 24;
            for (int i = 0; i < steps; i++)
            {
                GUI.color = Color.Lerp(top, bottom, i / (steps - 1f));
                GUI.DrawTexture(R(x, y + h * i / steps, w, h / steps + 0.5f), Mats.White);
            }
            GUI.color = o;
        }

        public static void Tex(Texture t, float x, float y, float w, float h, Color c)
        {
            var o = GUI.color; GUI.color = c; GUI.DrawTexture(R(x, y, w, h), t); GUI.color = o;
        }

        public static void Icon(string name, float cx, float cy, float size, Color c) => Tex(Icons.Get(name), cx - size / 2, cy - size / 2, size, size, c);

        public static void Disc(float cx, float cy, float r, Color c) => Tex(Mats.Disc, cx - r, cy - r, r * 2, r * 2, c);
        public static void RingC(float cx, float cy, float r, Color c, bool thick = false) => Tex(thick ? Mats.RingThick : Mats.RingThin, cx - r, cy - r, r * 2, r * 2, c);

        /// <summary>Progress ring (cooldowns): draws dots around the circle up to 'frac'.</summary>
        public static void Arc(float cx, float cy, float r, float frac, Color c, float dot = 3f)
        {
            int n = 48;
            for (int i = 0; i < n; i++)
            {
                if (i / (float)n > frac) break;
                float a = (-90 + i * 360f / n) * Mathf.Deg2Rad;
                Disc(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r, dot, c);
            }
        }

        public static void Text(float x, float y, float w, float h, string s, float size, Color c, TextAnchor a = TextAnchor.MiddleLeft, F f = F.Bold, bool shadow = true, bool wrap = false)
        {
            var st = Style(size, a, f, wrap);
            Rect r = R(x, y, w, h);
            var o = GUI.color;
            if (shadow)
            {
                GUI.color = new Color(0, 0, 0, c.a * 0.55f);
                GUI.Label(new Rect(r.x + 1.5f * S, r.y + 1.5f * S, r.width, r.height), s, st);
            }
            GUI.color = c;
            GUI.Label(r, s, st);
            GUI.color = o;
        }

        public static float TextWidth(string s, float size, F f = F.Bold)
        {
            var st = Style(size, TextAnchor.MiddleLeft, f);
            return st.CalcSize(new GUIContent(s)).x / S;
        }

        // ---------- input (taps are claimed by the first widget that asks for them)
        public class Ptr { public int id; public Vector2 pos, start, last; public bool isNew; public string owner; public bool claimed; }
        public static readonly Dictionary<int, Ptr> Ptrs = new Dictionary<int, Ptr>();
        static readonly HashSet<int> seen = new HashSet<int>();
        static readonly List<int> gone = new List<int>();
        public static Vector2 Hover; // virtual mouse position (desktop)

        public static void PollInput()
        {
            var list = InputHub.Poll();
            seen.Clear();
            foreach (var p in list)
            {
                seen.Add(p.id);
                Vector2 v = ToVirtual(p.pos);
                if (!Ptrs.TryGetValue(p.id, out var ptr))
                {
                    ptr = new Ptr { id = p.id, pos = v, start = v, last = v, isNew = true };
                    Ptrs[p.id] = ptr;
                }
                else { ptr.last = ptr.pos; ptr.pos = v; }
            }
            gone.Clear();
            foreach (var k in Ptrs.Keys) if (!seen.Contains(k)) gone.Add(k);
            foreach (var k in gone) Ptrs.Remove(k);
            if (InputHub.HasMouse) Hover = ToVirtual(InputHub.MousePos);
        }

        public static void EndFrame() { foreach (var p in Ptrs.Values) p.isNew = false; }

        static bool Contains(float x, float y, float w, float h, Vector2 p) => p.x >= x && p.x <= x + w && p.y >= y && p.y <= y + h;

        /// <summary>True on the frame a finger/mouse goes down inside the rect.</summary>
        public static bool Tap(float x, float y, float w, float h, string id = "tap")
        {
            if (Event.current.type != EventType.Repaint) return false;
            foreach (var p in Ptrs.Values)
                if (p.isNew && !p.claimed && Contains(x, y, w, h, p.start)) { p.claimed = true; p.owner = id; Sfx.I?.Play("click", 0.25f); return true; }
            return false;
        }

        /// <summary>True while a finger that started inside the rect is still down (for FIRE).</summary>
        public static bool Held(float x, float y, float w, float h, string id)
        {
            if (Event.current.type != EventType.Repaint) return false;
            bool any = false;
            foreach (var p in Ptrs.Values)
            {
                if (p.isNew && !p.claimed && Contains(x, y, w, h, p.start)) { p.claimed = true; p.owner = id; }
                if (p.owner == id) any = true;
            }
            return any;
        }

        public static bool Hovered(float x, float y, float w, float h) => InputHub.HasMouse && Contains(x, y, w, h, Hover);

        /// <summary>Square-ish outlined button like the web menus.</summary>
        public static bool Button(float x, float y, float w, float h, string label, float size = 18, Color? col = null, bool primary = false, bool enabled = true)
        {
            Color c = col ?? Color.white;
            bool hov = Hovered(x, y, w, h);
            if (primary) Fill(x, y, w, h, new Color(c.r, c.g, c.b, enabled ? 1f : 0.35f));
            else Fill(x, y, w, h, new Color(0.05f, 0.06f, 0.06f, hov ? 0.85f : 0.6f));
            Frame(x, y, w, h, new Color(c.r, c.g, c.b, enabled ? (hov ? 1f : 0.75f) : 0.3f), 2f);
            Text(x, y, w, h, Sp(label, 2), size, primary ? new Color(0.08f, 0.08f, 0.08f) : new Color(c.r, c.g, c.b, enabled ? 1f : 0.4f), TextAnchor.MiddleCenter, F.Bold, !primary);
            return enabled && Tap(x, y, w, h, label);
        }
    }
}
