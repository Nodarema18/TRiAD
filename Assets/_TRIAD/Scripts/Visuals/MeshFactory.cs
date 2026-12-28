using System.Collections.Generic;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>One cross-section of a lofted shape.</summary>
    public readonly struct LoftRing
    {
        public LoftRing(float y, float halfWidth, float halfDepth, float forward)
        {
            Y = y;
            HalfWidth = halfWidth;
            HalfDepth = halfDepth;
            Forward = forward;
        }

        public float Y { get; }
        public float HalfWidth { get; }
        public float HalfDepth { get; }
        public float Forward { get; }
    }

    /// <summary>Smooth shapes for bodies and clothing, built from stacked cross-sections.</summary>
    public static class MeshFactory
    {
        private const int Segments = 14;

        /// <param name="squareness">2 gives ellipses; higher values give boxier sections.</param>
        public static Mesh Loft(string name, float squareness, params LoftRing[] rings)
        {
            List<Vector3> vertices = new List<Vector3>();
            List<int> triangles = new List<int>();
            float power = 2f / squareness;

            for (int r = 0; r < rings.Length; r++)
            {
                for (int s = 0; s < Segments; s++)
                {
                    float angle = s * Mathf.PI * 2f / Segments;
                    float x = Shape(Mathf.Cos(angle), power) * rings[r].HalfWidth;
                    float z = Shape(Mathf.Sin(angle), power) * rings[r].HalfDepth + rings[r].Forward;
                    vertices.Add(new Vector3(x, rings[r].Y, z));
                }
            }

            for (int r = 0; r < rings.Length - 1; r++)
            {
                for (int s = 0; s < Segments; s++)
                {
                    int next = (s + 1) % Segments;
                    int a = r * Segments + s;
                    int b = r * Segments + next;
                    int c = a + Segments;
                    int d = b + Segments;
                    AddTriangle(triangles, a, c, b);
                    AddTriangle(triangles, b, c, d);
                }
            }

            AddCap(vertices, triangles, rings[0], 0, false);
            AddCap(vertices, triangles, rings[rings.Length - 1], (rings.Length - 1) * Segments, true);

            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static float Shape(float value, float power)
        {
            return Mathf.Sign(value) * Mathf.Pow(Mathf.Abs(value), power);
        }

        private static void AddCap(List<Vector3> vertices, List<int> triangles, LoftRing ring, int first, bool top)
        {
            int center = vertices.Count;
            vertices.Add(new Vector3(0f, ring.Y, ring.Forward));
            for (int s = 0; s < Segments; s++)
            {
                int a = first + s;
                int b = first + (s + 1) % Segments;
                if (top)
                {
                    AddTriangle(triangles, center, b, a);
                }
                else
                {
                    AddTriangle(triangles, center, a, b);
                }
            }
        }

        private static void AddTriangle(List<int> triangles, int a, int b, int c)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }
    }
}
