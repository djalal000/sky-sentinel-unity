using System.Collections.Generic;
using UnityEngine;

namespace SkySentinel
{
    public enum FlyMode { Run, Orbit }

    /// <summary>
    /// The gunship: flies real attack runs (racetrack: pass beside the target, run out, bank around, come back)
    /// or a pylon-turn orbit. Owns the camera, the stabilized sensor aim point and the three weapons,
    /// whose stats come from the hangar loadout and upgrades (Prog).
    /// </summary>
    public class Ship : MonoBehaviour
    {
        public Camera cam;
        public FlyMode mode = FlyMode.Run;
        public int current;          // 0 gun, 1 cannon, 2 missile

        // ---- flight (web: orbit R 150, H 225)
        public float altitude = 225f;
        float speed = 30f;
        const float RunHalf = 150f, RunRadius = 95f, OrbitRadius = 150f, OrbitSpeed = 14f;
        float s, trackYaw, orbitAngle;
        Vector3 pathCenter, shipPos, shipVel;
        float heading, roll, prevHeading;
        public float Heading => heading;
        public bool InTurn { get; private set; }

        // ---- sensor
        public Vector3 aimWorld;
        Vector3 lookPoint;
        public int zoomLevel;
        public static readonly float[] Fovs = { 34f, 17f, 8f };
        float fov = 34f, shake;
        public bool thermal;

        // ---- weapons state
        public int ammo; public float reloadT, shotT;      // gun
        public float canT;                                  // cannon cooldown (0 = ready)
        public int missiles; public float misT;            // missile stock & recharge
        public bool GunReloading => reloadT > 0;

        class Missile { public Transform tr; public Vector3 target; public Vector3 vel; public float t; public string kind; }
        readonly List<Missile> flying = new List<Missile>();
        class Pending { public Vector3 p; public float t; public int w; public bool structure; }
        readonly List<Pending> pending = new List<Pending>();

        public void Init()
        {
            var cgo = new GameObject("GunshipCamera");
            cgo.transform.SetParent(transform, false);
            cam = cgo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.78f, 0.66f, 0.48f);
            cam.nearClipPlane = 5f; cam.farClipPlane = 2200f;
            cam.fieldOfView = fov;
            cgo.AddComponent<AudioListener>();
            ResetFlight();
        }

        public void ResetWeapons()
        {
            Prog.ApplyLoadout();
            ammo = Prog.Mag; reloadT = 0; shotT = 0; canT = 0;
            missiles = Prog.MisMax; misT = 0;
            current = 0;
        }

        public void ResetFlight()
        {
            pathCenter = Vector3.zero; lookPoint = Vector3.zero; aimWorld = Vector3.zero;
            s = 0; trackYaw = 20f; orbitAngle = 0;
            shipPos = PathPoint(s, out _);
            shipVel = Vector3.zero;
            foreach (var m in flying) if (m.tr) Destroy(m.tr.gameObject);
            flying.Clear(); pending.Clear();
            zoomLevel = 0;
            ResetWeapons();
        }

        Vector3 PathPoint(float sp, out Vector3 tangent)
        {
            Vector3 local;
            if (mode == FlyMode.Orbit)
            {
                float a = orbitAngle;
                local = new Vector3(Mathf.Cos(a) * OrbitRadius, 0, Mathf.Sin(a) * OrbitRadius);
                tangent = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a));
            }
            else
            {
                float L = RunHalf, R = RunRadius;
                float straight = 2 * L, arc = Mathf.PI * R, total = 2 * straight + 2 * arc;
                float u = Mathf.Repeat(sp, total);
                if (u < straight) { local = new Vector3(-L + u, 0, -R); tangent = Vector3.right; }
                else if (u < straight + arc)
                {
                    float th = -Mathf.PI / 2 + (u - straight) / R;
                    local = new Vector3(L + Mathf.Cos(th) * R, 0, Mathf.Sin(th) * R);
                    tangent = new Vector3(-Mathf.Sin(th), 0, Mathf.Cos(th));
                }
                else if (u < 2 * straight + arc) { local = new Vector3(L - (u - straight - arc), 0, R); tangent = Vector3.left; }
                else
                {
                    float th = Mathf.PI / 2 + (u - 2 * straight - arc) / R;
                    local = new Vector3(-L + Mathf.Cos(th) * R, 0, Mathf.Sin(th) * R);
                    tangent = new Vector3(-Mathf.Sin(th), 0, Mathf.Cos(th));
                }
                Quaternion q = Quaternion.Euler(0, trackYaw, 0);
                local = q * local; tangent = q * tangent;
            }
            return pathCenter + local + Vector3.up * altitude;
        }

        public void SetMode(FlyMode m)
        {
            if (m == mode) return;
            Vector3 rel = shipPos - pathCenter; rel.y = 0;
            mode = m;
            if (m == FlyMode.Orbit) orbitAngle = Mathf.Atan2(rel.z, rel.x);
            else
            {
                float best = float.MaxValue, bestS = 0;
                for (float t = 0; t < 1300; t += 10)
                {
                    float d = (PathPoint(t, out _) - shipPos).sqrMagnitude;
                    if (d < best) { best = d; bestS = t; }
                }
                s = bestS;
            }
        }

        public void Fly(float dt, bool menu)
        {
            trackYaw += dt * 2.0f;
            if (mode == FlyMode.Run && !menu) s += speed * dt; else orbitAngle += (menu ? 6f : OrbitSpeed) / OrbitRadius * dt;
            pathCenter = Vector3.Lerp(pathCenter, new Vector3(lookPoint.x, 0, lookPoint.z), dt * 0.25f);
            Vector3 want = menu ? MenuPoint(out Vector3 tan) : PathPoint(s, out tan);
            Vector3 acc = (want - shipPos) * 2.2f - shipVel * 2.6f;
            shipVel += acc * dt;
            shipPos += shipVel * dt;
            Vector3 vdir = tan * speed + shipVel * 0.3f;
            heading = Mathf.Atan2(vdir.x, vdir.z) * Mathf.Rad2Deg;
            float turnRate = Mathf.DeltaAngle(prevHeading, heading) / Mathf.Max(dt, 0.0001f);
            prevHeading = heading;
            InTurn = Mathf.Abs(turnRate) > 6f;
            roll = Mathf.Lerp(roll, Mathf.Clamp(-turnRate * 0.9f, -22f, 22f), dt * 1.5f);

            float tt = Time.time;
            Vector3 turb = new Vector3(Mathf.PerlinNoise(tt * 0.3f, 1.7f) - 0.5f, Mathf.PerlinNoise(tt * 0.25f, 9.1f) - 0.5f, Mathf.PerlinNoise(tt * 0.3f, 4.2f) - 0.5f) * 2f;
            transform.position = shipPos + turb;

            shake = Mathf.MoveTowards(shake, 0, dt * 3f);
            fov = Mathf.Lerp(fov, Fovs[zoomLevel], dt * 6f);
            cam.fieldOfView = fov;
            float sh = Prog.D.shake ? shake : 0f;
            Vector3 look = lookPoint + Random.insideUnitSphere * sh * 0.8f * (fov / 34f);
            Quaternion rot = Quaternion.LookRotation(look - transform.position, Vector3.up);
            transform.rotation = rot * Quaternion.Euler(0, 0, roll * 0.3f);

            if (menu) return;
            // weapon timers
            if (shotT > 0) shotT -= dt;
            if (reloadT > 0) { reloadT -= dt; if (reloadT <= 0) ammo = Prog.Mag; }
            if (canT > 0) canT -= dt;
            if (missiles < Prog.MisMax)
            {
                misT += dt;
                if (misT >= Prog.MisRecharge) { misT = 0; missiles++; Sfx.I.Play("radio", 0.25f, 1.3f); }
            }
            UpdateProjectiles(dt);
        }

        Vector3 MenuPoint(out Vector3 tangent)
        {
            float a = orbitAngle;
            tangent = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a));
            return new Vector3(Mathf.Cos(a) * 60f, 330f, Mathf.Sin(a) * 60f);
        }

        public void Pan(Vector2 edge, float dt)
        {
            float m = Mathf.Max(Mathf.Abs(edge.x), Mathf.Abs(edge.y));
            float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.95f, m));
            Vector3 to = aimWorld - lookPoint; to.y = 0;
            lookPoint += to * Mathf.Min(1f, k * dt * 1.2f);
            Vector2 flat = new Vector2(lookPoint.x, lookPoint.z);
            if (flat.magnitude > 230f) { flat = flat.normalized * 230f; lookPoint = new Vector3(flat.x, 0, flat.y); }
        }

        public void CenterOn(Vector3 p) { lookPoint = new Vector3(p.x, 0, p.z); }
        public Vector3 LookPoint => lookPoint;
        public void AddShake(float a) { shake = Mathf.Max(shake, a); }

        public void Select(int i) { if (i >= 0 && i < 3 && i != current) { current = i; Sfx.I.Play("click", 0.4f, 0.8f); } }
        public void CycleZoom() { zoomLevel = (zoomLevel + 1) % Fovs.Length; Sfx.I.Play("click", 0.4f, 1.4f); }
        public void SetZoom(int z) { zoomLevel = Mathf.Clamp(z, 0, Fovs.Length - 1); }

        public void Reload()
        {
            if (current != 0 || GunReloading || ammo == Prog.Mag) return;
            reloadT = Prog.Reload; Sfx.I.Play("reload", 0.5f);
        }

        public float CanReady => canT <= 0 ? 1f : 1f - canT / Prog.CanReload;

        /// <summary>Called every frame while the trigger is held.</summary>
        public void TryFire()
        {
            if (current == 0) FireGun();
            else if (current == 1) FireCannon();
            else FireMissile();
        }

        Vector3 Muzzle => transform.position + transform.right * 3f - transform.up * 2f;

        void FireGun()
        {
            var w = Prog.Gun;
            if (GunReloading || shotT > 0) return;
            if (ammo <= 0) { Reload(); return; }
            ammo--; shotT = w.rate;
            if (ammo <= 0) { reloadT = Prog.Reload; Sfx.I.Play("reload", 0.5f); }
            Game.I.stats.shots++;
            Vector3 muzzle = Muzzle;
            float dist = (aimWorld - muzzle).magnitude;
            Vector2 rnd = Random.insideUnitCircle * w.spread * dist;
            Vector3 target = aimWorld + new Vector3(rnd.x, 0, rnd.y);
            Ray r = new Ray(muzzle, (target + Vector3.up * 0.2f - muzzle).normalized);
            Vector3 hit = target; bool structure = false;
            if (Game.I.world.Raycast(r, out Vector3 h, out bool st)) { hit = h; structure = st; }
            pending.Add(new Pending { p = hit, t = (hit - muzzle).magnitude / 900f, w = 0, structure = structure });
            if (Random.value < 0.5f) Fx.I.Tracer(muzzle, hit, 700f, new Color(1f, 0.85f, 0.45f));
            Sfx.I.Play("gun", w.id == "gau" ? 0.4f : 0.55f, w.id == "gau" ? 1.25f : w.id == "bush" ? 0.8f : 1f);
            AddShake(w.id == "bush" ? 0.4f : 0.25f);
        }

        void FireCannon()
        {
            var w = Prog.Can;
            if (canT > 0) return;
            canT = Prog.CanReload;
            Vector3 muzzle = Muzzle;
            for (int i = 0; i < w.n; i++)
            {
                float dist = (aimWorld - muzzle).magnitude;
                Vector2 rnd = Random.insideUnitCircle * 0.003f * dist + (i > 0 ? Random.insideUnitCircle * 3f : Vector2.zero);
                Vector3 target = aimWorld + new Vector3(rnd.x, 0, rnd.y);
                Ray r = new Ray(muzzle, (target - muzzle).normalized);
                Vector3 hit = target; bool structure = false;
                if (Game.I.world.Raycast(r, out Vector3 h, out bool st)) { hit = h; structure = st; }
                pending.Add(new Pending { p = hit, t = (hit - muzzle).magnitude / 600f + i * 0.18f, w = 1, structure = structure });
                Fx.I.Tracer(muzzle, hit, 600f, new Color(1f, 0.6f, 0.3f));
            }
            Game.I.stats.shots++;
            Sfx.I.Play("cannon", w.id == "how" ? 1f : 0.8f, w.id == "how" ? 0.7f : 1f);
            AddShake(w.id == "how" ? 2f : 0.9f);
        }

        void FireMissile()
        {
            if (missiles <= 0 || shotT > 0) return;
            missiles--; shotT = 0.6f;
            Game.I.stats.missiles++;
            var go = new GameObject("Missile");
            var mb = new MeshBuilder();
            mb.Box(Vector3.zero, new Vector3(0.35f, 0.35f, 2.2f), 0, MeshBuilder.Col(new Color(0.85f, 0.85f, 0.82f), 0.9f), false, null, false);
            mb.Box(new Vector3(0, 0, -0.9f), new Vector3(1.0f, 0.06f, 0.3f), 0, MeshBuilder.Col(new Color(0.5f, 0.5f, 0.5f)), false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.Build("missile");
            go.AddComponent<MeshRenderer>().sharedMaterial = Mats.Lit;
            Vector3 start = transform.position - transform.up * 3f + transform.right * (Random.value < 0.5f ? -4f : 4f);
            go.transform.position = start;
            flying.Add(new Missile { tr = go.transform, target = aimWorld, vel = (transform.forward * 0.4f - Vector3.up * 0.2f) * 40f, t = 0, kind = Prog.Mis.kind });
            Sfx.I.Play("missile", 0.9f);
            AddShake(0.6f);
        }

        void UpdateProjectiles(float dt)
        {
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                var p = pending[i];
                p.t -= dt;
                if (p.t > 0) continue;
                pending.RemoveAt(i);
                if (p.w == 0)
                {
                    var w = Prog.Gun;
                    Fx.I.Impact(p.p, p.structure);
                    if (w.splash > 0)
                    {
                        Fx.I.Explosion(p.p, 0.35f);
                        Game.I.Explode(p.p, w.splash * 1.6f * Prog.Blast, 70f, 0f, true, true);
                    }
                    else Game.I.Explode(p.p, 1.5f, 48f * w.dmg, 0f, false, true);
                    if (Random.value < 0.3f) Sfx.I.Play(p.structure ? "ricochet" : "impact", 0.3f, 1f, Game.I.DistToView(p.p) * 0.3f);
                }
                else
                {
                    var w = Prog.Can;
                    Game.I.Explode(p.p, w.r * Prog.Blast, w.pw * 18f, w.pw / 8f, true);
                }
            }
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                var m = flying[i];
                m.t += dt;
                Vector3 to = m.target - m.tr.position;
                float sp = Mathf.Min(170f, 40f + m.t * 170f);
                m.vel = Vector3.Lerp(m.vel, to.normalized * sp, Mathf.Clamp01(dt * (1.5f + m.t * 4f)));
                m.tr.position += m.vel * dt;
                if (m.vel.sqrMagnitude > 0.1f) m.tr.rotation = Quaternion.LookRotation(m.vel);
                Fx.I.Trail(m.tr.position - m.vel.normalized * 1.2f);
                bool clusterSplit = m.kind == "cluster" && m.tr.position.y < 45f;
                if (to.magnitude < sp * dt * 1.5f || m.tr.position.y <= 0.2f || m.t > 9f || clusterSplit)
                {
                    var w = Prog.Mis;
                    float r = w.r * Prog.Blast;
                    if (m.kind == "cluster")
                    {
                        Game.I.Explode(m.target, r * 0.6f, w.pw * 14f, 1.2f, true);
                        for (int k = 0; k < 8; k++)
                        {
                            float a = k * Mathf.PI / 4f + Random.Range(-0.2f, 0.2f);
                            Vector3 bp = m.target + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Random.Range(r * 0.6f, r * 1.4f);
                            Game.I.Later(0.15f + k * 0.07f, () => Game.I.Explode(bp, r * 0.55f, w.pw * 12f, 0.9f, true));
                        }
                    }
                    else if (m.kind == "thermo")
                    {
                        Game.I.Explode(m.target, r, w.pw * 25f, 3.6f, true);
                        Game.I.AddFires(m.target, r * 0.7f, 6);
                    }
                    else Game.I.Explode(m.target, r, w.pw * 25f, 2.4f, true);
                    Destroy(m.tr.gameObject);
                    flying.RemoveAt(i);
                }
            }
        }
    }
}
