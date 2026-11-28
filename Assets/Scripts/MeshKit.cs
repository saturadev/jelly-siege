using System.Collections.Generic;
using UnityEngine;

namespace Jelly
{
    /// Procedural meshes: jelly blob with eyes, island disc, flat ring, quad, sea grid.
    public static class MeshKit
    {
        static Mesh blob, quad, ring, sea, sphere, cylinder, cone;

        public static Mesh Blob => blob ? blob : blob = MakeBlob();
        public static Mesh Quad => quad ? quad : quad = MakeQuad();
        public static Mesh Ring => ring ? ring : ring = MakeRing(0.5f, 0.07f, 48);
        public static Mesh Sea => sea ? sea : sea = MakeGrid(120, 90f);
        public static Mesh Sphere => sphere ? sphere : sphere = Builtin(PrimitiveType.Sphere);
        public static Mesh Cylinder => cylinder ? cylinder : cylinder = Builtin(PrimitiveType.Cylinder);
        public static Mesh Cone => cone ? cone : cone = MakeCone(14);

        static Mesh Builtin(PrimitiveType t)
        {
            var go = GameObject.CreatePrimitive(t);
            var m = go.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(go);
            return m;
        }

        public static GameObject Obj(string name, Transform parent, Mesh mesh, Material mat, Vector3 lpos, Vector3 lscale, bool shadows = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = lpos; go.transform.localScale = lscale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = true;
            return go;
        }

        static void AddSphere(List<Vector3> v, List<Vector3> n, List<int> tri, Vector3 c, Vector3 r, int seg, int rings, float flatBottom = -9f)
        {
            int start = v.Count;
            for (int y = 0; y <= rings; y++)
            {
                float a = Mathf.PI * y / rings;
                for (int x = 0; x <= seg; x++)
                {
                    float b = 2f * Mathf.PI * x / seg;
                    var d = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                    var p = new Vector3(d.x * r.x, d.y * r.y, d.z * r.z);
                    var nn = new Vector3(d.x / r.x, d.y / r.y, d.z / r.z).normalized;
                    if (p.y < flatBottom) { float k = Mathf.Lerp(1f, 0.92f, Mathf.InverseLerp(flatBottom, -r.y, p.y)); p.x *= k; p.z *= k; p.y = flatBottom; nn = Vector3.Lerp(nn, Vector3.down, 0.7f).normalized; }
                    v.Add(c + p); n.Add(nn);
                }
            }
            for (int y = 0; y < rings; y++)
            for (int x = 0; x < seg; x++)
            {
                int i0 = start + y * (seg + 1) + x, i1 = i0 + 1, i2 = i0 + seg + 1, i3 = i2 + 1;
                tri.Add(i0); tri.Add(i1); tri.Add(i2);
                tri.Add(i1); tri.Add(i3); tri.Add(i2);
            }
        }

        /// A jelly blob of height ~0.85 resting on y=0, facing +z, with two eyes. Submeshes: body, eye white, pupil.
        static Mesh MakeBlob()
        {
            var v = new List<Vector3>(); var n = new List<Vector3>();
            var body = new List<int>(); var white = new List<int>(); var pupil = new List<int>();
            AddSphere(v, n, body, new Vector3(0, 0.36f, 0), new Vector3(0.5f, 0.44f, 0.5f), 22, 14, -0.3f + 0.0f);
            // shift so bottom sits on 0
            for (int i = 0; i < v.Count; i++) v[i] += new Vector3(0, -0.06f, 0);
            for (int s = -1; s <= 1; s += 2)
            {
                AddSphere(v, n, white, new Vector3(0.155f * s, 0.43f, 0.385f), new Vector3(0.12f, 0.15f, 0.09f), 12, 8);
                AddSphere(v, n, pupil, new Vector3(0.16f * s, 0.42f, 0.465f), new Vector3(0.068f, 0.088f, 0.04f), 10, 6);
            }
            var m = new Mesh { name = "Blob" };
            m.SetVertices(v); m.SetNormals(n);
            m.subMeshCount = 3;
            m.SetTriangles(body, 0); m.SetTriangles(white, 1); m.SetTriangles(pupil, 2);
            m.RecalculateBounds();
            return m;
        }

        /// Island: grassy top (submesh 0) and a sandy shore (submesh 1), radius 1 scaled by r, wobbly outline.
        public static Mesh Island(float r, int seed)
        {
            var rng = new System.Random(seed);
            int seg = 48;
            float[] wob = new float[seg];
            float p1 = (float)rng.NextDouble() * 6.28f, p2 = (float)rng.NextDouble() * 6.28f;
            for (int i = 0; i < seg; i++) { float a = i * Mathf.PI * 2f / seg; wob[i] = 1f + 0.06f * Mathf.Sin(a * 3f + p1) + 0.04f * Mathf.Sin(a * 5f + p2); }
            // profile rings: (radius factor, height) grass then sand
            var grass = new (float r, float y)[] { (0f, 0.34f), (0.55f, 0.34f), (0.8f, 0.32f), (0.9f, 0.28f), (0.95f, 0.2f) };
            var sand = new (float r, float y)[] { (0.95f, 0.2f), (1.0f, 0.12f), (1.06f, 0.02f), (1.14f, -0.12f), (1.2f, -0.4f) };
            var v = new List<Vector3>(); var n = new List<Vector3>(); var tg = new List<int>(); var ts = new List<int>();
            void Band((float r, float y)[] prof, List<int> tri)
            {
                int start = v.Count;
                for (int k = 0; k < prof.Length; k++)
                for (int i = 0; i <= seg; i++)
                {
                    float a = i * Mathf.PI * 2f / seg; float w = wob[i % seg];
                    v.Add(new Vector3(Mathf.Cos(a) * prof[k].r * r * w, prof[k].y, Mathf.Sin(a) * prof[k].r * r * w));
                    n.Add(Vector3.up);
                }
                for (int k = 0; k < prof.Length - 1; k++)
                for (int i = 0; i < seg; i++)
                {
                    int i0 = start + k * (seg + 1) + i, i1 = i0 + 1, i2 = i0 + seg + 1, i3 = i2 + 1;
                    tri.Add(i0); tri.Add(i1); tri.Add(i2);
                    tri.Add(i1); tri.Add(i3); tri.Add(i2);
                }
            }
            Band(grass, tg); Band(sand, ts);
            var m = new Mesh { name = "Island" };
            m.SetVertices(v); m.SetNormals(n);
            m.subMeshCount = 2; m.SetTriangles(tg, 0); m.SetTriangles(ts, 1);
            m.RecalculateNormals();
            // keep the flat top crisp
            var nn = m.normals;
            for (int i = 0; i < nn.Length; i++) if (v[i].y > 0.33f) nn[i] = Vector3.up;
            m.normals = nn;
            m.RecalculateBounds();
            return m;
        }

        static Mesh MakeQuad()
        {
            var m = new Mesh { name = "Quad" };
            m.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// Flat ring in the XZ plane.
        static Mesh MakeRing(float r, float w, int seg)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v.Add(d * (r - w)); v.Add(d * (r + w));
                uv.Add(new Vector2(i / (float)seg, 0)); uv.Add(new Vector2(i / (float)seg, 1));
            }
            for (int i = 0; i < seg; i++) { int a = i * 2; t.Add(a); t.Add(a + 1); t.Add(a + 2); t.Add(a + 1); t.Add(a + 3); t.Add(a + 2); }
            var m = new Mesh { name = "Ring" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            var cols = new Color[v.Count]; for (int i = 0; i < cols.Length; i++) cols[i] = Color.white; m.colors = cols;
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static Mesh MakeCone(int seg)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                int s = v.Count;
                v.Add(new Vector3(0, 1, 0)); v.Add(new Vector3(Mathf.Cos(a1) * 0.5f, 0, Mathf.Sin(a1) * 0.5f)); v.Add(new Vector3(Mathf.Cos(a0) * 0.5f, 0, Mathf.Sin(a0) * 0.5f));
                t.Add(s); t.Add(s + 1); t.Add(s + 2);
            }
            var m = new Mesh { name = "Cone" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static Mesh MakeGrid(int n, float size)
        {
            var v = new Vector3[(n + 1) * (n + 1)];
            for (int y = 0; y <= n; y++) for (int x = 0; x <= n; x++) v[y * (n + 1) + x] = new Vector3((x / (float)n - 0.5f) * size, 0, (y / (float)n - 0.5f) * size);
            var t = new int[n * n * 6]; int k = 0;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                int i = y * (n + 1) + x;
                t[k++] = i; t[k++] = i + n + 1; t[k++] = i + 1;
                t[k++] = i + 1; t[k++] = i + n + 1; t[k++] = i + n + 2;
            }
            var m = new Mesh { name = "SeaGrid", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.vertices = v; m.triangles = t; m.RecalculateNormals();
            m.bounds = new Bounds(Vector3.zero, new Vector3(size, 4f, size));
            return m;
        }
    }
}
