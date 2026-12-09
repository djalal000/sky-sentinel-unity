using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SkySentinel
{
    /// <summary>
    /// Builds one big vertex-colored mesh out of boxes, cylinders and quads.
    /// The whole static map becomes a handful of draw calls instead of thousands.
    /// Vertex alpha stores (1 - heat) for the thermal view.
    /// </summary>
    public class MeshBuilder
    {
        readonly List<Vector3> v = new List<Vector3>(4096);
        readonly List<Vector3> n = new List<Vector3>(4096);
        readonly List<Color32> c = new List<Color32>(4096);
        readonly List<int> t = new List<int>(8192);

        public int VertexCount => v.Count;

        public static Color32 Col(Color col, float heat = 0f)
        {
            Color32 k = col;
            k.a = (byte)Mathf.Clamp(Mathf.RoundToInt(255f * (1f - heat)), 0, 255);
            return k;
        }

        /// <summary>Quad from 4 corners. Winding is fixed automatically so the face points along 'normal'.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Vector3 normal, Color32 col)
        {
            int i = v.Count;
            Vector3 cross = Vector3.Cross(b - a, cc - a);
            bool flip = Vector3.Dot(cross, normal) < 0f;
            v.Add(a); v.Add(b); v.Add(cc); v.Add(d);
            for (int k = 0; k < 4; k++) { n.Add(normal); c.Add(col); }
            if (!flip) { t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); }
            else { t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2); }
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 cc, Color32 col)
        {
            Vector3 nn = Vector3.Cross(b - a, cc - a).normalized;
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(cc);
            for (int k = 0; k < 3; k++) { n.Add(nn); c.Add(col); }
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        /// <summary>Axis box rotated by yaw (degrees) around its center. bottom = true puts 'pos' at the base.</summary>
        public void Box(Vector3 pos, Vector3 size, float yaw, Color32 col, bool bottom = true, Color32? top = null, bool skipBottom = true)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 center = bottom ? pos + Vector3.up * (size.y * 0.5f) : pos;
            Vector3 hx = q * Vector3.right * (size.x * 0.5f);
            Vector3 hy = Vector3.up * (size.y * 0.5f);
            Vector3 hz = q * Vector3.forward * (size.z * 0.5f);
            Color32 tc = top ?? col;
            Face(center, hy, hx, hz, tc);                // top
            if (!skipBottom) Face(center, -hy, hx, hz, col);
            Face(center, hx, hy, hz, col);
            Face(center, -hx, hy, hz, col);
            Face(center, hz, hx, hy, col);
            Face(center, -hz, hx, hy, col);
        }

        /// <summary>Box with an arbitrary rotation.</summary>
        public void BoxRot(Vector3 center, Vector3 size, Quaternion q, Color32 col)
        {
            Vector3 hx = q * Vector3.right * (size.x * 0.5f);
            Vector3 hy = q * Vector3.up * (size.y * 0.5f);
            Vector3 hz = q * Vector3.forward * (size.z * 0.5f);
            Face(center, hy, hx, hz, col);
            Face(center, -hy, hx, hz, col);
            Face(center, hx, hy, hz, col);
            Face(center, -hx, hy, hz, col);
            Face(center, hz, hx, hy, col);
            Face(center, -hz, hx, hy, col);
        }

        void Face(Vector3 center, Vector3 nrm, Vector3 u, Vector3 w, Color32 col)
        {
            Vector3 fc = center + nrm;
            Quad(fc - u - w, fc - u + w, fc + u + w, fc + u - w, nrm.normalized, col);
        }

        /// <summary>Cylinder or cone (r1 = top radius). Flat-shaded sides look fine from altitude.</summary>
        public void Cyl(Vector3 basePos, float r0, float r1, float h, int seg, Color32 col, bool cap = true, Color32? capCol = null)
        {
            Vector3 top = basePos + Vector3.up * h;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                Vector3 mid = (d0 + d1).normalized;
                Vector3 nrm = (mid * h + Vector3.up * (r0 - r1)).normalized;
                if (r1 > 0.001f)
                    Quad(basePos + d0 * r0, top + d0 * r1, top + d1 * r1, basePos + d1 * r0, nrm, col);
                else
                {
                    int k = v.Count;
                    v.Add(basePos + d0 * r0); v.Add(top); v.Add(basePos + d1 * r0);
                    n.Add(nrm); n.Add(nrm); n.Add(nrm); c.Add(col); c.Add(col); c.Add(col);
                    Vector3 cr = Vector3.Cross(v[k + 1] - v[k], v[k + 2] - v[k]);
                    if (Vector3.Dot(cr, nrm) >= 0) { t.Add(k); t.Add(k + 1); t.Add(k + 2); }
                    else { t.Add(k); t.Add(k + 2); t.Add(k + 1); }
                }
                if (cap && r1 > 0.001f)
                {
                    int k = v.Count;
                    Color32 cc = capCol ?? col;
                    v.Add(top); v.Add(top + d0 * r1); v.Add(top + d1 * r1);
                    n.Add(Vector3.up); n.Add(Vector3.up); n.Add(Vector3.up); c.Add(cc); c.Add(cc); c.Add(cc);
                    Vector3 cr = Vector3.Cross(v[k + 1] - v[k], v[k + 2] - v[k]);
                    if (cr.y >= 0) { t.Add(k); t.Add(k + 1); t.Add(k + 2); }
                    else { t.Add(k); t.Add(k + 2); t.Add(k + 1); }
                }
            }
        }

        /// <summary>Flat ground-level quad (decal-like) rotated by yaw.</summary>
        public void Flat(Vector3 center, float sx, float sz, float yaw, Color32 col)
        {
            Quaternion q = Quaternion.Euler(0, yaw, 0);
            Vector3 hx = q * Vector3.right * (sx * 0.5f), hz = q * Vector3.forward * (sz * 0.5f);
            Quad(center - hx - hz, center - hx + hz, center + hx + hz, center + hx - hz, Vector3.up, col);
        }

        public void Append(MeshBuilder other, Matrix4x4 m)
        {
            int baseIdx = v.Count;
            for (int i = 0; i < other.v.Count; i++)
            {
                v.Add(m.MultiplyPoint3x4(other.v[i]));
                n.Add(m.MultiplyVector(other.n[i]).normalized);
                c.Add(other.c[i]);
            }
            for (int i = 0; i < other.t.Count; i++) t.Add(other.t[i] + baseIdx);
        }

        public void AddGrid(int cells, float size, System.Func<float, float, Color32> colorAt)
        {
            int baseIdx = v.Count;
            float step = size / cells, h = size * 0.5f;
            for (int z = 0; z <= cells; z++)
                for (int x = 0; x <= cells; x++)
                {
                    float px = -h + x * step, pz = -h + z * step;
                    v.Add(new Vector3(px, 0, pz)); n.Add(Vector3.up); c.Add(colorAt(px, pz));
                }
            int row = cells + 1;
            for (int z = 0; z < cells; z++)
                for (int x = 0; x < cells; x++)
                {
                    int i = baseIdx + z * row + x;
                    // clockwise seen from above
                    t.Add(i); t.Add(i + row); t.Add(i + row + 1);
                    t.Add(i); t.Add(i + row + 1); t.Add(i + 1);
                }
        }

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetColors(c);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        public GameObject BuildObject(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = Build(name);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Mats.Lit;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        public void Clear() { v.Clear(); n.Clear(); c.Clear(); t.Clear(); }

        static Mesh _cube;
        /// <summary>Unit cube centered at origin (used for character parts).</summary>
        public static Mesh UnitCube
        {
            get
            {
                if (_cube) return _cube;
                var b = new MeshBuilder();
                b.Box(Vector3.zero, Vector3.one, 0, new Color32(255, 255, 255, 255), false, null, false);
                _cube = b.Build("unitcube");
                return _cube;
            }
        }
    }
}
