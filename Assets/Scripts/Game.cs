using System.Collections.Generic;
using UnityEngine;

namespace SkySentinel
{
    public enum GameState { Menu, Playing, Paused, End }

    /// <summary>
    /// Creates everything at startup (no scene setup needed) and runs the missions:
    /// 6 levels with the same wave plans as the web version (men, motorcycles, technicals, Humvees).
    /// </summary>
    public class Game : MonoBehaviour
    {
        public static Game I;
        public World world;
        public Ship ship;
        public Hud hud;
        public Birds birds;
        public GameState state = GameState.Menu;
        public readonly List<Unit> friends = new List<Unit>();
        public readonly List<Unit> enemies = new List<Unit>();
        public readonly List<Vehicle> vehicles = new List<Vehicle>();

        // mission
        public int level = 1;
        public List<WavePlan> waves = new List<WavePlan>();
        public int wave = -1;
        public int kills, total, score, combo, bestCombo;
        float comboT;
        public string waveFrom = "";
        public class Stats { public int shots, hits, missiles; public float time; }
        public Stats stats = new Stats();
        float nextWaveT;
        class Spawn { public float t; public string kind; public Vector3 dir; public int routeIdx; }
        readonly List<Spawn> queue = new List<Spawn>();

        // end screen data
        public bool won; public int endStars, endReward;

        class Barrel { public Transform tr; public bool alive = true; public float fuse = -1f; }
        readonly List<Barrel> barrels = new List<Barrel>();
        class Rocket { public Transform tr; public Vector3 vel, target; public float t; }
        readonly List<Rocket> rockets = new List<Rocket>();
        class Burn { public Vector3 p; public float t, size; }
        readonly List<Burn> burns = new List<Burn>();
        class Timed { public float t; public System.Action a; }
        readonly List<Timed> timers = new List<Timed>();
        public class PopText { public Vector3 p; public string s; public Color c; public float t; }
        public readonly List<PopText> pops = new List<PopText>();

        public Unit Vip => friends.Count > 0 ? friends[0] : null;

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Prog.Load();

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Color.gray;
            RenderSettings.skybox = null;

            world = new World();
            world.Build();
            gameObject.AddComponent<Fx>();
            gameObject.AddComponent<Sfx>();
            gameObject.AddComponent<Support>();
            Sfx.I.ApplySettings();
            ship = new GameObject("Gunship").AddComponent<Ship>();
            ship.Init();
            ship.SetMode(Prog.D.orbit ? FlyMode.Orbit : FlyMode.Run);
            hud = gameObject.AddComponent<Hud>();
            birds = new GameObject("Birds").AddComponent<Birds>();
            birds.Init(world.PerchSpots);
            foreach (var p in world.BarrelSpots) SpawnBarrel(p);
            SetThermal(Prog.D.thermal);
            Sfx.I.SetMusic(1f);
        }

        // ------------------------------------------------------------ setup
        void SpawnBarrel(Vector3 p)
        {
            var mb = new MeshBuilder();
            mb.Cyl(Vector3.zero, 0.45f, 0.45f, 0.45f, 10, MeshBuilder.Col(new Color(0.85f, 0.12f, 0.1f), 0.15f));
            mb.Cyl(Vector3.up * 0.45f, 0.45f, 0.45f, 0.25f, 10, MeshBuilder.Col(new Color(0.95f, 0.95f, 0.95f), 0.15f));
            mb.Cyl(Vector3.up * 0.7f, 0.45f, 0.45f, 0.45f, 10, MeshBuilder.Col(new Color(0.85f, 0.12f, 0.1f), 0.15f));
            var go = mb.BuildObject("Barrel", world.Root);
            go.transform.position = p;
            barrels.Add(new Barrel { tr = go.transform });
        }

        public void SetThermal(bool on)
        {
            ship.thermal = on;
            Prog.D.thermal = on;
            Vector3 sd = World.SunDir;
            Shader.SetGlobalVector("_SS_SunDir", new Vector4(sd.x, sd.y, sd.z, 0));
            Shader.SetGlobalVector("_SS_SunCol", new Vector4(0.80f, 0.74f, 0.62f, 1));
            Shader.SetGlobalVector("_SS_Amb", new Vector4(0.62f, 0.62f, 0.64f, 1));
            Shader.SetGlobalFloat("_SS_Thermal", on ? 1f : 0f);
            Shader.SetGlobalVector("_SS_ThermTint", new Vector4(0.95f, 0.97f, 0.95f, 1));
            Color sky = new Color(0.80f, 0.70f, 0.53f);
            RenderSettings.fogColor = on ? new Color(0.16f, 0.17f, 0.16f) : sky;
            RenderSettings.fogStartDistance = on ? 300f : 520f;
            RenderSettings.fogEndDistance = on ? 1200f : 1700f;
            if (ship.cam) ship.cam.backgroundColor = RenderSettings.fogColor;
        }

        public void ToggleFly()
        {
            var m = ship.mode == FlyMode.Run ? FlyMode.Orbit : FlyMode.Run;
            ship.SetMode(m);
            Prog.D.orbit = m == FlyMode.Orbit; Prog.Save();
            if (state == GameState.Playing) hud.Message(m == FlyMode.Run ? "ATTACK RUNS" : "PYLON ORBIT", new Color(0.6f, 0.85f, 1f), 1.4f);
            Sfx.I.Play("radio", 0.4f);
        }

        void ClearActors()
        {
            foreach (var u in friends) if (u) Destroy(u.gameObject);
            foreach (var u in enemies) if (u) Destroy(u.gameObject);
            foreach (var v in vehicles) if (v) Destroy(v.gameObject);
            friends.Clear(); enemies.Clear(); vehicles.Clear();
            foreach (var r in rockets) if (r.tr) Destroy(r.tr.gameObject);
            rockets.Clear(); burns.Clear(); timers.Clear(); pops.Clear(); queue.Clear();
            foreach (var b in barrels) if (b.tr) Destroy(b.tr.gameObject);
            barrels.Clear();
            foreach (var p in world.BarrelSpots) SpawnBarrel(p);
            Support.I.ResetAll();
        }

        public void StartMission(int L)
        {
            Time.timeScale = 1f; AudioListener.pause = false;
            ClearActors();
            level = L;
            waves = Prog.Plan(L);
            total = 0; foreach (var w in waves) total += Prog.WaveCount(w);
            for (int i = 0; i < world.FriendSpots.Count; i++)
            {
                var u = Unit.Create(Team.Friend, world.FriendSpots[i], i == 0);
                u.inCover = true;
                Vector3 f = new Vector3(world.FriendSpots[i].x, 0, world.FriendSpots[i].z + 0.01f).normalized;
                u.transform.rotation = Quaternion.LookRotation(f);
                friends.Add(u);
            }
            ship.ResetFlight();
            ship.CenterOn(world.Compound);
            wave = -1; nextWaveT = 2.5f;
            kills = 0; score = 0; combo = 0; bestCombo = 0; comboT = 0;
            stats = new Stats();
            state = GameState.Playing;
            Sfx.I.SetMusic(0.55f);
        }

        public void ToMenu()
        {
            Time.timeScale = 1f; AudioListener.pause = false;
            ClearActors();
            state = GameState.Menu;
            ship.CenterOn(world.Compound);
            ship.SetZoom(0);
            Sfx.I.SetMusic(1f);
        }

        public void SetPaused(bool p)
        {
            if (p && state == GameState.Playing) { state = GameState.Paused; Time.timeScale = 0f; AudioListener.pause = true; }
            else if (!p && state == GameState.Paused) { state = GameState.Playing; Time.timeScale = 1f; AudioListener.pause = false; }
        }

        void OnApplicationPause(bool paused) { if (paused) SetPaused(true); }

        static string DirName(Vector3 d)
        {
            float a = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            string[] n = { "NORTH", "NORTH-EAST", "EAST", "SOUTH-EAST", "SOUTH", "SOUTH-WEST", "WEST", "NORTH-WEST" };
            return n[Mathf.RoundToInt(Mathf.Repeat(a, 360f) / 45f) % 8];
        }

        void StartWave()
        {
            wave++;
            var w = waves[wave];
            float baseA = Random.Range(0f, 360f);
            var dirs = new List<Vector3>();
            for (int i = 0; i < w.dirs; i++)
            {
                float a = (baseA + i * (360f / Mathf.Max(1, w.dirs)) + Random.Range(-20f, 20f)) * Mathf.Deg2Rad;
                dirs.Add(new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)));
            }
            float t = 1.5f;
            int men = w.men;
            int group = 0;
            while (men > 0)
            {
                int n = Mathf.Min(men, Random.Range(3, 6));
                for (int k = 0; k < n; k++) queue.Add(new Spawn { t = t + k * 0.4f, kind = "man", dir = dirs[group % dirs.Count] });
                men -= n; group++; t += Random.Range(4f, 7f);
            }
            for (int i = 0; i < w.bikes; i++) queue.Add(new Spawn { t = 3f + i * 3.5f, kind = "bike", routeIdx = Random.Range(0, world.Routes.Count) });
            for (int i = 0; i < w.trucks; i++) queue.Add(new Spawn { t = 5f + i * 9f, kind = "truck", routeIdx = Random.Range(0, world.Routes.Count) });
            for (int i = 0; i < w.apc; i++) queue.Add(new Spawn { t = 8f + i * 10f, kind = "apc", routeIdx = Random.Range(0, world.Routes.Count) });
            waveFrom = "FROM " + DirName(dirs[0]) + (dirs.Count > 1 ? " AND " + DirName(dirs[1]) : "");
            hud.Banner("WAVE " + (wave + 1) + "/" + waves.Count + ": HOSTILES INCOMING", waveFrom);
            Sfx.I.Play("alarm", 0.5f);
        }

        public Vector3 AttackSpot(Vector3 dir, bool rpg)
        {
            dir.y = 0; if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward; dir.Normalize();
            float r = rpg ? Random.Range(55f, 70f) : Random.Range(32f, 60f);
            Vector3 want = dir * r + Vector3.Cross(Vector3.up, dir) * Random.Range(-25f, 25f);
            Vector3 best = want; float bd = 18f * 18f;
            foreach (var cs in world.CoverSpots)
            {
                float d = (cs - want).sqrMagnitude;
                if (d < bd && cs.magnitude > 28f) { bd = d; best = cs + new Vector3(Random.Range(-2f, 2f), 0, Random.Range(-2f, 2f)); }
            }
            return best;
        }

        void DoSpawn(Spawn s)
        {
            if (s.kind == "man")
            {
                Vector3 p = s.dir * Random.Range(230f, 260f) + Vector3.Cross(Vector3.up, s.dir) * Random.Range(-12f, 12f);
                if (world.InsideBuilding(p)) p += s.dir * 8f;
                bool rpg = Random.value < 0.15f + level * 0.03f;
                var u = Unit.Create(Team.Enemy, p, false, rpg);
                u.transform.rotation = Quaternion.LookRotation(-s.dir);
                u.SetDestination(AttackSpot(s.dir, rpg));
                enemies.Add(u);
            }
            else
            {
                var route = world.Routes[s.routeIdx];
                Vector3 jit = Vector3.Cross(Vector3.up, (route[1] - route[0]).normalized) * Random.Range(-1f, 1f);
                vehicles.Add(Vehicle.Create(s.kind, route, jit));
                if (s.kind != "bike") hud.Message(s.kind == "apc" ? "ARMOR ON THE ROAD" : "TECHNICAL INBOUND", new Color(1f, 0.6f, 0.35f), 2f);
            }
        }

        // ------------------------------------------------------------ loop
        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            bool menu = state == GameState.Menu;
            ship.Fly(dt, menu);
            Sfx.I.SetEngine(state == GameState.Playing ? 1f : 0.5f);

            for (int i = 0; i < friends.Count; i++) if (friends[i]) friends[i].Tick(dt);
            for (int i = 0; i < enemies.Count; i++) if (enemies[i]) enemies[i].Tick(dt);
            for (int i = 0; i < vehicles.Count; i++) if (vehicles[i]) vehicles[i].Tick(dt);
            UpdateRockets(dt);
            UpdateBarrels(dt);
            UpdateBurns(dt);
            for (int i = timers.Count - 1; i >= 0; i--)
            {
                timers[i].t -= dt;
                if (timers[i].t <= 0) { var a = timers[i].a; timers.RemoveAt(i); a(); }
            }
            for (int i = pops.Count - 1; i >= 0; i--) { pops[i].t += dt; pops[i].p += Vector3.up * dt * 6f; if (pops[i].t > 1.4f) pops.RemoveAt(i); }

            if (state != GameState.Playing) return;
            stats.time += dt;
            if (comboT > 0) { comboT -= dt; if (comboT <= 0) combo = 0; }

            for (int i = queue.Count - 1; i >= 0; i--)
            {
                queue[i].t -= dt;
                if (queue[i].t <= 0) { var s = queue[i]; queue.RemoveAt(i); DoSpawn(s); }
            }
            if (queue.Count == 0 && EnemiesLeft() == 0)
            {
                nextWaveT -= dt;
                if (nextWaveT <= 0)
                {
                    if (wave + 1 >= waves.Count) { EndGame(true); return; }
                    if (wave >= 0) hud.Message("WAVE " + (wave + 1) + " CLEARED", new Color(0.5f, 1f, 0.5f), 2f);
                    StartWave();
                    nextWaveT = 4f;
                }
            }
            for (int i = enemies.Count - 1; i >= 0; i--)
                if (enemies[i] && enemies[i].dead && enemies[i].deadT > 45f) { Destroy(enemies[i].gameObject); enemies.RemoveAt(i); }
        }

        public void Later(float t, System.Action a) => timers.Add(new Timed { t = t, a = a });
        public void Pop(Vector3 p, string s, Color c) => pops.Add(new PopText { p = p + Vector3.up * 4f, s = s, c = c });

        public int EnemiesLeft()
        {
            int n = 0;
            foreach (var s in queue) n += s.kind == "man" ? 1 : s.kind == "bike" ? 1 : s.kind == "truck" ? 5 : 1;
            foreach (var e in enemies) if (e && !e.dead && !e.noCount) n++;
            foreach (var v in vehicles) if (v && !v.dead) { if (v.kind != "bike") n++; n += v.PendingTroops; }
            return n;
        }

        public int FriendsAlive()
        {
            int n = 0;
            foreach (var f in friends) if (f && !f.dead) n++;
            return n;
        }

        public float Objective => total > 0 ? Mathf.Clamp01(kills / (float)total) : 0f;

        public float DistToView(Vector3 p)
        {
            Vector3 d = p - ship.aimWorld; d.y = 0;
            return d.magnitude;
        }

        void EndGame(bool win)
        {
            if (state != GameState.Playing) return;
            won = win;
            float hp = Vip != null ? Vip.hp / Vip.maxHp * 100f : 0f;
            endStars = win ? (hp > 75 ? 3 : hp > 40 ? 2 : 1) : 0;
            endReward = Prog.Reward(win, endStars, level, score);
            state = GameState.End;
            Sfx.I.Play(win ? "victory" : "failure", 0.9f);
            Sfx.I.SetMusic(0.15f);
            Later(win ? 3.2f : 4.2f, () => { if (state == GameState.End) Sfx.I.SetMusic(0.6f); });
        }

        // ------------------------------------------------------------ combat
        /// <summary>Damage everything in radius. scale > 0 also makes a visible/audible explosion.</summary>
        public void Explode(Vector3 p, float radius, float dmg, float scale, bool explosive, bool bullet = false)
        {
            if (scale > 0f)
            {
                Fx.I.Explosion(p, scale);
                float dist = DistToView(p);
                Sfx.I.Play(scale >= 1.8f ? "boom_l" : "boom_s", Mathf.Clamp01(0.55f + scale * 0.2f), 1f, dist);
                ship.AddShake(scale * 1.4f / (1f + dist / 80f));
                if (scale >= 1.8f) burns.Add(new Burn { p = p, t = 14f, size = 3.5f });
                else if (Random.value < 0.4f) burns.Add(new Burn { p = p, t = 6f, size = 1.8f });
                if (birds) birds.Scare(p, 30f + scale * 30f);
            }
            else if (birds && Random.value < 0.1f) birds.Scare(p, 15f);
            bool hitFriend = false, hitEnemy = false;
            DamageList(friends, p, radius, dmg, explosive, ref hitFriend);
            DamageList(enemies, p, radius, dmg, explosive, ref hitEnemy);
            foreach (var v in vehicles)
            {
                if (!v || v.dead) continue;
                float d = (v.transform.position + Vector3.up - p).magnitude;
                float vr = radius + (v.kind == "bike" ? 1f : 2.5f);
                if (d < vr) { v.Damage(dmg * (explosive ? Mathf.Pow(1f - d / vr, 0.5f) : 1f), p, explosive); hitEnemy = true; }
            }
            if (bullet && hitEnemy) stats.hits++;
            if (hitFriend && state == GameState.Playing) hud.Message("FRIENDLY FIRE!", new Color(1f, 0.3f, 0.3f), 1.6f);
            float scare = Mathf.Max(radius * 2.5f, 10f);
            foreach (var e in enemies)
                if (e && !e.dead && (e.transform.position - p).sqrMagnitude < scare * scare && Random.value < 0.7f) e.Panic(p);
            foreach (var b in barrels)
            {
                if (!b.alive || b.fuse >= 0) continue;
                float d = (b.tr.position - p).magnitude;
                if (d < Mathf.Max(1.4f, radius * 0.8f)) b.fuse = scale > 0 ? Random.Range(0.08f, 0.25f) : 0.02f;
            }
        }

        void DamageList(List<Unit> list, Vector3 p, float radius, float dmg, bool explosive, ref bool any)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var u = list[i];
                if (u == null || u.dead) continue;
                Vector3 d = u.transform.position + Vector3.up * 0.8f - p;
                float dist = d.magnitude;
                float r = radius + (u.mounted || u.riding ? 0.8f : 0f);
                if (dist > r) continue;
                float k = explosive ? Mathf.Pow(1f - dist / r, 0.6f) : 1f - dist / r * 0.5f;
                float amount = dmg * k;
                if (u.team == Team.Friend) amount *= 0.6f;
                u.Damage(amount, p, explosive);
                any = true;
            }
        }

        public void AddFires(Vector3 c, float r, int n)
        {
            for (int i = 0; i < n; i++)
            {
                Vector2 o = Random.insideUnitCircle * r;
                burns.Add(new Burn { p = c + new Vector3(o.x, 0, o.y), t = Random.Range(10f, 18f), size = Random.Range(2f, 3.5f) });
            }
        }

        void UpdateBarrels(float dt)
        {
            foreach (var b in barrels)
            {
                if (!b.alive || b.fuse < 0) continue;
                b.fuse -= dt;
                if (b.fuse <= 0)
                {
                    b.alive = false;
                    Vector3 p = b.tr.position;
                    b.tr.gameObject.SetActive(false);
                    Explode(p + Vector3.up * 0.5f, 8f, 160f, 1.3f, true);
                    burns.Add(new Burn { p = p, t = 18f, size = 2.6f });
                }
            }
        }

        void UpdateBurns(float dt)
        {
            for (int i = burns.Count - 1; i >= 0; i--)
            {
                var b = burns[i];
                b.t -= dt;
                if (b.t <= 0) { burns.RemoveAt(i); continue; }
                float k = Mathf.Clamp01(b.t / 6f);
                if (Random.value < dt * 14f * k) Fx.I.Fire(b.p + Vector3.up * 0.4f, b.size * Random.Range(0.6f, 1.1f));
                if (Random.value < dt * 5f) Fx.I.Smoke(b.p + Vector3.up * (1f + b.size), b.size * 2.2f, Random.Range(3f, 6f));
            }
        }

        public void FireRocket(Unit shooter, Vector3 from, Vector3 target)
        {
            var mb = new MeshBuilder();
            mb.Box(Vector3.zero, new Vector3(0.25f, 0.25f, 1.0f), 0, MeshBuilder.Col(new Color(0.3f, 0.35f, 0.25f), 0.8f), false, null, false);
            var go = mb.BuildObject("RPG");
            go.transform.position = from;
            target += new Vector3(Random.Range(-3f, 3f), 0, Random.Range(-3f, 3f));
            Vector3 v = (target - from).normalized * 48f;
            rockets.Add(new Rocket { tr = go.transform, vel = v, target = target, t = 0 });
            Fx.I.Muzzle(from, 2f);
            Fx.I.Smoke(from - v.normalized * 1.5f, 2.5f, 2f);
            Sfx.I.Play("missile", 0.35f, 1.5f, DistToView(from));
        }

        void UpdateRockets(float dt)
        {
            for (int i = rockets.Count - 1; i >= 0; i--)
            {
                var r = rockets[i];
                r.t += dt;
                r.tr.position += r.vel * dt;
                r.tr.rotation = Quaternion.LookRotation(r.vel);
                if (Random.value < 0.8f) Fx.I.Smoke(r.tr.position, 1.0f, 1.2f);
                Vector3 to = r.target - r.tr.position;
                if (Vector3.Dot(to, r.vel) <= 0 || r.t > 4f)
                {
                    Explode(r.tr.position, 6f, 70f, 0.7f, true);
                    Destroy(r.tr.gameObject);
                    rockets.RemoveAt(i);
                }
            }
        }

        // ------------------------------------------------------------ events
        void AddKill(Vector3 p, int basePts)
        {
            kills++;
            combo = comboT > 0 ? combo + 1 : 1;
            comboT = 2.5f;
            bestCombo = Mathf.Max(bestCombo, combo);
            int pts = basePts * combo;
            score += pts;
            Pop(p, "+" + pts, combo > 1 ? Ui.Amber : Color.white);
            if (combo >= 3 && combo % 1 == 0) hud.Combo(combo);
        }

        public void OnPhantomKill() { if (state == GameState.Playing) { kills++; score += 100; } }

        public void OnVehicleDestroyed(Vehicle v)
        {
            if (state != GameState.Playing) return;
            if (v.kind != "bike") AddKill(v.transform.position, v.kind == "apc" ? 500 : 300);
            hud.Message(v.kind == "apc" ? "ARMOR DESTROYED" : v.kind == "truck" ? "TECHNICAL DESTROYED" : "", Ui.Amber, 1.5f);
        }

        public void OnUnitHurt(Unit u)
        {
            if (u.team == Team.Friend && u.vip) { hud.Hurt(); if (Random.value < 0.3f) Sfx.I.Play("hurt", 0.4f); }
        }

        public void OnUnitDied(Unit u)
        {
            if (u.team == Team.Enemy)
            {
                if (state == GameState.Playing && !u.noCount) AddKill(u.transform.position, u.rpg ? 150 : 100);
                return;
            }
            Sfx.I.Play("hurt", 0.7f, 0.8f);
            if (u.vip) { EndGame(false); return; }
            if (state == GameState.Playing) hud.Message("MAN DOWN", new Color(1f, 0.4f, 0.35f), 2f);
        }
    }
}
