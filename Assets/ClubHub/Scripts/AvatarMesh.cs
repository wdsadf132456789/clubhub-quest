using System.Collections.Generic;
using UnityEngine;

namespace ClubHub
{
    // Geometry is built once on equip. Each part uses the same opaque vertex-color material.
    internal sealed class AvatarMesh
    {
        readonly List<Vector3> points = new(2048), normals = new(2048);
        readonly List<Color32> colors = new(2048);
        readonly List<int> indices = new(12288);

        void Vertex(Vector3 p, Vector3 n, Color32 color)
        {
            points.Add(p);
            normals.Add(n);
            colors.Add(color);
        }

        void Triangle(int a, int b, int c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }

        // Join the last two cross-sections, including the seam.
        void Join(int count)
        {
            int start = points.Count - count * 2;
            for (int i = 0; i < count; ++i)
            {
                int a = start + i, b = start + (i + 1) % count;
                Triangle(a, b, a + count);
                Triangle(b, b + count, a + count);
            }
        }

        public void Ball(Vector3 center, Vector3 r, Color32 color, float tilt = 0, int sides = 12, int rings = 7) =>
            Ellipsoid(center, r, color, Quaternion.AngleAxis(tilt, Vector3.forward), sides, rings);

        void Ellipsoid(Vector3 center, Vector3 r, Color32 color, Quaternion rotation, int sides, int rings)
        {
            int start = points.Count;
            Vertex(center - rotation * Vector3.up * r.y, rotation * Vector3.down, color);
            for (int row = 1; row < rings; ++row)
            {
                float t = Mathf.PI * ((float)row / rings - .5f);
                float y = Mathf.Sin(t), w = Mathf.Cos(t);
                for (int i = 0; i < sides; ++i)
                {
                    float a = i * 2 * Mathf.PI / sides;
                    float x = w * Mathf.Sin(a), z = w * Mathf.Cos(a);
                    var p = new Vector3(x * r.x, y * r.y, z * r.z);
                    var n = new Vector3(x / r.x, y / r.y, z / r.z).normalized;
                    Vertex(center + rotation * p, rotation * n, color);
                }
                if (row > 1) Join(sides);
            }
            int top = points.Count;
            Vertex(center + rotation * Vector3.up * r.y, rotation * Vector3.up, color);
            for (int i = 0; i < sides; ++i)
            {
                int next = (i + 1) % sides;
                Triangle(start, start + next + 1, start + i + 1);
                Triangle(top, top - sides + i, top - sides + next);
            }
        }

        public void Stroke(Vector3 from, Vector3 to, float thickness, Color32 color) =>
            Ellipsoid((from + to) * .5f, new Vector3(thickness, (to - from).magnitude * .5f + thickness, thickness),
                color, Quaternion.FromToRotation(Vector3.up, to - from), 7, 5);

        public void Dot(Vector3 position, float radius, Color32 color) =>
            Ball(position, Vector3.one * radius, color, 0, 8, 5);

        // A flat or elliptical band around the Y axis. Sloping sides allow cuffs and brims.
        public void Band(Vector3 center, float h, float x, float z, Color32 color, float topScale = 1f, int sides = 20)
        {
            int start = points.Count;
            for (int row = 0; row <= 1; ++row)
            {
                float scale = row == 0 ? 1f : topScale;
                for (int i = 0; i < sides; ++i)
                {
                    float a = i * 2 * Mathf.PI / sides;
                    float dx = Mathf.Sin(a), dz = Mathf.Cos(a);
                    var p = new Vector3(x * dx * scale, (row - .5f) * h, z * dz * scale);
                    Vertex(center + p, new Vector3(dx / x, (1f - topScale) / h, dz / z).normalized, color);
                }
            }
            Join(sides);
            for (int i = 1; i < sides - 1; ++i)
            {
                Triangle(start, start + i + 1, start + i);
                Triangle(start + sides, start + sides + i, start + sides + i + 1);
            }
        }

        // Ring or arc in the XY plane. Used for wire frames, smile lines and charms.
        public void Arc(Vector3 center, float x, float y, float thickness, Color32 color,
            float from = 0, float to = 360, int steps = 18, float tilt = 0)
        {
            var rotation = Quaternion.AngleAxis(tilt, Vector3.forward);
            for (int i = 0; i <= steps; ++i)
            {
                float t = Mathf.Lerp(from, to, (float)i / steps) * Mathf.Deg2Rad;
                float dx = Mathf.Cos(t), dy = Mathf.Sin(t);
                Vector3 edge = new Vector3(dx / x, dy / y, 0).normalized;
                for (int j = 0; j < 6; ++j)
                {
                    float a = j * Mathf.PI / 3;
                    var n = edge * Mathf.Cos(a) - Vector3.forward * Mathf.Sin(a);
                    var p = new Vector3(x * dx, y * dy, 0);
                    Vertex(center + rotation * (p + n * thickness), rotation * n, color);
                }
                if (i > 0) Join(6);
            }
        }

        public void Star(Vector3 center, float radius, int tips, Color32 color, float inner = .5f)
        {
            int start = points.Count;
            Vertex(center + Vector3.forward * radius * .18f, Vector3.forward, color);
            for (int i = 0; i < 2 * tips; ++i)
            {
                float a = i * Mathf.PI / tips;
                var dir = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0);
                Vertex(center + dir * (i % 2 == 0 ? radius : radius * inner),
                    (Vector3.forward + dir * .25f).normalized, color);
                Triangle(start, start + 1 + i, start + 1 + (i + 1) % (2 * tips));
            }
        }

        public void Finish(Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            points.Clear();
            normals.Clear();
            colors.Clear();
            indices.Clear();
        }
    }
}
