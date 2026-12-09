using UnityEngine;
using UnityEngine.Rendering;

namespace SkySentinel
{
    /// <summary>
    /// All visual effects: fire, smoke, debris, sparks, blood, tracers, and ground decals.
    /// Each effect type is ONE world-space ParticleSystem that we Emit() into, so a huge
    /// explosion costs a single draw call.
    /// </summary>
    public class Fx : MonoBehaviour
    {
        ParticleSystem fire, smoke, dust, debris, sparks, blood, tracer, flash, trail;
        Decals decals;

        public static Fx I;

        void Awake()
        {
            I = this;
            fire = Make("Fire", Mats.Additive, 0f, Grad(new Color(1f, 0.85f, 0.4f), new Color(1f, 0.35f, 0.05f), 1f, 0f), Curve(0.5f, 1.4f), false);
            flash = Make("Flash", Mats.Additive, 0f, Grad(new Color(1f, 1f, 0.9f), new Color(1f, 0.7f, 0.3f), 1f, 0f), Curve(1f, 1.6f), false);
            smoke = Make("Smoke", Mats.Particle, -0.05f, Grad(new Color(0.25f, 0.24f, 0.23f), new Color(0.55f, 0.53f, 0.5f), 0.75f, 0f), Curve(0.4f, 2.6f), false);
            dust = Make("Dust", Mats.Particle, 0.25f, Grad(new Color(0.72f, 0.62f, 0.45f), new Color(0.8f, 0.72f, 0.58f), 0.8f, 0f), Curve(0.5f, 2.2f), false);
            debris = Make("Debris", Mats.Particle, 2.2f, Grad(new Color(0.18f, 0.15f, 0.12f), new Color(0.25f, 0.22f, 0.2f), 1f, 1f), Curve(1f, 1f), false);
            sparks = Make("Sparks", Mats.Additive, 1.2f, Grad(new Color(1f, 0.95f, 0.6f), new Color(1f, 0.5f, 0.1f), 1f, 0f), Curve(1f, 0.5f), true);
            blood = Make("Blood", Mats.Particle, 1.6f, Grad(new Color(0.75f, 0.02f, 0.02f), new Color(0.45f, 0f, 0f), 1f, 0.6f), Curve(0.8f, 1.3f), false);
            tracer = Make("Tracer", Mats.Additive, 0f, Grad(new Color(1f, 0.9f, 0.5f), new Color(1f, 0.6f, 0.2f), 1f, 1f), Curve(1f, 1f), true);
            trail = Make("Trail", Mats.Particle, -0.02f, Grad(new Color(0.85f, 0.85f, 0.85f), new Color(0.6f, 0.6f, 0.6f), 0.6f, 0f), Curve(0.5f, 2.5f), false);
            var tr = tracer.GetComponent<ParticleSystemRenderer>();
            tr.velocityScale = 0.035f; tr.lengthScale = 1f;
            var sr = sparks.GetComponent<ParticleSystemRenderer>();
            sr.velocityScale = 0.05f; sr.lengthScale = 1f;
            decals = new Decals(transform, 220);
        }

        static Gradient Grad(Color a, Color b, float a0, float a1)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 1f) },
                      new[] { new GradientAlphaKey(a0, 0f), new GradientAlphaKey(a0 * 0.8f + a1 * 0.2f, 0.4f), new GradientAlphaKey(a1, 1f) });
            return g;
        }

        static AnimationCurve Curve(float s0, float s1) => AnimationCurve.EaseInOut(0f, s0, 1f, s1);

        ParticleSystem Make(string n, Material m, float gravity, Gradient g, AnimationCurve size, bool stretch)
        {
            var go = new GameObject("FX_" + n);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; // keeps the system alive so Emit()ed particles always simulate
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 4000;
            main.gravityModifier = gravity;
            main.startSpeed = 0f;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var col = ps.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(g);
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, size);
            if (!stretch)
            {
                var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m;
            r.renderMode = stretch ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortMode = ParticleSystemSortMode.None;
            ps.Play();
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector3 pos, Vector3 vel, float size, float life, Color col)
        {
            var ep = new ParticleSystem.EmitParams
            {
                position = pos,
                velocity = vel,
                startSize = size,
                startLifetime = life,
                startColor = col,
                rotation = Random.Range(0f, 360f),
                applyShapeToPosition = false
            };
            ps.Emit(ep, 1);
        }

        /// <summary>scale: 0.4 = grenade/cannon pop, 1 = cannon, 2.5 = Hellfire.</summary>
        public void Explosion(Vector3 p, float scale)
        {
            p.y = Mathf.Max(p.y, 0.3f);
            Emit(flash, p + Vector3.up * scale, Vector3.zero, 9f * scale, 0.18f, Color.white);
            int nf = Mathf.RoundToInt(14 * scale);
            for (int i = 0; i < nf; i++)
                Emit(fire, p + Random.insideUnitSphere * scale * 1.2f, (Random.insideUnitSphere + Vector3.up * 0.8f) * 5f * scale, Random.Range(2.5f, 4.5f) * scale, Random.Range(0.35f, 0.8f), Color.white);
            int ns = Mathf.RoundToInt(16 * scale);
            for (int i = 0; i < ns; i++)
                Emit(smoke, p + Random.insideUnitSphere * scale * 1.5f, (Random.insideUnitSphere * 2f + Vector3.up * 3f) * scale, Random.Range(3f, 5f) * scale, Random.Range(2.5f, 5f), Color.white);
            int nd = Mathf.RoundToInt(18 * scale);
            for (int i = 0; i < nd; i++)
            {
                Vector3 d = Random.insideUnitSphere; d.y = Mathf.Abs(d.y) + 0.6f;
                Emit(debris, p, d * Random.Range(8f, 18f) * Mathf.Sqrt(scale), Random.Range(0.25f, 0.6f), Random.Range(0.8f, 1.6f), Color.white);
            }
            for (int i = 0; i < nd; i++)
            {
                Vector3 d = Random.insideUnitSphere; d.y = Mathf.Abs(d.y) + 0.3f;
                Emit(sparks, p, d * Random.Range(15f, 32f) * Mathf.Sqrt(scale), 0.35f, Random.Range(0.3f, 0.7f), Color.white);
            }
            for (int i = 0; i < 8 * scale; i++)
                Emit(dust, p + new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f)) * scale * 2f, new Vector3(Random.Range(-1f, 1f), 0.4f, Random.Range(-1f, 1f)) * 6f * scale, Random.Range(3f, 5f) * scale, Random.Range(1.5f, 3f), Color.white);
            decals.Add(new Vector3(p.x, 0, p.z), 3.2f * scale + 1f, new Color(0.08f, 0.07f, 0.06f, 0.85f));
        }

        public void Impact(Vector3 p, bool structure)
        {
            if (structure)
            {
                for (int i = 0; i < 5; i++)
                    Emit(sparks, p, (Random.insideUnitSphere + Vector3.up * 0.5f) * 14f, 0.25f, Random.Range(0.15f, 0.35f), Color.white);
                Emit(dust, p, Vector3.up * 1.5f, 1.4f, 0.9f, new Color(0.85f, 0.82f, 0.78f));
            }
            else
            {
                for (int i = 0; i < 3; i++)
                    Emit(dust, p + Random.insideUnitSphere * 0.4f, (Random.insideUnitSphere + Vector3.up * 2f) * 2.5f, Random.Range(1.0f, 1.8f), Random.Range(0.6f, 1.1f), Color.white);
                Emit(debris, p, (Random.insideUnitSphere + Vector3.up * 2f) * 4f, 0.2f, 0.6f, Color.white);
            }
        }

        public void Blood(Vector3 p, Vector3 dir, bool big)
        {
            int n = big ? 16 : 6;
            for (int i = 0; i < n; i++)
                Emit(blood, p + Vector3.up * 0.9f, (dir * 2f + Random.insideUnitSphere * 2.2f + Vector3.up * 1.5f), Random.Range(0.25f, 0.5f), Random.Range(0.4f, 0.8f), Color.white);
            decals.Add(new Vector3(p.x, 0, p.z) + dir * 0.6f, big ? Random.Range(1.6f, 2.4f) : Random.Range(0.7f, 1.1f), new Color(0.45f, 0.02f, 0.02f, 0.9f));
        }

        public void Tracer(Vector3 from, Vector3 to, float speed, Color col)
        {
            Vector3 d = to - from; float dist = d.magnitude;
            if (dist < 0.1f) return;
            Emit(tracer, from, d / dist * speed, 0.35f, dist / speed, col);
        }

        public void Muzzle(Vector3 p, float size)
        {
            Emit(flash, p, Vector3.zero, size, 0.06f, new Color(1f, 0.85f, 0.5f));
        }

        public void Smoke(Vector3 p, float size, float life)
        {
            Emit(smoke, p, Vector3.up * 1.2f + Random.insideUnitSphere * 0.4f, size, life, Color.white);
        }

        public void Trail(Vector3 p)
        {
            Emit(trail, p, Random.insideUnitSphere * 0.3f, 1.2f, 1.6f, Color.white);
            Emit(fire, p, Vector3.zero, 0.9f, 0.08f, Color.white);
        }

        public void Dust(Vector3 p)
        {
            Emit(dust, p + Vector3.up * 0.3f, Random.insideUnitSphere * 0.8f + Vector3.up * 0.6f, Random.Range(1.2f, 2.2f), Random.Range(1.0f, 1.8f), Color.white);
        }

        public void Fire(Vector3 p, float size)
        {
            Emit(fire, p + Random.insideUnitSphere * size * 0.4f, Vector3.up * 2.5f, size, Random.Range(0.4f, 0.8f), Color.white);
        }

        /// <summary>Ring buffer of flat ground quads (craters, blood pools) in ONE mesh.</summary>
        class Decals
        {
            readonly Mesh mesh;
            readonly Vector3[] v; readonly Color[] c; readonly Vector2[] uv; readonly int[] t;
            int next; readonly int max;

            public Decals(Transform parent, int count)
            {
                max = count;
                v = new Vector3[count * 4]; c = new Color[count * 4]; uv = new Vector2[count * 4]; t = new int[count * 6];
                for (int i = 0; i < count; i++)
                {
                    uv[i * 4] = new Vector2(0, 0); uv[i * 4 + 1] = new Vector2(0, 1); uv[i * 4 + 2] = new Vector2(1, 1); uv[i * 4 + 3] = new Vector2(1, 0);
                    t[i * 6] = i * 4; t[i * 6 + 1] = i * 4 + 1; t[i * 6 + 2] = i * 4 + 2;
                    t[i * 6 + 3] = i * 4; t[i * 6 + 4] = i * 4 + 2; t[i * 6 + 5] = i * 4 + 3;
                }
                mesh = new Mesh { name = "decals" };
                mesh.MarkDynamic();
                mesh.vertices = v; mesh.colors = c; mesh.uv = uv; mesh.triangles = t;
                mesh.bounds = new Bounds(Vector3.zero, new Vector3(2000, 50, 2000));
                var go = new GameObject("Decals");
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = Mats.Decal;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            public void Add(Vector3 p, float size, Color col)
            {
                int i = next; next = (next + 1) % max;
                float a = Random.Range(0f, Mathf.PI * 2f);
                Vector3 ax = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * size * 0.5f;
                Vector3 az = new Vector3(-ax.z, 0, ax.x);
                Vector3 up = Vector3.up * (0.05f + (i % 7) * 0.002f);
                v[i * 4] = p - ax - az + up; v[i * 4 + 1] = p - ax + az + up; v[i * 4 + 2] = p + ax + az + up; v[i * 4 + 3] = p + ax - az + up;
                for (int k = 0; k < 4; k++) c[i * 4 + k] = col;
                mesh.vertices = v;
                mesh.colors = c;
            }
        }
    }
}
