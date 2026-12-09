using UnityEngine;

namespace SkySentinel
{
    /// <summary>Menu shell like the web version: home, missions, briefing, hangar, upgrades, settings, pause, end.</summary>
    public partial class Hud
    {
        public enum Page { Home, Missions, Brief, Hangar, Upgrades, Settings }
        Page page = Page.Home;
        int selLevel = 1;
        string hangarTab = "gun";
        bool confirmReset;
        Page settingsBack = Page.Home;

        void Go(Page p) { page = p; fade = 1f; confirmReset = false; }

        // ---------------------------------------------------------------- shared pieces
        void Backdrop(float strength)
        {
            float W = Ui.W, H = Ui.H;
            Ui.FillPx(new Rect(0, 0, Screen.width, Screen.height), new Color(0.02f, 0.025f, 0.02f, strength));
            Ui.VGradient(0, H - 180, W, 180, new Color(0, 0, 0, 0), new Color(0, 0, 0, 0.35f));
        }

        void Credits(float rightX, float y)
        {
            string c = N0(Prog.D.credits);
            float w = Ui.TextWidth(c, 24, Ui.F.Black);
            Ui.Icon("diamond", rightX - w - 18, y + 16, 22, Ui.Gold);
            Ui.Text(rightX - w - 2, y, w + 4, 32, c, 24, Ui.Gold, TextAnchor.MiddleRight, Ui.F.Black);
        }

        bool Header(string title)
        {
            float W = Ui.W;
            Backdrop(0.72f);
            bool back = false;
            float bx = 50, by = 30;
            bool hov = Ui.Hovered(bx, by, 116, 42);
            Ui.Fill(bx, by, 116, 42, new Color(0.05f, 0.06f, 0.06f, hov ? 0.9f : 0.55f));
            Ui.Frame(bx, by, 116, 42, new Color(1, 1, 1, 0.6f), 2f);
            Ui.Icon("back", bx + 26, by + 21, 16, new Color(1, 1, 1, 0.85f));
            Ui.Text(bx + 38, by, 76, 42, Ui.Sp("BACK", 2), 15, new Color(1, 1, 1, 0.85f));
            if (Ui.Tap(bx, by, 116, 42, "back")) back = true;
            Ui.Text(186, 24, 700, 54, Ui.Sp(title, 3), 34, Color.white, TextAnchor.MiddleLeft, Ui.F.Black);
            Credits(W - 52, 34);
            Ui.Fill(50, 86, W - 100, 1.5f, new Color(1, 1, 1, 0.25f));
            return back;
        }

        static void StatBar(float x, float y, float w, int val, int max = 5)
        {
            Ui.Fill(x, y, w, 5, new Color(1, 1, 1, 0.12f));
            Ui.Gradient(x, y, w * val / (float)max, 5, new Color(0.95f, 0.65f, 0.25f), new Color(1f, 0.85f, 0.55f));
        }

        // ---------------------------------------------------------------- menu dispatcher
        void DrawMenu()
        {
            switch (page)
            {
                case Page.Home: DrawHome(); break;
                case Page.Missions: DrawMissions(); break;
                case Page.Brief: DrawMissions(); DrawBrief(); break;
                case Page.Hangar: DrawHangar(); break;
                case Page.Upgrades: DrawUpgrades(); break;
                case Page.Settings: DrawSettings(false); break;
            }
        }

        // ---------------------------------------------------------------- home
        void DrawHome()
        {
            float W = Ui.W, H = Ui.H;
            Ui.Gradient(0, 0, W * 0.62f, H, new Color(0.03f, 0.03f, 0.02f, 0.82f), new Color(0.03f, 0.03f, 0.02f, 0f));
            Ui.VGradient(0, 0, W, 140, new Color(0, 0, 0, 0.35f), new Color(0, 0, 0, 0));
            Ui.Gradient(W * 0.7f, 0, W * 0.3f, H, new Color(0, 0, 0, 0f), new Color(0, 0, 0, 0.45f));

            Ui.Text(70, 68, 600, 22, Ui.Sp("AC-130 REFUGE DEFENSE", 3), 13, Ui.Amber);
            Ui.Text(66, 88, 700, 110, "SKY", 100, Color.white, TextAnchor.MiddleLeft, Ui.F.Black);
            Ui.Text(66, 182, 900, 110, "SENTINEL", 100, Ui.Amber, TextAnchor.MiddleLeft, Ui.F.Black);
            Ui.Fill(70, 294, 120, 4, Ui.Amber);

            string[] ids = { "PLAY", "HANGAR", "UPGRADES", "SETTINGS" };
            string[] subs = { "CHOOSE A MISSION", "WEAPONS & LOADOUT", "IMPROVE YOUR GUNSHIP", "AUDIO, CONTROLS, DISPLAY" };
            for (int i = 0; i < 4; i++)
            {
                float x = 70, y = 338 + i * 86, w = 350, h = 74;
                bool hot = i == 0 || Ui.Hovered(x, y, w, h);
                Ui.Gradient(x, y, w, h, hot ? new Color(1f, 0.70f, 0.28f, 0.35f) : new Color(0.25f, 0.25f, 0.25f, 0.55f), new Color(0.2f, 0.2f, 0.2f, 0f));
                Ui.Fill(x, y, 4, h, i == 0 ? Ui.Amber : new Color(1, 1, 1, 0.4f));
                float tx = x + 24;
                if (i == 0) { Ui.Icon("play", x + 40, y + 30, 28, Ui.Amber); tx = x + 74; }
                Ui.Text(tx, y + 8, 300, 40, Ui.Sp(ids[i], 3), 26, i == 0 ? new Color(1f, 0.85f, 0.55f) : Color.white, TextAnchor.MiddleLeft, Ui.F.Black);
                Ui.Text(x + 24, y + 46, 320, 18, Ui.Sp(subs[i], 2), 11, new Color(1, 1, 1, 0.6f));
                if (Ui.Tap(x, y, w, h, ids[i]))
                {
                    if (i == 0) Go(Page.Missions);
                    else if (i == 1) Go(Page.Hangar);
                    else if (i == 2) Go(Page.Upgrades);
                    else { settingsBack = Page.Home; Go(Page.Settings); }
                }
            }

            // right column: credits, records, loadout
            float rx = W - 56;
            Credits(rx, 70);
            Ui.Text(rx - 200, 102, 200, 16, Ui.Sp("CREDITS", 2), 11, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleRight);
            string[] lab = { "BEST SCORE", "STARS", "MISSIONS" };
            string[] val = { N0(Prog.D.best), Prog.TotalStars() + "/" + (Prog.Levels.Length * 3), Prog.D.unlocked + "/" + Prog.Levels.Length };
            for (int i = 0; i < 3; i++)
            {
                Ui.Text(rx - 300, 132 + i * 25, 230, 22, Ui.Sp(lab[i], 2), 13, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleRight);
                Ui.Text(rx - 60, 132 + i * 25, 60, 22, val[i], 15, Color.white, TextAnchor.MiddleRight, Ui.F.Black);
            }
            Ui.Text(rx - 200, 220, 200, 18, Ui.Sp("LOADOUT", 3), 11, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleRight);
            WDef[] lo = { Prog.Gun, Prog.Can, Prog.Mis }; string[] ic = { "gun", "can", "mis" };
            for (int i = 0; i < 3; i++)
            {
                float y = 252 + i * 42;
                float tw = Ui.TextWidth(lo[i].name, 14, Ui.F.Black);
                Ui.Text(rx - tw - 4, y - 12, tw + 4, 24, lo[i].name, 14, Color.white, TextAnchor.MiddleRight, Ui.F.Black);
                float cx = rx - tw - 30;
                Ui.Disc(cx, y, 16, new Color(1, 1, 1, 0.85f));
                Ui.Disc(cx, y, 14, new Color(0.08f, 0.09f, 0.1f));
                Ui.Icon(ic[i], cx, y, 20, Color.white);
            }
            Ui.Text(0, H - 48, W, 24, Ui.Sp("THE REFUGE NEEDS YOU, SENTINEL", 4), 13, new Color(1, 1, 1, 0.55f), TextAnchor.MiddleCenter);
        }

        // ---------------------------------------------------------------- missions
        void DrawMissions()
        {
            float W = Ui.W;
            bool back = Header("MISSIONS");
            if (back && page == Page.Missions) Go(Page.Home);
            int cols = W >= 1230 ? 4 : 3;
            float gap = 16, cw = (W - 100 - gap * (cols - 1)) / cols, ch = 150;
            for (int i = 0; i < Prog.Levels.Length; i++)
            {
                int L = i + 1;
                float x = 50 + (i % cols) * (cw + gap), y = 108 + (i / cols) * (ch + gap);
                bool unlocked = L <= Prog.D.unlocked;
                bool sel = unlocked && L == Mathf.Min(Prog.D.unlocked, Prog.Levels.Length);
                Ui.Fill(x, y, cw, ch, new Color(0.06f, 0.07f, 0.07f, unlocked ? 0.75f : 0.5f));
                if (sel) Ui.Gradient(x, y, cw, ch, new Color(1f, 0.7f, 0.28f, 0.18f), new Color(1f, 0.7f, 0.28f, 0f));
                Ui.Frame(x, y, cw, ch, sel ? Color.white : new Color(1, 1, 1, unlocked ? 0.45f : 0.2f), sel ? 2.5f : 1.5f);
                Ui.Text(x + cw - 120, y + 10, 104, 50, L.ToString("00"), 40, new Color(Ui.Amber.r, Ui.Amber.g, Ui.Amber.b, unlocked ? 0.75f : 0.3f), TextAnchor.MiddleRight, Ui.F.Black, false);
                Ui.Text(x + 20, y + 32, cw - 40, 32, Ui.Sp(Prog.Levels[i].name, 2), 20, new Color(1, 1, 1, unlocked ? 1f : 0.4f), TextAnchor.MiddleLeft, Ui.F.Black);
                if (unlocked)
                {
                    string d = Prog.Levels[i].text; if (d.Length > 78) d = d.Substring(0, 75) + "...";
                    Ui.Text(x + 20, y + 66, cw - 40, 46, d, 12, new Color(1, 1, 1, 0.75f), TextAnchor.UpperLeft, Ui.F.Medium, false, true);
                }
                else
                {
                    Ui.Icon("lock", x + 27, y + 76, 14, new Color(1, 1, 1, 0.4f));
                    Ui.Text(x + 38, y + 66, 200, 20, Ui.Sp("LOCKED"), 12, new Color(1, 1, 1, 0.4f));
                }
                for (int s = 0; s < 3; s++) Ui.Icon("star", x + 30 + s * 24, y + ch - 26, 20, s < Prog.D.stars[L] ? Ui.Gold : new Color(1, 1, 1, 0.22f));
                if (page == Page.Missions && unlocked && Ui.Tap(x, y, cw, ch, "lvl" + L)) { selLevel = L; page = Page.Brief; }
            }
        }

        void DrawBrief()
        {
            float W = Ui.W, H = Ui.H;
            Ui.FillPx(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, 0.55f));
            float w = 560, h = 360, x = W * 0.5f - w * 0.5f, y = H * 0.5f - h * 0.5f;
            Ui.Fill(x, y, w, h, new Color(0.05f, 0.06f, 0.06f, 0.95f));
            Ui.Frame(x, y, w, h, new Color(0.8f, 0.82f, 0.88f, 0.8f), 2f);
            Ui.Text(x, y + 30, w, 24, Ui.Sp("MISSION " + selLevel, 3), 14, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter, Ui.F.Medium);
            Ui.Text(x, y + 66, w, 34, Ui.Sp(Prog.Levels[selLevel - 1].name, 2), 22, Color.white, TextAnchor.MiddleCenter, Ui.F.Black);
            Ui.Text(x + 36, y + 106, w - 72, 80, Prog.Levels[selLevel - 1].text, 15, new Color(1, 1, 1, 0.88f), TextAnchor.UpperCenter, Ui.F.Medium, false, true);
            string lo = Prog.Gun.name + "      " + Prog.Can.name + "      " + Prog.Mis.name;
            float lw = Ui.TextWidth(lo, 12);
            float lx = x + w * 0.5f - lw * 0.5f;
            Ui.Text(lx, y + 190, lw, 20, lo, 12, new Color(1, 1, 1, 0.85f));
            float o = 0;
            foreach (var n in new[] { Prog.Gun.name, Prog.Can.name, Prog.Mis.name })
            {
                Ui.Icon("diamond", lx + o - 12, y + 200, 10, Color.white);
                o += Ui.TextWidth(n + "      ", 12);
            }
            if (Ui.Button(x + w * 0.5f - 60, y + 222, 120, 48, "BEGIN", 17, Color.white)) { G.StartMission(selLevel); fade = 1f; }
            if (Ui.Button(x + w * 0.5f - 182, y + 282, 240, 48, "CHANGE LOADOUT", 16, new Color(0.85f, 0.85f, 0.85f))) Go(Page.Hangar);
            if (Ui.Button(x + w * 0.5f + 70, y + 282, 112, 48, "BACK", 16, new Color(0.85f, 0.85f, 0.85f))) page = Page.Missions;
        }

        // ---------------------------------------------------------------- hangar
        void DrawHangar()
        {
            if (Header("HANGAR")) Go(Page.Home);
            string[] tabs = { "gun", "can", "mis" }; string[] tabN = { "MAIN GUN", "CANNON", "MISSILES" };
            for (int i = 0; i < 3; i++)
            {
                float x = 50 + i * 230, y = 108;
                bool on = hangarTab == tabs[i];
                Ui.Fill(x, y, 220, 48, on ? Ui.Amber : new Color(0.05f, 0.06f, 0.06f, 0.6f));
                if (!on) Ui.Frame(x, y, 220, 48, new Color(1, 1, 1, 0.45f), 2f);
                Ui.Text(x, y, 220, 48, Ui.Sp(tabN[i], 3), 16, on ? new Color(0.1f, 0.08f, 0.05f) : new Color(1, 1, 1, 0.8f), TextAnchor.MiddleCenter, Ui.F.Black, !on);
                if (Ui.Tap(x, y, 220, 48, "tab" + i)) hangarTab = tabs[i];
            }
            var list = Prog.Slot(hangarTab);
            string[] statN = hangarTab == "gun" ? Prog.GunStats : hangarTab == "can" ? Prog.CanStats : Prog.MisStats;
            string icon = hangarTab;
            float cw = Mathf.Min(980, Ui.W - 100);
            for (int i = 0; i < list.Length; i++)
            {
                var w = list[i];
                float x = 50, y = 175 + i * 135, h = 122;
                bool eq = Prog.Equipped(hangarTab) == w.id, own = Prog.Owns(w);
                Ui.Fill(x, y, cw, h, new Color(0.06f, 0.07f, 0.07f, 0.82f));
                Ui.Frame(x, y, cw, h, eq ? Ui.Amber : new Color(1, 1, 1, 0.3f), 2f);
                if (eq) Ui.Fill(x, y, 5, h, Ui.Amber);
                Ui.RingC(x + 64, y + h / 2, 42, new Color(1, 1, 1, own ? 0.6f : 0.35f), true);
                Ui.Icon(icon, x + 64, y + h / 2, 50, new Color(1, 1, 1, own ? 1f : 0.55f));
                Ui.Text(x + 126, y + 14, 500, 30, Ui.Sp(w.name, 1), 20, Color.white, TextAnchor.MiddleLeft, Ui.F.Black);
                Ui.Text(x + 126, y + 42, cw - 330, 20, w.desc, 13, new Color(1, 1, 1, 0.72f), TextAnchor.MiddleLeft, Ui.F.Medium);
                float colW = (cw - 330) / 2f;
                for (int s = 0; s < statN.Length; s++)
                {
                    float sx = x + 126 + (s % 2) * colW, sy = y + 70 + (s / 2) * 20;
                    Ui.Text(sx, sy - 7, 100, 16, Ui.Sp(statN[s]), 11, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleLeft, Ui.F.Medium);
                    StatBar(sx + 100, sy - 1, colW - 115, w.st[s]);
                }
                float bx = x + cw - 168, by = y + h / 2 - 20;
                if (eq)
                {
                    Ui.Frame(bx, by, 148, 40, Ui.Green, 2f);
                    Ui.Text(bx, by, 148, 40, Ui.Sp("EQUIPPED", 2), 13, Ui.Green, TextAnchor.MiddleCenter, Ui.F.Black);
                }
                else if (own)
                {
                    if (Ui.Button(bx, by, 148, 40, "EQUIP", 13, Color.white)) { Prog.Equip(w); Sfx.I.Play("reload", 0.5f); }
                }
                else
                {
                    bool can = Prog.D.credits >= w.cost;
                    Color gc = new Color(Ui.Gold.r, Ui.Gold.g, Ui.Gold.b, can ? 1f : 0.45f);
                    bool hov = Ui.Hovered(bx, by, 148, 40);
                    Ui.Fill(bx, by, 148, 40, new Color(0.05f, 0.06f, 0.06f, hov && can ? 0.9f : 0.5f));
                    Ui.Frame(bx, by, 148, 40, gc, 2f);
                    Ui.Text(bx + 20, by, 50, 40, Ui.Sp("BUY", 2), 13, gc, TextAnchor.MiddleLeft, Ui.F.Black);
                    Ui.Icon("diamond", bx + 74, by + 20, 11, gc);
                    Ui.Text(bx + 82, by, 60, 40, N0(w.cost), 13, gc, TextAnchor.MiddleLeft, Ui.F.Black);
                    if (Ui.Tap(bx, by, 148, 40, "buy" + w.id))
                    {
                        if (Prog.Buy(w)) { Sfx.I.Play("victory", 0.35f, 1.4f); Message("PURCHASED", Ui.Gold, 1f); }
                        else Sfx.I.Play("hurt", 0.3f, 1.5f);
                    }
                }
            }
        }

        // ---------------------------------------------------------------- upgrades
        void DrawUpgrades()
        {
            if (Header("UPGRADES")) Go(Page.Home);
            float W = Ui.W;
            bool two = W >= 1240;
            int n = Prog.Upgrades.Length;
            float cw = two ? (W - 116) / 2f : Mathf.Min(980, W - 100);
            float rowH = two ? 112 : 78, gap = two ? 14 : 8;
            for (int i = 0; i < n; i++)
            {
                var u = Prog.Upgrades[i];
                int col = two ? i % 2 : 0, row = two ? i / 2 : i;
                float x = 50 + col * (cw + 16), y = 106 + row * (rowH + gap);
                int lv = Prog.UpLv(u.id);
                Ui.Fill(x, y, cw, rowH, new Color(0.06f, 0.07f, 0.07f, 0.82f));
                Ui.Frame(x, y, cw, rowH, new Color(1, 1, 1, 0.3f), 2f);
                float ib = two ? 54 : 46;
                Ui.Frame(x + 20, y + rowH / 2 - ib / 2, ib, ib, new Color(1, 1, 1, 0.6f), 2f);
                Ui.Icon(u.icon, x + 20 + ib / 2, y + rowH / 2, ib * 0.72f, Color.white);
                float tx = x + 40 + ib;
                Ui.Text(tx, y + (two ? 16 : 6), 400, 28, Ui.Sp(u.name, 1), two ? 19 : 17, Color.white, TextAnchor.MiddleLeft, Ui.F.Black);
                Ui.Text(tx, y + (two ? 44 : 32), cw - 300, 20, u.desc, 13, new Color(1, 1, 1, 0.72f), TextAnchor.MiddleLeft, Ui.F.Medium);
                for (int s = 0; s < Prog.UpMax; s++) Ui.Fill(tx + s * 36, y + (two ? 74 : 56), 31, 6, s < lv ? Ui.Amber : new Color(1, 1, 1, 0.15f));
                Ui.Text(tx + 190, y + (two ? 68 : 50), 80, 18, Ui.Sp("LV " + lv + "/" + Prog.UpMax), 11, new Color(1, 1, 1, 0.7f));
                float bx = x + cw - 128, by = y + rowH / 2 - 20;
                if (lv >= Prog.UpMax)
                {
                    Ui.Frame(bx, by, 108, 40, Ui.Green, 2f);
                    Ui.Text(bx, by, 108, 40, Ui.Sp("MAX", 2), 13, Ui.Green, TextAnchor.MiddleCenter, Ui.F.Black);
                }
                else
                {
                    int cost = Prog.UpCost(u);
                    bool can = Prog.D.credits >= cost;
                    Color gc = new Color(Ui.Gold.r, Ui.Gold.g, Ui.Gold.b, can ? 1f : 0.45f);
                    Ui.Fill(bx, by, 108, 40, new Color(0.05f, 0.06f, 0.06f, Ui.Hovered(bx, by, 108, 40) && can ? 0.9f : 0.5f));
                    Ui.Frame(bx, by, 108, 40, gc, 2f);
                    Ui.Icon("tri", bx + 20, by + 20, 11, gc);
                    Ui.Icon("diamond", bx + 38, by + 20, 11, gc);
                    Ui.Text(bx + 47, by, 60, 40, N0(cost), 13, gc, TextAnchor.MiddleLeft, Ui.F.Black);
                    if (Ui.Tap(bx, by, 108, 40, "up" + u.id))
                    {
                        if (Prog.BuyUpgrade(u)) Sfx.I.Play("heal", 0.5f, 1.3f);
                        else Sfx.I.Play("hurt", 0.3f, 1.5f);
                    }
                }
            }
        }

        // ---------------------------------------------------------------- settings
        void DrawSettings(bool overlay)
        {
            if (Header("SETTINGS")) { if (overlay) settingsOpen = false; else Go(settingsBack); }
            float x = 50, w = Mathf.Min(980, Ui.W - 100);
            float y = 110;
            Row(ref y, x, w, "MASTER VOLUME", Mathf.RoundToInt(Prog.D.master * 100) + "%", () => { Prog.D.master = Mathf.Clamp01(Prog.D.master - 0.1f); }, () => { Prog.D.master = Mathf.Clamp01(Prog.D.master + 0.1f); }, Prog.D.master);
            Row(ref y, x, w, "MUSIC VOLUME", Mathf.RoundToInt(Prog.D.music * 100) + "%", () => { Prog.D.music = Mathf.Clamp01(Prog.D.music - 0.1f); }, () => { Prog.D.music = Mathf.Clamp01(Prog.D.music + 0.1f); }, Prog.D.music);
            Toggle(ref y, x, w, "SCREEN SHAKE", Prog.D.shake ? "ON" : "OFF", () => Prog.D.shake = !Prog.D.shake);
            Toggle(ref y, x, w, "FLIGHT MODE", G.ship.mode == FlyMode.Run ? "ATTACK RUNS" : "ORBIT", () => G.ToggleFly());
            Toggle(ref y, x, w, "VIEW", G.ship.thermal ? "THERMAL" : "COLOR", () => G.SetThermal(!G.ship.thermal));
            // controls help
            Ui.Fill(x, y, w, 96, new Color(0.06f, 0.07f, 0.07f, 0.82f));
            Ui.Frame(x, y, w, 96, new Color(1, 1, 1, 0.3f), 2f);
            Ui.Text(x + 24, y + 10, 300, 24, Ui.Sp("CONTROLS", 2), 15, Color.white, TextAnchor.MiddleLeft, Ui.F.Black);
            Ui.Text(x + 24, y + 38, w - 48, 50, "Phone: drag anywhere to aim, hold FIRE, tap weapons and abilities.\nPC: mouse aims, hold left button to fire. 1/2/3 weapons, H/G/V abilities, Z zoom, T thermal, B flight, R reload, Esc pause.", 12, new Color(1, 1, 1, 0.75f), TextAnchor.UpperLeft, Ui.F.Medium, false, true);
            y += 108;
            if (!overlay)
            {
                if (!confirmReset) { if (Ui.Button(x, y, 260, 44, "RESET PROGRESS", 14, Ui.Red)) confirmReset = true; }
                else
                {
                    Ui.Text(x, y, 330, 44, "Erase credits, weapons, upgrades and stars?", 13, Ui.Red, TextAnchor.MiddleLeft, Ui.F.Medium);
                    if (Ui.Button(x + 340, y, 120, 44, "ERASE", 14, Ui.Red, true)) { Prog.D = new SaveData(); Prog.Save(); Prog.ApplyLoadout(); confirmReset = false; Message("PROGRESS RESET", Ui.Red, 1f); }
                    if (Ui.Button(x + 472, y, 120, 44, "CANCEL", 14)) confirmReset = false;
                }
            }
        }

        void Row(ref float y, float x, float w, string label, string value, System.Action minus, System.Action plus, float frac)
        {
            Ui.Fill(x, y, w, 62, new Color(0.06f, 0.07f, 0.07f, 0.82f));
            Ui.Frame(x, y, w, 62, new Color(1, 1, 1, 0.3f), 2f);
            Ui.Text(x + 24, y, 300, 62, Ui.Sp(label, 2), 15, Color.white, TextAnchor.MiddleLeft, Ui.F.Black);
            float bx = x + w - 380;
            if (Ui.Button(bx, y + 11, 44, 40, "-", 20)) { minus(); Prog.Save(); Sfx.I.ApplySettings(); }
            Ui.Fill(bx + 60, y + 28, 200, 6, new Color(1, 1, 1, 0.15f));
            Ui.Fill(bx + 60, y + 28, 200 * frac, 6, Ui.Amber);
            if (Ui.Button(bx + 276, y + 11, 44, 40, "+", 20)) { plus(); Prog.Save(); Sfx.I.ApplySettings(); }
            Ui.Text(bx + 326, y, 50, 62, value, 13, Color.white, TextAnchor.MiddleRight, Ui.F.Black);
            y += 72;
        }

        void Toggle(ref float y, float x, float w, string label, string value, System.Action act)
        {
            Ui.Fill(x, y, w, 62, new Color(0.06f, 0.07f, 0.07f, 0.82f));
            Ui.Frame(x, y, w, 62, new Color(1, 1, 1, 0.3f), 2f);
            Ui.Text(x + 24, y, 300, 62, Ui.Sp(label, 2), 15, Color.white, TextAnchor.MiddleLeft, Ui.F.Black);
            if (Ui.Button(x + w - 244, y + 11, 220, 40, value, 14, Ui.Amber)) { act(); Prog.Save(); }
            y += 72;
        }

        // ---------------------------------------------------------------- pause
        bool settingsOpen;
        void DrawPause()
        {
            if (settingsOpen) { DrawSettings(true); return; }
            float W = Ui.W, H = Ui.H;
            Ui.FillPx(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, 0.6f));
            Ui.Text(0, H * 0.22f, W, 70, Ui.Sp("PAUSED", 4), 48, Color.white, TextAnchor.MiddleCenter, Ui.F.Black);
            float bx = W * 0.5f - 160, by = H * 0.4f;
            if (Ui.Button(bx, by, 320, 56, "RESUME", 18, Ui.Amber, true)) G.SetPaused(false);
            if (Ui.Button(bx, by + 70, 320, 50, "RESTART MISSION", 15)) { G.StartMission(G.level); fade = 1f; }
            if (Ui.Button(bx, by + 132, 320, 50, "SETTINGS", 15)) settingsOpen = true;
            if (Ui.Button(bx, by + 194, 320, 50, "QUIT TO MENU", 15, Ui.Red)) { G.ToMenu(); page = Page.Home; fade = 1f; }
        }

        // ---------------------------------------------------------------- end of mission
        void DrawEnd()
        {
            float W = Ui.W, H = Ui.H;
            Ui.FillPx(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, 0.65f));
            float w = 620, h = 560, x = W * 0.5f - w * 0.5f, y = H * 0.5f - h * 0.5f;
            Ui.Fill(x, y, w, h, new Color(0.05f, 0.06f, 0.06f, 0.95f));
            Ui.Frame(x, y, w, h, G.won ? new Color(0.5f, 1f, 0.55f, 0.8f) : new Color(1f, 0.4f, 0.35f, 0.8f), 2f);
            Ui.Text(x, y + 24, w, 50, Ui.Sp(G.won ? "MISSION COMPLETE" : "MISSION FAILED", 3), 32, G.won ? new Color(0.55f, 1f, 0.6f) : Ui.Red, TextAnchor.MiddleCenter, Ui.F.Black);
            Ui.Text(x, y + 72, w, 24, G.won ? "The refuge is clear. The medic is safe." : "The medic was lost.", 15, new Color(1, 1, 1, 0.85f), TextAnchor.MiddleCenter, Ui.F.Medium);
            for (int s = 0; s < 3; s++) Ui.Icon("star", W * 0.5f + (s - 1) * 52, y + 128, 44, s < G.endStars ? Ui.Gold : new Color(1, 1, 1, 0.2f));
            string rw = "+" + N0(G.endReward) + " CREDITS";
            float rwW = Ui.TextWidth(rw, 18, Ui.F.Black);
            Ui.Icon("diamond", W * 0.5f - rwW * 0.5f - 14, y + 178, 16, Ui.Gold);
            Ui.Text(W * 0.5f - rwW * 0.5f, y + 165, rwW + 4, 26, rw, 18, Ui.Gold, TextAnchor.MiddleLeft, Ui.F.Black);

            var st = G.stats;
            int acc = st.shots > 0 ? Mathf.RoundToInt(Mathf.Min(st.hits, st.shots) / (float)st.shots * 100f) : 0;
            float hp = G.Vip != null ? G.Vip.hp / G.Vip.maxHp * 100f : 0;
            int mm = Mathf.FloorToInt(st.time / 60f), ss = Mathf.FloorToInt(st.time % 60f);
            string[,] rows =
            {
                { "Score", N0(G.score) }, { "Best score", N0(Prog.D.best) }, { "Best combo", "x" + G.bestCombo },
                { "Hostiles down", G.kills + "/" + G.total }, { "Medic health", Mathf.RoundToInt(hp) + "%" }, { "Squad alive", Mathf.Max(0, G.FriendsAlive() - (G.Vip != null && !G.Vip.dead ? 1 : 0)) + "/" + Mathf.Max(0, G.friends.Count - 1) },
                { "Accuracy", acc + "%" }, { "Missiles fired", st.missiles.ToString() }, { "Time", mm + ":" + ss.ToString("00") },
            };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                float rx = x + 60 + (i % 2) * 260, ry = y + 212 + (i / 2) * 30;
                Ui.Text(rx, ry, 150, 26, rows[i, 0], 14, new Color(1, 1, 1, 0.65f), TextAnchor.MiddleLeft, Ui.F.Medium);
                Ui.Text(rx + 120, ry, 110, 26, rows[i, 1], 14, Color.white, TextAnchor.MiddleRight, Ui.F.Black);
            }
            float by = y + h - 128;
            bool next = G.won && G.level < Prog.Levels.Length;
            if (next)
            {
                if (Ui.Button(x + w * 0.5f - 150, by, 300, 52, "NEXT MISSION", 17, Ui.Amber, true)) { G.StartMission(G.level + 1); fade = 1f; }
            }
            else if (Ui.Button(x + w * 0.5f - 150, by, 300, 52, "RETRY", 17, Ui.Amber, true)) { G.StartMission(G.level); fade = 1f; }
            float b2 = by + 64;
            if (next && Ui.Button(x + 60, b2, 150, 46, "RETRY", 14)) { G.StartMission(G.level); fade = 1f; }
            if (Ui.Button(x + (next ? 230 : 120), b2, 160, 46, "UPGRADES", 14)) { G.ToMenu(); Go(Page.Upgrades); }
            if (Ui.Button(x + (next ? 410 : 320), b2, 150, 46, "MENU", 14)) { G.ToMenu(); Go(Page.Home); }
        }
    }
}
