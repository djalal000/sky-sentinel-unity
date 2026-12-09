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

        static Material shadow, shadowSoft;
        static Mesh blob;
        /// <summary>Baked ground shadows (vertex alpha = darkness).</summary>
        public static Material Shadow
        {
            get
            {
                if (!shadow) shadow = new Material(Find("SkySentinel/Particle")) { mainTexture = White, name = "SS_Shadow", renderQueue = 2440 };
                return shadow;
            }
        }
        public static Material ShadowSoft
        {
            get
            {
                if (!shadowSoft) shadowSoft = new Material(Find("SkySentinel/Particle")) { mainTexture = Soft, name = "SS_ShadowSoft", renderQueue = 2445 };
                return shadowSoft;
            }
        }
        /// <summary>Soft blob shadow quad (1x1, flat, centered) for units and vehicles.</summary>
        public static Mesh Blob
        {
            get
            {
                if (blob) return blob;
                blob = new Mesh { name = "blob" };
                blob.vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(-0.5f, 0, 0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(0.5f, 0, -0.5f) };
                blob.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
                var c = new Color(0.05f, 0.04f, 0.03f, 0.5f);
                blob.colors = new[] { c, c, c, c };
                blob.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                blob.RecalculateBounds();
                return blob;
            }
        }
        public static GameObject AddBlob(Transform parent, float sx, float sz)
        {
            var g = new GameObject("shadow");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = new Vector3(0, 0.08f, 0);
            g.transform.localScale = new Vector3(sx, 1, sz);
            g.AddComponent<MeshFilter>().sharedMesh = Blob;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = ShadowSoft;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return g;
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

        static Texture2D disc, ringThin, ringThick;
        /// <summary>Anti-aliased filled disc (UI circles).</summary>
        public static Texture2D Disc { get { if (!disc) disc = MakeRadial(128, d => Mathf.Clamp01((1f - d) * 64f)); return disc; } }
        public static Texture2D RingThin { get { if (!ringThin) ringThin = MakeRadial(128, d => Mathf.Clamp01((1f - d) * 64f) * Mathf.Clamp01((d - 0.94f) * 64f)); return ringThin; } }
        public static Texture2D RingThick { get { if (!ringThick) ringThick = MakeRadial(128, d => Mathf.Clamp01((1f - d) * 64f) * Mathf.Clamp01((d - 0.86f) * 64f)); return ringThick; } }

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
