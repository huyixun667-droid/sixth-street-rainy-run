using UnityEngine;

namespace ZenlessRunner
{
    public static class StreetscapePolish
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ShadowColorId = Shader.PropertyToID("_ShadowColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly Color[] CrownColors =
        {
            new Color(0.64f, 0.32f, 0.16f),
            new Color(0.77f, 0.43f, 0.19f),
            new Color(0.85f, 0.56f, 0.25f),
            new Color(0.91f, 0.65f, 0.31f)
        };

        // Each shared spray contains many folded, lobed leaves in one mesh.
        private static readonly Mesh[] LeafSprays = new Mesh[4];

        public static void BuildTree(Transform root, int seed, Material trunk, Material leaves)
        {
            var random = new System.Random(seed);
            root.localRotation = Quaternion.Euler(0f, random.Next(360), 0f);
            BuildTreePit(root, trunk);
            Vector3 fork = new Vector3(0.07f, 2.2f, -0.06f);
            AddBranch(root, "Street tree trunk", Vector3.zero, fork, 0.25f, trunk);
            AddBranch(root, "Central leader", fork, new Vector3(-0.18f, 4.95f, 0.12f), 0.16f, trunk);
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_SpecColor", Color.black);
            properties.SetFloat("_OutlineWidth", 0f);
            properties.SetFloat("_RimIntensity", 0.035f);
            for (int i = 0; i < 8; i++)
            {
                float height = i / 7f;
                float angle = i * 2.4f + (float)random.NextDouble() * 0.45f;
                Vector3 lateral = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 shoulder = Vector3.Lerp(fork, new Vector3(-0.18f, 4.95f, 0.12f), height);
                Vector3 elbow = shoulder + lateral * Mathf.Lerp(0.46f, 0.19f, height) + Vector3.up * 0.35f;
                Vector3 tip = elbow + lateral * Mathf.Lerp(0.39f, 0.09f, height) + Vector3.up * 0.65f;
                AddBranch(root, "Bough", shoulder, elbow, 0.115f - height * 0.06f, trunk);
                AddBranch(root, "Branch tip", elbow, tip, 0.07f - height * 0.035f, trunk);
                int variant = i % LeafSprays.Length;
                if (!LeafSprays[variant]) LeafSprays[variant] = BuildLeafSpray(4201 + variant);
                var spray = new GameObject("Autumn foliage");
                spray.transform.SetParent(root, false);
                spray.transform.localPosition = tip;
                spray.transform.localRotation = Quaternion.Euler(0f, random.Next(360), 0f);
                spray.transform.localScale = Vector3.one * Mathf.Lerp(1.03f, 0.89f, height);
                spray.AddComponent<MeshFilter>().sharedMesh = LeafSprays[variant];
                var renderer = spray.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = leaves;
                properties.SetColor(BaseColorId, CrownColors[i / 2]);
                properties.SetColor(ShadowColorId, new Color(0.77f, 0.61f, 0.47f));
                properties.SetColor("_OutlineColor", CrownColors[i / 2] * new Color(0.72f, 0.63f, 0.59f));
                renderer.SetPropertyBlock(properties);
            }
        }

        private static Mesh treeGrate;
        private static Mesh fallenLeaves;

        public static void BuildTreePit(Transform root, Material material)
        {
            if (!treeGrate || !fallenLeaves)
            {
                var vertices = new System.Collections.Generic.List<Vector3>();
                var triangles = new System.Collections.Generic.List<int>();
                void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
                {
                    int n = vertices.Count;
                    vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                    triangles.Add(n); triangles.Add(n + 1); triangles.Add(n + 2);
                    triangles.Add(n); triangles.Add(n + 2); triangles.Add(n + 3);
                }
                void Strip(float x, float z, float w, float l)
                {
                    Quad(new Vector3(x, 0f, z), new Vector3(x, 0f, z + l),
                        new Vector3(x + w, 0f, z + l), new Vector3(x + w, 0f, z));
                }
                Strip(-0.64f, -0.76f, 1.28f, 0.06f);
                Strip(-0.64f, 0.7f, 1.28f, 0.06f);
                Strip(-0.64f, -0.7f, 0.06f, 1.4f);
                Strip(0.58f, -0.7f, 0.06f, 1.4f);
                for (int i = -5; i <= 5; i++)
                {
                    float x = i * 0.11f;
                    if (Mathf.Abs(i) > 1) Strip(x, -0.70f, 0.05f, 1.4f);
                    else
                    {
                        Strip(x, -0.70f, 0.05f, 0.49f);
                        Strip(x, 0.21f, 0.05f, 0.49f);
                    }
                }
                treeGrate = new Mesh { name = "Cast iron tree grate" };
                treeGrate.SetVertices(vertices); treeGrate.SetTriangles(triangles, 0);
                treeGrate.RecalculateNormals(); treeGrate.UploadMeshData(true);
                vertices.Clear(); triangles.Clear();
                var random = new System.Random(281);
                for (int i = 0; i < 11; i++)
                {
                    float theta = (float)random.NextDouble() * Mathf.PI * 2f;
                    var axis = new Vector3(Mathf.Cos(theta), 0f, Mathf.Sin(theta));
                    var center = axis * (0.38f + 0.58f * (float)random.NextDouble());
                    var width = Vector3.Cross(Vector3.up, axis) * 0.037f;
                    var length = axis * 0.074f;
                    Quad(center - length, center - width, center + length, center + width);
                }
                fallenLeaves = new Mesh { name = "Scattered autumn leaves" };
                fallenLeaves.SetVertices(vertices); fallenLeaves.SetTriangles(triangles, 0);
                fallenLeaves.RecalculateNormals(); fallenLeaves.UploadMeshData(true);
            }
            void Place(Mesh mesh, float lift, Color tint)
            {
                var piece = new GameObject(mesh.name);
                piece.transform.SetParent(root, false);
                piece.transform.localRotation = Quaternion.Inverse(root.localRotation);
                piece.transform.localPosition = Vector3.up * lift;
                piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = piece.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                var block = new MaterialPropertyBlock();
                block.SetColor(BaseColorId, tint);
                block.SetColor("_Color", tint);
                block.SetFloat("_OutlineWidth", 0f);
                renderer.SetPropertyBlock(block);
            }
            Place(treeGrate, 0.018f, new Color(0.29f, 0.28f, 0.27f));
            Place(fallenLeaves, 0.025f, new Color(0.78f, 0.42f, 0.15f));
        }
        private static Mesh BuildLeafSpray(int seed)
        {
            var random = new System.Random(seed);
            var vertices = new System.Collections.Generic.List<Vector3>();
            var indices = new System.Collections.Generic.List<int>();
            for (int i = 0; i < 100; i++)
            {
                float azimuth = (float)random.NextDouble() * 2f * Mathf.PI;
                float y = (float)random.NextDouble() * 2f - 1f;
                float ring = Mathf.Sqrt(1f - y * y);
                Vector3 outward = new Vector3(ring * Mathf.Cos(azimuth), y, ring * Mathf.Sin(azimuth));
                Vector3 center = Vector3.Scale(outward, new Vector3(0.94f, 0.72f, 0.86f))
                    * (0.55f + 0.45f * (float)random.NextDouble());
                Vector3 normal = (outward + Vector3.up * 0.35f).normalized;
                Quaternion orientation = Quaternion.LookRotation(normal)
                    * Quaternion.Euler(0f, 0f, (float)random.NextDouble() * 360f);
                float radius = 0.17f + 0.13f * (float)random.NextDouble();
                int start = vertices.Count;
                vertices.Add(center + normal * radius * 0.19f);
                const int contour = 10;
                for (int k = 0; k < contour; k++)
                {
                    float a = k * (2f * Mathf.PI / contour);
                    float extent = radius * ((k % 2 == 0) ? 1f : 0.56f);
                    vertices.Add(center + orientation * new Vector3(Mathf.Cos(a) * extent,
                        Mathf.Sin(a) * extent * 1.23f, 0f));
                    indices.Add(start);
                    indices.Add(start + 1 + k);
                    indices.Add(start + 1 + (k + 1) % contour);
                }
            }
            var mesh = new Mesh { name = "Folded autumn leaf spray" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        public static void BuildStorefront(Transform parent, Vector3 windowCenter, int side, Material glow, Material frame)
        {
            AddVisual(parent, PrimitiveType.Cube, "Window Surround", windowCenter,
                new Vector3(0.13f, 1.76f, 6.2f), frame);

            float faceOffset = -Mathf.Sign(side) * 0.085f;
            var properties = new MaterialPropertyBlock();
            for (int pane = 0; pane < 3; pane++)
            {
                Vector3 center = windowCenter + new Vector3(faceOffset, 0f, (pane - 1) * 1.92f);
                var glazing = AddVisual(parent, PrimitiveType.Cube, "Warm Window Pane", center,
                    new Vector3(0.05f, 1.42f, 1.76f), glow);
                float intensity = pane == 1 ? 1.55f : 0.92f;
                properties.SetColor(EmissionColorId, new Color(1f, 0.48f, 0.18f) * intensity);
                glazing.SetPropertyBlock(properties);
            }

            AddVisual(parent, PrimitiveType.Cube, "Window Sill",
                windowCenter + new Vector3(faceOffset, -0.83f, 0f), new Vector3(0.29f, 0.12f, 6.34f), frame);
        }

        private static void AddBranch(Transform root, string name, Vector3 start, Vector3 end, float diameter, Material material)
        {
            Vector3 axis = end - start;
            var branch = AddVisual(root, PrimitiveType.Cylinder, name, (start + end) * 0.5f,
                new Vector3(diameter, axis.magnitude * 0.5f, diameter), material);
            branch.transform.localRotation = Quaternion.FromToRotation(Vector3.up, axis);
        }

        private static MeshRenderer AddVisual(Transform parent, PrimitiveType shape, string name,
            Vector3 position, Vector3 size, Material material)
        {
            var visual = GameObject.CreatePrimitive(shape);
            visual.name = name;
            visual.transform.SetParent(parent, false);
            visual.transform.localPosition = position;
            visual.transform.localScale = size;
            if (visual.TryGetComponent(out Collider collider))
            {
                collider.enabled = false;
                if (Application.isPlaying)
                {
                    Object.Destroy(collider);
                }
                else
                {
                    Object.DestroyImmediate(collider);
                }
            }

            var renderer = visual.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }
    }
}
