using System.Collections.Generic;
using UnityEngine;

namespace SkySentinel
{
    /// <summary>Weapon definition (same catalog as the web version).</summary>
    public class WDef
    {
        public string id, name, desc, slot;
        public int cost;
        // gun
        public float rate, dmg, spread, reload, splash; public int mag;
        // cannon / missile
        public float r, pw, recharge; public int n = 1; public string kind = "std";
        public int[] st;
    }

    public class UDef { public string id, name, desc, icon; public int baseCost; }

    public class LevelDef { public string name, text; }

    public class WavePlan { public int men, bikes, apc, trucks, dirs; }

    [System.Serializable]
    public class SaveData
    {
        public int credits = 500;
        public int earned;
        public int best;
        public int unlocked = 1;
        public int[] stars = new int[8];
        public List<string> owned = new List<string> { "m61", "bofors", "hell" };
        public string eqGun = "m61", eqCan = "bofors", eqMis = "hell";
        public int[] up = new int[7];
        public float master = 0.8f, music = 0.8f;
        public bool shake = true, thermal = false, orbit = false, highFx = true;
    }

    /// <summary>Progression: credits, stars, owned/equipped weapons, upgrades, settings. Saved in PlayerPrefs.</summary>
    public static class Prog
    {
        public const int UpMax = 5;
        public static SaveData D = new SaveData();

        public static readonly LevelDef[] Levels =
        {
            new LevelDef { name = "REFUGE", text = "A survivor is holed up in the old depot. Hostile fighters are moving in on foot. Keep the survivor alive and clear every hostile from the refuge." },
            new LevelDef { name = "NIGHT WATCH", text = "They are coming back with more men. Watch every approach. Missiles recharge, so use them on groups." },
            new LevelDef { name = "CONVOY", text = "Armed trucks have been spotted on the roads. Hit them before they unload their troops." },
            new LevelDef { name = "CLOSE QUARTERS", text = "Large assault from several directions. Fighters will use the buildings for cover." },
            new LevelDef { name = "LAST STAND", text = "Everything they have left. Hold the refuge until the last hostile is down." },
            new LevelDef { name = "ENDLESS NIGHT", text = "Maximum threat. Heavy convoys and coordinated waves. Good luck, Sentinel." },
        };

        public static readonly WDef[] Guns =
        {
            new WDef { slot = "gun", id = "m61", name = "25mm Chaingun", desc = "Reliable rotary cannon. Balanced fire rate and accuracy.", cost = 0, rate = 0.08f, dmg = 1, mag = 80, spread = 0.0035f, reload = 1.6f, splash = 0, st = new[] { 3, 3, 3, 3 } },
            new WDef { slot = "gun", id = "gau", name = "GAU-17 Minigun", desc = "Shreds crowds with 3000 rounds per minute. Less accurate.", cost = 2500, rate = 0.04f, dmg = 1, mag = 220, spread = 0.0075f, reload = 2.4f, splash = 0, st = new[] { 3, 5, 5, 2 } },
            new WDef { slot = "gun", id = "bush", name = "30mm Bushmaster", desc = "Explosive rounds that kill everything near the impact.", cost = 5000, rate = 0.16f, dmg = 2, mag = 50, spread = 0.003f, reload = 1.8f, splash = 2.2f, st = new[] { 5, 2, 2, 4 } },
        };
        public static readonly WDef[] Cannons =
        {
            new WDef { slot = "can", id = "bofors", name = "40mm Bofors", desc = "Fast-cycling autocannon shells with a medium blast.", cost = 0, r = 7, pw = 8, reload = 2.4f, n = 1, st = new[] { 3, 3, 3 } },
            new WDef { slot = "can", id = "twin", name = "Twin 40mm", desc = "Two shells per shot, quicker reload, slightly smaller blast.", cost = 3500, r = 6, pw = 7, reload = 1.6f, n = 2, st = new[] { 3, 4, 4 } },
            new WDef { slot = "can", id = "how", name = "105mm Howitzer", desc = "The big gun. Huge blast that flattens armor. Slow reload.", cost = 6000, r = 11.5f, pw = 18, reload = 4.8f, n = 1, st = new[] { 5, 1, 5 } },
        };
        public static readonly WDef[] Missiles =
        {
            new WDef { slot = "mis", id = "hell", name = "AGM Hellfire", desc = "Precision missile with a heavy warhead.", cost = 0, r = 12, pw = 20, recharge = 9, kind = "std", st = new[] { 4, 3, 3 } },
            new WDef { slot = "mis", id = "clus", name = "Cluster Missile", desc = "Splits into 8 bomblets that carpet a wide area.", cost = 4500, r = 9, pw = 14, recharge = 11, kind = "cluster", st = new[] { 3, 3, 5 } },
            new WDef { slot = "mis", id = "thermo", name = "Thermobaric", desc = "Fuel-air warhead. Massive fireball and lingering fires.", cost = 8000, r = 19, pw = 30, recharge = 14, kind = "thermo", st = new[] { 5, 1, 5 } },
        };
        public static readonly string[] GunStats = { "Damage", "Fire rate", "Ammo", "Accuracy" };
        public static readonly string[] CanStats = { "Damage", "Reload", "Blast" };
        public static readonly string[] MisStats = { "Damage", "Recharge", "Blast" };

        public static readonly UDef[] Upgrades =
        {
            new UDef { id = "ammo", name = "Extended Belts", desc = "+15% gun ammo per level", icon = "ammo", baseCost = 400 },
            new UDef { id = "reload", name = "Fast Loaders", desc = "-10% gun reload time per level", icon = "reload", baseCost = 450 },
            new UDef { id = "cannon", name = "Autoloader", desc = "-8% cannon reload per level", icon = "can", baseCost = 600 },
            new UDef { id = "missile", name = "Missile Rack", desc = "-8% missile recharge. Level 5: +1 missile", icon = "mis", baseCost = 700 },
            new UDef { id = "blast", name = "Heavy Warheads", desc = "+6% blast radius for all explosives", icon = "blast", baseCost = 650 },
            new UDef { id = "armor", name = "Squad Armor", desc = "-8% damage taken by the medic and squad", icon = "armor", baseCost = 550 },
            new UDef { id = "support", name = "Support Network", desc = "-8% medkit, grenade and drone cooldowns", icon = "radio", baseCost = 500 },
        };

        // ---- derived loadout values (applyLoadout in the web version)
        public static WDef Gun, Can, Mis;
        public static int Mag; public static float Reload, CanReload, MisRecharge, Blast = 1, Armor = 1, Support = 1; public static int MisMax = 1;

        public static void Load()
        {
            try
            {
                string s = PlayerPrefs.GetString("ss_prog", "");
                if (!string.IsNullOrEmpty(s)) D = JsonUtility.FromJson<SaveData>(s) ?? new SaveData();
            }
            catch { D = new SaveData(); }
            if (D.stars == null || D.stars.Length < 8) D.stars = new int[8];
            if (D.up == null || D.up.Length < 7) D.up = new int[7];
            if (D.owned == null) D.owned = new List<string> { "m61", "bofors", "hell" };
            ApplyLoadout();
        }

        public static void Save()
        {
            PlayerPrefs.SetString("ss_prog", JsonUtility.ToJson(D));
            PlayerPrefs.Save();
        }

        public static int UpIndex(string id) { for (int i = 0; i < Upgrades.Length; i++) if (Upgrades[i].id == id) return i; return -1; }
        public static int UpLv(string id) { int i = UpIndex(id); return i < 0 ? 0 : D.up[i]; }
        public static int UpCost(UDef u) => Mathf.RoundToInt(u.baseCost * Mathf.Pow(1.75f, UpLv(u.id)) / 50f) * 50;

        public static WDef[] Slot(string slot) => slot == "gun" ? Guns : slot == "can" ? Cannons : Missiles;
        public static string Equipped(string slot) => slot == "gun" ? D.eqGun : slot == "can" ? D.eqCan : D.eqMis;
        public static void Equip(WDef w)
        {
            if (w.slot == "gun") D.eqGun = w.id; else if (w.slot == "can") D.eqCan = w.id; else D.eqMis = w.id;
            Save(); ApplyLoadout();
        }
        public static bool Owns(WDef w) => D.owned.Contains(w.id);
        public static bool Buy(WDef w)
        {
            if (Owns(w) || D.credits < w.cost) return false;
            D.credits -= w.cost; D.owned.Add(w.id); Equip(w); return true;
        }
        public static bool BuyUpgrade(UDef u)
        {
            int i = UpIndex(u.id);
            if (D.up[i] >= UpMax) return false;
            int c = UpCost(u);
            if (D.credits < c) return false;
            D.credits -= c; D.up[i]++; Save(); ApplyLoadout(); return true;
        }

        static WDef Find(WDef[] arr, string id) { foreach (var w in arr) if (w.id == id) return w; return arr[0]; }

        public static void ApplyLoadout()
        {
            Gun = Find(Guns, D.eqGun); Can = Find(Cannons, D.eqCan); Mis = Find(Missiles, D.eqMis);
            Mag = Mathf.RoundToInt(Gun.mag * (1 + 0.15f * UpLv("ammo")));
            Reload = Gun.reload * (1 - 0.1f * UpLv("reload"));
            CanReload = Can.reload * (1 - 0.08f * UpLv("cannon"));
            MisRecharge = Mis.recharge * (1 - 0.08f * UpLv("missile"));
            MisMax = 1 + (UpLv("missile") >= UpMax ? 1 : 0);
            Blast = 1 + 0.06f * UpLv("blast");
            Armor = 1 - 0.08f * UpLv("armor");
            Support = 1 - 0.08f * UpLv("support");
        }

        public static int TotalStars() { int s = 0; for (int i = 1; i <= Levels.Length; i++) s += D.stars[i]; return s; }

        /// <summary>Same wave formula as the web version (L = 1..6).</summary>
        public static List<WavePlan> Plan(int L)
        {
            var waves = new List<WavePlan>();
            int nW = Mathf.Min(2 + (L + 1) / 2, 5);
            for (int w = 0; w < nW; w++)
            {
                waves.Add(new WavePlan
                {
                    men = 6 + L + w * 2 + (L >= 4 ? 3 : 0),
                    bikes = L >= 2 ? Mathf.Min(4, (L + w) / 2) : (w == nW - 1 ? 1 : 0),
                    apc = L >= 2 && w == nW - 1 ? (L >= 5 ? 2 : 1) : 0,
                    trucks = L >= 3 ? Mathf.Min(3, (L + w - 1) / 3) : (L == 2 && w == nW - 1 ? 1 : 0),
                    dirs = Mathf.Min(3, 1 + (L + w) / 3),
                });
            }
            return waves;
        }
        public static int WaveCount(WavePlan w) => w.men + w.bikes + w.trucks * 5 + w.apc;

        public static int Reward(bool win, int stars, int level, int score)
        {
            int r = score / 10 + (win ? 250 + level * 150 + stars * 100 : 50);
            D.credits += r; D.earned += r;
            if (win)
            {
                D.stars[level] = Mathf.Max(D.stars[level], stars);
                D.unlocked = Mathf.Max(D.unlocked, Mathf.Min(Levels.Length, level + 1));
            }
            D.best = Mathf.Max(D.best, score);
            Save();
            return r;
        }
    }
}
