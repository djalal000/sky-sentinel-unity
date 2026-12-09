using System.Collections.Generic;
using UnityEngine;

namespace SkySentinel
{
    /// <summary>
    /// Every sound is synthesized at startup into an AudioClip (no audio files needed),
    /// then played through a pool of AudioSources. Distance to the gunship's view
    /// point controls volume, delay and muffling (far explosions are duller and later).
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        public static Sfx I;
        const int SR = 22050;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource[] pool;
        int poolIdx;
        AudioSource engine, music;
        System.Random rnd = new System.Random(3);
        public float Master = 1f;

        void Awake()
        {
            I = this;
            pool = new AudioSource[24];
            for (int i = 0; i < pool.Length; i++)
            {
                pool[i] = gameObject.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
                pool[i].spatialBlend = 0f;
            }
            Build();
            engine = gameObject.AddComponent<AudioSource>();
            engine.clip = clips["engine"]; engine.loop = true; engine.volume = 0f; engine.Play();
            music = gameObject.AddComponent<AudioSource>();
            music.clip = clips["music"]; music.loop = true; music.volume = 0.0f; music.Play();
        }

        float N() => (float)(rnd.NextDouble() * 2.0 - 1.0);

        AudioClip Clip(string name, float seconds, System.Func<float, float, float> f, bool normalize = true)
        {
            int n = Mathf.CeilToInt(seconds * SR);
            var data = new float[n];
            float peak = 0.0001f;
            for (int i = 0; i < n; i++)
            {
                float tt = i / (float)SR;
                data[i] = f(tt, tt / seconds);
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            }
            if (normalize) { float g = 0.95f / peak; for (int i = 0; i < n; i++) data[i] *= g; }
            var clip = AudioClip.Create(name, n, 1, SR, false);
            clip.SetData(data, 0);
            clips[name] = clip;
            return clip;
        }

        void Build()
        {
            // 25MM chaingun: sharp crack + mechanical thump
            float lp = 0;
            Clip("gun", 0.28f, (t, u) =>
            {
                float env = Mathf.Exp(-t * 28f);
                lp += 0.35f * (N() - lp);
                float thump = Mathf.Sin(2 * Mathf.PI * (95f - 40f * u) * t) * Mathf.Exp(-t * 18f);
                float click = t < 0.004f ? N() : 0f;
                return lp * env * 0.9f + thump * 0.8f + click * 0.5f;
            });
            // 40MM Bofors: deep boom with a long tail
            lp = 0;
            Clip("cannon", 1.1f, (t, u) =>
            {
                lp += 0.12f * (N() - lp);
                float body = Mathf.Sin(2 * Mathf.PI * (60f - 25f * u) * t) * Mathf.Exp(-t * 5f);
                float crack = N() * Mathf.Exp(-t * 60f);
                return body * 1.0f + lp * Mathf.Exp(-t * 4f) * 1.4f + crack * 0.6f;
            });
            // Hellfire launch: ignition crack, then a roaring whoosh that fades away
            lp = 0; float lp2 = 0;
            Clip("missile", 1.8f, (t, u) =>
            {
                lp += 0.25f * (N() - lp);
                lp2 += 0.05f * (N() - lp2);
                float env = Mathf.Clamp01(t * 12f) * Mathf.Exp(-t * 1.6f);
                float hiss = (lp - lp2) * env;
                float roar = lp2 * env * 2.0f;
                float ign = N() * Mathf.Exp(-t * 40f);
                return hiss * 1.2f + roar + ign * 0.7f;
            });
            // Explosions (small / large)
            MakeBoom("boom_s", 1.4f, 0.16f, 6f);
            MakeBoom("boom_l", 3.2f, 0.07f, 2.2f);
            // Enemy rifle shot (crack)
            float prev = 0;
            Clip("enemy", 0.2f, (t, u) =>
            {
                float x = N(); float hp = x - prev; prev = x;
                return hp * Mathf.Exp(-t * 40f) + Mathf.Sin(2 * Mathf.PI * 180f * t) * Mathf.Exp(-t * 30f) * 0.4f;
            });
            // Bullet impact on ground
            lp = 0;
            Clip("impact", 0.12f, (t, u) => { lp += 0.4f * (N() - lp); return lp * Mathf.Exp(-t * 45f); });
            // Ricochet / concrete
            Clip("ricochet", 0.35f, (t, u) => Mathf.Sin(2 * Mathf.PI * (2400f - 1600f * u) * t) * Mathf.Exp(-t * 9f) * 0.5f + N() * Mathf.Exp(-t * 80f));
            // Gunship engine drone: 4 turboprops beating against each other. Frequencies fit the loop exactly.
            Clip("engine", 2f, (t, u) =>
            {
                float s = 0;
                s += Mathf.Sin(2 * Mathf.PI * 55f * t) * 0.5f;
                s += Mathf.Sin(2 * Mathf.PI * 110.5f * t) * 0.35f;
                s += Mathf.Sin(2 * Mathf.PI * 82.5f * t) * 0.25f;
                float blade = 0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * 18f * t);
                return s * blade;
            });
            // Radio blip
            Clip("radio", 0.35f, (t, u) => (u < 0.4f ? Mathf.Sin(2 * Mathf.PI * 1200f * t) : N() * 0.4f) * (1 - u));
            // Alarm (wave incoming)
            Clip("alarm", 1.2f, (t, u) => Mathf.Sign(Mathf.Sin(2 * Mathf.PI * (u % 0.5f < 0.25f ? 880f : 660f) * t)) * 0.3f * (1 - u * 0.3f));
            // Man down / friendly hit
            Clip("hurt", 0.4f, (t, u) => Mathf.Sin(2 * Mathf.PI * (300f - 150f * u) * t) * (1 - u) * 0.8f);
            // Heal pulse
            Clip("heal", 0.6f, (t, u) => Mathf.Sin(2 * Mathf.PI * (520f + 400f * u) * t) * Mathf.Sin(Mathf.PI * u) * 0.6f);
            // Mission complete fanfare (major arpeggio)
            float[] win = { 523.25f, 659.25f, 783.99f, 1046.5f };
            Clip("victory", 2.4f, (t, u) =>
            {
                int k = Mathf.Min(3, (int)(t / 0.25f));
                float f = win[k];
                float e = Mathf.Exp(-(t - k * 0.25f) * (k == 3 ? 1.5f : 6f));
                return (Mathf.Sin(2 * Mathf.PI * f * t) + 0.4f * Mathf.Sin(2 * Mathf.PI * f * 2 * t) + 0.3f * Mathf.Sign(Mathf.Sin(2 * Mathf.PI * f * 0.5f * t))) * e;
            });
            // Mission failed (descending minor)
            float[] lose = { 392f, 349.23f, 311.13f, 261.63f };
            Clip("failure", 2.6f, (t, u) =>
            {
                int k = Mathf.Min(3, (int)(t / 0.45f));
                float f = lose[k];
                float e = Mathf.Exp(-(t - k * 0.45f) * (k == 3 ? 1.2f : 3f));
                return (Mathf.Sin(2 * Mathf.PI * f * t) + 0.5f * Mathf.Sin(2 * Mathf.PI * f * 1.5f * t)) * e;
            });
            // UI click
            Clip("click", 0.06f, (t, u) => Mathf.Sin(2 * Mathf.PI * 1800f * t) * (1 - u) * 0.6f + N() * Mathf.Exp(-t * 300f) * 0.3f);
            // reload: two mechanical clacks
            Clip("reload", 0.6f, (t, u) => (N() * (Mathf.Exp(-t * 90f) + (t > 0.35f ? Mathf.Exp(-(t - 0.35f) * 90f) : 0f))) + Mathf.Sin(2 * Mathf.PI * 300f * t) * Mathf.Exp(-t * 30f) * 0.3f);
            // grenade pin pull and throw whoosh
            Clip("pin", 0.3f, (t, u) => Mathf.Sin(2 * Mathf.PI * (3000f - 1500f * u) * t) * Mathf.Exp(-t * 25f) * 0.5f + N() * Mathf.Exp(-t * 120f) * 0.6f);
            lp = 0;
            Clip("throw", 0.4f, (t, u) => { lp += 0.2f * (N() - lp); return lp * Mathf.Sin(Mathf.PI * u); });
            // helicopter loop: blade slap at 20 Hz on a turbine whine (fits a 1 s loop exactly)
            lp = 0;
            Clip("heli", 1f, (t, u) =>
            {
                lp += 0.15f * (N() - lp);
                float slap = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(2 * Mathf.PI * 20f * t)), 6f);
                return lp * (0.3f + slap * 1.6f) + Mathf.Sin(2 * Mathf.PI * 60f * t) * slap * 0.5f + Mathf.Sin(2 * Mathf.PI * 1600f * t) * 0.03f;
            });
            // drone loop: four buzzing motors slightly detuned
            Clip("drone", 1f, (t, u) =>
            {
                float sum = 0;
                float[] f = { 180f, 184f, 190f, 176f };
                foreach (var fr in f) { float ph = (t * fr) % 1f; sum += (ph * 2f - 1f) * 0.25f; }
                return sum * (0.8f + 0.2f * Mathf.Sin(2 * Mathf.PI * 4f * t));
            });
            BuildMusic();
        }

        /// <summary>A looping 3D-less source the caller fades and destroys.</summary>
        public AudioSource Loop(string name, float vol)
        {
            if (!clips.TryGetValue(name, out var clip)) return null;
            var src = gameObject.AddComponent<AudioSource>();
            src.clip = clip; src.loop = true; src.volume = vol; src.Play();
            return src;
        }

        void MakeBoom(string name, float len, float cutoff, float decay)
        {
            float l1 = 0, l2 = 0;
            Clip(name, len, (t, u) =>
            {
                float x = N();
                l1 += cutoff * (x - l1);
                l2 += cutoff * 0.5f * (l1 - l2);
                float body = l2 * 3f * Mathf.Exp(-t * decay);
                float crack = x * Mathf.Exp(-t * 35f) * 0.8f;
                float sub = Mathf.Sin(2 * Mathf.PI * (48f - 20f * u) * t) * Mathf.Exp(-t * decay * 1.3f);
                float rumble = l2 * Mathf.Exp(-t * decay * 0.5f) * (0.6f + 0.4f * Mathf.Sin(t * 37f));
                return body + crack + sub * 0.9f + rumble;
            });
        }

        /// <summary>A short tense loop: low pulse bass + snare-like noise + minor pad. 8 s, seamless.</summary>
        void BuildMusic()
        {
            float bpm = 120f, beat = 60f / bpm; // 16 beats = 8 s
            float[] bass = { 55f, 55f, 65.41f, 49f };
            float lpn = 0;
            Clip("music", 8f, (t, u) =>
            {
                int b = (int)(t / beat);
                float tb = t - b * beat;
                float bf = bass[(b / 4) % 4];
                float s = 0;
                s += Mathf.Sin(2 * Mathf.PI * bf * t) * Mathf.Exp(-tb * 3f) * 0.6f;
                s += Mathf.Sin(2 * Mathf.PI * bf * 2f * t) * Mathf.Exp(-tb * 6f) * 0.2f;
                float kick = Mathf.Sin(2 * Mathf.PI * (60f - 30f * Mathf.Clamp01(tb * 8f)) * tb) * Mathf.Exp(-tb * 12f);
                s += kick * 0.8f;
                if (b % 2 == 1) { lpn += 0.5f * (N() - lpn); s += lpn * Mathf.Exp(-tb * 18f) * 0.45f; }
                float hat = (((int)(t / (beat * 0.5f))) % 2 == 1) ? N() * Mathf.Exp(-(t % (beat * 0.5f)) * 60f) * 0.12f : 0f;
                s += hat;
                float pad = (Mathf.Sin(2 * Mathf.PI * 220f * t) + Mathf.Sin(2 * Mathf.PI * 261.63f * t) + Mathf.Sin(2 * Mathf.PI * 329.63f * t)) * 0.05f * (0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * t / 8f));
                return s + pad;
            });
        }

        /// <summary>Play a clip. dist = distance from the camera focus (0 = right here).</summary>
        public void Play(string name, float vol = 1f, float pitch = 1f, float dist = 0f)
        {
            if (!clips.TryGetValue(name, out var clip)) return;
            float att = 1f / (1f + dist / 90f);
            if (att * vol * Master < 0.01f) return;
            var src = pool[poolIdx];
            poolIdx = (poolIdx + 1) % pool.Length;
            src.clip = clip;
            src.volume = Mathf.Clamp01(vol * att * Master);
            src.pitch = pitch * (1f - Mathf.Clamp01(dist / 900f) * 0.25f) * Random.Range(0.95f, 1.05f);
            float delay = dist / 343f;
            if (delay > 0.02f) src.PlayDelayed(delay); else src.Play();
        }

        public bool Muted, MusicOff;
        float musicLevel = 1f;
        public void SetEngine(float v) { if (engine) engine.volume = Muted ? 0f : v * 0.35f * Master; }
        public void SetMusic(float v) { musicLevel = v; ApplyMusic(); }
        public void ApplyMusic() { if (music) music.volume = (Muted || MusicOff) ? 0f : musicLevel * 0.32f * Master * Prog.D.music / 0.8f; }
        public void ApplySettings() { Master = Muted ? 0f : Prog.D.master; ApplyMusic(); }
    }
}
