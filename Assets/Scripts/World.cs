using System.Collections.Generic;
using UnityEngine;

namespace SkySentinel
{
    /// <summary>
    /// Procedural battlefield: ground, roads, the VIP compound, a colorful village,
    /// hangar, water tower, trees and rocks. Everything static is merged into a few meshes.
    /// </summary>
    public class World
    {
        public const float Size = 640f;
        public readonly List<Bounds> Buildings = new List<Bounds>();
        public readonly List<Vector3> BarrelSpots = new List<Vector3>();
        public readonly List<Vector3> FriendSpots = new List<Vector3>();
        public readonly List<Vector3> CoverSpots = new List<Vector3>();
        public Vector3 Compound = Vector3.zero;
        public Transform Root;

        System.Random rng = new System.Random(7);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        static readonly Color[] Walls =
        {
            new Color(0.93f, 0.86f, 0.70f), new Color(0.86f, 0.74f, 0.55f), new Color(0.95f, 0.93f, 0.88f),
            new Color(0.91f, 0.70f, 0.70f), new Color(0.66f, 0.78f, 0.90f), new Color(0.84f, 0.58f, 0.42f),
            new Color(0.78f, 0.82f, 0.62f), new Color(0.96f, 0.84f, 0.56f)
        };

        // Roads: an east-west road north of the compound and a north-south road east of it, plus a loop.
        static bool OnRoad(float x, float z)
        {
            if (Mathf.Abs(z - 46f) < 6f) return true;
            if (Mathf.Abs(x - 52f) < 6f) return true;
            float d = Mathf.Sqrt((x + 20) * (x + 20) + (z + 10) * (z + 10));
            if (Mathf.Abs(d - 150f) < 5f) return true;
            return false;
        }

        public void Build()
        {
            Root = new GameObject("World").transform;
            var ground = new MeshBuilder();
            BuildGround(ground);
            ground.BuildObject("Ground", Root);

            var mb = new MeshBuilder();
            BuildCompound(mb);
            BuildVillage(mb);
            BuildLandmarks(mb);
            BuildNature(mb);
            // Split into chunks so each mesh stays reasonable and can be culled.
            mb.BuildObject("Structures", Root);
        }

        void BuildGround(MeshBuilder b)
        {
            Color grassA = new Color(0.42f, 0.62f, 0.26f), grassB = new Color(0.55f, 0.70f, 0.30f);
            Color dry = new Color(0.74f, 0.66f, 0.42f), dirt = new Color(0.62f, 0.50f, 0.34f), road = new Color(0.70f, 0.60f, 0.45f);
            b.AddGrid(160, Size, (x, z) =>
            {
                float p = Mathf.PerlinNoise(x * 0.012f + 31f, z * 0.012f + 7f);
                float q = Mathf.PerlinNoise(x * 0.05f + 3f, z * 0.05f + 91f);
                Color col = Color.Lerp(grassA, grassB, q);
                col = Color.Lerp(col, dry, Mathf.SmoothStep(0.45f, 0.75f, p));
                float dc = Mathf.Sqrt(x * x + z * z);
                col = Color.Lerp(dirt, col, Mathf.SmoothStep(20f, 34f, dc));
                if (OnRoad(x, z)) col = Color.Lerp(road, dirt, q * 0.4f);
                col *= 0.92f + 0.16f * Mathf.PerlinNoise(x * 0.3f, z * 0.3f);
                return MeshBuilder.Col(col);
            });
            // Edges of the map fade into darker fields so the border is not a hard line.
            Color farm = new Color(0.36f, 0.52f, 0.24f);
            float h = Size * 0.5f, f = 2000f;
            b.Quad(new Vector3(-f, -0.05f, h), new Vector3(-f, -0.05f, f), new Vector3(f, -0.05f, f), new Vector3(f, -0.05f, h), Vector3.up, MeshBuilder.Col(farm));
            b.Quad(new Vector3(-f, -0.05f, -f), new Vector3(-f, -0.05f, -h), new Vector3(f, -0.05f, -h), new Vector3(f, -0.05f, -f), Vector3.up, MeshBuilder.Col(farm));
            b.Quad(new Vector3(-f, -0.05f, -h), new Vector3(-f, -0.05f, h), new Vector3(-h, -0.05f, h), new Vector3(-h, -0.05f, -h), Vector3.up, MeshBuilder.Col(farm));
            b.Quad(new Vector3(h, -0.05f, -h), new Vector3(h, -0.05f, h), new Vector3(f, -0.05f, h), new Vector3(f, -0.05f, -h), Vector3.up, MeshBuilder.Col(farm));
        }

        void AddBuilding(Vector3 pos, Vector3 size)
        {
            Buildings.Add(new Bounds(pos + Vector3.up * size.y * 0.5f, size));
        }

        void Sandbags(MeshBuilder b, Vector3 a, Vector3 c)
        {
            Color32 bag = MeshBuilder.Col(new Color(0.76f, 0.68f, 0.47f));
            Color32 bag2 = MeshBuilder.Col(new Color(0.68f, 0.60f, 0.40f));
            Vector3 d = c - a; float len = d.magnitude; float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            int nBags = Mathf.Max(1, Mathf.RoundToInt(len / 1.1f));
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < nBags; i++)
                {
                    float tt = (i + (row % 2) * 0.5f + 0.5f) / nBags;
                    if (tt > 1f) continue;
                    b.Box(a + d * tt + Vector3.up * row * 0.42f, new Vector3(0.9f, 0.42f, 1.05f), yaw, (i + row) % 2 == 0 ? bag : bag2);
                }
        }

        void BuildCompound(MeshBuilder b)
        {
            // Concrete pad
            b.Flat(new Vector3(0, 0.03f, 0), 34, 34, 0, MeshBuilder.Col(new Color(0.70f, 0.68f, 0.62f)));
            // Sandbag perimeter with a gate on the north side
            float s = 15f;
            Sandbags(b, new Vector3(-s, 0, -s), new Vector3(s, 0, -s));
            Sandbags(b, new Vector3(-s, 0, -s), new Vector3(-s, 0, s));
            Sandbags(b, new Vector3(s, 0, -s), new Vector3(s, 0, s));
            Sandbags(b, new Vector3(-s, 0, s), new Vector3(-4, 0, s));
            Sandbags(b, new Vector3(4, 0, s), new Vector3(s, 0, s));
            // Jersey barriers at the gate (hazard colors)
            for (int i = 0; i < 3; i++)
                b.Box(new Vector3(-3f + i * 3f, 0, s + 6f), new Vector3(2.4f, 1.0f, 0.7f), 0, MeshBuilder.Col(i % 2 == 0 ? new Color(0.95f, 0.78f, 0.15f) : new Color(0.9f, 0.9f, 0.88f)));
            // Command building (VIP shelter)
            b.Box(new Vector3(-6, 0, -6), new Vector3(10, 4.2f, 8), 0, MeshBuilder.Col(new Color(0.80f, 0.74f, 0.58f)), true, MeshBuilder.Col(new Color(0.55f, 0.55f, 0.52f)));
            b.Box(new Vector3(-6, 4.2f, -6), new Vector3(10.4f, 0.4f, 8.4f), 0, MeshBuilder.Col(new Color(0.6f, 0.58f, 0.52f)));
            b.Box(new Vector3(-3, 4.6f, -8), new Vector3(1.2f, 1.2f, 1.2f), 0, MeshBuilder.Col(new Color(0.3f, 0.3f, 0.32f), 0.35f)); // generator (warm)
            AddBuilding(new Vector3(-6, 0, -6), new Vector3(10, 4.6f, 8));
            // Red cross on the roof
            b.Flat(new Vector3(-6, 4.62f, -5), 4.6f, 1.3f, 0, MeshBuilder.Col(new Color(0.85f, 0.1f, 0.1f)));
            b.Flat(new Vector3(-6, 4.62f, -5), 1.3f, 4.6f, 0, MeshBuilder.Col(new Color(0.85f, 0.1f, 0.1f)));
            // Watchtower in the south-east corner
            Vector3 tw = new Vector3(12, 0, -12);
            Color32 wood = MeshBuilder.Col(new Color(0.48f, 0.34f, 0.2f));
            for (int i = 0; i < 4; i++)
            {
                float ox = (i % 2 == 0 ? -1.3f : 1.3f), oz = (i < 2 ? -1.3f : 1.3f);
                b.Box(tw + new Vector3(ox, 0, oz), new Vector3(0.3f, 6.5f, 0.3f), 0, wood);
            }
            b.Box(tw + Vector3.up * 6.2f, new Vector3(3.4f, 0.3f, 3.4f), 0, wood);
            b.Box(tw + Vector3.up * 6.5f + new Vector3(0, 0, -1.6f), new Vector3(3.4f, 1.0f, 0.2f), 0, wood);
            b.Cyl(tw + Vector3.up * 8.0f, 2.6f, 0f, 1.5f, 4, MeshBuilder.Col(new Color(0.42f, 0.3f, 0.2f)));
            for (int i = 0; i < 4; i++)
            {
                float ox = (i % 2 == 0 ? -1.3f : 1.3f), oz = (i < 2 ? -1.3f : 1.3f);
                b.Box(tw + new Vector3(ox, 6.5f, oz), new Vector3(0.2f, 1.6f, 0.2f), 0, wood);
            }
            // Crates, ammo boxes and tents
            Color32 crate = MeshBuilder.Col(new Color(0.55f, 0.42f, 0.24f));
            Color32 olive = MeshBuilder.Col(new Color(0.36f, 0.42f, 0.24f));
            b.Box(new Vector3(6, 0, 4), new Vector3(1.4f, 1.4f, 1.4f), 10, crate);
            b.Box(new Vector3(7.5f, 0, 4.4f), new Vector3(1.4f, 1.4f, 1.4f), -5, crate);
            b.Box(new Vector3(6.7f, 1.4f, 4.2f), new Vector3(1.3f, 1.3f, 1.3f), 20, crate);
            b.Box(new Vector3(9, 0, 9), new Vector3(1.2f, 0.6f, 0.6f), 0, olive);
            b.Box(new Vector3(9, 0.6f, 9), new Vector3(1.2f, 0.6f, 0.6f), 0, olive);
            // Tent
            Color32 tent = MeshBuilder.Col(new Color(0.40f, 0.46f, 0.30f));
            Vector3 tp = new Vector3(4, 0, -8);
            b.Quad(tp + new Vector3(-2.5f, 0, -3), tp + new Vector3(-2.5f, 0, 3), tp + new Vector3(0, 2.6f, 3), tp + new Vector3(0, 2.6f, -3), new Vector3(-1, 1, 0).normalized, tent);
            b.Quad(tp + new Vector3(2.5f, 0, -3), tp + new Vector3(2.5f, 0, 3), tp + new Vector3(0, 2.6f, 3), tp + new Vector3(0, 2.6f, -3), new Vector3(1, 1, 0).normalized, tent);
            AddBuilding(tp, new Vector3(5, 2.6f, 6));
            // Flagpole
            b.Box(new Vector3(-12, 0, 12), new Vector3(0.15f, 7f, 0.15f), 0, MeshBuilder.Col(new Color(0.8f, 0.8f, 0.8f)));
            b.Box(new Vector3(-11.1f, 6f, 12), new Vector3(1.8f, 1.0f, 0.05f), 0, MeshBuilder.Col(new Color(0.2f, 0.45f, 0.85f)));

            FriendSpots.Add(new Vector3(-1.5f, 0, -1.0f));   // VIP medic, near the shelter door
            FriendSpots.Add(new Vector3(-12.5f, 0, 12.5f));
            FriendSpots.Add(new Vector3(12.5f, 0, 12.0f));
            FriendSpots.Add(new Vector3(12f, 6.5f, -12.3f));  // tower scout
            FriendSpots.Add(new Vector3(-13f, 0, -2f));

            BarrelSpots.Add(new Vector3(9.5f, 0, -3));
            BarrelSpots.Add(new Vector3(10.3f, 0, -2.4f));
            BarrelSpots.Add(new Vector3(-10, 0, 6));
        }

        void House(MeshBuilder b, Vector3 p, float w, float d, float h, float yaw)
        {
            Color wall = Walls[rng.Next(Walls.Length)];
            Color roof = Color.Lerp(wall, new Color(0.55f, 0.52f, 0.48f), 0.55f);
            b.Box(p, new Vector3(w, h, d), yaw, MeshBuilder.Col(wall), true, MeshBuilder.Col(roof));
            // parapet
            Quaternion q = Quaternion.Euler(0, yaw, 0);
            Color32 par = MeshBuilder.Col(wall * 0.92f);
            b.Box(p + Vector3.up * h + q * new Vector3(0, 0, d * 0.5f - 0.15f), new Vector3(w, 0.6f, 0.3f), yaw, par);
            b.Box(p + Vector3.up * h + q * new Vector3(0, 0, -d * 0.5f + 0.15f), new Vector3(w, 0.6f, 0.3f), yaw, par);
            b.Box(p + Vector3.up * h + q * new Vector3(w * 0.5f - 0.15f, 0, 0), new Vector3(0.3f, 0.6f, d), yaw, par);
            b.Box(p + Vector3.up * h + q * new Vector3(-w * 0.5f + 0.15f, 0, 0), new Vector3(0.3f, 0.6f, d), yaw, par);
            // windows & door (dark panels slightly outside the wall)
            Color32 win = MeshBuilder.Col(new Color(0.18f, 0.2f, 0.24f));
            Vector3 fwd = q * Vector3.forward, right = q * Vector3.right;
            for (int i = 0; i < Mathf.Max(1, (int)(w / 3.2f)); i++)
            {
                float ox = -w * 0.5f + 1.6f + i * 3.2f;
                Vector3 c = p + fwd * (d * 0.5f + 0.02f) + right * ox + Vector3.up * (h * 0.6f);
                b.Quad(c - right * 0.55f - Vector3.up * 0.5f, c - right * 0.55f + Vector3.up * 0.5f, c + right * 0.55f + Vector3.up * 0.5f, c + right * 0.55f - Vector3.up * 0.5f, fwd, win);
                Vector3 c2 = p - fwd * (d * 0.5f + 0.02f) + right * ox + Vector3.up * (h * 0.6f);
                b.Quad(c2 - right * 0.55f - Vector3.up * 0.5f, c2 - right * 0.55f + Vector3.up * 0.5f, c2 + right * 0.55f + Vector3.up * 0.5f, c2 + right * 0.55f - Vector3.up * 0.5f, -fwd, win);
            }
            Vector3 dc = p + fwd * (d * 0.5f + 0.03f) + Vector3.up * 1.05f;
            b.Quad(dc - right * 0.6f - Vector3.up * 1.05f, dc - right * 0.6f + Vector3.up * 1.05f, dc + right * 0.6f + Vector3.up * 1.05f, dc + right * 0.6f - Vector3.up * 1.05f, fwd, MeshBuilder.Col(new Color(0.38f, 0.24f, 0.14f)));
            // rooftop clutter
            float roll = (float)rng.NextDouble();
            if (roll < 0.35f) b.Cyl(p + Vector3.up * h + q * new Vector3(w * 0.2f, 0, -d * 0.2f), 0.7f, 0.7f, 1.3f, 8, MeshBuilder.Col(new Color(0.25f, 0.25f, 0.27f)));
            else if (roll < 0.6f)
            {
                Vector3 dish = p + Vector3.up * h + q * new Vector3(-w * 0.25f, 0, d * 0.2f);
                b.Box(dish, new Vector3(0.12f, 0.8f, 0.12f), 0, MeshBuilder.Col(new Color(0.7f, 0.7f, 0.7f)));
                b.Cyl(dish + Vector3.up * 0.8f, 0.7f, 0.1f, 0.35f, 10, MeshBuilder.Col(new Color(0.92f, 0.92f, 0.9f)), false);
            }
            else if (roll < 0.75f)
                b.Box(p + Vector3.up * h, new Vector3(w * 0.4f, 0.1f, d * 0.4f), yaw + 8, MeshBuilder.Col(new Color(0.2f, 0.45f, 0.7f))); // tarp
            float r = Mathf.Max(w, d) * 0.5f;
            AddBuilding(p, new Vector3(r * 2, h + 0.6f, r * 2));
        }

        bool Free(Vector3 p, float r)
        {
            if (p.magnitude < 34f + r) return false;
            if (OnRoad(p.x, p.z) || OnRoad(p.x + r, p.z) || OnRoad(p.x - r, p.z) || OnRoad(p.x, p.z + r) || OnRoad(p.x, p.z - r)) return false;
            foreach (var bb in Buildings)
            {
                Vector3 c = bb.center; c.y = 0;
                if ((c - p).magnitude < r + bb.extents.x + 2f) return false;
            }
            return Mathf.Abs(p.x) < Size * 0.5f - 20 && Mathf.Abs(p.z) < Size * 0.5f - 20;
        }

        void BuildVillage(MeshBuilder b)
        {
            Vector2[] clusters = { new Vector2(-80, 70), new Vector2(100, 90), new Vector2(-110, -70), new Vector2(90, -60), new Vector2(0, 120), new Vector2(-30, -110) };
            foreach (var cl in clusters)
            {
                int count = 5 + rng.Next(4);
                for (int i = 0; i < count; i++)
                {
                    for (int tries = 0; tries < 12; tries++)
                    {
                        Vector3 p = new Vector3(cl.x + R(-28, 28), 0, cl.y + R(-28, 28));
                        float w = R(6, 11), d = R(6, 10), h = R(3.2f, 7.5f);
                        if (!Free(p, Mathf.Max(w, d) * 0.6f)) continue;
                        House(b, p, w, d, h, rng.Next(2) == 0 ? 0 : 90);
                        if (rng.NextDouble() < 0.5) BarrelSpots.Add(p + new Vector3(w * 0.5f + 1.2f, 0, R(-2, 2)));
                        CoverSpots.Add(p + new Vector3(-w * 0.5f - 1.5f, 0, d * 0.5f + 1.5f));
                        CoverSpots.Add(p + new Vector3(w * 0.5f + 1.5f, 0, -d * 0.5f - 1.5f));
                        break;
                    }
                }
            }
        }

        void BuildLandmarks(MeshBuilder b)
        {
            // Hangar with a red curved roof
            Vector3 hp = new Vector3(150, 0, -150);
            Color32 red = MeshBuilder.Col(new Color(0.75f, 0.2f, 0.16f));
            int seg = 10; float rad = 9f, len = 26f;
            for (int i = 0; i < seg; i++)
            {
                float a0 = Mathf.PI * i / seg, a1 = Mathf.PI * (i + 1) / seg;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * rad, Mathf.Sin(a0) * rad, 0), p1 = new Vector3(Mathf.Cos(a1) * rad, Mathf.Sin(a1) * rad, 0);
                Vector3 nrm = ((p0 + p1) * 0.5f).normalized;
                b.Quad(hp + p0 + Vector3.forward * -len * 0.5f, hp + p0 + Vector3.forward * len * 0.5f, hp + p1 + Vector3.forward * len * 0.5f, hp + p1 + Vector3.forward * -len * 0.5f, nrm, red);
            }
            for (int i = 0; i < seg; i++)
            {
                float a0 = Mathf.PI * i / seg, a1 = Mathf.PI * (i + 1) / seg;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * rad, Mathf.Sin(a0) * rad, 0), p1 = new Vector3(Mathf.Cos(a1) * rad, Mathf.Sin(a1) * rad, 0);
                Color32 end = MeshBuilder.Col(new Color(0.62f, 0.62f, 0.6f));
                b.Tri(hp + Vector3.forward * len * 0.5f, hp + p0 + Vector3.forward * len * 0.5f, hp + p1 + Vector3.forward * len * 0.5f, end);
                b.Tri(hp - Vector3.forward * len * 0.5f, hp + p1 - Vector3.forward * len * 0.5f, hp + p0 - Vector3.forward * len * 0.5f, end);
            }
            AddBuilding(hp, new Vector3(18, 9, 26));
            b.Flat(hp + new Vector3(0, 0.03f, 28), 22, 30, 0, MeshBuilder.Col(new Color(0.55f, 0.55f, 0.55f)));

            // Water tower (blue-gray)
            Vector3 wt = new Vector3(-120, 0, 140);
            Color32 steel = MeshBuilder.Col(new Color(0.55f, 0.6f, 0.62f));
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + 0.785f;
                b.Box(wt + new Vector3(Mathf.Cos(a) * 3f, 0, Mathf.Sin(a) * 3f), new Vector3(0.4f, 14f, 0.4f), 0, steel);
            }
            b.Cyl(wt + Vector3.up * 14f, 4.5f, 4.5f, 5f, 14, MeshBuilder.Col(new Color(0.45f, 0.58f, 0.72f)));
            b.Cyl(wt + Vector3.up * 19f, 4.6f, 0.3f, 2f, 14, MeshBuilder.Col(new Color(0.40f, 0.5f, 0.6f)));
            AddBuilding(wt, new Vector3(9, 21, 9));

            // Fuel depot with tanks
            Vector3 fd = new Vector3(-160, 0, -10);
            for (int i = 0; i < 3; i++)
            {
                b.Cyl(fd + new Vector3(i * 9f, 0, 0), 3.5f, 3.5f, 4.5f, 14, MeshBuilder.Col(new Color(0.9f, 0.9f, 0.86f)), true, MeshBuilder.Col(new Color(0.75f, 0.75f, 0.7f)));
                AddBuilding(fd + new Vector3(i * 9f, 0, 0), new Vector3(7, 4.5f, 7));
                BarrelSpots.Add(fd + new Vector3(i * 9f + 4.5f, 0, 5f));
            }
        }

        void Tree(MeshBuilder b, Vector3 p, float s)
        {
            Color32 trunk = MeshBuilder.Col(new Color(0.42f, 0.3f, 0.2f));
            b.Cyl(p, 0.25f * s, 0.18f * s, 2.2f * s, 5, trunk, false);
            Color leaf = Color.Lerp(new Color(0.2f, 0.45f, 0.15f), new Color(0.38f, 0.6f, 0.2f), (float)rng.NextDouble());
            if (rng.NextDouble() < 0.3)
            {
                b.Cyl(p + Vector3.up * 1.5f * s, 1.9f * s, 0f, 3.6f * s, 7, MeshBuilder.Col(leaf * 0.85f));
                b.Cyl(p + Vector3.up * 3.2f * s, 1.4f * s, 0f, 2.8f * s, 7, MeshBuilder.Col(leaf));
            }
            else
            {
                b.BoxRot(p + Vector3.up * 3.0f * s, new Vector3(3.2f, 2.4f, 3.0f) * s, Quaternion.Euler(R(-12, 12), R(0, 90), R(-12, 12)), MeshBuilder.Col(leaf));
                b.BoxRot(p + Vector3.up * 3.9f * s + new Vector3(R(-0.6f, 0.6f), 0, R(-0.6f, 0.6f)) * s, new Vector3(2.2f, 1.8f, 2.3f) * s, Quaternion.Euler(R(-15, 15), R(0, 90), R(-15, 15)), MeshBuilder.Col(leaf * 1.12f));
            }
        }

        void BuildNature(MeshBuilder b)
        {
            for (int i = 0; i < 260; i++)
            {
                Vector3 p = new Vector3(R(-300, 300), 0, R(-300, 300));
                if (!Free(p, 2.5f)) continue;
                Tree(b, p, R(0.8f, 1.35f));
            }
            Color32 rock = MeshBuilder.Col(new Color(0.55f, 0.53f, 0.5f));
            Color32 rock2 = MeshBuilder.Col(new Color(0.46f, 0.44f, 0.42f));
            for (int i = 0; i < 90; i++)
            {
                Vector3 p = new Vector3(R(-300, 300), 0, R(-300, 300));
                if (!Free(p, 2f)) continue;
                float s = R(0.6f, 2.2f);
                b.BoxRot(p + Vector3.up * s * 0.3f, new Vector3(R(1, 2), R(0.6f, 1.2f), R(1, 2)) * s, Quaternion.Euler(R(-20, 20), R(0, 180), R(-20, 20)), i % 2 == 0 ? rock : rock2);
                if (s > 1.4f) CoverSpots.Add(p + new Vector3(1.5f * s, 0, 0));
            }
            // Fences along the north road
            Color32 post = MeshBuilder.Col(new Color(0.5f, 0.4f, 0.28f));
            for (float x = -200; x < 200; x += 4f)
            {
                if (Mathf.Abs(x - 52) < 10) continue;
                b.Box(new Vector3(x, 0, 53f), new Vector3(0.15f, 1.2f, 0.15f), 0, post);
                b.Box(new Vector3(x + 2, 0.8f, 53f), new Vector3(4f, 0.1f, 0.06f), 0, post);
            }
        }

        /// <summary>Ray against ground (y=0) and building boxes. Returns hit point and whether it hit a structure.</summary>
        public bool Raycast(Ray ray, out Vector3 hit, out bool structure)
        {
            float best = float.MaxValue; structure = false; hit = Vector3.zero;
            if (ray.direction.y < -0.0001f)
            {
                float tg = -ray.origin.y / ray.direction.y;
                best = tg;
            }
            foreach (var bb in Buildings)
            {
                if (bb.IntersectRay(ray, out float d) && d < best) { best = d; structure = true; }
            }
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
