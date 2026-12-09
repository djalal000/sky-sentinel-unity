using System.Collections.Generic;
using UnityEngine;

namespace SkySentinel
{
    public enum FlyMode { Run, Orbit }

    [System.Serializable]
    public class Weapon
    {
        public string id, name;
        public float interval, reload, dmg, radius, speed, spread, blastScale;
        public int mag, ammo;
        public float cool, reloadT;
        public bool Reloading => reloadT > 0f;
    }

    /// <summary>
    /// The gunship: flies real attack runs (racetrack: pass beside the target, run out, bank around, come back)
    /// or a classic pylon-turn orbit. Owns the camera, the stabilized sensor aim point and the three weapons.
    /// </summary>
    public class Ship : MonoBehaviour
    {
        public Camera cam;
        public FlyMode mode = FlyMode.Run;
        public Weapon[] weapons;
        public int current;
        public Weapon W => weapons[current];

        // flight
        public float altitude = 105f, speed = 27f;
        const float RunHalf = 110f, RunRadius = 80f, OrbitRadius = 140f;
        float s, trackYaw, orbitAngle;
        Vector3 pathCenter, shipPos, shipVel;
        float heading, roll, prevHeading;
        public Vector3 Position => shipPos;
        public float Roll => roll;
        public bool InTurn { get; private set; }

        // sensor
        public Vector3 aimWorld;
        Vector3 lookPoint;
        public int zoomLevel;
        static readonly float[] Fovs = { 34f, 17f, 8.5f };
        float fov = 34f, shake;
        public bool thermal;

        // missiles in flight
        class Missile { public Transform tr; public Vector3 target; public Vector3 vel; public float t; }
        readonly List<Missile> missiles = new List<Missile>();
        class Pending { public Vector3 p; public float t; public int w; public bool structure; }
        readonly List<Pending> pending = new List<Pending>();
        public int missileCount = 3;
        public const int MissileMax = 3;
        public float missileRecharge;
        const float MissileRechargeTime = 10f;

        public void Init()
        {
            var cgo = new GameObject("GunshipCamera");
            cgo.transform.SetParent(transform, false);
            cam = cgo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.62f, 0.74f, 0.86f);
            cam.nearClipPlane = 2f; cam.farClipPlane = 1400f;
            cam.fieldOfView = fov;
            cgo.AddComponent<AudioListener>();

            weapons = new[]
            {
                new Weapon { id = "gun", name = "25MM", interval = 0.085f, mag = 90, reload = 2.4f, dmg = 42f, radius = 1.8f, speed = 950f, spread = 0.9f, blastScale = 0f },
                new Weapon { id = "can", name = "40MM", interval = 0.85f, mag = 8, reload = 3.2f, dmg = 150f, radius = 6.5f, speed = 650f, spread = 1.0f, blastScale = 1f },
                new Weapon { id = "mis", name = "HELLFIRE", interval = 1.2f, mag = 1, reload = 0f, dmg = 600f, radius = 13f, speed = 130f, spread = 0f, blastScale = 2.4f },
            };
            foreach (var w in weapons) w.ammo = w.mag;
            ResetFlight();
        }

        public void ResetFlight()
        {
            pathCenter = Vector3.zero; lookPoint = Vector3.zero; aimWorld = Vector3.zero;
            s = 0; trackYaw = 20f; orbitAngle = 0;
            shipPos = PathPoint(s, out _);
            shipVel = Vector3.zero;
            missileCount = MissileMax; missileRecharge = 0;
            foreach (var w in weapons) { w.ammo = w.mag; w.reloadT = 0; w.cool = 0; }
            foreach (var m in missiles) if (m.tr) Destroy(m.tr.gameObject);
            missiles.Clear(); pending.Clear();
            zoomLevel = 0;
        }

        /// <summary>Point on the current flight path (local racetrack or orbit) around pathCenter.</summary>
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
            // keep continuity: pick the orbit angle / track param closest to where we are
            Vector3 rel = shipPos - pathCenter; rel.y = 0;
            mode = m;
            if (m == FlyMode.Orbit) orbitAngle = Mathf.Atan2(rel.z, rel.x);
            else
            {
                float best = float.MaxValue, bestS = 0;
                for (float t = 0; t < 1000; t += 10)
                {
                    float d = (PathPoint(t, out _) - shipPos).sqrMagnitude;
                    if (d < best) { best = d; bestS = t; }
                }
                s = bestS;
            }
        }

        public void Fly(float dt)
        {
            // the track slowly precesses so every run comes in from a new angle
            trackYaw += dt * 2.0f;
            if (mode == FlyMode.Run) s += speed * dt; else orbitAngle += speed / OrbitRadius * dt;
            pathCenter = Vector3.Lerp(pathCenter, new Vector3(lookPoint.x, 0, lookPoint.z), dt * 0.25f);
            Vector3 want = PathPoint(s, out Vector3 tan);
            // critically damped follow, so mode switches and center shifts stay smooth
            Vector3 acc = (want - shipPos) * 2.2f - shipVel * 2.6f;
            shipVel += acc * dt;
            shipPos += shipVel * dt;
            Vector3 vdir = tan * speed + shipVel * 0.3f;
            heading = Mathf.Atan2(vdir.x, vdir.z) * Mathf.Rad2Deg;
            float turnRate = Mathf.DeltaAngle(prevHeading, heading) / Mathf.Max(dt, 0.0001f);
            prevHeading = heading;
            InTurn = Mathf.Abs(turnRate) > 6f;
            roll = Mathf.Lerp(roll, Mathf.Clamp(-turnRate * 0.9f, -22f, 22f), dt * 1.5f);

            // turbulence
            float tt = Time.time;
            Vector3 turb = new Vector3(Mathf.PerlinNoise(tt * 0.3f, 1.7f) - 0.5f, Mathf.PerlinNoise(tt * 0.25f, 9.1f) - 0.5f, Mathf.PerlinNoise(tt * 0.3f, 4.2f) - 0.5f) * 1.6f;
            transform.position = shipPos + turb;

            shake = Mathf.MoveTowards(shake, 0, dt * 3f);
            fov = Mathf.Lerp(fov, Fovs[zoomLevel], dt * 6f);
            cam.fieldOfView = fov;

            Vector3 look = lookPoint + Random.insideUnitSphere * shake * 0.8f * (fov / 34f);
            Quaternion rot = Quaternion.LookRotation(look - transform.position, Vector3.up);
            transform.rotation = rot * Quaternion.Euler(0, 0, roll * 0.35f);

            // missile stock
            if (missileCount < MissileMax)
            {
                missileRecharge += dt;
                if (missileRecharge >= MissileRechargeTime) { missileRecharge = 0; missileCount++; }
            }
            foreach (var w in weapons)
            {
                if (w.cool > 0) w.cool -= dt;
                if (w.reloadT > 0) { w.reloadT -= dt; if (w.reloadT <= 0) w.ammo = w.mag; }
            }
            UpdateProjectiles(dt);
        }

        /// <summary>Moves the camera's look point toward the aim point when the crosshair nears the screen edge.</summary>
        public void Pan(Vector2 edge, float dt)
        {
            float m = Mathf.Max(Mathf.Abs(edge.x), Mathf.Abs(edge.y));
            float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.95f, m));
            Vector3 to = aimWorld - lookPoint; to.y = 0;
            lookPoint += to * Mathf.Min(1f, k * dt * 1.2f);
            Vector2 flat = new Vector2(lookPoint.x, lookPoint.z);
            if (flat.magnitude > 200f) { flat = flat.normalized * 200f; lookPoint = new Vector3(flat.x, 0, flat.y); }
        }

        public void CenterOn(Vector3 p) { lookPoint = new Vector3(p.x, 0, p.z); }

        public void AddShake(float a) { shake = Mathf.Max(shake, a); }

        public void Select(int i) { if (i >= 0 && i < weapons.Length && i != current) { current = i; Sfx.I.Play("radio", 0.25f, 1.6f); } }

        public void Reload()
        {
            var w = W;
            if (w.id == "mis" || w.Reloading || w.ammo == w.mag) return;
            w.reloadT = w.reload;
        }

        public void TryFire()
        {
            var w = W;
            if (w.cool > 0 || w.Reloading) return;
            if (w.id == "mis")
            {
                if (missileCount <= 0) return;
                missileCount--;
                w.cool = w.interval;
                LaunchMissile(aimWorld);
                return;
            }
            if (w.ammo <= 0) { Reload(); return; }
            w.ammo--; w.cool = w.interval;
            if (w.ammo <= 0) w.reloadT = w.reload;

            Vector3 muzzle = transform.position + transform.right * 3f - transform.up * 2f;
            Vector3 target = aimWorld + new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f)) * w.spread;
            Ray r = new Ray(muzzle, (target + Vector3.up * 0.2f - muzzle).normalized);
            Vector3 hit = target; bool structure = false;
            if (Game.I.world.Raycast(r, out Vector3 h, out bool st)) { hit = h; structure = st; }
            float dist = (hit - muzzle).magnitude;
            pending.Add(new Pending { p = hit, t = dist / w.speed, w = current, structure = structure });
            Fx.I.Tracer(muzzle, hit, w.speed * 0.6f, w.id == "gun" ? new Color(1f, 0.85f, 0.45f) : new Color(1f, 0.6f, 0.3f));
            if (w.id == "gun") { Sfx.I.Play("gun", 0.55f, Random.Range(0.95f, 1.05f)); AddShake(0.25f); }
            else { Sfx.I.Play("cannon", 0.8f); AddShake(0.9f); }
        }

        void LaunchMissile(Vector3 target)
        {
            var go = new GameObject("Hellfire");
            var mb = new MeshBuilder();
            mb.Box(Vector3.zero, new Vector3(0.35f, 0.35f, 2.2f), 0, MeshBuilder.Col(new Color(0.85f, 0.85f, 0.82f), 0.9f), false, null, false);
            mb.Box(new Vector3(0, 0, -0.9f), new Vector3(1.0f, 0.06f, 0.3f), 0, MeshBuilder.Col(new Color(0.5f, 0.5f, 0.5f)), false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.Build("missile");
            go.AddComponent<MeshRenderer>().sharedMaterial = Mats.Lit;
            Vector3 start = transform.position - transform.up * 3f + transform.right * (Random.value < 0.5f ? -4f : 4f);
            go.transform.position = start;
            var m = new Missile { tr = go.transform, target = target, vel = (transform.forward * 0.4f - Vector3.up * 0.2f) * 40f, t = 0 };
            missiles.Add(m);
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
                var w = weapons[p.w];
                if (w.id == "gun")
                {
                    Fx.I.Impact(p.p, p.structure);
                    Game.I.Explode(p.p, w.radius, w.dmg, 0f, false);
                    if (Random.value < 0.35f) Sfx.I.Play(p.structure ? "ricochet" : "impact", 0.35f, 1f, Game.I.DistToView(p.p) * 0.3f);
                }
                else
                {
                    Game.I.Explode(p.p, w.radius, w.dmg, w.blastScale, true);
                }
            }
            for (int i = missiles.Count - 1; i >= 0; i--)
            {
                var m = missiles[i];
                m.t += dt;
                Vector3 to = m.target - m.tr.position;
                float sp = Mathf.Min(150f, 40f + m.t * 160f);
                Vector3 desired = to.normalized * sp;
                m.vel = Vector3.Lerp(m.vel, desired, Mathf.Clamp01(dt * (1.5f + m.t * 4f)));
                m.tr.position += m.vel * dt;
                if (m.vel.sqrMagnitude > 0.1f) m.tr.rotation = Quaternion.LookRotation(m.vel);
                Fx.I.Trail(m.tr.position - m.vel.normalized * 1.2f);
                if (to.magnitude < sp * dt * 1.5f || m.tr.position.y <= 0.2f || m.t > 8f)
                {
                    Game.I.Explode(m.target, weapons[2].radius, weapons[2].dmg, weapons[2].blastScale, true);
                    Destroy(m.tr.gameObject);
                    missiles.RemoveAt(i);
                }
            }
        }

        public void CycleZoom() { zoomLevel = (zoomLevel + 1) % Fovs.Length; Sfx.I.Play("radio", 0.2f, 2f); }
    }
}
