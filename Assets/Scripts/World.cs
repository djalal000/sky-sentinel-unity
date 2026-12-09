using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SkySentinel
{
    /// <summary>
    /// Procedural desert battlefield in the style of the web version: sand, asphalt roads with
    /// yellow dashes, the refuge compound, colorful flat-roof houses, red hangar, water tower,
    /// watchtowers, palms, leafy trees, rocks and scattered debris. Static geometry is merged into
    /// a few meshes, and building/tree shadows are baked as transparent ground polygons.
    /// </summary>
    public class World
    {
        public const float Size = 700f;
        public readonly List<Bounds> Buildings = new List<Bounds>();
        public readonly List<Vector3> BarrelSpots = new List<Vector3>();
        public readonly List<Vector3> FriendSpots = new List<Vector3>();
        public readonly List<Vector3> CoverSpots = new List<Vector3>();
        public readonly List<Vector3> PerchSpots = new List<Vector3>();
        public readonly List<Vector3[]> Routes = new List<Vector3[]>();
        public Vector3 Compound = Vector3.zero;
        public Transform Root;

        public static readonly Vector3 SunDir = new Vector3(-0.5f, 0.78f, 0.38f).normalized;
        public static Vector3 ShadowDir => new Vector3(-SunDir.x, 0, -SunDir.z) / SunDir.y; // ground offset per meter of height

        readonly System.Random rng = new System.Random(11);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        // Two asphalt roads: A runs diagonally north of the refuge, B crosses it east of the refuge.
        static readonly Vector2 RoadADir = new Vector2(Mathf.Cos(32 * Mathf.Deg2Rad), Mathf.Sin(32 * Mathf.Deg2Rad));
        static readonly Vector2 RoadAPt = new Vector2(-20, 48);
        static readonly Vector2 RoadBDir = new Vector2(-Mathf.Sin(32 * Mathf.Deg2Rad), Mathf.Cos(32 * Mathf.Deg2Rad));
        static readonly Vector2 RoadBPt = new Vector2(62, 0);
        const float RoadHalf = 5.5f;

        static float LineDist(Vector2 p, Vector2 pt, Vector2 dir) { Vector2 d = p - pt; return Mathf.Abs(d.x * dir.y - d.y * dir.x); }
        public static bool OnRoad(float x, float z, float pad = 0f)
        {
            Vector2 p = new Vector2(x, z);
            return LineDist(p, RoadAPt, RoadADir) < RoadHalf + pad || LineDist(p, RoadBPt, RoadBDir) < RoadHalf + pad;
        }

        static readonly Color[] Walls =
        {
            new Color(0.93f, 0.89f, 0.80f), new Color(0.88f, 0.80f, 0.66f), new Color(0.97f, 0.96f, 0.93f),
            new Color(0.92f, 0.74f, 0.76f), new Color(0.62f, 0.76f, 0.90f), new Color(0.80f, 0.58f, 0.46f),
            new Color(0.90f, 0.86f, 0.74f), new Color(0.72f, 0.80f, 0.86f)
        };

        MeshBuilder shadows;

        public void Build()
        {
            Root = new GameObject("World").transform;
            shadows = new MeshBuilder();

            var ground = new MeshBuilder();
            BuildGround(ground);
            ground.BuildObject("Ground", Root);

            var roads = new MeshBuilder();
            BuildRoads(roads);
            roads.BuildObject("Roads", Root);

            var mb = new MeshBuilder();
            BuildCompound(mb);
            BuildVillage(mb);
            BuildLandmarks(mb);
            BuildNature(mb);
            mb.BuildObject("Structures", Root);

            var details = new MeshBuilder();
            BuildDebris(details);
            details.BuildObject("Details", Root);

            var sgo = new GameObject("Shadows");
            sgo.transform.SetParent(Root, false);
            sgo.AddComponent<MeshFilter>().sharedMesh = shadows.Build("shadows");
            var sr = sgo.AddComponent<MeshRenderer>();
            sr.sharedMaterial = Mats.Shadow;
            sr.shadowCastingMode = ShadowCastingMode.Off;
            sr.receiveShadows = false;

            BuildRoutes();
        }

        // ------------------------------------------------------------ ground
        void BuildGround(MeshBuilder b)
        {
            Color sand = new Color(0.83f, 0.70f, 0.50f), sandLight = new Color(0.90f, 0.80f, 0.61f), sandDark = new Color(0.72f, 0.58f, 0.40f);
            Color packed = new Color(0.76f, 0.67f, 0.52f);
            b.AddGrid(175, Size, (x, z) =>
            {
                float p = Mathf.PerlinNoise(x * 0.008f + 31f, z * 0.008f + 7f);
                float q = Mathf.PerlinNoise(x * 0.04f + 3f, z * 0.04f + 91f);
                float k = Mathf.PerlinNoise(x * 0.18f + 50f, z * 0.18f + 12f);
                Color col = Color.Lerp(sandDark, sandLight, p);
                col = Color.Lerp(col, sand, 0.45f + 0.3f * q);
                // wind streaks
                float streak = Mathf.PerlinNoise(x * 0.004f + z * 0.02f, z * 0.004f - x * 0.02f);
                col = Color.Lerp(col, sandLight, Mathf.SmoothStep(0.55f, 0.8f, streak) * 0.35f);
                float dc = Mathf.Sqrt(x * x + z * z);
                col = Color.Lerp(packed, col, Mathf.SmoothStep(18f, 30f, dc));
                if (OnRoad(x, z, 3f)) col = Color.Lerp(col, sandDark, 0.25f);
                col *= 0.94f + 0.12f * k;
                return MeshBuilder.Col(col);
            });
            Color far = new Color(0.78f, 0.65f, 0.46f);
            float h = Size * 0.5f, f = 3000f;
            b.Quad(new Vector3(-f, -0.05f, h), new Vector3(-f, -0.05f, f), new Vector3(f, -0.05f, f), new Vector3(f, -0.05f, h), Vector3.up, MeshBuilder.Col(far));
            b.Quad(new Vector3(-f, -0.05f, -f), new Vector3(-f, -0.05f, -h), new Vector3(f, -0.05f, -h), new Vector3(f, -0.05f, -f), Vector3.up, MeshBuilder.Col(far));
            b.Quad(new Vector3(-f, -0.05f, -h), new Vector3(-f, -0.05f, h), new Vector3(-h, -0.05f, h), new Vector3(-h, -0.05f, -h), Vector3.up, MeshBuilder.Col(far));
            b.Quad(new Vector3(h, -0.05f, -h), new Vector3(h, -0.05f, h), new Vector3(f, -0.05f, h), new Vector3(f, -0.05f, -h), Vector3.up, MeshBuilder.Col(far));
        }

        void RoadStrip(MeshBuilder b, Vector2 pt, Vector2 dir, float from, float to)
        {
            Vector3 d = new Vector3(dir.x, 0, dir.y), n = new Vector3(-dir.y, 0, dir.x);
            Vector3 c = new Vector3(pt.x, 0, pt.y);
            Color32 asphalt = MeshBuilder.Col(new Color(0.30f, 0.30f, 0.31f));
            Color32 shoulder = MeshBuilder.Col(new Color(0.55f, 0.50f, 0.42f));
            Color32 dash = MeshBuilder.Col(new Color(0.95f, 0.78f, 0.22f));
            Color32 edge = MeshBuilder.Col(new Color(0.85f, 0.84f, 0.80f));
            float y = 0.04f;
            Vector3 a0 = c + d * from, a1 = c + d * to;
            b.Quad(a0 - n * (RoadHalf + 1.6f) + Vector3.up * (y - 0.01f), a1 - n * (RoadHalf + 1.6f) + Vector3.up * (y - 0.01f), a1 + n * (RoadHalf + 1.6f) + Vector3.up * (y - 0.01f), a0 + n * (RoadHalf + 1.6f) + Vector3.up * (y - 0.01f), Vector3.up, shoulder);
            b.Quad(a0 - n * RoadHalf + Vector3.up * y, a1 - n * RoadHalf + Vector3.up * y, a1 + n * RoadHalf + Vector3.up * y, a0 + n * RoadHalf + Vector3.up * y, Vector3.up, asphalt);
            for (float s = from; s < to; s += 7f)
            {
                Vector3 p0 = c + d * s + Vector3.up * (y + 0.01f), p1 = c + d * (s + 3f) + Vector3.up * (y + 0.01f);
                b.Quad(p0 - n * 0.18f, p1 - n * 0.18f, p1 + n * 0.18f, p0 + n * 0.18f, Vector3.up, dash);
            }
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 o = n * side * (RoadHalf - 0.4f) + Vector3.up * (y + 0.01f);
                b.Quad(a0 + o - n * 0.1f, a1 + o - n * 0.1f, a1 + o + n * 0.1f, a0 + o + n * 0.1f, Vector3.up, edge);
            }
        }

        void BuildRoads(MeshBuilder b)
        {
            RoadStrip(b, RoadAPt, RoadADir, -500, 500);
            RoadStrip(b, RoadBPt, RoadBDir, -500, 500);
            // dirt track from the refuge gate to road A
            Color32 dirt = MeshBuilder.Col(new Color(0.70f, 0.58f, 0.42f));
            b.Flat(new Vector3(0, 0.035f, 30), 6, 30, 0, dirt);
        }

        void BuildRoutes()
        {
            // vehicles drive in along a road from the map edge and stop close to the refuge
            Vector2[] pts = { RoadAPt, RoadAPt, RoadBPt, RoadBPt };
            Vector2[] dirs = { RoadADir, -RoadADir, RoadBDir, -RoadBDir };
            for (int i = 0; i < 4; i++)
            {
                Vector2 pt = pts[i], dir = dirs[i];
                float sNear = Vector2.Dot(-pt, dir); // closest point on the road to the refuge
                Vector2 start = pt + dir * (sNear + 320f), stop = pt + dir * (sNear + 55f);
                Vector3 side = new Vector3(-dir.y, 0, dir.x) * 2.4f;
                Routes.Add(new[] { new Vector3(start.x, 0, start.y) - side, new Vector3(stop.x, 0, stop.y) - side });
            }
        }

        // ------------------------------------------------------------ shadows
        void ShadowOfBox(Vector3 basePos, Vector3 size, float yaw, float alpha = 0.32f)
        {
            Quaternion q = Quaternion.Euler(0, yaw, 0);
            Vector3 hx = q * Vector3.right * (size.x * 0.5f), hz = q * Vector3.forward * (size.z * 0.5f);
            Vector3 off = ShadowDir * size.y;
            var pts = new List<Vector2>(8);
            foreach (var c in new[] { -hx - hz, -hx + hz, hx + hz, hx - hz })
            {
                Vector3 p = basePos + c;
                pts.Add(new Vector2(p.x, p.z));
                pts.Add(new Vector2(p.x + off.x, p.z + off.z));
            }
            Hull(pts, alpha);
        }

        void ShadowOfDisc(Vector3 center, float radius, float height, float alpha = 0.26f)
        {
            Vector3 off = ShadowDir * height;
            var pts = new List<Vector2>(16);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                pts.Add(new Vector2(center.x + off.x + Mathf.Cos(a) * radius, center.z + off.z + Mathf.Sin(a) * radius));
            }
            Hull(pts, alpha);
        }

        void ShadowOfPole(Vector3 basePos, float height, float width, float alpha = 0.25f)
        {
            Vector3 off = ShadowDir * height;
            Vector3 n = Vector3.Cross(Vector3.up, off.normalized) * width * 0.5f;
            Vector3 y = Vector3.up * 0.06f;
            shadows.Quad(basePos - n + y, basePos + off - n + y, basePos + off + n + y, basePos + n + y, Vector3.up, ShadowCol(alpha));
        }

        static Color32 ShadowCol(float a) => new Color32(20, 16, 12, (byte)(a * 255));

        void Hull(List<Vector2> pts, float alpha)
        {
            pts.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            var h = new List<Vector2>();
            for (int pass = 0; pass < 2; pass++)
            {
                int start = h.Count;
                for (int i = 0; i < pts.Count; i++)
                {
                    var p = pass == 0 ? pts[i] : pts[pts.Count - 1 - i];
                    while (h.Count >= start + 2 && Cross(h[h.Count - 2], h[h.Count - 1], p) <= 0) h.RemoveAt(h.Count - 1);
                    h.Add(p);
                }
                h.RemoveAt(h.Count - 1);
            }
            if (h.Count < 3) return;
            Color32 col = ShadowCol(alpha);
            float y = 0.06f;
            Vector3 c0 = new Vector3(h[0].x, y, h[0].y);
            for (int i = 1; i < h.Count - 1; i++)
                shadows.Tri(c0, new Vector3(h[i].x, y, h[i].y), new Vector3(h[i + 1].x, y, h[i + 1].y), col);
        }
        static float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);

        // ------------------------------------------------------------ helpers
        void AddBuilding(Vector3 pos, Vector3 size) { Buildings.Add(new Bounds(pos + Vector3.up * size.y * 0.5f, size)); }

        void Sandbags(MeshBuilder b, Vector3 a, Vector3 c, int rows = 3)
        {
            Color32 bag = MeshBuilder.Col(new Color(0.80f, 0.71f, 0.50f));
            Color32 bag2 = MeshBuilder.Col(new Color(0.71f, 0.62f, 0.43f));
            Vector3 d = c - a; float len = d.magnitude; float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            int nBags = Mathf.Max(1, Mathf.RoundToInt(len / 1.1f));
            for (int row = 0; row < rows; row++)
                for (int i = 0; i < nBags; i++)
                {
                    float tt = (i + (row % 2) * 0.5f + 0.5f) / nBags;
                    if (tt > 1f) continue;
                    b.Box(a + d * tt + Vector3.up * row * 0.42f, new Vector3(0.9f, 0.42f, 1.05f), yaw, (i + row) % 2 == 0 ? bag : bag2);
                }
            Vector3 mid = (a + c) * 0.5f;
            ShadowOfBox(mid, new Vector3(1f, rows * 0.42f, len), yaw, 0.22f);
        }

        void Fence(MeshBuilder b, Vector3 a, Vector3 c)
        {
            Color32 post = MeshBuilder.Col(new Color(0.42f, 0.40f, 0.38f));
            Vector3 d = c - a; float len = d.magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(len / 3f));
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            for (int i = 0; i <= n; i++)
            {
                Vector3 p = a + d * (i / (float)n);
                b.Box(p, new Vector3(0.12f, 1.8f, 0.12f), 0, post);
                ShadowOfPole(p, 1.8f, 0.12f, 0.2f);
            }
            b.Box(a + d * 0.5f + Vector3.up * 1.6f, new Vector3(0.05f, 0.05f, len), yaw, post, false);
            b.Box(a + d * 0.5f + Vector3.up * 0.9f, new Vector3(0.05f, 0.05f, len), yaw, post, false);
        }

        void Watchtower(MeshBuilder b, Vector3 tw)
        {
            Color32 wood = MeshBuilder.Col(new Color(0.50f, 0.36f, 0.22f));
            for (int i = 0; i < 4; i++)
            {
                float ox = (i % 2 == 0 ? -1.3f : 1.3f), oz = (i < 2 ? -1.3f : 1.3f);
                b.Box(tw + new Vector3(ox, 0, oz), new Vector3(0.3f, 6.5f, 0.3f), 0, wood);
            }
            b.Box(tw + Vector3.up * 6.2f, new Vector3(3.4f, 0.3f, 3.4f), 0, wood);
            b.Box(tw + Vector3.up * 6.5f + new Vector3(0, 0, -1.6f), new Vector3(3.4f, 1.0f, 0.2f), 0, wood);
            b.Box(tw + Vector3.up * 6.5f + new Vector3(-1.6f, 0, 0), new Vector3(0.2f, 1.0f, 3.4f), 0, wood);
            for (int i = 0; i < 4; i++)
            {
                float ox = (i % 2 == 0 ? -1.4f : 1.4f), oz = (i < 2 ? -1.4f : 1.4f);
                b.Box(tw + new Vector3(ox, 6.5f, oz), new Vector3(0.2f, 1.7f, 0.2f), 0, wood);
            }
            b.Cyl(tw + Vector3.up * 8.2f, 2.7f, 0f, 1.4f, 4, MeshBuilder.Col(new Color(0.95f, 0.45f, 0.15f)));
            ShadowOfBox(tw, new Vector3(3.2f, 9f, 3.2f), 0, 0.2f);
            PerchSpots.Add(tw + Vector3.up * 9.6f);
        }

        // ------------------------------------------------------------ the refuge
        void BuildCompound(MeshBuilder b)
        {
            b.Flat(new Vector3(0, 0.03f, 0), 36, 36, 0, MeshBuilder.Col(new Color(0.74f, 0.70f, 0.62f)));
            float s = 15f;
            Sandbags(b, new Vector3(-s, 0, -s), new Vector3(s, 0, -s));
            Sandbags(b, new Vector3(-s, 0, -s), new Vector3(-s, 0, s));
            Sandbags(b, new Vector3(s, 0, -s), new Vector3(s, 0, s));
            Sandbags(b, new Vector3(-s, 0, s), new Vector3(-4, 0, s));
            Sandbags(b, new Vector3(4, 0, s), new Vector3(s, 0, s));
            for (int i = 0; i < 3; i++)
                b.Box(new Vector3(-3f + i * 3f, 0, s + 6f), new Vector3(2.4f, 1.0f, 0.7f), 0, MeshBuilder.Col(i % 2 == 0 ? new Color(0.96f, 0.80f, 0.16f) : new Color(0.93f, 0.93f, 0.9f)));
            // medic shelter (old depot)
            Vector3 dp = new Vector3(-6, 0, -6);
            b.Box(dp, new Vector3(10, 4.2f, 8), 0, MeshBuilder.Col(new Color(0.85f, 0.80f, 0.68f)), true, MeshBuilder.Col(new Color(0.62f, 0.60f, 0.56f)));
            b.Box(dp + Vector3.up * 4.2f, new Vector3(10.4f, 0.4f, 8.4f), 0, MeshBuilder.Col(new Color(0.66f, 0.64f, 0.58f)));
            b.Box(new Vector3(-3, 4.6f, -8), new Vector3(1.2f, 1.2f, 1.2f), 0, MeshBuilder.Col(new Color(0.3f, 0.3f, 0.32f), 0.35f));
            b.Flat(new Vector3(-6, 4.62f, -5), 4.6f, 1.3f, 0, MeshBuilder.Col(new Color(0.88f, 0.12f, 0.12f)));
            b.Flat(new Vector3(-6, 4.62f, -5), 1.3f, 4.6f, 0, MeshBuilder.Col(new Color(0.88f, 0.12f, 0.12f)));
            AddBuilding(dp, new Vector3(10, 4.6f, 8));
            ShadowOfBox(dp, new Vector3(10, 4.6f, 8), 0);
            PerchSpots.Add(dp + new Vector3(3, 4.7f, 2));

            Watchtower(b, new Vector3(12, 0, -12));
            Color32 crate = MeshBuilder.Col(new Color(0.58f, 0.44f, 0.26f));
            Color32 olive = MeshBuilder.Col(new Color(0.38f, 0.44f, 0.26f));
            b.Box(new Vector3(6, 0, 4), new Vector3(1.4f, 1.4f, 1.4f), 10, crate);
            b.Box(new Vector3(7.5f, 0, 4.4f), new Vector3(1.4f, 1.4f, 1.4f), -5, crate);
            b.Box(new Vector3(6.7f, 1.4f, 4.2f), new Vector3(1.3f, 1.3f, 1.3f), 20, crate);
            ShadowOfBox(new Vector3(6.8f, 0, 4.2f), new Vector3(3, 2.7f, 1.6f), 0, 0.25f);
            b.Box(new Vector3(9, 0, 9), new Vector3(1.2f, 0.6f, 0.6f), 0, olive);
            b.Box(new Vector3(9, 0.6f, 9), new Vector3(1.2f, 0.6f, 0.6f), 0, olive);
            // tent
            Color32 tent = MeshBuilder.Col(new Color(0.42f, 0.48f, 0.30f));
            Vector3 tp = new Vector3(4, 0, -8);
            b.Quad(tp + new Vector3(-2.5f, 0, -3), tp + new Vector3(-2.5f, 0, 3), tp + new Vector3(0, 2.6f, 3), tp + new Vector3(0, 2.6f, -3), new Vector3(-1, 1, 0).normalized, tent);
            b.Quad(tp + new Vector3(2.5f, 0, -3), tp + new Vector3(2.5f, 0, 3), tp + new Vector3(0, 2.6f, 3), tp + new Vector3(0, 2.6f, -3), new Vector3(1, 1, 0).normalized, tent);
            AddBuilding(tp, new Vector3(5, 2.6f, 6));
            ShadowOfBox(tp, new Vector3(4.6f, 2.6f, 6), 0, 0.25f);
            // flag
            b.Box(new Vector3(-12, 0, 12), new Vector3(0.15f, 7f, 0.15f), 0, MeshBuilder.Col(new Color(0.85f, 0.85f, 0.85f)));
            b.Box(new Vector3(-11.1f, 6f, 12), new Vector3(1.8f, 1.0f, 0.05f), 0, MeshBuilder.Col(new Color(0.2f, 0.45f, 0.85f)));
            ShadowOfPole(new Vector3(-12, 0, 12), 7f, 0.15f);
            // fence around the outer yard
            Fence(b, new Vector3(-24, 0, -24), new Vector3(24, 0, -24));
            Fence(b, new Vector3(-24, 0, -24), new Vector3(-24, 0, 22));
            Fence(b, new Vector3(24, 0, -24), new Vector3(24, 0, 22));

            FriendSpots.Add(new Vector3(-1.5f, 0, -1.0f));
            FriendSpots.Add(new Vector3(-12.5f, 0, 12.5f));
            FriendSpots.Add(new Vector3(12.5f, 0, 12.0f));
            FriendSpots.Add(new Vector3(12f, 6.5f, -12.3f));
            FriendSpots.Add(new Vector3(-13f, 0, -2f));

            BarrelSpots.Add(new Vector3(9.5f, 0, -3));
            BarrelSpots.Add(new Vector3(10.3f, 0, -2.4f));
            BarrelSpots.Add(new Vector3(-10, 0, 6));
        }

        // ------------------------------------------------------------ village
        void House(MeshBuilder b, Vector3 p, float w, float d, float h, float yaw)
        {
            Color wall = Walls[rng.Next(Walls.Length)];
            Quaternion q = Quaternion.Euler(0, yaw, 0);
            Vector3 fwd = q * Vector3.forward, right = q * Vector3.right;
            bool tiled = rng.NextDouble() < 0.25;
            if (tiled)
            {
                b.Box(p, new Vector3(w, h, d), yaw, MeshBuilder.Col(wall));
                Color32 tile = MeshBuilder.Col(new Color(0.66f, 0.26f, 0.18f));
                Vector3 top = p + Vector3.up * h;
                Vector3 c0 = top - right * (w * 0.5f + 0.4f) - fwd * (d * 0.5f + 0.4f), c1 = top - right * (w * 0.5f + 0.4f) + fwd * (d * 0.5f + 0.4f);
                Vector3 c2 = top + right * (w * 0.5f + 0.4f) + fwd * (d * 0.5f + 0.4f), c3 = top + right * (w * 0.5f + 0.4f) - fwd * (d * 0.5f + 0.4f);
                Vector3 r0 = top + Vector3.up * 2.4f - right * (w * 0.25f), r1 = top + Vector3.up * 2.4f + right * (w * 0.25f);
                b.Quad(c0, r0, r1, c3, (-fwd + Vector3.up).normalized, tile);
                b.Quad(c1, r0, r1, c2, (fwd + Vector3.up).normalized, MeshBuilder.Col(new Color(0.58f, 0.22f, 0.15f)));
                b.Tri(c0, c1, r0, MeshBuilder.Col(new Color(0.62f, 0.24f, 0.16f)));
                b.Tri(c3, r1, c2, MeshBuilder.Col(new Color(0.62f, 0.24f, 0.16f)));
                h += 2.4f;
            }
            else
            {
                Color roof = Color.Lerp(wall, new Color(0.82f, 0.80f, 0.76f), 0.6f);
                b.Box(p, new Vector3(w, h, d), yaw, MeshBuilder.Col(wall), true, MeshBuilder.Col(roof));
                Color32 par = MeshBuilder.Col(wall * 0.9f);
                b.Box(p + Vector3.up * h + fwd * (d * 0.5f - 0.15f), new Vector3(w, 0.6f, 0.3f), yaw, par);
                b.Box(p + Vector3.up * h - fwd * (d * 0.5f - 0.15f), new Vector3(w, 0.6f, 0.3f), yaw, par);
                b.Box(p + Vector3.up * h + right * (w * 0.5f - 0.15f), new Vector3(0.3f, 0.6f, d), yaw, par);
                b.Box(p + Vector3.up * h - right * (w * 0.5f - 0.15f), new Vector3(0.3f, 0.6f, d), yaw, par);
                // stair hut on the roof
                Vector3 hut = p + Vector3.up * h + right * (w * 0.22f) + fwd * (d * 0.15f);
                b.Box(hut, new Vector3(w * 0.32f, 2.0f, d * 0.32f), yaw, MeshBuilder.Col(wall * 0.95f), true, MeshBuilder.Col(roof * 0.95f));
                double roll = rng.NextDouble();
                if (roll < 0.35) b.Cyl(p + Vector3.up * h - right * (w * 0.2f) - fwd * (d * 0.2f), 0.7f, 0.7f, 1.3f, 8, MeshBuilder.Col(new Color(0.22f, 0.22f, 0.24f)));
                else if (roll < 0.6)
                {
                    Vector3 dish = p + Vector3.up * h - right * (w * 0.25f) + fwd * (d * 0.2f);
                    b.Box(dish, new Vector3(0.12f, 0.8f, 0.12f), 0, MeshBuilder.Col(new Color(0.7f, 0.7f, 0.7f)));
                    b.Cyl(dish + Vector3.up * 0.8f, 0.7f, 0.1f, 0.35f, 10, MeshBuilder.Col(new Color(0.95f, 0.95f, 0.93f)), false);
                }
                else if (roll < 0.75)
                    b.Box(p + Vector3.up * h - right * (w * 0.15f), new Vector3(w * 0.35f, 0.1f, d * 0.35f), yaw + 8, MeshBuilder.Col(new Color(0.2f, 0.45f, 0.72f)));
                PerchSpots.Add(p + Vector3.up * (h + 0.6f) - right * (w * 0.5f - 0.2f));
            }
            Color32 win = MeshBuilder.Col(new Color(0.16f, 0.18f, 0.22f));
            float hh = tiled ? h - 2.4f : h;
            for (int i = 0; i < Mathf.Max(1, (int)(w / 3.2f)); i++)
            {
                float ox = -w * 0.5f + 1.6f + i * 3.2f;
                foreach (float sgn in new[] { 1f, -1f })
                {
                    Vector3 c = p + fwd * sgn * (d * 0.5f + 0.02f) + right * ox + Vector3.up * (hh * 0.6f);
                    b.Quad(c - right * 0.5f - Vector3.up * 0.5f, c - right * 0.5f + Vector3.up * 0.5f, c + right * 0.5f + Vector3.up * 0.5f, c + right * 0.5f - Vector3.up * 0.5f, fwd * sgn, win);
                }
            }
            Vector3 dc = p + fwd * (d * 0.5f + 0.03f) + Vector3.up * 1.05f;
            b.Quad(dc - right * 0.6f - Vector3.up * 1.05f, dc - right * 0.6f + Vector3.up * 1.05f, dc + right * 0.6f + Vector3.up * 1.05f, dc + right * 0.6f - Vector3.up * 1.05f, fwd, MeshBuilder.Col(new Color(0.36f, 0.24f, 0.15f)));
            float r = Mathf.Max(w, d) * 0.5f;
            AddBuilding(p, new Vector3(r * 2, h + 0.6f, r * 2));
            ShadowOfBox(p, new Vector3(w, h + 0.6f, d), yaw);
        }

        bool Free(Vector3 p, float r)
        {
            if (p.magnitude < 36f + r) return false;
            if (OnRoad(p.x, p.z, r + 2f)) return false;
            foreach (var bb in Buildings)
            {
                Vector3 c = bb.center; c.y = 0;
                if ((c - p).magnitude < r + bb.extents.x + 3f) return false;
            }
            return Mathf.Abs(p.x) < Size * 0.5f - 20 && Mathf.Abs(p.z) < Size * 0.5f - 20;
        }

        void BuildVillage(MeshBuilder b)
        {
            Vector2[] clusters = { new Vector2(-90, 75), new Vector2(110, 95), new Vector2(-115, -75), new Vector2(95, -70), new Vector2(10, 130), new Vector2(-30, -120), new Vector2(170, 10), new Vector2(-175, 10) };
            foreach (var cl in clusters)
            {
                int count = 5 + rng.Next(4);
                for (int i = 0; i < count; i++)
                {
                    for (int tries = 0; tries < 14; tries++)
                    {
                        Vector3 p = new Vector3(cl.x + R(-30, 30), 0, cl.y + R(-30, 30));
                        float w = R(7, 12), d = R(7, 11), h = R(3.4f, 8f);
                        if (!Free(p, Mathf.Max(w, d) * 0.6f)) continue;
                        House(b, p, w, d, h, 32f + (rng.Next(2) == 0 ? 0 : 90));
                        if (rng.NextDouble() < 0.5) BarrelSpots.Add(p + new Vector3(w * 0.5f + 1.5f, 0, R(-2, 2)));
                        CoverSpots.Add(p + new Vector3(-w * 0.5f - 1.6f, 0, d * 0.5f + 1.6f));
                        CoverSpots.Add(p + new Vector3(w * 0.5f + 1.6f, 0, -d * 0.5f - 1.6f));
                        break;
                    }
                }
                // a walled yard in some clusters
                if (rng.NextDouble() < 0.5)
                {
                    Vector3 y0 = new Vector3(cl.x + R(-10, 10), 0, cl.y + R(-10, 10));
                    if (Free(y0, 14f))
                    {
                        Fence(b, y0 + new Vector3(-12, 0, -9), y0 + new Vector3(12, 0, -9));
                        Fence(b, y0 + new Vector3(-12, 0, -9), y0 + new Vector3(-12, 0, 9));
                        Fence(b, y0 + new Vector3(12, 0, -9), y0 + new Vector3(12, 0, 9));
                    }
                }
            }
            Vector3[] towers = { new Vector3(70, 0, 40), new Vector3(-60, 0, -40), new Vector3(40, 0, -90), new Vector3(-80, 0, 130) };
            foreach (var t in towers) if (Free(t, 3)) Watchtower(b, t);
        }

        // ------------------------------------------------------------ landmarks
        void BuildLandmarks(MeshBuilder b)
        {
            // red-roofed hangar
            Vector3 hp = new Vector3(-70, 0, 20);
            Color32 red = MeshBuilder.Col(new Color(0.66f, 0.18f, 0.13f));
            Color32 red2 = MeshBuilder.Col(new Color(0.58f, 0.15f, 0.11f));
            int seg = 12; float rad = 9f, len = 26f;
            Quaternion q = Quaternion.Euler(0, 32, 0);
            for (int i = 0; i < seg; i++)
            {
                float a0 = Mathf.PI * i / seg, a1 = Mathf.PI * (i + 1) / seg;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * rad, Mathf.Sin(a0) * rad, 0), p1 = new Vector3(Mathf.Cos(a1) * rad, Mathf.Sin(a1) * rad, 0);
                Vector3 nrm = q * ((p0 + p1) * 0.5f).normalized;
                Vector3 f = q * Vector3.forward * len * 0.5f;
                b.Quad(hp + q * p0 - f, hp + q * p0 + f, hp + q * p1 + f, hp + q * p1 - f, nrm, i % 2 == 0 ? red : red2);
                Color32 end = MeshBuilder.Col(new Color(0.72f, 0.70f, 0.66f));
                b.Tri(hp + f, hp + q * p0 + f, hp + q * p1 + f, end);
                b.Tri(hp - f, hp + q * p1 - f, hp + q * p0 - f, end);
            }
            AddBuilding(hp, new Vector3(20, 9, 26));
            ShadowOfBox(hp, new Vector3(18, 8.5f, 26), 32);
            PerchSpots.Add(hp + Vector3.up * 9.2f);

            // water tower
            Vector3 wt = new Vector3(-40, 0, 85);
            Color32 steel = MeshBuilder.Col(new Color(0.30f, 0.32f, 0.34f));
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + 0.785f;
                b.Box(wt + new Vector3(Mathf.Cos(a) * 3f, 0, Mathf.Sin(a) * 3f), new Vector3(0.4f, 14f, 0.4f), 0, steel);
            }
            b.Cyl(wt + Vector3.up * 14f, 4.5f, 4.5f, 5f, 14, MeshBuilder.Col(new Color(0.36f, 0.40f, 0.44f)));
            b.Cyl(wt + Vector3.up * 19f, 4.6f, 0.3f, 2f, 14, MeshBuilder.Col(new Color(0.30f, 0.34f, 0.38f)));
            AddBuilding(wt, new Vector3(9, 21, 9));
            ShadowOfDisc(wt, 4.6f, 18f, 0.3f);
            ShadowOfPole(wt, 14f, 5f, 0.15f);
            PerchSpots.Add(wt + Vector3.up * 21.2f);

            // fuel depot
            Vector3 fd = new Vector3(150, 0, -140);
            for (int i = 0; i < 3; i++)
            {
                Vector3 tp = fd + new Vector3(i * 9f, 0, 0);
                b.Cyl(tp, 3.5f, 3.5f, 4.5f, 14, MeshBuilder.Col(new Color(0.92f, 0.92f, 0.88f)), true, MeshBuilder.Col(new Color(0.78f, 0.78f, 0.74f)));
                AddBuilding(tp, new Vector3(7, 4.5f, 7));
                ShadowOfDisc(tp, 3.5f, 4.5f, 0.3f);
                BarrelSpots.Add(tp + new Vector3(4.5f, 0, 5f));
            }
            // abandoned bus and cars along the roads
            Color[] cars = { new Color(0.85f, 0.2f, 0.15f), new Color(0.9f, 0.9f, 0.88f), new Color(0.2f, 0.35f, 0.7f), new Color(0.85f, 0.7f, 0.2f) };
            for (int i = 0; i < 9; i++)
            {
                bool a = i % 2 == 0;
                Vector2 pt = a ? RoadAPt : RoadBPt, dir = a ? RoadADir : RoadBDir;
                float sPos = R(-260, 260);
                if (Mathf.Abs(sPos) < 60) sPos += 90;
                Vector2 p2 = pt + dir * sPos + new Vector2(-dir.y, dir.x) * (RoadHalf + 2.5f) * (rng.Next(2) == 0 ? 1 : -1);
                Vector3 p = new Vector3(p2.x, 0, p2.y);
                float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg + R(-15, 15);
                if (i == 0)
                {
                    b.Box(p, new Vector3(2.6f, 2.9f, 10f), yaw, MeshBuilder.Col(new Color(0.92f, 0.75f, 0.2f)), true, MeshBuilder.Col(new Color(0.85f, 0.85f, 0.82f)));
                    ShadowOfBox(p, new Vector3(2.6f, 2.9f, 10f), yaw, 0.3f);
                }
                else
                {
                    b.Box(p, new Vector3(1.9f, 0.9f, 4.3f), yaw, MeshBuilder.Col(cars[i % cars.Length]));
                    b.Box(p + Vector3.up * 0.9f, new Vector3(1.7f, 0.65f, 2.2f), yaw, MeshBuilder.Col(cars[i % cars.Length] * 0.85f), true, MeshBuilder.Col(new Color(0.2f, 0.25f, 0.3f)));
                    ShadowOfBox(p, new Vector3(1.9f, 1.5f, 4.3f), yaw, 0.3f);
                }
            }
        }

        // ------------------------------------------------------------ vegetation
        void Palm(MeshBuilder b, Vector3 p, float s)
        {
            Color32 trunk = MeshBuilder.Col(new Color(0.48f, 0.37f, 0.25f));
            float lean = R(0, 360) * Mathf.Deg2Rad, leanAmt = R(0.05f, 0.22f);
            Vector3 dirL = new Vector3(Mathf.Cos(lean), 0, Mathf.Sin(lean));
            Vector3 cur = p; int segs = 5; float hgt = R(6f, 9f) * s;
            for (int i = 0; i < segs; i++)
            {
                Vector3 nxt = p + Vector3.up * hgt * (i + 1) / segs + dirL * hgt * leanAmt * Mathf.Pow((i + 1f) / segs, 2f);
                Vector3 mid = (cur + nxt) * 0.5f;
                b.BoxRot(mid, new Vector3(0.38f * s, (nxt - cur).magnitude + 0.05f, 0.38f * s), Quaternion.FromToRotation(Vector3.up, (nxt - cur).normalized), trunk);
                cur = nxt;
            }
            Color baseLeaf = Color.Lerp(new Color(0.22f, 0.45f, 0.16f), new Color(0.38f, 0.58f, 0.2f), (float)rng.NextDouble());
            int fronds = 8;
            for (int i = 0; i < fronds; i++)
            {
                float a = (i / (float)fronds) * Mathf.PI * 2f + R(-0.2f, 0.2f);
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 side = Vector3.Cross(Vector3.up, d) * 0.55f * s;
                float L = R(3.2f, 4.2f) * s;
                Vector3 m = cur + d * L * 0.5f + Vector3.up * 0.4f * s, e = cur + d * L - Vector3.up * 1.3f * s;
                Color32 lc = MeshBuilder.Col(baseLeaf * R(0.85f, 1.1f));
                b.Quad(cur - side * 0.3f, m - side, m + side, cur + side * 0.3f, Vector3.up, lc);
                b.Quad(m - side, e, e, m + side, Vector3.up, lc);
            }
            ShadowOfPole(p, hgt, 0.4f * s, 0.22f);
            ShadowOfDisc(cur - Vector3.up * cur.y, 3.2f * s, cur.y, 0.22f);
            PerchSpots.Add(cur + Vector3.up * 0.3f);
        }

        void Tree(MeshBuilder b, Vector3 p, float s)
        {
            Color32 trunk = MeshBuilder.Col(new Color(0.42f, 0.30f, 0.20f));
            b.Cyl(p, 0.25f * s, 0.18f * s, 2.2f * s, 5, trunk, false);
            Color leaf = Color.Lerp(new Color(0.28f, 0.55f, 0.18f), new Color(0.45f, 0.70f, 0.25f), (float)rng.NextDouble());
            b.BoxRot(p + Vector3.up * 3.0f * s, new Vector3(3.2f, 2.4f, 3.0f) * s, Quaternion.Euler(R(-12, 12), R(0, 90), R(-12, 12)), MeshBuilder.Col(leaf));
            b.BoxRot(p + Vector3.up * 3.9f * s + new Vector3(R(-0.6f, 0.6f), 0, R(-0.6f, 0.6f)) * s, new Vector3(2.2f, 1.8f, 2.3f) * s, Quaternion.Euler(R(-15, 15), R(0, 90), R(-15, 15)), MeshBuilder.Col(leaf * 1.12f));
            ShadowOfDisc(p, 1.9f * s, 3.4f * s, 0.25f);
            PerchSpots.Add(p + Vector3.up * 4.9f * s);
        }

        void BuildNature(MeshBuilder b)
        {
            for (int i = 0; i < 170; i++)
            {
                Vector3 p = new Vector3(R(-330, 330), 0, R(-330, 330));
                if (!Free(p, 2.5f)) continue;
                if (rng.NextDouble() < 0.6) Palm(b, p, R(0.8f, 1.25f)); else Tree(b, p, R(0.8f, 1.3f));
            }
            // palms near the refuge and along the roads
            for (int i = 0; i < 12; i++)
            {
                float a = R(0, Mathf.PI * 2); Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * R(28, 34);
                if (!OnRoad(p.x, p.z, 3)) Palm(b, p, R(0.9f, 1.2f));
            }
            Color32 rock = MeshBuilder.Col(new Color(0.62f, 0.56f, 0.50f));
            Color32 rock2 = MeshBuilder.Col(new Color(0.52f, 0.47f, 0.42f));
            for (int i = 0; i < 110; i++)
            {
                Vector3 p = new Vector3(R(-330, 330), 0, R(-330, 330));
                if (!Free(p, 2f)) continue;
                float s = R(0.6f, 2.2f);
                b.BoxRot(p + Vector3.up * s * 0.3f, new Vector3(R(1, 2), R(0.6f, 1.2f), R(1, 2)) * s, Quaternion.Euler(R(-20, 20), R(0, 180), R(-20, 20)), i % 2 == 0 ? rock : rock2);
                ShadowOfDisc(p, s * 0.8f, s * 0.9f, 0.22f);
                if (s > 1.4f) CoverSpots.Add(p + new Vector3(1.5f * s, 0, 0));
            }
        }

        /// <summary>Little things all over the sand: scrub, stones, litter, crates, tires (like the web map).</summary>
        void BuildDebris(MeshBuilder b)
        {
            Color[] litter = { new Color(0.85f, 0.55f, 0.55f), new Color(0.55f, 0.65f, 0.85f), new Color(0.9f, 0.85f, 0.6f), new Color(0.75f, 0.3f, 0.2f), new Color(0.3f, 0.5f, 0.3f) };
            for (int i = 0; i < 1400; i++)
            {
                Vector3 p = new Vector3(R(-340, 340), 0.06f, R(-340, 340));
                if (OnRoad(p.x, p.z, 0.5f) && rng.NextDouble() < 0.8) continue;
                double k = rng.NextDouble();
                if (k < 0.45) // scrub tuft
                {
                    Color g = Color.Lerp(new Color(0.40f, 0.45f, 0.22f), new Color(0.55f, 0.58f, 0.28f), (float)rng.NextDouble());
                    b.Box(p, new Vector3(R(0.5f, 1.2f), R(0.2f, 0.5f), R(0.5f, 1.2f)), R(0, 90), MeshBuilder.Col(g));
                }
                else if (k < 0.75) // stones
                    b.Box(p, new Vector3(R(0.3f, 0.8f), R(0.15f, 0.35f), R(0.3f, 0.8f)), R(0, 90), MeshBuilder.Col(new Color(0.35f, 0.31f, 0.28f) * R(0.8f, 1.3f)));
                else if (k < 0.92) // litter
                    b.Flat(p, R(0.4f, 1.0f), R(0.4f, 1.0f), R(0, 90), MeshBuilder.Col(litter[rng.Next(litter.Length)]));
                else if (k < 0.97) // crate
                {
                    float s = R(0.6f, 1.1f);
                    b.Box(p, new Vector3(s, s, s), R(0, 90), MeshBuilder.Col(new Color(0.55f, 0.42f, 0.25f)));
                    ShadowOfBox(p, new Vector3(s, s, s), 0, 0.2f);
                }
                else // tire
                    b.Cyl(p, 0.45f, 0.45f, 0.25f, 8, MeshBuilder.Col(new Color(0.12f, 0.12f, 0.12f)));
            }
        }

        // ------------------------------------------------------------ queries
        /// <summary>Ray against ground (y=0) and building boxes. Returns hit point and whether it hit a structure.</summary>
        public bool Raycast(Ray ray, out Vector3 hit, out bool structure)
        {
            float best = float.MaxValue; structure = false; hit = Vector3.zero;
            if (ray.direction.y < -0.0001f) best = -ray.origin.y / ray.direction.y;
            foreach (var bb in Buildings)
                if (bb.IntersectRay(ray, out float d) && d < best) { best = d; structure = true; }
            if (best == float.MaxValue) return false;
            hit = ray.origin + ray.direction * best;
            return true;
        }

        public bool InsideBuilding(Vector3 p)
        {
            foreach (var bb in Buildings) if (bb.Contains(p + Vector3.up * 0.5f)) return true;
            return false;
        }
    }
}
