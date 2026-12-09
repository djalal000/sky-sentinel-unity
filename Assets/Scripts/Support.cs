using System.Collections.Generic;
using UnityEngine;

namespace SkySentinel
{
    /// <summary>
    /// The three support abilities from the web version:
    /// MEDKIT (a medevac helicopter flies in and drops a crate that heals the squad),
    /// GRENADES (a cluster of grenades around the crosshair),
    /// DRONE (a kamikaze quadcopter launched from the refuge that dives on the crosshair).
    /// </summary>
    public class Support : MonoBehaviour
    {
        public static Support I;
        public readonly float[] cd = { 40, 25, 30 };     // med, grenade, drone (before upgrades)
        public readonly float[] t = new float[3];        // remaining cooldown
        public static readonly string[] Names = { "med", "grn", "drn" };

        class Heli { public Transform tr, rotor, tail; public Vector3 from, to, drop; public float t; public int phase; public AudioSource snd; }
        class Crate { public Transform tr; public float vy; }
        class Drone { public Transform tr; public Transform[] props; public Vector3 target; public float t; public AudioSource snd; }
        readonly List<Heli> helis = new List<Heli>();
        readonly List<Crate> crates = new List<Crate>();
        readonly List<Drone> drones = new List<Drone>();

        void Awake() { I = this; }

        public float Cooldown(int i) => cd[i] * Prog.Support;
        public bool Ready(int i) => t[i] <= 0;
        public float Frac(int i) => t[i] <= 0 ? 1f : 1f - t[i] / Cooldown(i);

        public void ResetAll()
        {
            for (int i = 0; i < 3; i++) t[i] = 0;
            foreach (var h in helis) { if (h.tr) Destroy(h.tr.gameObject); if (h.snd) Destroy(h.snd); }
            foreach (var c in crates) if (c.tr) Destroy(c.tr.gameObject);
            foreach (var d in drones) { if (d.tr) Destroy(d.tr.gameObject); if (d.snd) Destroy(d.snd); }
            helis.Clear(); crates.Clear(); drones.Clear();
        }

        public void Use(int i)
        {
            if (!Ready(i) || Game.I.state != GameState.Playing) return;
            t[i] = Cooldown(i);
            if (i == 0) Medevac();
            else if (i == 1) Grenades(Game.I.ship.aimWorld);
            else LaunchDrone(Game.I.ship.aimWorld);
        }

        // ---------------------------------------------------------------- medkit
        void Medevac()
        {
            var vip = Game.I.Vip;
            Vector3 over = vip != null && !vip.dead ? vip.transform.position : Vector3.zero;
            float a = Random.Range(0f, Mathf.PI * 2);
            Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            var h = new Heli { from = over + dir * 320f + Vector3.up * 40f, to = over - dir * 320f + Vector3.up * 40f, drop = over + Vector3.up * 26f };
            h.tr = BuildHeli(out h.rotor, out h.tail);
            h.tr.position = h.from;
            h.snd = Sfx.I.Loop("heli", 0.0f);
            helis.Add(h);
            Game.I.hud.Message("MEDEVAC INBOUND", new Color(0.5f, 1f, 0.6f), 2f);
            Sfx.I.Play("radio", 0.5f);
        }

        Transform BuildHeli(out Transform rotor, out Transform tail)
        {
            var b = new MeshBuilder();
            Color body = new Color(0.32f, 0.38f, 0.28f);
            b.Box(new Vector3(0, 0, 0), new Vector3(2.4f, 2.2f, 6f), 0, MeshBuilder.Col(body, 0.5f), false, null, false);
            b.Box(new Vector3(0, 0.2f, 3.2f), new Vector3(2.0f, 1.6f, 1.2f), 0, MeshBuilder.Col(new Color(0.25f, 0.3f, 0.35f)), false, null, false);
            b.Box(new Vector3(0, 0.4f, -6f), new Vector3(0.5f, 0.6f, 7f), 0, MeshBuilder.Col(body), false, null, false);
            b.Box(new Vector3(0, 1.4f, -9.2f), new Vector3(0.2f, 2.2f, 1.0f), 0, MeshBuilder.Col(body), false, null, false);
            b.Box(new Vector3(0, -1.5f, 0), new Vector3(2.8f, 0.15f, 4.5f), 0, MeshBuilder.Col(new Color(0.2f, 0.2f, 0.2f)), false, null, false);
            // red cross on the roof
            b.Box(new Vector3(0, 1.12f, 0), new Vector3(1.6f, 0.02f, 0.5f), 0, MeshBuilder.Col(new Color(0.9f, 0.1f, 0.1f)), false, null, false);
            b.Box(new Vector3(0, 1.12f, 0), new Vector3(0.5f, 0.02f, 1.6f), 0, MeshBuilder.Col(new Color(0.9f, 0.1f, 0.1f)), false, null, false);
            var go = b.BuildObject("Medevac");
            go.transform.localScale = Vector3.one * 1.5f;
            Mats.AddBlob(go.transform, 6f, 9f).SetActive(false);
            var rb = new MeshBuilder();
            rb.Box(Vector3.zero, new Vector3(14f, 0.08f, 0.5f), 0, MeshBuilder.Col(new Color(0.12f, 0.12f, 0.12f)), false, null, false);
            rb.Box(Vector3.zero, new Vector3(0.5f, 0.08f, 14f), 0, MeshBuilder.Col(new Color(0.12f, 0.12f, 0.12f)), false, null, false);
            var r = rb.BuildObject("Rotor", go.transform);
            r.transform.localPosition = new Vector3(0, 1.5f, 0);
            rotor = r.transform;
            var tb = new MeshBuilder();
            tb.Box(Vector3.zero, new Vector3(0.06f, 2.4f, 0.3f), 0, MeshBuilder.Col(new Color(0.12f, 0.12f, 0.12f)), false, null, false);
            var tr = tb.BuildObject("Tail", go.transform);
            tr.transform.localPosition = new Vector3(0.25f, 1.4f, -9.2f);
            tail = tr.transform;
            return go.transform;
        }

        void DropCrate(Vector3 p)
        {
            var b = new MeshBuilder();
            b.Box(Vector3.zero, new Vector3(1.4f, 1.0f, 1.4f), 0, MeshBuilder.Col(new Color(0.92f, 0.92f, 0.9f)), false, null, false);
            b.Box(new Vector3(0, 0.51f, 0), new Vector3(1.0f, 0.02f, 0.3f), 0, MeshBuilder.Col(new Color(0.9f, 0.1f, 0.1f)), false, null, false);
            b.Box(new Vector3(0, 0.51f, 0), new Vector3(0.3f, 0.02f, 1.0f), 0, MeshBuilder.Col(new Color(0.9f, 0.1f, 0.1f)), false, null, false);
            // parachute
            b.Cyl(new Vector3(0, 4f, 0), 2.6f, 0.4f, 1.4f, 8, MeshBuilder.Col(new Color(0.95f, 0.55f, 0.15f)), true);
            var go = b.BuildObject("Medkit");
            go.transform.position = p;
            crates.Add(new Crate { tr = go.transform, vy = -6f });
        }

        void Heal()
        {
            foreach (var f in Game.I.friends)
                if (f && !f.dead) f.hp = Mathf.Min(f.maxHp, f.hp + f.maxHp * 0.45f);
            Sfx.I.Play("heal", 0.8f);
            Game.I.hud.Message("SQUAD HEALED", new Color(0.5f, 1f, 0.6f), 1.8f);
            Game.I.Pop(Game.I.Vip ? Game.I.Vip.transform.position : Vector3.zero, "+45% HP", new Color(0.5f, 1f, 0.6f));
        }

        // ---------------------------------------------------------------- grenades
        void Grenades(Vector3 at)
        {
            Sfx.I.Play("pin", 0.7f);
            for (int k = 0; k < 6; k++)
            {
                float a = k * Mathf.PI / 3f + Random.Range(-0.3f, 0.3f);
                Vector3 p = at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Random.Range(2f, 7f);
                float delay = 0.9f + k * 0.18f;
                Game.I.Later(0.35f + k * 0.1f, () => Sfx.I.Play("throw", 0.35f, Random.Range(0.9f, 1.2f)));
                Game.I.Later(delay, () => Game.I.Explode(p, 5.5f * Prog.Blast, 120f, 0.6f, true));
            }
        }

        // ---------------------------------------------------------------- drone
        void LaunchDrone(Vector3 at)
        {
            var b = new MeshBuilder();
            Color32 dark = MeshBuilder.Col(new Color(0.15f, 0.15f, 0.16f), 0.6f);
            b.Box(Vector3.zero, new Vector3(0.6f, 0.25f, 0.6f), 0, dark, false, null, false);
            b.BoxRot(Vector3.zero, new Vector3(1.8f, 0.08f, 0.12f), Quaternion.Euler(0, 45, 0), dark);
            b.BoxRot(Vector3.zero, new Vector3(1.8f, 0.08f, 0.12f), Quaternion.Euler(0, -45, 0), dark);
            b.Box(new Vector3(0, -0.2f, 0.1f), new Vector3(0.25f, 0.25f, 0.5f), 0, MeshBuilder.Col(new Color(0.4f, 0.45f, 0.3f)), false, null, false); // charge
            var go = b.BuildObject("Drone");
            go.transform.localScale = Vector3.one * 1.6f;
            go.transform.position = new Vector3(0, 6f, 0);
            var props = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var pb = new MeshBuilder();
                pb.Box(Vector3.zero, new Vector3(0.7f, 0.02f, 0.08f), 0, MeshBuilder.Col(new Color(0.3f, 0.3f, 0.3f)), false, null, false);
                var p = pb.BuildObject("prop", go.transform);
                float a = (45 + i * 90) * Mathf.Deg2Rad;
                p.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.64f, 0.1f, Mathf.Sin(a) * 0.64f);
                props[i] = p.transform;
            }
            drones.Add(new Drone { tr = go.transform, props = props, target = at, snd = Sfx.I.Loop("drone", 0.0f) });
            Game.I.hud.Message("DRONE AWAY", new Color(1f, 0.8f, 0.4f), 1.4f);
        }

        // ---------------------------------------------------------------- update
        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            if (Game.I.state == GameState.Playing) for (int i = 0; i < 3; i++) if (t[i] > 0) t[i] -= dt;

            for (int i = helis.Count - 1; i >= 0; i--)
            {
                var h = helis[i];
                h.t += dt;
                h.rotor.Rotate(0, 1500f * dt, 0);
                h.tail.Rotate(2000f * dt, 0, 0);
                Vector3 goal = h.phase == 0 ? h.drop : h.to;
                Vector3 to = goal - h.tr.position;
                float sp = h.phase == 0 ? Mathf.Clamp(to.magnitude * 0.6f, 4f, 40f) : 45f;
                Vector3 step = to.normalized * Mathf.Min(to.magnitude, sp * dt);
                h.tr.position += step;
                if (to.sqrMagnitude > 1f)
                {
                    Vector3 flat = to; flat.y = 0;
                    if (flat.sqrMagnitude > 0.1f) h.tr.rotation = Quaternion.Slerp(h.tr.rotation, Quaternion.LookRotation(flat) * Quaternion.Euler(Mathf.Clamp(sp * 0.4f, 0, 14f), 0, 0), dt * 2f);
                }
                float dist = Game.I.DistToView(h.tr.position);
                if (h.snd) h.snd.volume = Mathf.Clamp01(0.6f / (1f + dist / 120f)) * Sfx.I.Master;
                if (h.phase == 0 && to.magnitude < 1.5f) { h.phase = 1; DropCrate(h.tr.position - Vector3.up * 2f); }
                if (h.phase == 1 && to.magnitude < 5f)
                {
                    if (h.snd) Destroy(h.snd);
                    Destroy(h.tr.gameObject);
                    helis.RemoveAt(i);
                }
            }
            for (int i = crates.Count - 1; i >= 0; i--)
            {
                var c = crates[i];
                c.tr.position += Vector3.up * c.vy * dt;
                c.tr.Rotate(0, 30f * dt, 0);
                if (c.tr.position.y <= 0.5f)
                {
                    Heal();
                    Fx.I.Smoke(c.tr.position, 2f, 2f);
                    Destroy(c.tr.gameObject);
                    crates.RemoveAt(i);
                }
            }
            for (int i = drones.Count - 1; i >= 0; i--)
            {
                var d = drones[i];
                d.t += dt;
                foreach (var p in d.props) p.Rotate(0, 2400f * dt, 0);
                Vector3 flat = d.target - d.tr.position; flat.y = 0;
                Vector3 goal = flat.magnitude > 18f ? new Vector3(d.target.x, 14f, d.target.z) : d.target;
                Vector3 to = goal - d.tr.position;
                float sp = flat.magnitude > 18f ? 32f : 40f;
                d.tr.position += to.normalized * Mathf.Min(to.magnitude, sp * dt);
                if (flat.sqrMagnitude > 0.1f) d.tr.rotation = Quaternion.Slerp(d.tr.rotation, Quaternion.LookRotation(flat) * Quaternion.Euler(15, 0, 0), dt * 4f);
                if (d.snd) d.snd.volume = Mathf.Clamp01(0.5f / (1f + Game.I.DistToView(d.tr.position) / 80f)) * Sfx.I.Master;
                if (to.magnitude < 1.2f || d.t > 25f)
                {
                    Game.I.Explode(d.tr.position, 9f * Prog.Blast, 300f, 1.3f, true);
                    if (d.snd) Destroy(d.snd);
                    Destroy(d.tr.gameObject);
                    drones.RemoveAt(i);
                }
            }
        }
    }
}
