using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkySentinel
{
    /// <summary>
    /// Vector icons rasterized at startup (signed-distance shapes on a 48x48 grid, like the web SVGs).
    /// White with alpha, so they can be tinted with GUI.color.
    /// </summary>
    public static class Icons
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        const int Px = 96;

        class Canvas
        {
            public readonly List<Func<Vector2, float>> shapes = new List<Func<Vector2, float>>();
            public void Seg(float x0, float y0, float x1, float y1, float w)
            {
                Vector2 a = new Vector2(x0, y0), b = new Vector2(x1, y1);
                shapes.Add(p =>
                {
                    Vector2 pa = p - a, ba = b - a;
                    float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
                    return (pa - ba * h).magnitude - w * 0.5f;
                });
            }
            public void Line(float w, params float[] xy) { for (int i = 0; i + 3 < xy.Length; i += 2) Seg(xy[i], xy[i + 1], xy[i + 2], xy[i + 3], w); }
            public void Box(float x, float y, float w, float h, float round = 0)
            {
                Vector2 c = new Vector2(x + w / 2, y + h / 2), he = new Vector2(w / 2 - round, h / 2 - round);
                shapes.Add(p =>
                {
                    Vector2 d = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - he;
                    return new Vector2(Mathf.Max(d.x, 0), Mathf.Max(d.y, 0)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0) - round;
                });
            }
            public void BoxLine(float x, float y, float w, float h, float t, float round = 0)
            {
                Vector2 c = new Vector2(x + w / 2, y + h / 2), he = new Vector2(w / 2 - round, h / 2 - round);
                shapes.Add(p =>
                {
                    Vector2 d = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - he;
                    float sd = new Vector2(Mathf.Max(d.x, 0), Mathf.Max(d.y, 0)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0) - round;
                    return Mathf.Abs(sd) - t * 0.5f;
                });
            }
            public void Circle(float x, float y, float r) { Vector2 c = new Vector2(x, y); shapes.Add(p => (p - c).magnitude - r); }
            public void Ring(float x, float y, float r, float t) { Vector2 c = new Vector2(x, y); shapes.Add(p => Mathf.Abs((p - c).magnitude - r) - t * 0.5f); }
            public void Arc(float x, float y, float r, float a0, float a1, float t)
            {
                int n = 24; float px = 0, py = 0;
                for (int i = 0; i <= n; i++)
                {
                    float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad;
                    float qx = x + Mathf.Cos(a) * r, qy = y + Mathf.Sin(a) * r;
                    if (i > 0) Seg(px, py, qx, qy, t);
                    px = qx; py = qy;
                }
            }
            public void Poly(params float[] xy)
            {
                var pts = new Vector2[xy.Length / 2];
                for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
                shapes.Add(p =>
                {
                    float d = float.MaxValue; bool inside = false;
                    for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
                    {
                        Vector2 a = pts[j], b = pts[i];
                        Vector2 pa = p - a, ba = b - a;
                        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
                        d = Mathf.Min(d, (pa - ba * h).magnitude);
                        if (((a.y > p.y) != (b.y > p.y)) && (p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)) inside = !inside;
                    }
                    return inside ? -d : d;
                });
            }
            public void PolyLine(float w, params float[] xy) { Line(w, xy); Seg(xy[xy.Length - 2], xy[xy.Length - 1], xy[0], xy[1], w); }

            public Texture2D Bake()
            {
                var tex = new Texture2D(Px, Px, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color32[Px * Px];
                float unit = 48f / Px;
                for (int y = 0; y < Px; y++)
                    for (int x = 0; x < Px; x++)
                    {
                        Vector2 p = new Vector2((x + 0.5f) * unit, (Px - 1 - y + 0.5f) * unit); // texture rows go bottom-up
                        float a = 0;
                        foreach (var s in shapes) a = Mathf.Max(a, Mathf.Clamp01(0.5f - s(p) / unit));
                        px[y * Px + x] = new Color32(255, 255, 255, (byte)(a * 255));
                    }
                tex.SetPixels32(px);
                tex.Apply();
                return tex;
            }
        }

        public static Texture2D Get(string name)
        {
            if (cache.TryGetValue(name, out var t) && t) return t;
            var c = new Canvas();
            switch (name)
            {
                case "gun": // three bullets
                    for (int i = 0; i < 3; i++) { float y = 13 + i * 8; c.Box(10, y, 20, 6, 1); c.Poly(30, y, 38, y + 3, 30, y + 6); }
                    break;
                case "can": // shell
                    c.Box(9, 19, 20, 10, 1); c.Poly(29, 19, 39, 24, 29, 29); c.Box(25, 18, 2.5f, 12);
                    break;
                case "mis": // missile in a launch bracket
                    c.Box(13, 22, 20, 4, 2); c.Poly(33, 22, 38, 24, 33, 26); c.Poly(13, 22, 9, 17, 16, 22); c.Poly(13, 26, 9, 31, 16, 26);
                    c.Line(2.2f, 37, 12, 41, 12, 41, 17); c.Line(2.2f, 37, 36, 41, 36, 41, 31);
                    break;
                case "med":
                    c.BoxLine(8, 14, 32, 24, 3, 3); c.Line(3, 18, 14, 18, 9, 30, 9, 30, 14); c.Box(22, 19, 4, 14); c.Box(17, 24, 14, 4);
                    break;
                case "grn":
                    c.Circle(22, 29, 11); c.Box(19, 13, 8, 6, 1); c.Line(3, 27, 15, 36, 12, 36, 12, 38, 22); c.Ring(33, 13, 3.5f, 2.2f);
                    break;
                case "drn":
                    c.Seg(13, 13, 35, 35, 3.2f); c.Seg(35, 13, 13, 35, 3.2f); c.Box(19, 19, 10, 10, 2);
                    foreach (var p in new[] { new Vector2(12, 12), new Vector2(36, 12), new Vector2(12, 36), new Vector2(36, 36) }) c.Ring(p.x, p.y, 6, 2.4f);
                    break;
                case "heart":
                    c.PolyLine(2.6f, 24, 4, 41, 14, 41, 34, 24, 44, 7, 34, 7, 14);
                    c.Circle(19.5f, 21, 5.2f); c.Circle(28.5f, 21, 5.2f); c.Poly(14.6f, 23, 33.4f, 23, 24, 34);
                    c.Box(22.6f, 17, 2.8f, 9); c.Box(19.5f, 20.1f, 9, 2.8f);
                    break;
                case "heart_plus": // the cross cut-out is drawn by the caller in black
                    break;
                case "ammo": c.Line(2.6f, 10, 40, 10, 18, 16, 10, 22, 18, 22, 40, 10, 40); c.Line(2.6f, 26, 40, 26, 18, 32, 10, 38, 18, 38, 40, 26, 40); c.Seg(8, 44, 40, 44, 2.6f); break;
                case "reload": c.Arc(24, 24, 14, -45, 250, 2.8f); c.Line(2.8f, 36, 6, 36, 15, 27, 15); break;
                case "blast": c.PolyLine(2.4f, 24, 4, 28, 14, 38, 10, 34, 20, 44, 24, 34, 28, 38, 38, 28, 34, 24, 44, 20, 34, 10, 38, 14, 28, 4, 24, 14, 20, 10, 10, 20, 14); break;
                case "armor": c.PolyLine(2.6f, 24, 4, 40, 10, 40, 22, 34, 36, 24, 44, 14, 36, 8, 22, 8, 10); c.Line(2.8f, 17, 24, 22, 29, 31, 19); break;
                case "radio": c.BoxLine(12, 16, 24, 26, 2.6f, 3); c.Seg(18, 16, 30, 4, 2.6f); c.Seg(18, 26, 30, 26, 2.6f); c.Seg(18, 33, 30, 33, 2.6f); break;
                case "bino": c.Ring(15, 30, 7, 3); c.Ring(33, 30, 7, 3); c.Box(10, 14, 8, 14, 2); c.Box(30, 14, 8, 14, 2); c.Box(18, 22, 12, 5); break;
                case "lock": c.Box(13, 22, 22, 18, 2); c.Arc(24, 22, 7, 180, 360, 3); break;
                case "star": c.Poly(Star(24, 25, 20, 8.5f)); break;
                case "diamond": c.Poly(24, 6, 42, 24, 24, 42, 6, 24); break;
                case "play": c.Poly(12, 6, 40, 24, 12, 42); break;
                case "back": c.Seg(10, 24, 38, 24, 3.2f); c.Line(3.2f, 20, 14, 10, 24, 20, 34); break;
                case "pause": c.Box(12, 8, 8, 32, 1); c.Box(28, 8, 8, 32, 1); break;
                case "chev": c.Poly(14, 18, 34, 18, 24, 30); break;
                case "plane": c.Poly(24, 4, 27, 18, 44, 26, 44, 30, 27, 26, 26, 38, 32, 42, 32, 45, 24, 43, 16, 45, 16, 42, 22, 38, 21, 26, 4, 30, 4, 26, 21, 18); break;
                case "pin": c.Circle(24, 17, 11); c.Poly(14, 22, 34, 22, 24, 42); break;
                case "tri": c.Poly(24, 8, 42, 40, 6, 40); break;
                default: c.Circle(24, 24, 12); break;
            }
            var tex = c.Bake();
            cache[name] = tex;
            return tex;
        }

        static float[] Star(float cx, float cy, float ro, float ri)
        {
            var r = new float[20];
            for (int i = 0; i < 10; i++)
            {
                float a = (-90 + i * 36) * Mathf.Deg2Rad, rad = i % 2 == 0 ? ro : ri;
                r[i * 2] = cx + Mathf.Cos(a) * rad; r[i * 2 + 1] = cy + Mathf.Sin(a) * rad;
            }
            return r;
        }
    }
}
