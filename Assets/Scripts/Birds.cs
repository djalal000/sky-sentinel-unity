using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SkySentinel
{
    /// <summary>
    /// Eagles, gulls, crows and pigeons. They perch on roofs, towers and trees, glide around,
    /// and burst into the air when something explodes nearby.
    /// </summary>
    public class Birds : MonoBehaviour
    {
        class Bird
        {
            public Transform tr, wingL, wingR;
            public int state; // 0 perch, 1 fly, 2 land
            public Vector3 vel, target, perch;
            public float t, flap, speed, size;
            public bool soar;
        }
        readonly List<Bird> birds = new List<Bird>();
        List<Vector3> perches;
        public static Birds I;

        static Transform Part(Transform parent, Vector3 pos, Vector3 scale, Color c)
        {
            var g = new GameObject("p");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale;
            g.AddComponent<MeshFilter>().sharedMesh = MeshBuilder.UnitCube;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = Mats.Lit;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            Mats.Tint(r, c, 0.75f);
            return g.transform;
        }

        public void Init(List<Vector3> perchSpots)
        {
            I = this;
            perches = perchSpots;
            var kinds = new[]
            {
                (new Color(0.45f, 0.32f, 0.2f), 2.6f, true),   // eagle
                (new Color(0.95f, 0.95f, 0.95f), 1.6f, true),  // gull
                (new Color(0.12f, 0.12f, 0.14f), 1.2f, false), // crow
                (new Color(0.6f, 0.62f, 0.68f), 1.0f, false),  // pigeon
            };
            for (int i = 0; i < 46; i++)
            {
                var k = kinds[i < 3 ? 0 : i < 12 ? 1 : i < 28 ? 2 : 3];
                var root = new GameObject("Bird").transform;
                root.SetParent(transform, false);
                float s = k.Item2;
                Part(root, Vector3.zero, new Vector3(0.25f, 0.22f, 0.7f) * s, k.Item1);
                Part(root, new Vector3(0, 0.05f, 0.4f) * s, new Vector3(0.18f, 0.18f, 0.2f) * s, k.Item1 * 0.9f);
                var wl = new GameObject("wl").transform; wl.SetParent(root, false); wl.localPosition = new Vector3(-0.1f * s, 0.05f, 0);
                var wr = new GameObject("wr").transform; wr.SetParent(root, false); wr.localPosition = new Vector3(0.1f * s, 0.05f, 0);
                Part(wl, new Vector3(-0.45f, 0, 0) * s, new Vector3(0.9f, 0.04f, 0.38f) * s, k.Item1);
                Part(wr, new Vector3(0.45f, 0, 0) * s, new Vector3(0.9f, 0.04f, 0.38f) * s, k.Item1);
                var b = new Bird { tr = root, wingL = wl, wingR = wr, size = s, soar = k.Item3, speed = k.Item3 ? 13f : 10f };
                if (i % 3 == 0 || perches.Count == 0) { b.state = 1; root.position = new Vector3(Random.Range(-250f, 250f), Random.Range(25f, 60f), Random.Range(-250f, 250f)); b.target = RandomSky(); b.t = Random.Range(5f, 20f); }
                else { b.state = 0; b.perch = perches[Random.Range(0, perches.Count)]; root.position = b.perch; root.rotation = Quaternion.Euler(0, Random.Range(0, 360), 0); b.t = Random.Range(10f, 60f); }
                birds.Add(b);
            }
        }

        static Vector3 RandomSky() => new Vector3(Random.Range(-260f, 260f), Random.Range(25f, 70f), Random.Range(-260f, 260f));

        public void Scare(Vector3 p, float radius)
        {
            foreach (var b in birds)
            {
                if ((b.tr.position - p).sqrMagnitude > radius * radius) continue;
                Vector3 away = b.tr.position - p; away.y = 0;
                if (away.sqrMagnitude < 0.1f) away = Random.insideUnitSphere;
                away.y = 0;
                b.state = 1;
                b.vel = (away.normalized * 0.8f + Vector3.up) .normalized * b.speed * 1.4f;
                b.target = b.tr.position + away.normalized * Random.Range(80f, 160f) + Vector3.up * Random.Range(30f, 60f);
                b.t = Random.Range(12f, 25f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            foreach (var b in birds)
            {
                if (b.state == 0)
                {
                    b.t -= dt;
                    b.wingL.localRotation = Quaternion.Euler(0, 0, -8); b.wingR.localRotation = Quaternion.Euler(0, 0, 8);
                    if (Random.value < dt * 0.3f) b.tr.rotation *= Quaternion.Euler(0, Random.Range(-60f, 60f), 0);
                    if (b.t <= 0) { b.state = 1; b.target = RandomSky(); b.t = Random.Range(10f, 30f); b.vel = Vector3.up * 4f + b.tr.forward * 4f; }
                    continue;
                }
                Vector3 to = b.target - b.tr.position;
                if (b.state == 1)
                {
                    b.t -= dt;
                    if (to.magnitude < 10f) b.target = RandomSky();
                    if (b.t <= 0 && perches.Count > 0) { b.state = 2; b.perch = perches[Random.Range(0, perches.Count)]; b.target = b.perch; }
                }
                else if (to.magnitude < 0.8f)
                {
                    b.state = 0; b.tr.position = b.perch; b.t = Random.Range(15f, 60f);
                    b.tr.rotation = Quaternion.Euler(0, b.tr.eulerAngles.y, 0);
                    continue;
                }
                float sp = b.state == 2 ? Mathf.Lerp(3f, b.speed, Mathf.Clamp01(to.magnitude / 25f)) : b.speed;
                b.vel = Vector3.Lerp(b.vel, to.normalized * sp, dt * (b.state == 2 ? 2.5f : 0.9f));
                b.tr.position += b.vel * dt;
                if (b.vel.sqrMagnitude > 0.1f)
                {
                    Quaternion look = Quaternion.LookRotation(b.vel);
                    float bank = Vector3.SignedAngle(b.tr.forward, b.vel, Vector3.up) * 2f;
                    b.tr.rotation = Quaternion.Slerp(b.tr.rotation, look * Quaternion.Euler(0, 0, -Mathf.Clamp(bank, -40, 40)), dt * 3f);
                }
                bool gliding = b.soar && b.vel.y < 1f && b.state == 1;
                b.flap += dt * (gliding ? 2f : 14f / b.size);
                float a = gliding ? 4f + Mathf.Sin(b.flap) * 3f : Mathf.Sin(b.flap) * 45f;
                b.wingL.localRotation = Quaternion.Euler(0, 0, a); b.wingR.localRotation = Quaternion.Euler(0, 0, -a);
            }
        }
    }
}
