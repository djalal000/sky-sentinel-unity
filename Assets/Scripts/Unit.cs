using UnityEngine;
using UnityEngine.Rendering;

namespace SkySentinel
{
    public enum Team { Friend, Enemy }

    /// <summary>
    /// A soldier: articulated box rig (hips, spine, head, arms with elbows, legs with knees, rifle)
    /// animated in code, plus simple AI. Friends defend the compound; enemies advance, take cover and shoot.
    /// </summary>
    public class Unit : MonoBehaviour
    {
        public Team team;
        public float hp = 100, maxHp = 100;
        public bool dead, vip, rpg;
        public bool mounted, riding, noCount;   // vehicle gunner / motorcycle rider / not counted as a hostile
        public float deadT;
        public string label;

        // rig
        Transform hips, spine, head, thighL, thighR, kneeL, kneeR, shL, shR, elL, elR;
        Renderer[] rends;
        Color[] baseCols;
        float phase, aimBlend, crouchBlend, hitFlash, recoil;
        public const float Scale = 1.7f; // exaggerated so people read well from the gunship altitude
        GameObject blob;

        // ai
        Vector3 dest;
        bool moving;
        public bool inCover;
        float fireT, panicT, healT;
        Unit target;
        float speed;

        static readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();

        public static Unit Create(Team team, Vector3 pos, bool vip = false, bool rpg = false)
        {
            var go = new GameObject(team == Team.Friend ? (vip ? "VIP_Medic" : "Friend") : "Enemy");
            go.transform.position = pos;
            var u = go.AddComponent<Unit>();
            u.team = team; u.vip = vip; u.rpg = rpg;
            u.maxHp = u.hp = vip ? 160 : (team == Team.Friend ? 110 : (rpg ? 90 : 80));
            u.speed = Random.Range(3.0f, 4.2f);
            u.BuildRig();
            u.blob = Mats.AddBlob(go.transform, 1.6f, 1.6f);
            u.fireT = Random.Range(1f, 3f);
            return u;
        }

        // ---------- rig ----------
        Transform Joint(Transform parent, Vector3 p)
        {
            var t = new GameObject("j").transform;
            t.SetParent(parent, false);
            t.localPosition = p;
            return t;
        }

        Renderer Part(Transform parent, Vector3 center, Vector3 size, Color col)
        {
            var g = new GameObject("p");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = center;
            g.transform.localScale = size;
            g.AddComponent<MeshFilter>().sharedMesh = MeshBuilder.UnitCube;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = Mats.Lit;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        void BuildRig()
        {
            Color uni, pants, helm, skin = new Color(0.78f, 0.58f, 0.42f);
            if (team == Team.Friend)
            {
                uni = vip ? new Color(0.92f, 0.92f, 0.92f) : new Color(0.45f, 0.5f, 0.32f);
                pants = vip ? new Color(0.85f, 0.85f, 0.85f) : new Color(0.40f, 0.44f, 0.30f);
                helm = vip ? new Color(0.9f, 0.15f, 0.12f) : new Color(0.36f, 0.4f, 0.26f);
            }
            else
            {
                uni = rpg ? new Color(0.25f, 0.25f, 0.28f) : new Color(0.62f, 0.52f, 0.38f);
                pants = new Color(0.32f, 0.3f, 0.28f);
                helm = rpg ? new Color(0.15f, 0.15f, 0.15f) : new Color(0.75f, 0.68f, 0.55f); // headscarf
            }
            var root = Joint(transform, Vector3.zero);
            root.localScale = Vector3.one * Scale;
            hips = Joint(root, new Vector3(0, 0.95f, 0));
            spine = Joint(hips, Vector3.zero);
            var cols = new System.Collections.Generic.List<Color>();
            var rs = new System.Collections.Generic.List<Renderer>();
            void P(Transform par, Vector3 c, Vector3 s, Color col) { rs.Add(Part(par, c, s, col)); cols.Add(col); }

            P(spine, new Vector3(0, 0.3f, 0), new Vector3(0.44f, 0.6f, 0.26f), uni);
            if (team == Team.Friend && !vip) P(spine, new Vector3(0, 0.32f, -0.17f), new Vector3(0.34f, 0.4f, 0.14f), new Color(0.3f, 0.33f, 0.22f)); // pack
            if (vip) { P(spine, new Vector3(0, 0.4f, 0.135f), new Vector3(0.2f, 0.07f, 0.01f), Color.red); P(spine, new Vector3(0, 0.4f, 0.135f), new Vector3(0.07f, 0.2f, 0.01f), Color.red); }
            head = Joint(spine, new Vector3(0, 0.62f, 0));
            P(head, new Vector3(0, 0.13f, 0), new Vector3(0.22f, 0.25f, 0.22f), skin);
            P(head, new Vector3(0, 0.26f, 0), new Vector3(0.28f, 0.12f, 0.28f), helm);

            thighL = Joint(hips, new Vector3(-0.12f, 0, 0)); thighR = Joint(hips, new Vector3(0.12f, 0, 0));
            P(thighL, new Vector3(0, -0.22f, 0), new Vector3(0.17f, 0.46f, 0.18f), pants);
            P(thighR, new Vector3(0, -0.22f, 0), new Vector3(0.17f, 0.46f, 0.18f), pants);
            kneeL = Joint(thighL, new Vector3(0, -0.45f, 0)); kneeR = Joint(thighR, new Vector3(0, -0.45f, 0));
            P(kneeL, new Vector3(0, -0.22f, 0), new Vector3(0.15f, 0.45f, 0.16f), pants);
            P(kneeR, new Vector3(0, -0.22f, 0), new Vector3(0.15f, 0.45f, 0.16f), pants);
            P(kneeL, new Vector3(0, -0.46f, 0.05f), new Vector3(0.16f, 0.08f, 0.26f), new Color(0.2f, 0.17f, 0.14f));
            P(kneeR, new Vector3(0, -0.46f, 0.05f), new Vector3(0.16f, 0.08f, 0.26f), new Color(0.2f, 0.17f, 0.14f));

            shL = Joint(spine, new Vector3(-0.29f, 0.55f, 0)); shR = Joint(spine, new Vector3(0.29f, 0.55f, 0));
            P(shL, new Vector3(0, -0.15f, 0), new Vector3(0.13f, 0.32f, 0.13f), uni);
            P(shR, new Vector3(0, -0.15f, 0), new Vector3(0.13f, 0.32f, 0.13f), uni);
            elL = Joint(shL, new Vector3(0, -0.3f, 0)); elR = Joint(shR, new Vector3(0, -0.3f, 0));
            P(elL, new Vector3(0, -0.14f, 0), new Vector3(0.11f, 0.3f, 0.11f), skin);
            P(elR, new Vector3(0, -0.14f, 0), new Vector3(0.11f, 0.3f, 0.11f), skin);
            // weapon held in the right hand
            if (!vip)
            {
                if (rpg) P(elR, new Vector3(0.05f, -0.3f, 0.1f), new Vector3(0.12f, 0.12f, 1.1f), new Color(0.3f, 0.35f, 0.25f));
                else P(elR, new Vector3(0.0f, -0.3f, 0.25f), new Vector3(0.06f, 0.09f, 0.75f), new Color(0.12f, 0.12f, 0.12f));
            }
            else P(elR, new Vector3(0.0f, -0.32f, 0.05f), new Vector3(0.22f, 0.18f, 0.12f), new Color(0.9f, 0.9f, 0.9f)); // med bag

            rends = rs.ToArray();
            baseCols = cols.ToArray();
            ApplyColors(0f);
        }

        void ApplyColors(float flash)
        {
            for (int i = 0; i < rends.Length; i++)
            {
                Color c = Color.Lerp(baseCols[i], Color.white, flash);
                if (dead) c *= 0.6f;
                mpb.Clear();
                mpb.SetColor(Mats.ColorId, c);
                mpb.SetFloat(Mats.HeatId, dead ? Mathf.Lerp(1f, 0.25f, Mathf.Clamp01(deadT / 25f)) : 1f);
                rends[i].SetPropertyBlock(mpb);
            }
        }

        static Quaternion X(float deg) => Quaternion.Euler(deg, 0, 0);

        void Animate(float dt)
        {
            if (blob) blob.SetActive(!mounted && !riding && !dead);
            float targetAim = (!moving && target != null && !dead && !riding) ? 1f : 0f;
            aimBlend = Mathf.MoveTowards(aimBlend, targetAim, dt * 4f);
            crouchBlend = Mathf.MoveTowards(crouchBlend, (inCover && !moving) ? 1f : 0f, dt * 3f);
            recoil = Mathf.MoveTowards(recoil, 0, dt * 6f);

            if (dead)
            {
                deadT += dt;
                float k = Mathf.Clamp01(deadT * 2.5f);
                transform.GetChild(0).localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(-88f, 0, 0), k * k);
                transform.GetChild(0).localPosition = new Vector3(0, 0.25f * k, 0);
                thighL.localRotation = Quaternion.Slerp(thighL.localRotation, X(-10), dt * 4);
                thighR.localRotation = Quaternion.Slerp(thighR.localRotation, X(8), dt * 4);
                shL.localRotation = Quaternion.Slerp(shL.localRotation, Quaternion.Euler(-160, 0, -30), dt * 4);
                shR.localRotation = Quaternion.Slerp(shR.localRotation, Quaternion.Euler(-150, 0, 30), dt * 4);
                if (deadT < 30f && Mathf.Repeat(deadT, 1f) < dt) ApplyColors(0);
                return;
            }

            if (riding)
            {
                hips.localPosition = new Vector3(0, 0.95f, 0);
                spine.localRotation = X(25f);
                thighL.localRotation = X(-80f); thighR.localRotation = X(-80f);
                kneeL.localRotation = X(80f); kneeR.localRotation = X(80f);
                shL.localRotation = X(-70f); shR.localRotation = X(-70f);
                elL.localRotation = X(-10f); elR.localRotation = X(-10f);
                return;
            }
            float run = moving ? 1f : 0f;
            phase += dt * (moving ? speed * 2.6f : 0f);
            float s = Mathf.Sin(phase);
            float hipsY = 0.95f - crouchBlend * 0.38f + (moving ? Mathf.Abs(Mathf.Cos(phase)) * 0.05f : 0f);
            hips.localPosition = new Vector3(0, hipsY, 0);
            spine.localRotation = X(moving ? 12f : crouchBlend * 18f - recoil * 6f);

            float legA = 38f * run;
            thighL.localRotation = X(-s * legA - crouchBlend * 70f);
            thighR.localRotation = X(s * legA - crouchBlend * 40f);
            kneeL.localRotation = X(Mathf.Max(0, s) * 55f * run + crouchBlend * 100f);
            kneeR.localRotation = X(Mathf.Max(0, -s) * 55f * run + crouchBlend * 75f);

            // arms: swing while running, rifle up when aiming
            Quaternion swingL = X(s * 35f * run), swingR = X(-s * 35f * run);
            Quaternion aimL = Quaternion.Euler(-80f, 25f, 0f), aimR = Quaternion.Euler(-85f - recoil * 10f, -10f, 0f);
            if (rpg) { aimR = Quaternion.Euler(-180f, 0, 10f); aimL = Quaternion.Euler(-100f, 20f, 0); }
            if (vip) { aimL = Quaternion.Euler(-60f, 10, 0); aimR = Quaternion.Euler(-40f, 0, 0); }
            shL.localRotation = Quaternion.Slerp(swingL, aimL, aimBlend);
            shR.localRotation = Quaternion.Slerp(swingR, aimR, aimBlend);
            elL.localRotation = X(Mathf.Lerp(-20f * run, -40f, aimBlend));
            elR.localRotation = X(Mathf.Lerp(-20f * run, -10f, aimBlend));

            if (hitFlash > 0) { hitFlash -= dt * 4f; ApplyColors(Mathf.Max(0, hitFlash)); }
        }

        // ---------- behaviour ----------
        public void SetDestination(Vector3 d) { dest = d; moving = true; inCover = false; }

        public void Damage(float d, Vector3 from, bool explosive)
        {
            if (dead) return;
            if (team == Team.Friend) d *= Prog.Armor;
            hp -= d;
            hitFlash = 1f;
            Vector3 dir = transform.position - from; dir.y = 0; dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Random.insideUnitSphere;
            Fx.I.Blood(transform.position, dir, hp <= 0 || explosive);
            if (team == Team.Enemy && hp > 0 && panicT <= 0f && !mounted && !riding) Panic(from);
            if (hp <= 0) Die(dir, explosive);
            else Game.I.OnUnitHurt(this);
        }

        void Die(Vector3 dir, bool explosive)
        {
            dead = true; moving = false; hp = 0;
            if (mounted || riding)
            {
                // thrown off the vehicle
                Vector3 wp = transform.position; wp.y = 0;
                transform.SetParent(null, true);
                transform.position = wp + dir * Random.Range(1.5f, 3f);
                mounted = riding = false;
            }
            transform.rotation = Quaternion.LookRotation(-dir); // fall away from the blast
            if (explosive) transform.position += dir * Random.Range(1f, 3f);
            ApplyColors(0);
            Game.I.OnUnitDied(this);
        }

        public void Dismount(Vector3 attackSpot)
        {
            if (dead) return;
            Vector3 wp = transform.position; wp.y = 0;
            transform.SetParent(null, true);
            transform.position = wp + transform.right * 1.2f;
            Vector3 f = transform.forward; f.y = 0;
            transform.rotation = Quaternion.LookRotation(f.sqrMagnitude > 0.01f ? f : Vector3.forward);
            mounted = riding = false;
            SetDestination(attackSpot);
        }

        public void Panic(Vector3 from)
        {
            if (dead || team != Team.Enemy || mounted || riding) return;
            panicT = Random.Range(2f, 3.5f);
            Vector3 away = transform.position - from; away.y = 0;
            if (away.sqrMagnitude < 0.1f) away = Random.insideUnitSphere;
            away.y = 0;
            Vector3 side = Vector3.Cross(Vector3.up, away.normalized) * (Random.value < 0.5f ? 1 : -1);
            SetDestination(transform.position + (away.normalized * 0.5f + side).normalized * Random.Range(8f, 14f));
        }

        Unit FindTarget(float range)
        {
            Unit best = null; float bd = range * range;
            var list = team == Team.Enemy ? Game.I.friends : Game.I.enemies;
            foreach (var u in list)
            {
                if (u == null || u.dead) continue;
                float d = (u.transform.position - transform.position).sqrMagnitude;
                if (team == Team.Enemy && u.vip) d *= 0.6f; // enemies want the medic
                if (d < bd) { bd = d; best = u; }
            }
            return best;
        }

        public void Tick(float dt)
        {
            Animate(dt);
            if (dead || riding) return;
            if (panicT > 0) panicT -= dt;

            if (moving)
            {
                Vector3 to = dest - transform.position; to.y = 0;
                float d = to.magnitude;
                if (d < 0.6f) { moving = false; inCover = true; if (panicT > 0) panicT = 0; }
                else
                {
                    Vector3 step = to / d * Mathf.Min(d, speed * (panicT > 0 ? 1.4f : 1f) * dt);
                    Vector3 np = transform.position + step;
                    if (!Game.I.world.InsideBuilding(np)) transform.position = np;
                    else { // slide around buildings
                        Vector3 side = Vector3.Cross(Vector3.up, to / d);
                        np = transform.position + side * speed * dt;
                        if (!Game.I.world.InsideBuilding(np)) transform.position = np; else moving = false;
                    }
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), dt * 8f);
                }
            }

            if (team == Team.Friend && vip)
            {
                healT -= dt;
                if (healT <= 0)
                {
                    healT = 1f;
                    foreach (var f in Game.I.friends)
                        if (f && !f.dead && f.hp < f.maxHp && (f.transform.position - transform.position).sqrMagnitude < 40 * 40)
                            f.hp = Mathf.Min(f.maxHp, f.hp + 2.5f);
                }
                return;
            }

            float range = team == Team.Friend ? 95f : mounted ? 110f : (rpg ? 75f : 70f);
            if (target == null || target.dead || Random.value < dt * 0.3f) target = FindTarget(range);
            if (target == null || moving || panicT > 0) return;
            Vector3 aim = target.transform.position - transform.position; aim.y = 0;
            if (aim.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(aim), dt * 6f);
            fireT -= dt;
            if (fireT <= 0f)
            {
                fireT = team == Team.Friend ? Random.Range(0.7f, 1.4f) : mounted ? Random.Range(0.5f, 0.9f) : (rpg ? Random.Range(5f, 8f) : Random.Range(1.4f, 2.8f));
                Shoot();
            }
        }

        void Shoot()
        {
            recoil = 1f;
            Vector3 muzzle = transform.position + Vector3.up * 1.35f * Scale + transform.forward * 0.9f;
            Vector3 tp = target.transform.position + Vector3.up * 1.0f;
            float dist = (tp - muzzle).magnitude;
            if (rpg)
            {
                Game.I.FireRocket(this, muzzle, target.transform.position);
                return;
            }
            float hitChance = team == Team.Friend ? 0.42f : Mathf.Lerp(0.30f, 0.08f, dist / 70f);
            if (mounted) hitChance = Mathf.Lerp(0.35f, 0.12f, dist / 110f);
            if (target.inCover) hitChance *= 0.6f;
            bool hit = Random.value < hitChance;
            Vector3 end = hit ? tp : tp + new Vector3(Random.Range(-2f, 2f), Random.Range(-0.8f, 0.5f), Random.Range(-2f, 2f));
            int burst = team == Team.Friend ? 3 : 2;
            for (int i = 0; i < burst; i++)
                Fx.I.Tracer(muzzle, end + Random.insideUnitSphere * 0.3f, 160f, team == Team.Friend ? new Color(0.6f, 1f, 0.5f) : new Color(1f, 0.55f, 0.35f));
            Fx.I.Muzzle(muzzle, 0.7f);
            Sfx.I.Play("enemy", team == Team.Friend ? 0.35f : 0.45f, team == Team.Friend ? 1.15f : 1f, Game.I.DistToView(muzzle));
            if (hit) target.Damage(team == Team.Friend ? Random.Range(28f, 45f) : mounted ? Random.Range(6f, 10f) : Random.Range(4f, 8f), transform.position, false);
            else Fx.I.Impact(new Vector3(end.x, 0.05f, end.z), false);
        }
    }
}
