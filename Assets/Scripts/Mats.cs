using UnityEngine;

namespace SkySentinel
{
    /// <summary>Shared materials and procedural textures (no imported assets needed).</summary>
    public static class Mats
    {
        static Material lit, particle, additive, decal;
        static Texture2D soft, white, ring, circle;
        static readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        public static readonly int ColorId = Shader.PropertyToID("_Color");
        public static readonly int HeatId = Shader.PropertyToID("_Heat");

        static Shader Find(string n)
        {
            var s = Shader.Find(n);
            if (!s) Debug.LogError("Sky Sentinel: missing shader " + n);
            return s;
        }

        public static Material Lit
        {
            get
            {
                if (!lit) lit = new Material(Find("SkySentinel/VertexLit")) { enableInstancing = true, name = "SS_Lit" };
                return lit;
            }
        }

        public static Material Particle
        {
            get
            {
                if (!particle) particle = new Material(Find("SkySentinel/Particle")) { mainTexture = Soft, name = "SS_Particle" };
                return particle;
            }
        }

        public static Material Additive
        {
            get
            {
                if (!additive) additive = new Material(Find("SkySentinel/ParticleAdd")) { mainTexture = Soft, name = "SS_Add" };
                return additive;
            }
        }

        public static Material Decal
        {
            get
            {
                if (!decal) decal = new Material(Find("SkySentinel/Particle")) { mainTexture = Circle, name = "SS_Decal", renderQueue = 2450 };
                return decal;
            }
        }

        public static void Tint(Renderer r, Color col, float heat)
        {
            mpb.Clear();
            mpb.SetColor(ColorId, col);
            mpb.SetFloat(HeatId, heat);
            r.SetPropertyBlock(mpb);
        }

        /// <summary>Soft radial blob for smoke and fire.</summary>
        public static Texture2D Soft
        {
            get
            {
                if (soft) return soft;
                soft = MakeRadial(64, d => { float a = Mathf.Clamp01(1f - d); return a * a * (3f - 2f * a); });
                return soft;
            }
        }

        /// <summary>Hard-edged disc with a slightly irregular rim (craters, blood pools).</summary>
        public static Texture2D Circle
        {
            get
            {
                if (circle) return circle;
                circle = MakeRadial(64, d => Mathf.Clamp01((1f - d) * 6f) * (0.75f + 0.25f * (1f - d)));
                return circle;
            }
        }

        public static Texture2D Ring
        {
            get
            {
                if (ring) return ring;
                ring = MakeRadial(128, d => Mathf.Clamp01(1f - Mathf.Abs(d - 0.86f) * 18f));
                return ring;
            }
        }

        public static Texture2D White
        {
            get
            {
                if (white) return white;
                white = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                white.SetPixels32(new[] { new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255) });
                white.Apply();
                return white;
            }
        }

        static Texture2D MakeRadial(int size, System.Func<float, float> alpha)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            float h = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - h) * (x - h) + (y - h) * (y - h)) / h;
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(alpha(d))));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}
