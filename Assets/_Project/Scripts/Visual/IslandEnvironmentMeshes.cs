using System.Collections.Generic;
using UnityEngine;

namespace BelowTheFlame.Visual
{
    internal static class IslandEnvironmentMeshes
    {
        public const float ClothTop = 1.77f;
        public const float ClothLength = 0.76f;
        private const float ClothWidth = 0.60f;
        public static Bounds ClothBounds => new Bounds(
            new Vector3(0.39f, ClothTop - ClothLength * 0.5f, 0f),
            new Vector3(ClothWidth, ClothLength, 0.04f));

        public static Mesh CreateCloud()
        {
            var mesh = new Geometry();
            AddLobe(mesh, new Vector3(-0.28f, -0.05f, 0.04f), new Vector3(0.25f, 0.30f, 0.41f));
            AddLobe(mesh, new Vector3(-0.06f, 0.12f, -0.04f), new Vector3(0.29f, 0.40f, 0.49f));
            AddLobe(mesh, new Vector3(0.18f, 0.06f, 0.03f), new Vector3(0.29f, 0.36f, 0.41f));
            AddLobe(mesh, new Vector3(0.36f, -0.10f, -0.02f), new Vector3(0.20f, 0.24f, 0.35f));
            return mesh.Build("Island cloud lobes");
        }

        private static void AddLobe(Geometry mesh, Vector3 center, Vector3 radius)
        {
            const int sides = 10, bands = 5;
            int start = mesh.vertices.Count;
            var low = new Color(0.59f, 0.53f, 0.56f);
            var high = new Color(0.98f, 0.88f, 0.76f);
            for (int row = 0; row <= bands; row++)
            {
                float latitude = Mathf.Lerp(-Mathf.PI / 2f, Mathf.PI / 2f, row / (float)bands);
                for (int col = 0; col < sides; col++)
                {
                    float theta = col * (2f * Mathf.PI / sides);
                    var normal = new Vector3(Mathf.Cos(latitude) * Mathf.Cos(theta),
                        Mathf.Sin(latitude), Mathf.Cos(latitude) * Mathf.Sin(theta));
                    Vector3 point = center + Vector3.Scale(radius, normal);
                    mesh.Add(point, Color.Lerp(low, high, point.y + 0.52f));

                    if (row > 0)
                    {
                        int a = start + (row - 1) * sides + col;
                        int b = start + (row - 1) * sides + (col + 1) % sides;
                        if (row > 1) mesh.Triangle(a, a + sides, b);
                        if (row < bands) mesh.Triangle(b, a + sides, b + sides);
                    }
                }
            }
        }

        public static Mesh CreateBannerStand()
        {
            var mesh = new Geometry();
            var bronze = new Color(0.32f, 0.23f, 0.16f);
            var brass = new Color(0.65f, 0.49f, 0.24f);
            mesh.Box(new Vector3(0f, 0.87f, 0f), new Vector3(0.06f, 1.74f, 0.06f), bronze);
            mesh.Box(new Vector3(0.38f, ClothTop, 0f), new Vector3(0.72f, 0.045f, 0.045f), brass);
            mesh.Box(new Vector3(0f, 0.095f, 0f), new Vector3(0.12f, 0.19f, 0.12f), brass);
            return mesh.Build("Banner stand");
        }

        public static Mesh CreateBannerCloth(out Vector3[] rest)
        {
            const int columns = 6, rows = 8;
            var mesh = new Geometry();
            for (int row = 0; row <= rows; row++)
            {
                float v = row / (float)rows;
                for (int col = 0; col <= columns; col++)
                {
                    float u = col / (float)columns;
                    float point = Mathf.Clamp01((v - 0.77f) / 0.23f);
                    float y = ClothTop - v * ClothLength + Mathf.Abs(2f * u - 1f) * point * 0.14f;
                    mesh.Add(new Vector3(0.09f + u * ClothWidth, y, 0f), Color.white,
                        new Vector2(u, 2f + v));
                    if (col > 0 && row > 0)
                    {
                        int bottomRight = row * (columns + 1) + col;
                        int topRight = bottomRight - columns - 1;
                        mesh.Quad(topRight - 1, bottomRight - 1, bottomRight, topRight);
                    }
                }
            }

            rest = mesh.vertices.ToArray();
            Mesh cloth = mesh.Build("Banner cloth");
            cloth.MarkDynamic();
            cloth.bounds = ClothBounds;
            return cloth;
        }

        public static Mesh CreateRing()
        {
            const int sides = 32, bevels = 6;
            var mesh = new Geometry();
            var dark = new Color(0.30f, 0.20f, 0.12f);
            var gold = new Color(0.88f, 0.66f, 0.34f);
            for (int i = 0; i < sides; i++)
            {
                float angle = i * (Mathf.PI * 2f / sides);
                var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float thickness = i % 8 < 2 ? 0.082f : 0.042f;
                Color color = i % 8 < 2 ? gold : dark;
                for (int j = 0; j < bevels; j++)
                {
                    float bevel = j * (Mathf.PI * 2f / bevels);
                    mesh.Add(outward * (1f + thickness * Mathf.Cos(bevel))
                        + Vector3.up * (thickness * Mathf.Sin(bevel)), color);
                    int next = (i + 1) % sides * bevels;
                    int following = (j + 1) % bevels;
                    mesh.Quad(i * bevels + j, i * bevels + following, next + following, next + j);
                }
            }
            return mesh.Build("Plaza ornament ring");
        }

        private sealed class Geometry
        {
            public readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Color> colors = new List<Color>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private readonly List<int> indices = new List<int>();

            public void Add(Vector3 vertex, Color color, Vector2 texcoord = default)
            {
                vertices.Add(vertex);
                colors.Add(color);
                uv.Add(texcoord);
            }

            public void Triangle(int a, int b, int c)
            {
                indices.Add(a);
                indices.Add(b);
                indices.Add(c);
            }

            public void Quad(int a, int b, int c, int d)
            {
                Triangle(a, b, c);
                Triangle(a, c, d);
            }

            public void Box(Vector3 center, Vector3 size, Color color)
            {
                Vector3 h = size * 0.5f;
                Face(center, new Vector3(h.x, 0, 0), new Vector3(0, h.y, 0), new Vector3(0, 0, h.z), color);
                Face(center, new Vector3(-h.x, 0, 0), new Vector3(0, h.y, 0), new Vector3(0, 0, -h.z), color);
                Face(center, new Vector3(0, 0, -h.z), new Vector3(0, h.y, 0), new Vector3(h.x, 0, 0), color);
                Face(center, new Vector3(0, 0, h.z), new Vector3(0, h.y, 0), new Vector3(-h.x, 0, 0), color);
                Face(center, new Vector3(h.x, 0, 0), new Vector3(0, 0, -h.z), new Vector3(0, h.y, 0), color);
                Face(center, new Vector3(h.x, 0, 0), new Vector3(0, 0, h.z), new Vector3(0, -h.y, 0), color);
            }

            private void Face(Vector3 center, Vector3 right, Vector3 up, Vector3 normal, Color color)
            {
                int start = vertices.Count;
                Vector3 origin = center + normal;
                Add(origin - right - up, color);
                Add(origin + right - up, color);
                Add(origin + right + up, color);
                Add(origin - right + up, color);
                Quad(start, start + 1, start + 2, start + 3);
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateNormals();
                return mesh;
            }
        }
    }
}
