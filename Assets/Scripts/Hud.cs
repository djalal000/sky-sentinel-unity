using System.Collections.Generic;
using UnityEngine;

namespace SkySentinel
{
    /// <summary>
    /// Touch + mouse controls and the whole HUD / screens (drawn with IMGUI, no UI assets needed).
    /// Phone: drag anywhere to move the crosshair, hold FIRE with the other thumb.
    /// PC: mouse aims, hold left button to fire, 1/2/3 weapons, Z zoom, T thermal, B flight mode, R reload, Esc pause.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        class Btn { public Rect r; public string id, label, sub; public bool on; public float fill = -1f; public Color col; }
        class Track { public string owner; public Vector2 last; }

        readonly List<Btn> buttons = new List<Btn>();
        readonly Dictionary<int, Track> tracks = new Dictionary<int, Track>();
        readonly HashSet<int> seen = new HashSet<int>();
        public Vector2 aimScreen;   // GUI coords
        public bool firing;
        float S => Screen.height / 720f;
        GUIStyle big, mid, small, center, btnStyle;
        string message; float messageT; Color messageCol = Color.white;
        float hurtFlash;
        const float TouchSensitivity = 1.35f;

        Game G => Game.I;

        void Start() { aimScreen = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f); }

        public void Message(string m, Color c, float time = 2.6f) { message = m; messageCol = c; messageT = time; }
        public void Hurt() { hurtFlash = 1f; }

        void Layout()
        {
            buttons.Clear();
            float s = S, W = Screen.width, H = Screen.height;
            var st = G.state;
            if (st == GameState.Title)
            {
                Add(new Rect(W * 0.5f - 160 * s, H * 0.62f, 320 * s, 84 * s), "play", "START MISSION", "Defend the medic. Survive 3 waves.", new Color(1f, 0.7f, 0.28f));
                Add(new Rect(W * 0.5f - 160 * s, H * 0.62f + 100 * s, 155 * s, 60 * s), "fly", G.ship.mode == FlyMode.Run ? "FLIGHT: RUN" : "FLIGHT: ORBIT", null, new Color(0.6f, 0.8f, 1f));
                Add(new Rect(W * 0.5f + 5 * s, H * 0.62f + 100 * s, 155 * s, 60 * s), "sound", Sfx.I.Master > 0 ? "SOUND: ON" : "SOUND: OFF", null, new Color(0.6f, 0.8f, 1f));
                return;
            }
            if (st == GameState.Won || st == GameState.Lost)
            {
                Add(new Rect(W * 0.5f - 160 * s, H * 0.6f, 320 * s, 76 * s), "play", "PLAY AGAIN", null, new Color(1f, 0.7f, 0.28f));
                Add(new Rect(W * 0.5f - 160 * s, H * 0.6f + 92 * s, 320 * s, 60 * s), "menu", "MAIN MENU", null, new Color(0.6f, 0.8f, 1f));
                return;
            }
            if (st == GameState.Paused)
            {
                Add(new Rect(W * 0.5f - 160 * s, H * 0.42f, 320 * s, 76 * s), "resume", "RESUME", null, new Color(1f, 0.7f, 0.28f));
                Add(new Rect(W * 0.5f - 160 * s, H * 0.42f + 92 * s, 320 * s, 60 * s), "menu", "ABORT MISSION", null, new Color(1f, 0.45f, 0.4f));
                return;
            }
            // playing
            var sh = G.ship;
            for (int i = 0; i < 3; i++)
            {
                var w = sh.weapons[i];
                var b = Add(new Rect(16 * s, H - (100 + (2 - i) * 86) * s, 190 * s, 76 * s), "w" + i, w.name, null, WeaponColor(i));
                b.on = sh.current == i;
                if (i == 2) { b.sub = "x" + sh.missileCount; b.fill = sh.missileCount >= Ship.MissileMax ? 1f : sh.missileRecharge / 10f; }
                else if (w.Reloading) { b.sub = "RELOADING"; b.fill = 1f - w.reloadT / w.reload; }
                else { b.sub = w.ammo + "/" + w.mag; b.fill = w.ammo / (float)w.mag; }
            }
            Add(new Rect(W - 200 * s, H - 210 * s, 180 * s, 180 * s), "fire", "FIRE", null, new Color(1f, 0.35f, 0.3f)).on = firing;
            Add(new Rect(W - 330 * s, H - 110 * s, 116 * s, 80 * s), "zoom", "ZOOM", (1 << sh.zoomLevel) + "x", new Color(0.6f, 0.9f, 1f));
            Add(new Rect(W - 330 * s, H - 200 * s, 116 * s, 80 * s), "therm", "THERMAL", sh.thermal ? "WHT HOT" : "OFF", new Color(0.8f, 1f, 0.8f)).on = sh.thermal;
            Add(new Rect(W - 330 * s, H - 290 * s, 116 * s, 80 * s), "fly", "FLIGHT", sh.mode == FlyMode.Run ? "RUN" : "ORBIT", new Color(0.6f, 0.8f, 1f));
            Add(new Rect(W - 200 * s, H - 290 * s, 180 * s, 70 * s), "reload", "RELOAD", null, new Color(0.9f, 0.9f, 0.6f));
            Add(new Rect(W - 84 * s, 14 * s, 70 * s, 60 * s), "pause", "II", null, Color.white);
        }

        static Color WeaponColor(int i) => i == 0 ? new Color(0.65f, 1f, 0.55f) : i == 1 ? new Color(1f, 0.75f, 0.3f) : new Color(1f, 0.4f, 0.35f);

        Btn Add(Rect r, string id, string label, string sub, Color c)
        {
            var b = new Btn { r = r, id = id, label = label, sub = sub, col = c };
            buttons.Add(b);
            return b;
        }

        Btn HitTest(Vector2 p)
        {
            foreach (var b in buttons) if (b.r.Contains(p)) return b;
            return null;
        }

        void Press(string id)
        {
            var sh = G.ship;
            switch (id)
            {
                case "play": G.StartMission(); break;
                case "menu": G.ToTitle(); break;
                case "resume": G.SetPaused(false); break;
                case "pause": G.SetPaused(true); break;
                case "w0": sh.Select(0); break;
                case "w1": sh.Select(1); break;
                case "w2": sh.Select(2); break;
                case "zoom": sh.CycleZoom(); break;
                case "therm": G.SetThermal(!sh.thermal); break;
                case "fly": G.ToggleFly(); break;
                case "reload": sh.Reload(); break;
                case "sound": Sfx.I.Master = Sfx.I.Master > 0 ? 0f : 1f; PlayerPrefs.SetFloat("ss_sound", Sfx.I.Master); break;
            }
        }

        void Update()
        {
            if (G == null || G.ship == null || G.ship.cam == null) return;
            Layout();
            var ptrs = InputHub.Poll();
            bool desktop = InputHub.HasMouse;
            Vector2 aimDelta = Vector2.zero;
            bool fireHeld = false;

            seen.Clear();
            foreach (var p in ptrs)
            {
                seen.Add(p.id);
                if (!tracks.TryGetValue(p.id, out var tr))
                {
                    var b = HitTest(p.pos);
                    tr = new Track { owner = b != null ? b.id : null, last = p.pos };
                    tracks[p.id] = tr;
                    if (b != null && b.id != "fire") Press(b.id);
                }
                else if (tr.owner == null && p.id != -1)
                {
                    aimDelta += (p.pos - tr.last) * TouchSensitivity;
                }
                tr.last = p.pos;
                if (tr.owner == "fire") fireHeld = true;
                if (tr.owner == null && p.id == -1) fireHeld = true; // mouse button on the map
            }
            var gone = new List<int>();
            foreach (var k in tracks.Keys) if (!seen.Contains(k)) gone.Add(k);
            foreach (var k in gone) tracks.Remove(k);

            if (InputHub.Down(Key2.Pause))
            {
                if (G.state == GameState.Playing) G.SetPaused(true);
                else if (G.state == GameState.Paused) G.SetPaused(false);
            }
            if (G.state != GameState.Playing) { firing = false; return; }

            if (InputHub.Down(Key2.Gun)) G.ship.Select(0);
            if (InputHub.Down(Key2.Cannon)) G.ship.Select(1);
            if (InputHub.Down(Key2.Missile)) G.ship.Select(2);
            if (InputHub.Down(Key2.Zoom)) G.ship.CycleZoom();
            if (InputHub.Down(Key2.Thermal)) G.SetThermal(!G.ship.thermal);
            if (InputHub.Down(Key2.Fly)) G.ToggleFly();
            if (InputHub.Down(Key2.Reload)) G.ship.Reload();
            if (InputHub.Down(Key2.Fire)) fireHeld = true;

            var cam = G.ship.cam;
            if (desktop)
            {
                aimScreen = InputHub.MousePos;
            }
            else
            {
                // stabilized sensor: the crosshair stays locked on its ground point while the ship flies
                Vector3 sp = cam.WorldToScreenPoint(G.ship.aimWorld);
                if (sp.z > 0) aimScreen = new Vector2(sp.x, Screen.height - sp.y);
                aimScreen += aimDelta * (G.ship.zoomLevel == 0 ? 1f : 0.7f);
            }
            aimScreen.x = Mathf.Clamp(aimScreen.x, 0, Screen.width);
            aimScreen.y = Mathf.Clamp(aimScreen.y, 0, Screen.height);
            Ray r = cam.ScreenPointToRay(new Vector3(aimScreen.x, Screen.height - aimScreen.y, 0));
            if (G.world.Raycast(r, out Vector3 hit, out _)) G.ship.aimWorld = hit;

            Vector2 edge = new Vector2(aimScreen.x / Screen.width * 2f - 1f, aimScreen.y / Screen.height * 2f - 1f);
            G.ship.Pan(edge, Time.deltaTime);

            firing = fireHeld;
            if (firing) G.ship.TryFire();
            if (hurtFlash > 0) hurtFlash -= Time.deltaTime * 1.5f;
            if (messageT > 0) messageT -= Time.deltaTime;
        }

        // ------------------------------------------------------------ drawing
        void Styles()
        {
            if (big != null && big.fontSize == Mathf.RoundToInt(54 * S)) return;
            float s = S;
            big = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(54 * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            mid = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(24 * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            small = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(16 * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            center = new GUIStyle(mid) { alignment = TextAnchor.MiddleCenter };
            btnStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(21 * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        }

        static void Fill(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, Mats.White); GUI.color = o; }
        static void Frame(Rect r, Color c, float t)
        {
            Fill(new Rect(r.x, r.y, r.width, t), c); Fill(new Rect(r.x, r.yMax - t, r.width, t), c);
            Fill(new Rect(r.x, r.y, t, r.height), c); Fill(new Rect(r.xMax - t, r.y, t, r.height), c);
        }
        void Text(Rect r, string s, GUIStyle st, Color c)
        {
            var o = GUI.color;
            GUI.color = new Color(0, 0, 0, c.a * 0.75f);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, st);
            GUI.color = c;
            GUI.Label(r, s, st);
            GUI.color = o;
        }

        Color HudCol(Color c) => G.ship.thermal ? new Color(0.85f, 1f, 0.85f, c.a) : c;

        void OnGUI()
        {
            if (G == null || G.ship == null) return;
            Styles();
            float s = S, W = Screen.width, H = Screen.height;
            var st = G.state;

            if (st == GameState.Playing || st == GameState.Paused)
            {
                DrawFriendMarkers();
                DrawCrosshair();
                DrawTop();
            }
            if (hurtFlash > 0) Fill(new Rect(0, 0, W, H), new Color(0.8f, 0f, 0f, hurtFlash * 0.25f));

            if (st == GameState.Title)
            {
                Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.35f));
                Text(new Rect(0, H * 0.2f, W, 80 * s), "SKY SENTINEL", big, new Color(1f, 0.72f, 0.3f));
                Text(new Rect(0, H * 0.2f + 70 * s, W, 40 * s), "AERIAL GUNSHIP SUPPORT", center, new Color(0.85f, 0.9f, 1f));
                Text(new Rect(0, H * 0.2f + 120 * s, W, 30 * s), "Drag to aim  -  Hold FIRE  -  25MM / 40MM / HELLFIRE", new GUIStyle(center) { fontSize = Mathf.RoundToInt(18 * s) }, new Color(1f, 1f, 1f, 0.85f));
            }
            else if (st == GameState.Won || st == GameState.Lost)
            {
                Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.55f));
                bool won = st == GameState.Won;
                Text(new Rect(0, H * 0.22f, W, 80 * s), won ? "MISSION COMPLETE" : "MISSION FAILED", big, won ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.4f, 0.35f));
                Text(new Rect(0, H * 0.22f + 80 * s, W, 40 * s), won ? "The medic and the wounded are safe." : G.loseReason, center, Color.white);
                Text(new Rect(0, H * 0.22f + 130 * s, W, 40 * s), "KILLS " + G.kills + "     SCORE " + G.score + (won ? "     " + Stars(G.Stars()) : ""), center, new Color(1f, 0.85f, 0.4f));
            }
            else if (st == GameState.Paused)
            {
                Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.5f));
                Text(new Rect(0, H * 0.25f, W, 80 * s), "PAUSED", big, Color.white);
            }

            foreach (var b in buttons) DrawButton(b);

            if (messageT > 0 && (st == GameState.Playing))
            {
                float a = Mathf.Clamp01(messageT * 2f);
                Text(new Rect(0, H * 0.18f, W, 70 * s), message, new GUIStyle(big) { fontSize = Mathf.RoundToInt(40 * s) }, new Color(messageCol.r, messageCol.g, messageCol.b, a));
            }
        }

        static string Stars(int n) => "STARS " + n + "/3";

        void DrawButton(Btn b)
        {
            float s = S;
            Color c = HudCol(b.col);
            bool pressed = b.on;
            Fill(b.r, new Color(0.03f, 0.05f, 0.06f, pressed ? 0.75f : 0.5f));
            if (pressed) Fill(b.r, new Color(c.r, c.g, c.b, 0.22f));
            Frame(b.r, new Color(c.r, c.g, c.b, pressed ? 1f : 0.7f), Mathf.Max(2f, 2.5f * s));
            if (b.fill >= 0f)
            {
                var fr = new Rect(b.r.x + 6 * s, b.r.yMax - 12 * s, (b.r.width - 12 * s) * Mathf.Clamp01(b.fill), 6 * s);
                Fill(new Rect(b.r.x + 6 * s, b.r.yMax - 12 * s, b.r.width - 12 * s, 6 * s), new Color(1, 1, 1, 0.15f));
                Fill(fr, new Color(c.r, c.g, c.b, 0.9f));
            }
            if (b.sub == null) Text(b.r, b.label, btnStyle, c);
            else
            {
                Text(new Rect(b.r.x, b.r.y + 4 * s, b.r.width, b.r.height * 0.5f), b.label, btnStyle, c);
                Text(new Rect(b.r.x, b.r.y + b.r.height * 0.42f, b.r.width, b.r.height * 0.4f), b.sub, new GUIStyle(btnStyle) { fontSize = Mathf.RoundToInt(16 * s) }, new Color(1, 1, 1, 0.9f));
            }
        }

        void DrawCrosshair()
        {
            float s = S;
            var sh = G.ship;
            Color c = HudCol(WeaponColor(sh.current));
            Vector2 p = aimScreen;
            float gap = 10 * s, len = 22 * s, th = Mathf.Max(2f, 2.5f * s);
            Fill(new Rect(p.x - gap - len, p.y - th * 0.5f, len, th), c);
            Fill(new Rect(p.x + gap, p.y - th * 0.5f, len, th), c);
            Fill(new Rect(p.x - th * 0.5f, p.y - gap - len, th, len), c);
            Fill(new Rect(p.x - th * 0.5f, p.y + gap, th, len), c);
            Fill(new Rect(p.x - 2, p.y - 2, 4, 4), c);
            // blast radius ring for the cannon and Hellfire, sized in real meters
            var w = sh.W;
            if (w.radius > 3f)
            {
                float dist = (sh.aimWorld - sh.cam.transform.position).magnitude;
                float px = w.radius / (dist * Mathf.Tan(sh.cam.fieldOfView * 0.5f * Mathf.Deg2Rad)) * Screen.height * 0.5f;
                var o = GUI.color; GUI.color = new Color(c.r, c.g, c.b, 0.6f);
                GUI.DrawTexture(new Rect(p.x - px, p.y - px, px * 2, px * 2), Mats.Ring);
                GUI.color = o;
            }
            float rng = (sh.aimWorld - sh.cam.transform.position).magnitude;
            Text(new Rect(p.x + 30 * s, p.y + 12 * s, 200 * s, 24 * s), "RNG " + Mathf.RoundToInt(rng) + "m", small, new Color(c.r, c.g, c.b, 0.9f));
            // corner brackets = sensor frame
            float W = Screen.width, H = Screen.height, m = 40 * s, L = 50 * s;
            Color fc = new Color(1, 1, 1, 0.35f);
            Fill(new Rect(m, m, L, th), fc); Fill(new Rect(m, m, th, L), fc);
            Fill(new Rect(W - m - L, m, L, th), fc); Fill(new Rect(W - m, m, th, L), fc);
            Fill(new Rect(m, H - m, L, th), fc); Fill(new Rect(m, H - m - L, th, L), fc);
            Fill(new Rect(W - m - L, H - m, L, th), fc); Fill(new Rect(W - m, H - m - L, th, L), fc);
        }

        void DrawFriendMarkers()
        {
            float s = S;
            var cam = G.ship.cam;
            foreach (var f in G.friends)
            {
                if (f == null || f.dead) continue;
                Vector3 sp = cam.WorldToScreenPoint(f.transform.position + Vector3.up * 3.6f);
                if (sp.z <= 0) continue;
                Vector2 g = new Vector2(sp.x, Screen.height - sp.y);
                Color c = f.vip ? new Color(1f, 0.35f, 0.35f) : new Color(0.4f, 0.75f, 1f);
                float sz = (f.vip ? 12 : 9) * s;
                Fill(new Rect(g.x - sz * 0.5f, g.y - sz * 0.5f, sz, sz), new Color(0, 0, 0, 0.5f));
                Fill(new Rect(g.x - sz * 0.35f, g.y - sz * 0.35f, sz * 0.7f, sz * 0.7f), c);
                if (f.vip) Text(new Rect(g.x - 40 * s, g.y - 30 * s, 80 * s, 20 * s), "MEDIC", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter }, c);
                // health tick
                Fill(new Rect(g.x - 14 * s, g.y + 9 * s, 28 * s, 4 * s), new Color(0, 0, 0, 0.6f));
                Fill(new Rect(g.x - 14 * s, g.y + 9 * s, 28 * s * f.hp / f.maxHp, 4 * s), c);
            }
        }

        void DrawTop()
        {
            float s = S, W = Screen.width;
            Color c = HudCol(new Color(1f, 0.85f, 0.45f));
            Text(new Rect(20 * s, 14 * s, 400 * s, 30 * s), "WAVE " + Mathf.Max(1, G.wave) + "/" + Game.Waves + "   ENEMIES " + G.EnemiesLeft(), mid, c);
            Text(new Rect(20 * s, 46 * s, 400 * s, 26 * s), "KILLS " + G.kills + "   SCORE " + G.score, small, new Color(1, 1, 1, 0.9f));
            // medic health
            var vip = G.Vip;
            float bw = 360 * s; Rect bar = new Rect(W * 0.5f - bw * 0.5f, 18 * s, bw, 16 * s);
            Fill(bar, new Color(0, 0, 0, 0.55f));
            float hp = vip != null ? vip.hp / vip.maxHp : 0f;
            Fill(new Rect(bar.x + 2, bar.y + 2, (bar.width - 4) * hp, bar.height - 4), Color.Lerp(new Color(1f, 0.25f, 0.2f), new Color(0.35f, 1f, 0.45f), hp));
            Text(new Rect(bar.x, bar.yMax, bw, 24 * s), "MEDIC " + Mathf.CeilToInt(hp * 100) + "%   SQUAD " + G.FriendsAlive() + "/" + G.friends.Count, new GUIStyle(small) { alignment = TextAnchor.MiddleCenter }, Color.white);
            // flight status
            string fl = G.ship.mode == FlyMode.Run ? (G.ship.InTurn ? "ATTACK RUN - BANKING" : "ATTACK RUN - INBOUND") : "PYLON ORBIT";
            Text(new Rect(W - 520 * s, 18 * s, 420 * s, 24 * s), fl + "   ALT " + Mathf.RoundToInt(G.ship.altitude * 3.28f) + "ft", new GUIStyle(small) { alignment = TextAnchor.MiddleRight }, new Color(0.7f, 0.9f, 1f, 0.9f));
        }
    }
}
