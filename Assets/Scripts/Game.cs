using System.Collections.Generic;
using UnityEngine;

namespace SkySentinel
{
    public enum GameState { Title, Playing, Paused, Won, Lost }

    /// <summary>
    /// Creates everything at startup (no scene setup needed) and runs the mission:
    /// waves of enemies attack the compound; the gunship must keep the medic alive.
    /// </summary>
    public class Game : MonoBehaviour
    {
        public static Game I;
        public World world;
        public Ship ship;
        public Hud hud;
        public GameState state = GameState.Title;
        public readonly List<Unit> friends = new List<Unit>();
        public readonly List<Unit> enemies = new List<Unit>();

        public const int Waves = 3;
        static readonly int[] WaveSize = { 8, 12, 16 };
        static readonly int[] WaveRpg = { 1, 2, 4 };
        public int wave, kills, score;
        int toSpawn, rpgToSpawn;
        float spawnT, nextWaveT, missionTime;
        int friendlyFireHits;
        public string loseReason = "";

        class Barrel { public Transform tr; public bool alive = true; public float fuse = -1f; }
        readonly List<Barrel> barrels = new List<Barrel>();
        class Rocket { public Transform tr; public Vector3 vel, target; public float t; }
        readonly List<Rocket> rockets = new List<Rocket>();
        class Burn { public Vector3 p; public float t, size; }
        readonly List<Burn> burns = new List<Burn>();

        public Unit Vip => friends.Count > 0 ? friends[0] : null;

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Color.gray;
            RenderSettings.skybox = null;

            world = new World();
            world.Build();
            gameObject.AddComponent<Fx>();
            gameObject.AddComponent<Sfx>();
            Sfx.I.Master = PlayerPrefs.GetFloat("ss_sound", 1f);
            ship = new GameObject("Gunship").AddComponent<Ship>();
            ship.Init();
            ship.SetMode(PlayerPrefs.GetInt("ss_fly", 0) == 1 ? FlyMode.Orbit : FlyMode.Run);
            hud = gameObject.AddComponent<Hud>();
            foreach (var p in world.BarrelSpots) SpawnBarrel(p);
            SetThermal(false);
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
            Shader.SetGlobalVector("_SS_SunDir", new Vector4(0.45f, 0.8f, 0.35f, 0));
            Shader.SetGlobalVector("_SS_SunCol", new Vector4(0.78f, 0.74f, 0.66f, 1));
            Shader.SetGlobalVector("_SS_Amb", new Vector4(0.56f, 0.6f, 0.68f, 1));
            Shader.SetGlobalFloat("_SS_Thermal", on ? 1f : 0f);
            Shader.SetGlobalVector("_SS_ThermTint", new Vector4(0.92f, 1f, 0.92f, 1));
            Color sky = new Color(0.62f, 0.74f, 0.86f);
            RenderSettings.fogColor = on ? new Color(0.12f, 0.13f, 0.12f) : sky;
            RenderSettings.fogStartDistance = on ? 200f : 380f;
            RenderSettings.fogEndDistance = on ? 900f : 1200f;
            if (ship.cam) ship.cam.backgroundColor = on ? new Color(0.1f, 0.11f, 0.1f) : sky;
        }

        public void ToggleFly()
        {
            var m = ship.mode == FlyMode.Run ? FlyMode.Orbit : FlyMode.Run;
            ship.SetMode(m);
            PlayerPrefs.SetInt("ss_fly", m == FlyMode.Orbit ? 1 : 0);
            if (state == GameState.Playing) hud.Message(m == FlyMode.Run ? "ATTACK RUNS" : "ORBIT", new Color(0.6f, 0.85f, 1f), 1.4f);
            Sfx.I.Play("radio", 0.4f);
        }

        void ClearUnits()
        {
            foreach (var u in friends) if (u) Destroy(u.gameObject);
            foreach (var u in enemies) if (u) Destroy(u.gameObject);
            friends.Clear(); enemies.Clear();
            foreach (var r in rockets) if (r.tr) Destroy(r.tr.gameObject);
            rockets.Clear(); burns.Clear();
            foreach (var b in barrels) if (b.tr) Destroy(b.tr.gameObject);
            barrels.Clear();
            foreach (var p in world.BarrelSpots) SpawnBarrel(p);
        }

        public void StartMission()
        {
            Time.timeScale = 1f;
            ClearUnits();
            for (int i = 0; i < world.FriendSpots.Count; i++)
            {
                var u = Unit.Create(Team.Friend, world.FriendSpots[i], i == 0);
                u.inCover = true;
                u.transform.rotation = Quaternion.LookRotation(new Vector3(world.FriendSpots[i].x, 0, world.FriendSpots[i].z + 0.01f).normalized);
                friends.Add(u);
            }
            ship.ResetFlight();
            ship.CenterOn(world.Compound);
            wave = 0; kills = 0; score = 0; friendlyFireHits = 0; missionTime = 0;
            state = GameState.Playing;
            Sfx.I.SetMusic(0.55f);
            NextWave();
        }

        public void ToTitle()
        {
            Time.timeScale = 1f;
            ClearUnits();
            state = GameState.Title;
            ship.CenterOn(world.Compound);
            Sfx.I.SetMusic(1f);
        }

        public void SetPaused(bool p)
        {
            if (p && state == GameState.Playing) { state = GameState.Paused; Time.timeScale = 0f; AudioListener.pause = true; }
            else if (!p && state == GameState.Paused) { state = GameState.Playing; Time.timeScale = 1f; AudioListener.pause = false; }
        }

        void OnApplicationPause(bool paused) { if (paused) SetPaused(true); }

        void NextWave()
        {
            wave++;
            toSpawn = WaveSize[wave - 1];
            rpgToSpawn = WaveRpg[wave - 1];
            spawnT = 2.5f;
            hud.Message("WAVE " + wave + " INCOMING", new Color(1f, 0.55f, 0.35f));
            Sfx.I.Play("alarm", 0.5f);
        }

        void SpawnGroup()
        {
            int n = Mathf.Min(toSpawn, Random.Range(3, 6));
            float ang = Random.Range(0f, Mathf.PI * 2f);
            Vector3 dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
            Vector3 c = dir * Random.Range(215f, 250f);
            for (int i = 0; i < n; i++)
            {
                Vector3 p = c + new Vector3(Random.Range(-8f, 8f), 0, Random.Range(-8f, 8f));
                if (world.InsideBuilding(p)) p += dir * 6f;
                bool rpg = rpgToSpawn > 0 && (i == 0 || Random.value < 0.3f);
                if (rpg) rpgToSpawn--;
                var u = Unit.Create(Team.Enemy, p, false, rpg);
                u.transform.rotation = Quaternion.LookRotation(-dir);
                u.SetDestination(PickAttackSpot(dir, rpg));
                enemies.Add(u);
                toSpawn--;
            }
            Sfx.I.Play("radio", 0.3f, 0.8f);
        }

        Vector3 PickAttackSpot(Vector3 dir, bool rpg)
        {
            float r = rpg ? Random.Range(55f, 70f) : Random.Range(32f, 60f);
            Vector3 want = dir * r + Vector3.Cross(Vector3.up, dir) * Random.Range(-25f, 25f);
            // prefer a cover spot near that position (behind houses / rocks)
            Vector3 best = want; float bd = 18f * 18f;
            foreach (var cs in world.CoverSpots)
            {
                float d = (cs - want).sqrMagnitude;
                if (d < bd && cs.magnitude > 28f) { bd = d; best = cs + new Vector3(Random.Range(-2f, 2f), 0, Random.Range(-2f, 2f)); }
            }
            return best;
        }

        // ------------------------------------------------------------ loop
        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            ship.Fly(dt);
            Sfx.I.SetEngine(state == GameState.Playing ? 1f : 0.6f);

            for (int i = 0; i < friends.Count; i++) if (friends[i]) friends[i].Tick(dt);
            for (int i = 0; i < enemies.Count; i++) if (enemies[i]) enemies[i].Tick(dt);
            UpdateRockets(dt);
            UpdateBarrels(dt);
            UpdateBurns(dt);

            if (state != GameState.Playing) return;
            missionTime += dt;

            if (toSpawn > 0)
            {
                spawnT -= dt;
                if (spawnT <= 0) { SpawnGroup(); spawnT = Random.Range(6f, 9f); }
            }
            else if (EnemiesLeft() == 0)
            {
                if (nextWaveT <= 0) nextWaveT = 4f;
                nextWaveT -= dt;
                if (nextWaveT <= 0.01f)
                {
                    nextWaveT = 0;
                    if (wave >= Waves) Win();
                    else NextWave();
                }
                else if (nextWaveT > 3.95f && wave < Waves) hud.Message("WAVE " + wave + " CLEARED", new Color(0.5f, 1f, 0.5f), 2.5f);
            }

            // tidy up bodies far in the past (keeps draw calls low)
            for (int i = enemies.Count - 1; i >= 0; i--)
                if (enemies[i] && enemies[i].dead && enemies[i].deadT > 45f) { Destroy(enemies[i].gameObject); enemies.RemoveAt(i); }
        }

        public int EnemiesLeft()
        {
            int n = toSpawn;
            foreach (var e in enemies) if (e && !e.dead) n++;
            return n;
        }

        public int FriendsAlive()
        {
            int n = 0;
            foreach (var f in friends) if (f && !f.dead) n++;
            return n;
        }

        public float DistToView(Vector3 p)
        {
            Vector3 d = p - ship.aimWorld; d.y = 0;
            return d.magnitude;
        }

        public int Stars()
        {
            int st = 1;
            if (FriendsAlive() == friends.Count) st++;
            if (friendlyFireHits == 0 && Vip != null && Vip.hp > Vip.maxHp * 0.5f) st++;
            return st;
        }

        void Win()
        {
            state = GameState.Won;
            score += FriendsAlive() * 500 + Stars() * 1000;
            Sfx.I.Play("victory", 0.9f);
            Sfx.I.SetMusic(0.3f);
        }

        void Lose(string why)
        {
            if (state != GameState.Playing) return;
            loseReason = why;
            state = GameState.Lost;
            Sfx.I.Play("failure", 0.9f);
            Sfx.I.SetMusic(0.3f);
        }

        // ------------------------------------------------------------ combat
        /// <summary>Damage everything in radius. scale > 0 also makes a visible/audible explosion.</summary>
        public void Explode(Vector3 p, float radius, float dmg, float scale, bool explosive)
        {
            if (scale > 0f)
            {
                Fx.I.Explosion(p, scale);
                float dist = DistToView(p);
                Sfx.I.Play(scale >= 1.8f ? "boom_l" : "boom_s", Mathf.Clamp01(0.55f + scale * 0.2f), 1f, dist);
                ship.AddShake(scale * 1.4f / (1f + dist / 80f));
                if (scale >= 1.8f) burns.Add(new Burn { p = p, t = 14f, size = 3.5f });
                else if (Random.value < 0.4f) burns.Add(new Burn { p = p, t = 6f, size = 1.8f });
            }
            bool hitFriend = false;
            DamageList(friends, p, radius, dmg, explosive, ref hitFriend);
            bool dummy = false;
            DamageList(enemies, p, radius, dmg, explosive, ref dummy);
            if (hitFriend && state == GameState.Playing)
            {
                friendlyFireHits++;
                hud.Message("FRIENDLY FIRE!", new Color(1f, 0.3f, 0.3f), 1.6f);
            }
            // nearby enemies scatter
            float scare = Mathf.Max(radius * 2.5f, 10f);
            foreach (var e in enemies)
                if (e && !e.dead && (e.transform.position - p).sqrMagnitude < scare * scare && Random.value < 0.7f) e.Panic(p);
            // barrels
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
                if (dist > radius) continue;
                float k = explosive ? Mathf.Pow(1f - dist / radius, 0.6f) : 1f - dist / radius * 0.5f;
                float amount = dmg * k;
                if (u.team == Team.Friend) amount *= 0.6f; // armor / cover
                u.Damage(amount, p, explosive);
                any = true;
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

        public void OnUnitHurt(Unit u)
        {
            if (u.team == Team.Friend && u.vip) { hud.Hurt(); if (Random.value < 0.3f) Sfx.I.Play("hurt", 0.4f); }
        }

        public void OnUnitDied(Unit u)
        {
            if (u.team == Team.Enemy)
            {
                kills++;
                score += u.rpg ? 150 : 100;
                return;
            }
            Sfx.I.Play("hurt", 0.7f, 0.8f);
            if (u.vip) { Lose("The medic was killed."); return; }
            if (state == GameState.Playing) hud.Message("MAN DOWN", new Color(1f, 0.4f, 0.35f), 2f);
            if (FriendsAlive() == 0) Lose("The squad was wiped out.");
        }
    }
}
