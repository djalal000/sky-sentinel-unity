using System.Collections.Generic;
using UnityEngine;

namespace SkySentinel
{
    /// <summary>
    /// Enemy vehicles: technical pickup (gunner + troops it unloads), Humvee with a turret gunner,
    /// and motorcycles whose rider jumps off near the refuge. They drive in along the roads.
    /// </summary>
    public class Vehicle : MonoBehaviour
    {
        float wob = -1f;
        float Wob => wob >= 0 ? wob : (wob = Random.value * 10f);

        public string kind;          // "truck", "apc", "bike"
        public float hp, maxHp;
        public bool dead, arrived;
        public int PendingTroops => troops;
        Vector3[] route; int wp;
        float speed, burnT, wheelSpin;
        Unit gunner, rider;
        int troops;
        Renderer body;
        Transform turret;
        Vector3 offRoad;
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();

        public static Vehicle Create(string kind, Vector3[] route, Vector3 jitter)
        {
            var go = new GameObject("Vehicle_" + kind);
            var v = go.AddComponent<Vehicle>();
            v.kind = kind;
            v.route = route;
            v.offRoad = jitter;
            go.transform.position = route[0] + jitter;
            Vector3 dir = (route[1] - route[0]).normalized;
            go.transform.rotation = Quaternion.LookRotation(dir);
            v.maxHp = v.hp = kind == "apc" ? 520f : kind == "truck" ? 260f : 70f;
            v.speed = kind == "bike" ? 17f : kind == "apc" ? 9f : 11f;
            go.AddComponent<MeshFilter>().sharedMesh = MeshFor(kind);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Mats.Lit;
            v.body = r;
            Mats.AddBlob(go.transform, kind == "bike" ? 1.4f : 3.4f, kind == "bike" ? 2.6f : 6.5f);

            if (kind == "truck" || kind == "apc")
            {
                v.turret = new GameObject("turret").transform;
                v.turret.SetParent(go.transform, false);
                v.turret.localPosition = kind == "truck" ? new Vector3(0, 1.25f, -1.2f) : new Vector3(0, 2.05f, -0.2f);
                v.gunner = Unit.Create(Team.Enemy, Vector3.zero, false, false);
                v.gunner.mounted = true;
                v.gunner.noCount = kind == "apc";
                v.gunner.transform.SetParent(v.turret, false);
                v.gunner.transform.localPosition = Vector3.zero;
                v.gunner.transform.localScale = Vector3.one * 0.62f; // the rig is exaggerated; keep it inside the vehicle
                Game.I.enemies.Add(v.gunner);
                v.troops = kind == "truck" ? 3 : 0;
            }
            else
            {
                v.rider = Unit.Create(Team.Enemy, Vector3.zero, false, false);
                v.rider.riding = true;
                v.rider.transform.SetParent(go.transform, false);
                v.rider.transform.localPosition = new Vector3(0, -0.05f, -0.1f);
                v.rider.transform.localScale = Vector3.one * 0.62f;
                Game.I.enemies.Add(v.rider);
            }
            return v;
        }

        static Mesh MeshFor(string kind)
        {
            if (meshes.TryGetValue(kind, out var m) && m) return m;
            var b = new MeshBuilder();
            Color32 tire = MeshBuilder.Col(new Color(0.1f, 0.1f, 0.1f), 0.3f);
            if (kind == "truck")
            {
                Color paint = new Color(0.86f, 0.84f, 0.78f);
                b.Box(new Vector3(0, 0.55f, 0.2f), new Vector3(2.0f, 0.6f, 5.2f), 0, MeshBuilder.Col(paint * 0.8f));            // chassis
                b.Box(new Vector3(0, 1.15f, 1.45f), new Vector3(1.9f, 1.05f, 1.9f), 0, MeshBuilder.Col(paint), true, MeshBuilder.Col(paint * 0.95f)); // cab
                b.Box(new Vector3(0, 1.45f, 2.42f), new Vector3(1.7f, 0.55f, 0.05f), 0, MeshBuilder.Col(new Color(0.2f, 0.25f, 0.3f))); // windshield
                b.Box(new Vector3(0, 1.15f, 2.35f), new Vector3(1.9f, 0.5f, 0.6f), 0, MeshBuilder.Col(paint * 0.9f, 0.7f)); // hood (warm engine)
                // bed walls
                b.Box(new Vector3(0.95f, 1.15f, -0.9f), new Vector3(0.1f, 0.5f, 2.8f), 0, MeshBuilder.Col(paint * 0.85f));
                b.Box(new Vector3(-0.95f, 1.15f, -0.9f), new Vector3(0.1f, 0.5f, 2.8f), 0, MeshBuilder.Col(paint * 0.85f));
                b.Box(new Vector3(0, 1.15f, -2.3f), new Vector3(2.0f, 0.5f, 0.1f), 0, MeshBuilder.Col(paint * 0.85f));
                // DShK mount
                b.Box(new Vector3(0, 1.15f, -1.2f), new Vector3(0.15f, 1.0f, 0.15f), 0, MeshBuilder.Col(new Color(0.2f, 0.2f, 0.2f)));
                b.Box(new Vector3(0, 2.05f, -0.6f), new Vector3(0.12f, 0.12f, 1.4f), 0, MeshBuilder.Col(new Color(0.15f, 0.15f, 0.15f)), false);
                foreach (var z in new[] { 1.6f, -1.3f }) foreach (var x in new[] { 1.0f, -1.0f })
                        b.BoxRot(new Vector3(x, 0.42f, z), new Vector3(0.32f, 0.84f, 0.84f), Quaternion.identity, tire);
            }
            else if (kind == "apc")
            {
                Color paint = new Color(0.72f, 0.64f, 0.46f);
                b.Box(new Vector3(0, 0.55f, 0), new Vector3(2.3f, 1.1f, 4.9f), 0, MeshBuilder.Col(paint), true, MeshBuilder.Col(paint * 1.05f));
                b.Box(new Vector3(0, 1.65f, -0.2f), new Vector3(2.1f, 0.4f, 2.6f), 0, MeshBuilder.Col(paint * 0.95f), true, MeshBuilder.Col(paint));
                b.Box(new Vector3(0, 1.1f, 1.9f), new Vector3(2.2f, 0.25f, 1.1f), 0, MeshBuilder.Col(paint * 0.9f, 0.7f));
                b.Box(new Vector3(0, 1.45f, 0.95f), new Vector3(1.9f, 0.4f, 0.05f), 0, MeshBuilder.Col(new Color(0.2f, 0.25f, 0.3f)));
                b.Cyl(new Vector3(0, 2.05f, -0.2f), 0.55f, 0.5f, 0.35f, 8, MeshBuilder.Col(paint * 0.8f));
                b.Box(new Vector3(0, 2.3f, 0.5f), new Vector3(0.12f, 0.12f, 1.4f), 0, MeshBuilder.Col(new Color(0.15f, 0.15f, 0.15f)), false);
                foreach (var z in new[] { 1.55f, -1.55f }) foreach (var x in new[] { 1.15f, -1.15f })
                        b.BoxRot(new Vector3(x, 0.45f, z), new Vector3(0.4f, 0.9f, 0.9f), Quaternion.identity, tire);
            }
            else
            {
                Color paint = new Color(0.7f, 0.12f, 0.1f);
                b.BoxRot(new Vector3(0, 0.38f, 0.7f), new Vector3(0.1f, 0.76f, 0.76f), Quaternion.identity, tire);
                b.BoxRot(new Vector3(0, 0.38f, -0.7f), new Vector3(0.12f, 0.76f, 0.76f), Quaternion.identity, tire);
                b.Box(new Vector3(0, 0.55f, 0), new Vector3(0.35f, 0.35f, 1.2f), 0, MeshBuilder.Col(paint, 0.6f));
                b.Box(new Vector3(0, 0.8f, -0.2f), new Vector3(0.3f, 0.15f, 0.7f), 0, MeshBuilder.Col(new Color(0.1f, 0.1f, 0.1f)));
                b.Box(new Vector3(0, 0.95f, 0.55f), new Vector3(0.7f, 0.06f, 0.06f), 0, MeshBuilder.Col(new Color(0.6f, 0.6f, 0.6f)));
            }
            m = b.Build("veh_" + kind);
            meshes[kind] = m;
            return m;
        }

        public void Tick(float dt)
        {
            if (dead)
            {
                burnT -= dt;
                if (burnT > 0)
                {
                    if (Random.value < dt * 10f) Fx.I.Fire(transform.position + Vector3.up * 1.2f, kind == "bike" ? 1f : 2.2f);
                    if (Random.value < dt * 4f) Fx.I.Smoke(transform.position + Vector3.up * 3f, 4f, 5f);
                }
                return;
            }
            if (!arrived)
            {
                Vector3 to = route[1] + offRoad - transform.position; to.y = 0;
                float d = to.magnitude;
                if (d < 1f) { Arrive(); }
                else
                {
                    float sp = speed * Mathf.Clamp01(d / 12f + 0.25f);
                    transform.position += to / d * sp * dt;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), dt * 3f);
                    if (kind == "bike") transform.rotation *= Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 2f + Wob) * 4f);
                    if (Random.value < dt * 3f) Fx.I.Dust(transform.position - transform.forward * 2f);
                }
            }
            // keep the turret gunner facing his target
            if (turret && gunner && !gunner.dead)
            {
                Vector3 f = gunner.transform.forward; f.y = 0;
                if (f.sqrMagnitude > 0.01f) turret.rotation = Quaternion.LookRotation(f);
                gunner.transform.localRotation = Quaternion.identity;
            }
        }

        void Arrive()
        {
            arrived = true;
            if (kind == "truck")
            {
                for (int i = 0; i < troops; i++)
                {
                    var u = Unit.Create(Team.Enemy, transform.position - transform.forward * 3f + transform.right * (i - 1) * 1.6f);
                    u.SetDestination(Game.I.AttackSpot((transform.position).normalized, false));
                    Game.I.enemies.Add(u);
                }
                troops = 0;
                Sfx.I.Play("radio", 0.35f, 0.8f);
            }
            else if (kind == "bike" && rider && !rider.dead)
            {
                rider.Dismount(Game.I.AttackSpot(transform.position.normalized, false));
                rider = null;
            }
        }

        public void Damage(float d, Vector3 from, bool explosive)
        {
            if (dead) return;
            hp -= explosive ? d : d * (kind == "bike" ? 0.8f : 0.2f);
            mpb.Clear(); mpb.SetColor(Mats.ColorId, Color.Lerp(Color.white, new Color(0.45f, 0.42f, 0.4f), 1f - hp / maxHp)); mpb.SetFloat(Mats.HeatId, 0.15f);
            body.SetPropertyBlock(mpb);
            if (hp <= 0) Die(from);
        }

        void Die(Vector3 from)
        {
            dead = true;
            burnT = kind == "bike" ? 8f : 22f;
            mpb.Clear(); mpb.SetColor(Mats.ColorId, new Color(0.18f, 0.16f, 0.15f)); mpb.SetFloat(Mats.HeatId, 0.7f);
            body.SetPropertyBlock(mpb);
            Vector3 dir = transform.position - from; dir.y = 0;
            transform.rotation *= Quaternion.Euler(Random.Range(-6f, 6f), Random.Range(-25f, 25f), Random.Range(-10f, 10f));
            Game.I.Explode(transform.position + Vector3.up, kind == "bike" ? 4f : 7f, 120f, kind == "bike" ? 0.7f : 1.5f, true);
            if (gunner && !gunner.dead) gunner.Damage(999f, from, true);
            if (rider && !rider.dead) rider.Damage(999f, from, true);
            if (kind == "truck" && troops > 0)
            {
                // troops in the back die with the truck
                for (int i = 0; i < troops; i++) Game.I.OnPhantomKill();
                troops = 0;
            }
            Game.I.OnVehicleDestroyed(this);
        }
    }
}
