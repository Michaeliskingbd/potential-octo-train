using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace NeonRhythm.Editor
{
    public static class ProceduralMeshFactory
    {
        public static Mesh CreateOrLoadTileMesh(string assetPath)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null) return existing;

            // Unit cube (-0.5..0.5) whose top face (+Y) has 0..1 UV coordinates for SDF border & emblem
            Mesh mesh = new Mesh();
            mesh.name = "NeonTileMesh";

            Vector3[] verts = new Vector3[]
            {
                // Top (+Y)
                new Vector3(-0.5f,  0.5f, -0.5f),
                new Vector3( 0.5f,  0.5f, -0.5f),
                new Vector3( 0.5f,  0.5f,  0.5f),
                new Vector3(-0.5f,  0.5f,  0.5f),
                // Front (-Z, facing camera)
                new Vector3(-0.5f, -0.5f, -0.5f),
                new Vector3( 0.5f, -0.5f, -0.5f),
                new Vector3( 0.5f,  0.5f, -0.5f),
                new Vector3(-0.5f,  0.5f, -0.5f),
                // Left (-X)
                new Vector3(-0.5f, -0.5f,  0.5f),
                new Vector3(-0.5f, -0.5f, -0.5f),
                new Vector3(-0.5f,  0.5f, -0.5f),
                new Vector3(-0.5f,  0.5f,  0.5f),
                // Right (+X)
                new Vector3( 0.5f, -0.5f, -0.5f),
                new Vector3( 0.5f, -0.5f,  0.5f),
                new Vector3( 0.5f,  0.5f,  0.5f),
                new Vector3( 0.5f,  0.5f, -0.5f),
                // Back (+Z)
                new Vector3( 0.5f, -0.5f,  0.5f),
                new Vector3(-0.5f, -0.5f,  0.5f),
                new Vector3(-0.5f,  0.5f,  0.5f),
                new Vector3( 0.5f,  0.5f,  0.5f)
            };

            Vector3[] norms = new Vector3[]
            {
                Vector3.up, Vector3.up, Vector3.up, Vector3.up,
                Vector3.back, Vector3.back, Vector3.back, Vector3.back,
                Vector3.left, Vector3.left, Vector3.left, Vector3.left,
                Vector3.right, Vector3.right, Vector3.right, Vector3.right,
                Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward
            };

            Vector2[] uvs = new Vector2[]
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f)
            };

            int[] tris = new int[]
            {
                0, 3, 2, 0, 2, 1,
                4, 7, 6, 4, 6, 5,
                8, 11, 10, 8, 10, 9,
                12, 15, 14, 12, 14, 13,
                16, 19, 18, 16, 18, 17
            };

            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();

            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }

        public static Mesh CreateOrLoadQuadMesh(string assetPath)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null) return existing;

            Mesh mesh = new Mesh();
            mesh.name = "NeonQuadMesh";
            mesh.vertices = new Vector3[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3( 0.5f, -0.5f, 0f),
                new Vector3( 0.5f,  0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f)
            };
            mesh.normals = new Vector3[]
            {
                Vector3.back, Vector3.back, Vector3.back, Vector3.back
            };
            mesh.uv = new Vector2[]
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f)
            };
            mesh.triangles = new int[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();

            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }

        public static Mesh CreateOrLoadCrystalMountainMesh(string assetPath, int seed)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null) return existing;

            System.Random rng = new System.Random(seed);
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            int peakCount = 4;
            for (int p = 0; p < peakCount; p++)
            {
                float cx = ((float)rng.NextDouble() - 0.5f) * 1.4f;
                float cz = ((float)rng.NextDouble() - 0.5f) * 1.4f;
                float radius = 0.7f + (float)rng.NextDouble() * 0.75f;
                float height = 1.0f + (float)rng.NextDouble() * 2.1f;
                int sides = 5;

                Vector3 apex = new Vector3(
                    cx + ((float)rng.NextDouble() - 0.5f) * 0.35f,
                    height,
                    cz + ((float)rng.NextDouble() - 0.5f) * 0.35f);

                Vector3[] basePts = new Vector3[sides];
                for (int i = 0; i < sides; i++)
                {
                    float angle = (i / (float)sides) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.3f;
                    float r = radius * (0.75f + (float)rng.NextDouble() * 0.45f);
                    basePts[i] = new Vector3(cx + Mathf.Cos(angle) * r, 0f, cz + Mathf.Sin(angle) * r);
                }

                for (int i = 0; i < sides; i++)
                {
                    Vector3 b0 = basePts[i];
                    Vector3 b1 = basePts[(i + 1) % sides];
                    int vStart = verts.Count;
                    verts.Add(b0);
                    verts.Add(apex);
                    verts.Add(b1);
                    tris.Add(vStart);
                    tris.Add(vStart + 1);
                    tris.Add(vStart + 2);
                }
            }

            Mesh mesh = new Mesh();
            mesh.name = "CrystalMountain_" + seed;
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }

        public static Mesh CreateOrLoadCrystalShardMesh(string assetPath)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null) return existing;

            Vector3 top = new Vector3(0f, 0.85f, 0f);
            Vector3 bottom = new Vector3(0f, -0.65f, 0f);
            Vector3[] ring = new Vector3[]
            {
                new Vector3( 0.45f, 0f,  0f),
                new Vector3( 0f,    0f,  0.45f),
                new Vector3(-0.45f, 0f,  0f),
                new Vector3( 0f,    0f, -0.45f)
            };

            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = ring[i];
                Vector3 b = ring[(i + 1) % 4];

                int v0 = verts.Count;
                verts.Add(a); verts.Add(top); verts.Add(b);
                tris.Add(v0); tris.Add(v0 + 1); tris.Add(v0 + 2);

                int v1 = verts.Count;
                verts.Add(b); verts.Add(bottom); verts.Add(a);
                tris.Add(v1); tris.Add(v1 + 1); tris.Add(v1 + 2);
            }

            Mesh mesh = new Mesh();
            mesh.name = "CrystalShardMesh";
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }
    }
}
