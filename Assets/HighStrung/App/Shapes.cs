using System.Collections.Generic;
using UnityEngine;

namespace HighStrung.App
{
    /// <summary>The few meshes the game needs, made in code: strips for cords and coils, turned brass, plates, hoops, scissors.</summary>
    public static class Shapes
    {
        static readonly Dictionary<string, Mesh> Made = new Dictionary<string, Mesh>();

        static Mesh Once(string name, System.Func<Mesh> make)
        {
            if (Made.TryGetValue(name, out var mesh) && mesh != null) return mesh;
            mesh = make();
            mesh.name = name;
            Made[name] = mesh;
            return mesh;
        }

        /// <summary>A strip the Link shader bends: x is the place around the strand, y the place along it.</summary>
        static Mesh Strand(int along, int around)
        {
            var place = new List<Vector2>();
            var points = new List<Vector3>();
            var indices = new List<int>();
            for (int i = 0; i <= along; i++)
                for (int j = 0; j <= around; j++)
                {
                    place.Add(new Vector2(j / (float)around, i / (float)along));
                    points.Add(Vector3.zero);
                }
            int row = around + 1;
            for (int i = 0; i < along; i++)
                for (int j = 0; j < around; j++)
                {
                    int a = i * row + j;
                    indices.AddRange(new[] { a, a + 1, a + row, a + 1, a + row + 1, a + row });
                }
            var mesh = new Mesh { indexFormat = points.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(points);
            mesh.SetUVs(0, place);
            mesh.SetIndices(indices, MeshTopology.Triangles, 0);
            // The shader moves every vertex, so Unity must not cull by the shape it knows.
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 50);
            return mesh;
        }

        public static Mesh Cord => Once("Cord", () => Strand(36, 8));
        public static Mesh Coil => Once("Coil", () => Strand(560, 6));

        /// <summary>A profile spun around y. Points are (radius, height), from the top down.</summary>
        public static Mesh Turned(string name, Vector2[] profile, int around = 40, bool smooth = true) => Once(name, () =>
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var indices = new List<int>();
            void Ring(Vector2 p, Vector2 n)
            {
                for (int j = 0; j <= around; j++)
                {
                    float a = j * Mathf.PI * 2 / around, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    points.Add(new Vector3(p.x * c, p.y, p.x * s));
                    normals.Add(new Vector3(n.x * c, n.y, n.x * s).normalized);
                }
            }
            Vector2 Across(int i)
            {
                var d = profile[i + 1] - profile[i];
                return new Vector2(-d.y, d.x).normalized;
            }
            for (int i = 0; i + 1 < profile.Length; i++)
            {
                var flat = Across(i);
                var first = smooth && i > 0 && Vector2.Dot(Across(i - 1), flat) > 0.6f ? (Across(i - 1) + flat).normalized : flat;
                var last = smooth && i + 2 < profile.Length && Vector2.Dot(Across(i + 1), flat) > 0.6f ? (Across(i + 1) + flat).normalized : flat;
                int start = points.Count, row = around + 1;
                Ring(profile[i], first);
                Ring(profile[i + 1], last);
                for (int j = 0; j < around; j++)
                {
                    int a = start + j;
                    indices.AddRange(new[] { a, a + 1, a + row, a + 1, a + row + 1, a + row });
                }
            }
            return Finish(points, normals, indices);
        });

        public static Mesh Torus(string name, float radius, float thick, int around = 72, int section = 10) => Once(name, () =>
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var indices = new List<int>();
            for (int i = 0; i <= around; i++)
            {
                float a = i * Mathf.PI * 2 / around;
                var out_ = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                for (int j = 0; j <= section; j++)
                {
                    float b = j * Mathf.PI * 2 / section;
                    var n = out_ * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    points.Add(out_ * radius + n * thick);
                    normals.Add(n);
                }
            }
            int row = section + 1;
            for (int i = 0; i < around; i++)
                for (int j = 0; j < section; j++)
                {
                    int a = i * row + j;
                    indices.AddRange(new[] { a, a + 1, a + row, a + 1, a + row + 1, a + row });
                }
            return Finish(points, normals, indices);
        });

        /// <summary>A plate with round corners and a soft edge, facing -z.</summary>
        public static Mesh Plate(float width, float height, float corner, float thick) => Once($"Plate {width:0.000} {height:0.000} {corner:0.000} {thick:0.0000}", () =>
        {
            const int turn = 8;
            var outline = new List<Vector2>();
            for (int c = 0; c < 4; c++)
            {
                var middle = new Vector2((c == 0 || c == 3 ? 1 : -1) * (width / 2 - corner), (c < 2 ? 1 : -1) * (height / 2 - corner));
                for (int i = 0; i <= turn; i++)
                {
                    float a = (c + i / (float)turn) * Mathf.PI / 2;
                    outline.Add(middle + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * corner);
                }
            }
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var indices = new List<int>();
            int n = outline.Count;
            // Front, a rounded edge in four steps, back.
            void Loop(float inset, float z, float face)
            {
                for (int i = 0; i < n; i++)
                {
                    var p = outline[i];
                    var around = (outline[(i + 1) % n] - outline[(i + n - 1) % n]).normalized;
                    var side = new Vector2(around.y, -around.x);
                    p -= side * inset;
                    points.Add(new Vector3(p.x, p.y, z));
                    normals.Add(new Vector3(side.x * (1 - Mathf.Abs(face)), side.y * (1 - Mathf.Abs(face)), face).normalized);
                }
            }
            float e = thick / 2;
            Loop(e, -e, -1);
            Loop(e * 0.3f, -e * 0.7f, -0.6f);
            Loop(0, 0, 0);
            Loop(e * 0.3f, e * 0.7f, 0.6f);
            Loop(e, e, 1);
            for (int k = 0; k < 4; k++)
                for (int i = 0; i < n; i++)
                {
                    int a = k * n + i, b = k * n + (i + 1) % n;
                    indices.AddRange(new[] { a, b, a + n, b, b + n, a + n });
                }
            points.Add(new Vector3(0, 0, -e));
            normals.Add(Vector3.back);
            points.Add(new Vector3(0, 0, e));
            normals.Add(Vector3.forward);
            for (int i = 0; i < n; i++)
            {
                indices.AddRange(new[] { 5 * n, (i + 1) % n, i });
                indices.AddRange(new[] { 5 * n + 1, 4 * n + i, 4 * n + (i + 1) % n });
            }
            return Finish(points, normals, indices);
        });

        /// <summary>One half of a pair of scissors: blade up, handle down, turning around the origin, flat in the xy plane.</summary>
        public static Mesh Blade => Once("Blade", () =>
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var indices = new List<int>();
            // Blade: a long wedge. Sizes in units of the whole pair, about 1 tall.
            var blade = new[] { new Vector2(-0.045f, -0.06f), new Vector2(0.05f, -0.04f), new Vector2(0.055f, 0.12f), new Vector2(0.012f, 0.56f), new Vector2(-0.004f, 0.57f), new Vector2(-0.008f, 0.1f) };
            Slab(points, normals, indices, blade, 0.018f);
            var shank = new[] { new Vector2(-0.045f, -0.06f), new Vector2(-0.115f, -0.2f), new Vector2(-0.075f, -0.215f), new Vector2(0.05f, -0.04f) };
            Slab(points, normals, indices, shank, 0.018f);
            // Handle: an oval loop.
            var centre = new Vector2(-0.135f, -0.335f);
            const int around = 28, section = 8;
            int start = points.Count;
            for (int i = 0; i <= around; i++)
            {
                float a = i * Mathf.PI * 2 / around;
                var spoke = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                var middle = new Vector3(centre.x + spoke.x * 0.085f, centre.y + spoke.y * 0.135f, 0);
                for (int j = 0; j <= section; j++)
                {
                    float b = j * Mathf.PI * 2 / section;
                    var n = spoke * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                    points.Add(middle + n * 0.021f);
                    normals.Add(n);
                }
            }
            for (int i = 0; i < around; i++)
                for (int j = 0; j < section; j++)
                {
                    int a = start + i * (section + 1) + j;
                    indices.AddRange(new[] { a, a + section + 1, a + 1, a + 1, a + section + 1, a + section + 2 });
                }
            return Finish(points, normals, indices);
        });

        static void Slab(List<Vector3> points, List<Vector3> normals, List<int> indices, Vector2[] outline, float thick)
        {
            int n = outline.Length;
            for (int side = -1; side <= 1; side += 2)
            {
                int start = points.Count;
                foreach (var p in outline)
                {
                    points.Add(new Vector3(p.x, p.y, side * thick / 2));
                    normals.Add(new Vector3(0, 0, side));
                }
                for (int i = 1; i + 1 < n; i++)
                    indices.AddRange(side < 0 ? new[] { start, start + i + 1, start + i } : new[] { start, start + i, start + i + 1 });
            }
            for (int i = 0; i < n; i++)
            {
                var a = outline[i];
                var b = outline[(i + 1) % n];
                var d = (b - a).normalized;
                var normal = new Vector3(d.y, -d.x, 0);
                int start = points.Count;
                points.Add(new Vector3(a.x, a.y, -thick / 2));
                points.Add(new Vector3(b.x, b.y, -thick / 2));
                points.Add(new Vector3(b.x, b.y, thick / 2));
                points.Add(new Vector3(a.x, a.y, thick / 2));
                for (int k = 0; k < 4; k++) normals.Add(normal);
                indices.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }
        }

        /// <summary>A square that carries a glow, one unit wide, facing -z.</summary>
        public static Mesh Card => Once("Card", () =>
        {
            var mesh = new Mesh();
            mesh.SetVertices(new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) });
            mesh.SetUVs(0, new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up });
            mesh.SetColors(new[] { Color.white, Color.white, Color.white, Color.white });
            mesh.SetIndices(new[] { 0, 2, 1, 0, 3, 2 }, MeshTopology.Triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        });

        /// <summary>The inside of a box standing on y = 0, for a room when the headset has none to offer.</summary>
        public static Mesh Inside(Vector3 size) => Once($"Inside {size}", () =>
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var indices = new List<int>();
            void Wall(Vector3 middle, Vector3 right, Vector3 up)
            {
                var normal = Vector3.Cross(up, right).normalized;
                if (Vector3.Dot(normal, new Vector3(0, size.y / 2, 0) - middle) < 0) normal = -normal;
                int start = points.Count;
                points.AddRange(new[] { middle - right - up, middle + right - up, middle + right + up, middle - right + up });
                for (int i = 0; i < 4; i++) normals.Add(normal);
                indices.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }
            Vector3 x = Vector3.right * size.x / 2, y = Vector3.up * size.y / 2, z = Vector3.forward * size.z / 2;
            Wall(y - z, x, y);
            Wall(y + z, x, y);
            Wall(y - x, z, y);
            Wall(y + x, z, y);
            Wall(Vector3.zero, x, z);
            Wall(y * 2, x, z);
            return Finish(points, normals, indices);
        });

        static Mesh Finish(List<Vector3> points, List<Vector3> normals, List<int> indices)
        {
            var mesh = new Mesh();
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetIndices(indices, MeshTopology.Triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static GameObject Put(Transform parent, string name, Mesh mesh, Material material, bool shadow = true)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return g;
        }
    }
}
