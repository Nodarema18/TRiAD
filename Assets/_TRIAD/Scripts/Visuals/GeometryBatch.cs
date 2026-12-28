using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Triad.Game
{
    /// <summary>
    /// Collects many small static shapes and merges them into a few meshes, grouped by
    /// material and map area. This is what keeps a detailed room cheap to draw.
    /// </summary>
    public sealed class GeometryBatch
    {
        /// <summary>One texture repeat covers this many metres.</summary>
        private const float TextureMetres = 2f;
        private const float ChunkMetres = 20f;

        private readonly Dictionary<Material, int> materialIndex = new Dictionary<Material, int>();
        private readonly Dictionary<int, Chunk> chunks = new Dictionary<int, Chunk>();
        private readonly List<Chunk> ordered = new List<Chunk>();

        public void Box(Vector3 center, Vector3 size, Material material)
        {
            Box(center, size, Quaternion.identity, material);
        }

        public void Box(Vector3 center, Vector3 size, Quaternion rotation, Material material)
        {
            Chunk chunk = ChunkFor(center, material);
            Vector3 half = size * 0.5f;
            Vector3 right = rotation * new Vector3(half.x, 0f, 0f);
            Vector3 up = rotation * new Vector3(0f, half.y, 0f);
            Vector3 forward = rotation * new Vector3(0f, 0f, half.z);

            // Offsets keep textures continuous between neighbouring boxes.
            chunk.Quad(center + forward, right * -1f, up, forward, size.x, size.y, -center.x, center.y, TextureMetres);
            chunk.Quad(center - forward, right, up, forward * -1f, size.x, size.y, center.x, center.y, TextureMetres);
            chunk.Quad(center + right, forward, up, right, size.z, size.y, center.z, center.y, TextureMetres);
            chunk.Quad(center - right, forward * -1f, up, right * -1f, size.z, size.y, -center.z, center.y, TextureMetres);
            chunk.Quad(center + up, right, forward, up, size.x, size.z, center.x, center.z, TextureMetres);
            chunk.Quad(center - up, right, forward * -1f, up * -1f, size.x, size.z, center.x, -center.z, TextureMetres);
        }

        /// <summary>A panel whose texture fills it exactly once, facing along normal.</summary>
        public void Panel(Vector3 center, float width, float height, Vector3 normal, Material material)
        {
            Vector3 right = Quaternion.LookRotation(normal * -1f) * new Vector3(width * 0.5f, 0f, 0f);
            Vector3 up = new Vector3(0f, height * 0.5f, 0f);
            ChunkFor(center, material).Quad(center, right, up, normal, 1f, 1f, 0.5f, 0.5f, 1f);
        }

        /// <summary>An open-ended round pipe.</summary>
        public void Pipe(Vector3 from, Vector3 to, float radius, Material material)
        {
            const int Sides = 10;
            Chunk chunk = ChunkFor((from + to) * 0.5f, material);
            Quaternion rotation = Quaternion.LookRotation(to - from);
            float length = Vector3.Distance(from, to);
            for (int i = 0; i < Sides; i++)
            {
                Vector3 a = rotation * Around(i, Sides);
                Vector3 b = rotation * Around(i + 1, Sides);
                float u = i * 2f * Mathf.PI * radius / Sides / TextureMetres;
                float v = (i + 1) * 2f * Mathf.PI * radius / Sides / TextureMetres;
                chunk.Curved(from + a * radius, from + b * radius, to + a * radius, to + b * radius, a, b, u, v, length / TextureMetres);
            }
        }

        public void Flush(Transform parent)
        {
            foreach (Chunk chunk in ordered)
            {
                chunk.Build(parent);
            }

            ordered.Clear();
            chunks.Clear();
        }

        private static Vector3 Around(int index, int sides)
        {
            float angle = index * Mathf.PI * 2f / sides;
            return new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
        }

        private Chunk ChunkFor(Vector3 position, Material material)
        {
            if (!materialIndex.TryGetValue(material, out int index))
            {
                index = materialIndex.Count;
                materialIndex.Add(material, index);
            }

            int cellX = Mathf.FloorToInt(position.x / ChunkMetres) + 2;
            int cellZ = Mathf.FloorToInt(position.z / ChunkMetres) + 2;
            int floor = position.y < -0.9f ? 1 : 0;
            int key = index * 1000 + cellX * 20 + cellZ * 2 + floor;
            if (!chunks.TryGetValue(key, out Chunk chunk))
            {
                chunk = new Chunk(material);
                chunks.Add(key, chunk);
                ordered.Add(chunk);
            }

            return chunk;
        }

        private sealed class Chunk
        {
            private readonly Material material;
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector3> normals = new List<Vector3>();
            private readonly List<Vector2> uvs = new List<Vector2>();
            private readonly List<int> triangles = new List<int>();

            public Chunk(Material material)
            {
                this.material = material;
            }

            /// <summary>right and up are half extents, as seen from the front of the face.</summary>
            public void Quad(Vector3 center, Vector3 right, Vector3 up, Vector3 normal, float width, float height, float offsetU, float offsetV, float metres)
            {
                int first = vertices.Count;
                Vector3 unit = normal.normalized;
                vertices.Add(center - right - up);
                vertices.Add(center - right + up);
                vertices.Add(center + right + up);
                vertices.Add(center + right - up);
                float left = (offsetU - width * 0.5f) / metres;
                float low = (offsetV - height * 0.5f) / metres;
                float wide = width / metres;
                float tall = height / metres;
                uvs.Add(new Vector2(left, low));
                uvs.Add(new Vector2(left, low + tall));
                uvs.Add(new Vector2(left + wide, low + tall));
                uvs.Add(new Vector2(left + wide, low));
                for (int i = 0; i < 4; i++)
                {
                    normals.Add(unit);
                }

                Triangle(first, first + 1, first + 2);
                Triangle(first, first + 2, first + 3);
            }

            public void Curved(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normalA, Vector3 normalB, float u, float v, float length)
            {
                int first = vertices.Count;
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                vertices.Add(d);
                normals.Add(normalA);
                normals.Add(normalB);
                normals.Add(normalA);
                normals.Add(normalB);
                uvs.Add(new Vector2(u, 0f));
                uvs.Add(new Vector2(v, 0f));
                uvs.Add(new Vector2(u, length));
                uvs.Add(new Vector2(v, length));
                Triangle(first, first + 1, first + 2);
                Triangle(first + 1, first + 3, first + 2);
            }

            public void Build(Transform parent)
            {
                GameObject instance = new GameObject("Batch - " + material.name);
                instance.transform.SetParent(parent, false);
                Mesh mesh = new Mesh();
                mesh.name = instance.name;
                mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                instance.AddComponent<MeshFilter>().sharedMesh = mesh;
                instance.AddComponent<MeshRenderer>().sharedMaterial = material;
            }

            private void Triangle(int a, int b, int c)
            {
                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(c);
            }
        }
    }
}
