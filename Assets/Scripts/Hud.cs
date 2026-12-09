using System.Globalization;
using UnityEngine;

namespace SkySentinel
{
    /// <summary>
    /// All screens and the in-game HUD, laid out like the web version.
    /// Phone: drag anywhere to aim, hold FIRE. PC: mouse aims, hold left button to fire;
    /// 1/2/3 weapons, H/G/V abilities, Z zoom, T thermal, B flight mode, R reload, Esc pause.
    /// This file: input, gameplay HUD. Menus.cs: home, missions, briefing, hangar, upgrades, settings, pause, end.
    /// </summary>
    public partial class Hud : MonoBehaviour
    {
        public Vector2 aimScreen;     // GUI pixels
        bool firing;
        string message; float messageT; Color messageCol = Color.white;
        string banner, bannerSub; float bannerT;
        int comboShow; float comboT;
        float hurtFlash, fade;
        float intro = 3.4f; Texture2D logo;
        const float TouchSensitivity = 1.35f;
        Game G => Game.I;

        void Start() { aimScreen = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f); }

        public void Message(string m, Color c, float time = 2.6f) { if (string.IsNullOrEmpty(m)) return; message = m; messageCol = c; messageT = time; }
        public void Banner(string a, string b) { banner = a; bannerSub = b; bannerT = 3.5f; }
        public void Combo(int n) { comboShow = n; comboT = 1.6f; }
        public void Hurt() { hurtFlash = 1f; }
        public static string N0(int v) => v.ToString("N0", CultureInfo.InvariantCulture);

        // ================================================================ input / aiming
        void Update()
        {
            if (G == null || G.ship == null || G.ship.cam == null) return;
            Ui.BeginFrame();
            Ui.PollInput();
            float dt = Time.unscaledDeltaTime;
            if (fade > 0) fade -= dt * 3.3f;
            if (intro > 0) intro -= dt;
            if (hurtFlash > 0) hurtFlash -= dt * 1.5f;
            if (messageT > 0) messageT -= dt;
            if (bannerT > 0) bannerT -= dt;
            if (comboT > 0) comboT -= dt;

            if (InputHub.Down(Key2.Pause))
            {
                if (G.state == GameState.Playing) G.SetPaused(true);
                else if (G.state == GameState.Paused) G.SetPaused(false);
                else if (G.state == GameState.Menu && page != Page.Home) Go(Page.Home);
            }
            if (G.state != GameState.Playing) return;

            var sh = G.ship;
            if (InputHub.Down(Key2.Gun)) sh.Select(0);
            if (InputHub.Down(Key2.Cannon)) sh.Select(1);
            if (InputHub.Down(Key2.Missile)) sh.Select(2);
            if (InputHub.Down(Key2.Zoom)) sh.CycleZoom();
            if (InputHub.Down(Key2.Thermal)) G.SetThermal(!sh.thermal);
            if (InputHub.Down(Key2.Fly)) G.ToggleFly();
            if (InputHub.Down(Key2.Reload)) sh.Reload();
            if (InputHub.Down(Key2.Med)) Support.I.Use(0);
            if (InputHub.Down(Key2.Grn)) Support.I.Use(1);
            if (InputHub.Down(Key2.Drn)) Support.I.Use(2);

            Vector2 delta = Vector2.zero;
            bool mouseFire = false;
            foreach (var p in Ui.Ptrs.Values)
            {
                if (p.isNew || p.owner != null) continue;
                if (p.id == -1) mouseFire = true;
                else delta += (p.pos - p.last) * Ui.S * TouchSensitivity;
            }
            var cam = sh.cam;
            if (InputHub.HasMouse) aimScreen = InputHub.MousePos;
            else
            {
                Vector3 sp = cam.WorldToScreenPoint(sh.aimWorld);
                if (sp.z > 0) aimScreen = new Vector2(sp.x, Screen.height - sp.y);
                aimScreen += delta * (sh.zoomLevel == 0 ? 1f : 0.6f);
            }
            aimScreen.x = Mathf.Clamp(aimScreen.x, 0, Screen.width);
            aimScreen.y = Mathf.Clamp(aimScreen.y, 0, Screen.height);
            Ray r = cam.ScreenPointToRay(new Vector3(aimScreen.x, Screen.height - aimScreen.y, 0));
            if (G.world.Raycast(r, out Vector3 hit, out _)) sh.aimWorld = hit;
            Vector2 edge = new Vector2(aimScreen.x / Screen.width * 2f - 1f, aimScreen.y / Screen.height * 2f - 1f);
            sh.Pan(edge, Time.deltaTime);

            if (firing || mouseFire || InputHub.Down(Key2.Fire)) sh.TryFire();
        }

        // ================================================================ drawing entry
        void OnGUI()
        {
            if (G == null || G.ship == null) return;
            Ui.BeginFrame();
            bool repaint = Event.current.type == EventType.Repaint;
            if (intro > 0.6f && G.state == GameState.Menu) { DrawIntro(); if (repaint) Ui.EndFrame(); return; }
            switch (G.state)
            {
                case GameState.Menu: DrawMenu(); break;
                case GameState.Playing: DrawHud(true); break;
                case GameState.Paused: DrawHud(false); DrawPause(); break;
                case GameState.End: DrawHud(false); DrawEnd(); break;
            }
            if (fade > 0) Ui.FillPx(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, Mathf.Clamp01(fade)));
            if (intro > 0) DrawIntro();
            if (repaint) Ui.EndFrame();
        }

        /// <summary>Opening splash with the game logo; fades into the home screen, tap to skip.</summary>
        void DrawIntro()
        {
            if (logo == null) logo = Resources.Load<Texture2D>("Art/Logo");
            float a = Mathf.Clamp01(intro / 0.6f);
            Ui.FillPx(new Rect(0, 0, Screen.width, Screen.height), new Color(0.02f, 0.02f, 0.03f, a));
            if (logo != null)
            {
                // fit the square logo to the full screen height, slowly zooming in
                float grow = 1f + (3.4f - Mathf.Max(intro, 0)) * 0.015f;
                float sz = Screen.height * grow;
                var r = new Rect(Screen.width * 0.5f - sz * 0.5f, Screen.height * 0.5f - sz * 0.5f, sz, sz);
                var o = GUI.color; GUI.color = new Color(1, 1, 1, a); GUI.DrawTexture(r, logo, ScaleMode.StretchToFill); GUI.color = o;
                // soft dark edges so the square image blends into the black sides
                Ui.FillPx(new Rect(0, 0, r.x, Screen.height), new Color(0.02f, 0.02f, 0.03f, a));
                Ui.FillPx(new Rect(r.xMax, 0, Screen.width - r.xMax, Screen.height), new Color(0.02f, 0.02f, 0.03f, a));
            }
            if (intro > 0.6f)
            {
                float blink = 0.45f + 0.45f * Mathf.Sin(Time.unscaledTime * 4f);
                Ui.Text(0, Ui.H - 44, Ui.W, 30, Ui.Sp("TAP TO CONTINUE", 3), 13, new Color(1, 1, 1, blink * a), TextAnchor.MiddleCenter);
                if (Ui.Tap(-1000, -1000, Ui.W + 2000, Ui.H + 2000, "intro")) intro = 0.6f;
            }
        }

        Color Hc(Color c) => G.ship.thermal ? new Color(0.92f, 1f, 0.92f, c.a) : c;

        // ================================================================ gameplay HUD
        void DrawHud(bool interactive)
        {
            float W = Ui.W, H = Ui.H;
            var sh = G.ship;
            bool touch = !InputHub.HasMouse;
            if (hurtFlash > 0)
            {
                Ui.VGradient(0, 0, W, 120, new Color(0.8f, 0, 0, hurtFlash * 0.35f), new Color(0.8f, 0, 0, 0));
                Ui.VGradient(0, H - 120, W, 120, new Color(0.8f, 0, 0, 0), new Color(0.8f, 0, 0, hurtFlash * 0.35f));
            }
            DrawPops();
            DrawEdgeArrows();
            DrawFriendMarkers();
            DrawCrosshair();

            // ---- top centre: medic health, squad, flight status
            var vip = G.Vip;
            float hp = vip != null ? Mathf.Clamp01(vip.hp / vip.maxHp) : 0f;
            float bx = W * 0.5f - 108, by = 26;
            Ui.Disc(bx - 26, by + 12, 20, new Color(0.05f, 0.06f, 0.06f, 0.85f));
            Ui.Icon("heart", bx - 26, by + 12, 34, Hc(hp > 0.4f ? Ui.Green : Ui.Red));
            Ui.Fill(bx, by, 216, 24, new Color(0.03f, 0.04f, 0.04f, 0.75f));
            Ui.Frame(bx, by, 216, 24, new Color(1, 1, 1, 0.55f), 1.5f);
            Color hc = Hc(hp > 0.5f ? new Color(0.25f, 0.85f, 0.35f) : hp > 0.25f ? new Color(1f, 0.75f, 0.2f) : Ui.Red);
            int segs = 10;
            for (int i = 0; i < segs; i++)
            {
                float f = Mathf.Clamp01(hp * segs - i);
                if (f <= 0) break;
                Ui.Fill(bx + 3 + i * 21, by + 3, 19 * f, 18, hc);
            }
            Ui.Text(bx, by, 216, 24, (hp * 100f).ToString("0.0", CultureInfo.InvariantCulture) + "%", 14, Color.white, TextAnchor.MiddleCenter);
            int alive = G.FriendsAlive(), squad = Mathf.Max(0, G.friends.Count - 1);
            float sqx = W * 0.5f - 70;
            for (int i = 0; i < squad; i++) Ui.Fill(sqx + i * 13, by + 33, 8, 8, i < alive - 1 ? Hc(new Color(0.45f, 0.75f, 1f)) : new Color(1, 1, 1, 0.2f));
            Ui.Text(sqx + squad * 13 + 4, by + 28, 120, 18, Ui.Sp("SQUAD " + Mathf.Max(0, alive - (vip != null && !vip.dead ? 1 : 0)) + "/" + squad), 12, Hc(new Color(0.55f, 0.8f, 1f)));
            string fl = sh.mode == FlyMode.Run ? (sh.InTurn ? "ATTACK RUN - BANKING" : "ATTACK RUN") : "PYLON ORBIT";
            int hdg = Mathf.RoundToInt(Mathf.Repeat(sh.Heading, 360f));
            Ui.Text(0, by + 46, W, 18, Ui.Sp(fl + "  -  ALT " + Mathf.RoundToInt(sh.altitude * 3.28f) + " FT  -  HDG " + hdg.ToString("000")), 11, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter);

            // ---- top left: objective
            Ui.Text(35, 92, 400, 16, Ui.Sp("OBJECTIVE"), 11, new Color(1, 1, 1, 0.65f));
            Ui.Text(35, 112, 600, 28, Ui.Sp("PROTECT THE MEDIC AND HIS SQUAD."), 18, Hc(Color.white), TextAnchor.MiddleLeft, Ui.F.Black);
            Ui.Text(35, 142, 600, 28, Ui.Sp("CLEAR EVERY HOSTILE FROM THE REFUGE."), 18, Hc(Color.white), TextAnchor.MiddleLeft, Ui.F.Black);
            Ui.Text(35, 176, 400, 18, Ui.Sp("WAVE " + Mathf.Max(1, G.wave + 1) + "/" + G.waves.Count + "  -  HOSTILES: " + G.EnemiesLeft()), 12, new Color(1, 1, 1, 0.7f));

            // ---- top right: toggles, pause, score
            float tx = W - 382, ty = 70;
            if (TopBtn(tx, ty, 66, sh.mode == FlyMode.Run ? "FLIGHT\nRUN" : "FLIGHT\nORBIT", true, interactive)) G.ToggleFly();
            if (TopBtn(tx + 78, ty, 58, sh.thermal ? "IR" : "COLOR", false, interactive)) G.SetThermal(!sh.thermal);
            if (TopBtn(tx + 148, ty, 58, Sfx.I.MusicOff ? "MUS\nOFF" : "MUS", false, interactive)) { Sfx.I.MusicOff = !Sfx.I.MusicOff; Sfx.I.ApplyMusic(); }
            if (TopBtn(tx + 218, ty, 58, Sfx.I.Muted ? "SND\nOFF" : "SND", false, interactive)) { Sfx.I.Muted = !Sfx.I.Muted; Sfx.I.ApplySettings(); }
            Ui.Fill(tx + 288, ty, 54, 54, new Color(0.05f, 0.06f, 0.06f, 0.75f));
            Ui.Frame(tx + 288, ty, 54, 54, new Color(1, 1, 1, 0.8f), 2f);
            Ui.Icon("pause", tx + 315, ty + 27, 26, Color.white);
            if (interactive && Ui.Tap(tx + 288, ty, 54, 54, "pause")) G.SetPaused(true);
            Ui.Text(W - 200, 136, 160, 16, Ui.Sp("SCORE"), 11, new Color(1, 1, 1, 0.65f), TextAnchor.MiddleRight);
            Ui.Text(W - 300, 150, 260, 34, N0(G.score), 28, Hc(Color.white), TextAnchor.MiddleRight, Ui.F.Black);
            if (G.combo > 1) Ui.Text(W - 300, 184, 260, 22, "x" + G.combo + " COMBO", 15, Ui.Amber, TextAnchor.MiddleRight, Ui.F.Black);
            Ui.Text(W - 400, 345, 360, 26, Ui.Sp("OBJECTIVE: " + Mathf.RoundToInt(G.Objective * 100) + "%"), 18, Hc(Color.white), TextAnchor.MiddleRight);

            // ---- left: zoom box
            float zx = 42, zy = 372;
            Ui.Fill(zx, zy, 64, 150, new Color(0.05f, 0.06f, 0.06f, 0.75f));
            Ui.Frame(zx, zy, 64, 150, new Color(1, 1, 1, 0.75f), 2f);
            Ui.Text(zx, zy + 8, 64, 28, "X" + (1 << sh.zoomLevel), 19, Color.white, TextAnchor.MiddleCenter, Ui.F.Black);
            for (int i = 0; i < 3; i++) Ui.Fill(zx + 18, zy + 50 + i * 13, 28, 5, (2 - i) == sh.zoomLevel ? Color.white : new Color(1, 1, 1, 0.3f));
            Ui.Icon("chev", zx + 32, zy + 96, 18, Color.white);
            Ui.Icon("bino", zx + 32, zy + 124, 32, Color.white);
            if (interactive && Ui.Tap(zx, zy, 64, 150, "zoom")) sh.CycleZoom();

            // ---- bottom left: weapons
            string[] icons = { "gun", "can", "mis" };
            WDef[] defs = { Prog.Gun, Prog.Can, Prog.Mis };
            for (int i = 0; i < 3; i++)
            {
                float cx = 72 + i * 136, cy = H - 92, rr = 46;
                bool sel = sh.current == i;
                Ui.Text(cx - 80, cy - rr - 24, 160, 18, Ui.Sp(defs[i].name.ToUpperInvariant()), 11, new Color(1, 1, 1, 0.85f), TextAnchor.MiddleCenter);
                Ui.Disc(cx, cy, rr, sel ? Color.white : new Color(0.75f, 0.75f, 0.75f, 0.6f));
                Ui.Disc(cx, cy, rr - (sel ? 5 : 4), new Color(0.08f, 0.09f, 0.1f, 0.92f));
                float frac = i == 0 ? (sh.GunReloading ? 1f - sh.reloadT / Prog.Reload : 1f) : i == 1 ? sh.CanReady : (sh.missiles > 0 ? 1f : sh.misT / Prog.MisRecharge);
                if (frac < 1f) Ui.Arc(cx, cy, rr - 2.5f, frac, Ui.Amber, 2.6f);
                Ui.Icon(icons[i], cx, cy, 52, sel ? Color.white : new Color(1, 1, 1, 0.75f));
                string val = i == 0 ? (sh.GunReloading ? "RELOAD" : sh.ammo.ToString()) : i == 1 ? (sh.CanReady >= 1f ? "READY" : Mathf.CeilToInt(sh.canT) + "s") : sh.missiles.ToString();
                Ui.Text(cx - 80, cy + rr + 4, 160, 30, val, i == 1 || val == "RELOAD" ? 16 : 25, Hc(Color.white), TextAnchor.MiddleCenter, Ui.F.Black);
                if (interactive && Ui.Tap(cx - rr, cy - rr, rr * 2, rr * 2, "w" + i)) { if (sh.current == i && i == 0) sh.Reload(); else sh.Select(i); }
            }

            // ---- bottom centre: abilities
            string[] keys = { "H", "G", "V" };
            for (int i = 0; i < 3; i++)
            {
                float cx = W * 0.5f + (i - 1) * 76, cy = H - 62, rr = 31;
                bool ready = Support.I.Ready(i);
                Ui.Text(cx - 40, cy - rr - 22, 80, 16, ready ? Ui.Sp("READY") : Mathf.CeilToInt(Support.I.t[i]) + "s", 11, ready ? Color.white : new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter);
                Ui.Disc(cx, cy, rr, ready ? Color.white : new Color(1, 1, 1, 0.35f));
                Ui.Disc(cx, cy, rr - 3, new Color(0.08f, 0.09f, 0.1f, 0.92f));
                if (!ready) Ui.Arc(cx, cy, rr - 1.5f, Support.I.Frac(i), Ui.Amber, 2f);
                Ui.Icon(Support.Names[i], cx, cy, 36, ready ? Color.white : new Color(1, 1, 1, 0.4f));
                if (!touch)
                {
                    Ui.Fill(cx + rr - 14, cy + rr - 14, 16, 16, Color.white);
                    Ui.Text(cx + rr - 14, cy + rr - 14, 16, 16, keys[i], 10, Color.black, TextAnchor.MiddleCenter, Ui.F.Black, false);
                }
                if (interactive && Ui.Tap(cx - rr, cy - rr, rr * 2, rr * 2, "ab" + i)) Support.I.Use(i);
            }

            // ---- bottom right: radar, FIRE (touch)
            DrawRadar(W - 108, H - 112, 74);
            if (touch)
            {
                float fx = W - 112, fy = H - 300, fr = 58;
                bool held = interactive && Ui.Held(fx - fr, fy - fr, fr * 2, fr * 2, "fire");
                firing = held;
                Ui.Disc(fx, fy, fr, held ? new Color(1f, 0.35f, 0.3f, 0.9f) : new Color(1f, 1f, 1f, 0.75f));
                Ui.Disc(fx, fy, fr - 4, new Color(0.08f, 0.09f, 0.1f, held ? 0.6f : 0.85f));
                Ui.Text(fx - fr, fy - fr, fr * 2, fr * 2, Ui.Sp("FIRE"), 18, held ? Ui.Red : Color.white, TextAnchor.MiddleCenter, Ui.F.Black);
            }
            else firing = false;

            // ---- center banner & messages
            if (bannerT > 0)
            {
                float a = Mathf.Clamp01(bannerT * 2f) * Mathf.Clamp01((3.5f - bannerT) * 4f);
                Ui.Text(0, 190, W, 44, Ui.Sp(banner), 30, new Color(1, 1, 1, a), TextAnchor.MiddleCenter, Ui.F.Black);
                Ui.Text(0, 232, W, 24, Ui.Sp(bannerSub), 15, new Color(1, 1, 1, a * 0.85f), TextAnchor.MiddleCenter);
            }
            else if (messageT > 0)
            {
                float a = Mathf.Clamp01(messageT * 2f);
                Ui.Text(0, 200, W, 40, Ui.Sp(message), 24, new Color(messageCol.r, messageCol.g, messageCol.b, a), TextAnchor.MiddleCenter, Ui.F.Black);
            }
            if (comboT > 0 && comboShow >= 3)
            {
                float a = Mathf.Clamp01(comboT * 2f);
                Ui.Text(0, H * 0.5f + 70, W, 40, "x" + comboShow + " COMBO", 26, new Color(Ui.Amber.r, Ui.Amber.g, Ui.Amber.b, a), TextAnchor.MiddleCenter, Ui.F.Black);
            }
            Ui.Text(8, H - 18, 60, 14, "V2", 9, new Color(1, 1, 1, 0.4f), TextAnchor.MiddleLeft, Ui.F.Medium, false);
        }

        bool TopBtn(float x, float y, float w, string label, bool accent, bool interactive)
        {
            Color c = accent ? Ui.Amber : Color.white;
            Ui.Fill(x, y, w, 54, accent ? new Color(0.35f, 0.22f, 0.05f, 0.75f) : new Color(0.05f, 0.06f, 0.06f, 0.75f));
            Ui.Frame(x, y, w, 54, new Color(c.r, c.g, c.b, 0.85f), 2f);
            Ui.Text(x, y, w, 54, label, 11, Color.white, TextAnchor.MiddleCenter, Ui.F.Black);
            return interactive && Ui.Tap(x, y, w, 54, label);
        }

        Vector2? ToV(Vector3 world)
        {
            Vector3 sp = G.ship.cam.WorldToScreenPoint(world);
            if (sp.z <= 0) return null;
            return Ui.ToVirtual(new Vector2(sp.x, Screen.height - sp.y));
        }

        void DrawCrosshair()
        {
            var sh = G.ship;
            Vector2 c = Ui.ToVirtual(aimScreen);
            Color col = Hc(Color.white);
            float t = 2f;
            // centre bracket
            float b = 15, L = 6;
            foreach (var sx in new[] { -1, 1 }) foreach (var sy in new[] { -1, 1 })
                {
                    float x0 = c.x + sx * b, y0 = c.y + sy * b;
                    Ui.Fill(sx > 0 ? x0 - L : x0, sy > 0 ? y0 - t : y0, L, t, col);
                    Ui.Fill(sx > 0 ? x0 - t : x0, sy > 0 ? y0 - L : y0, t, L, col);
                }
            Ui.Fill(c.x - 1.5f, c.y - 1.5f, 3, 3, col);
            // long arms with ticks
            Ui.Fill(c.x - 205, c.y - 1, 150, t, col); Ui.Fill(c.x + 55, c.y - 1, 150, t, col);
            Ui.Fill(c.x - 1, c.y - 140, t, 110, col); Ui.Fill(c.x - 1, c.y + 30, t, 110, col);
            foreach (float o in new[] { 55f, 105f, 155f, 205f })
            {
                float h = o == 205f ? 14 : 8;
                Ui.Fill(c.x - o, c.y - h / 2, t, h, col); Ui.Fill(c.x + o - t, c.y - h / 2, t, h, col);
            }
            foreach (float o in new[] { 30f, 90f, 140f })
            {
                float w = o == 140f ? 14 : 8;
                Ui.Fill(c.x - w / 2, c.y - o, w, t, col); Ui.Fill(c.x - w / 2, c.y + o - t, w, t, col);
            }
            float rng = (sh.aimWorld - sh.cam.transform.position).magnitude;
            Ui.Text(c.x + 62, c.y + 6, 120, 22, Mathf.RoundToInt(rng) + " M", 13, col);
            // blast ring for cannon / missile
            float radius = sh.current == 1 ? Prog.Can.r * Prog.Blast : sh.current == 2 ? Prog.Mis.r * Prog.Blast : 0f;
            if (radius > 0)
            {
                float px = radius / (rng * Mathf.Tan(sh.cam.fieldOfView * 0.5f * Mathf.Deg2Rad)) * Ui.H * 0.5f;
                Ui.Tex(Mats.Ring, c.x - px, c.y - px, px * 2, px * 2, new Color(col.r, col.g, col.b, 0.5f));
            }
            // compass letters around the crosshair
            string[] names = { "N", "E", "S", "W" };
            Vector3[] dirs = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
            var cen = ToV(sh.aimWorld);
            if (cen.HasValue)
                for (int i = 0; i < 4; i++)
                {
                    var p = ToV(sh.aimWorld + dirs[i] * 20f);
                    if (!p.HasValue) continue;
                    Vector2 d = (p.Value - cen.Value);
                    if (d.sqrMagnitude < 0.01f) continue;
                    d.Normalize();
                    Vector2 q = c + d * 230f;
                    Ui.Text(q.x - 20, q.y - 14, 40, 28, names[i], 18, new Color(col.r, col.g, col.b, 0.85f), TextAnchor.MiddleCenter);
                }
        }

        void DrawFriendMarkers()
        {
            foreach (var f in G.friends)
            {
                if (f == null || f.dead) continue;
                var p = ToV(f.transform.position + Vector3.up * 4.5f);
                if (!p.HasValue) continue;
                Color c = f.vip ? new Color(0.3f, 1f, 0.45f) : new Color(0.45f, 0.75f, 1f);
                Ui.Icon("pin", p.Value.x, p.Value.y - 6, f.vip ? 22 : 16, Hc(c));
                if (f.hp < f.maxHp)
                {
                    Ui.Fill(p.Value.x - 12, p.Value.y + 6, 24, 3.5f, new Color(0, 0, 0, 0.6f));
                    Ui.Fill(p.Value.x - 12, p.Value.y + 6, 24 * f.hp / f.maxHp, 3.5f, c);
                }
            }
        }

        void DrawPops()
        {
            foreach (var pp in G.pops)
            {
                var p = ToV(pp.p);
                if (!p.HasValue) continue;
                float a = Mathf.Clamp01(1.4f - pp.t);
                Ui.Text(p.Value.x - 60, p.Value.y - 12, 120, 24, pp.s, 15, new Color(pp.c.r, pp.c.g, pp.c.b, a), TextAnchor.MiddleCenter, Ui.F.Black);
            }
        }

        /// <summary>Red arrows at the screen edge pointing at hostiles outside the view (like the web HUD).</summary>
        void DrawEdgeArrows()
        {
            float W = Ui.W, H = Ui.H; int n = 0;
            var cam = G.ship.cam;
            foreach (var e in G.enemies)
            {
                if (e == null || e.dead || n > 14) continue;
                Vector3 sp = cam.WorldToViewportPoint(e.transform.position);
                if (sp.z > 0 && sp.x > 0 && sp.x < 1 && sp.y > 0 && sp.y < 1) continue;
                Vector2 d = new Vector2(sp.x - 0.5f, 0.5f - sp.y);
                if (sp.z < 0) d = -d;
                if (d.sqrMagnitude < 0.0001f) continue;
                float k = Mathf.Min(0.46f / Mathf.Abs(d.x + 1e-5f), 0.45f / Mathf.Abs(d.y + 1e-5f));
                Vector2 q = new Vector2(0.5f + d.x * k, 0.5f + d.y * k);
                float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90f;
                var m = GUI.matrix;
                Rect pr = Ui.R(q.x * W - 9, q.y * H - 9, 18, 18);
                GUIUtility.RotateAroundPivot(ang, pr.center);
                var o = GUI.color; GUI.color = Hc(new Color(1f, 0.25f, 0.2f, 0.95f)); GUI.DrawTexture(pr, Icons.Get("tri")); GUI.color = o;
                GUI.matrix = m;
                n++;
            }
        }

        void DrawRadar(float cx, float cy, float r)
        {
            var sh = G.ship;
            Ui.Disc(cx, cy, r + 3, new Color(0.75f, 0.95f, 0.75f, 0.55f));
            Ui.Disc(cx, cy, r, new Color(0.05f, 0.16f, 0.1f, 0.85f));
            Ui.RingC(cx, cy, r * 0.66f, new Color(0.5f, 0.9f, 0.5f, 0.3f));
            Ui.RingC(cx, cy, r * 0.33f, new Color(0.5f, 0.9f, 0.5f, 0.3f));
            Ui.Fill(cx - r, cy - 0.5f, r * 2, 1, new Color(0.5f, 0.9f, 0.5f, 0.25f));
            Ui.Fill(cx - 0.5f, cy - r, 1, r * 2, new Color(0.5f, 0.9f, 0.5f, 0.25f));
            // sweep
            float sw = Time.unscaledTime * 2f;
            for (int i = 0; i < 18; i++)
            {
                float a = sw - i * 0.035f;
                Ui.Disc(cx + Mathf.Cos(a) * r * (i % 3 == 0 ? 0.5f : 0.8f), cy + Mathf.Sin(a) * r * (i % 3 == 0 ? 0.5f : 0.8f), 1.6f, new Color(0.5f, 1f, 0.5f, 0.35f * (1 - i / 18f)));
            }
            Ui.Text(cx - 10, cy - r - 2, 20, 14, "N", 10, new Color(0.7f, 1f, 0.7f, 0.9f), TextAnchor.MiddleCenter);
            float range = 260f, k = r / range;
            Vector2 Map(Vector3 w) => new Vector2(cx + w.x * k, cy - w.z * k);
            // view box
            Vector2 lp = Map(sh.LookPoint);
            Ui.Frame(lp.x - 9, lp.y - 7, 18, 14, new Color(1, 1, 1, 0.8f), 1.2f);
            foreach (var e in G.enemies)
            {
                if (e == null || e.dead) continue;
                Vector2 p = Map(e.transform.position);
                if ((p - new Vector2(cx, cy)).magnitude > r - 3) continue;
                Ui.Disc(p.x, p.y, 2.4f, new Color(1f, 0.3f, 0.25f));
            }
            foreach (var v in G.vehicles)
            {
                if (v == null || v.dead) continue;
                Vector2 p = Map(v.transform.position);
                if ((p - new Vector2(cx, cy)).magnitude > r - 3) continue;
                Ui.Fill(p.x - 3, p.y - 3, 6, 6, new Color(1f, 0.6f, 0.2f));
            }
            foreach (var f in G.friends)
            {
                if (f == null || f.dead) continue;
                Vector2 p = Map(f.transform.position);
                Ui.Disc(p.x, p.y, f.vip ? 3.4f : 2.6f, f.vip ? new Color(0.3f, 1f, 0.45f) : new Color(0.45f, 0.85f, 1f));
            }
            // gunship arrow
            Vector2 gp = Map(sh.transform.position);
            if ((gp - new Vector2(cx, cy)).magnitude < r)
            {
                var m = GUI.matrix;
                Rect pr = Ui.R(gp.x - 7, gp.y - 7, 14, 14);
                GUIUtility.RotateAroundPivot(sh.Heading, pr.center);
                var o = GUI.color; GUI.color = Color.white; GUI.DrawTexture(pr, Icons.Get("plane")); GUI.color = o;
                GUI.matrix = m;
            }
            Ui.Text(cx - 50, cy + r + 6, 100, 16, Ui.Sp("RADAR"), 11, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleCenter);
        }
    }
}
