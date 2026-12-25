using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VoxelGlow
{
    /// <summary>
    /// Turns a VoxelShape into one mesh of cubes, so a whole creature is a single draw call.
    /// Only faces that touch empty space are kept. Every vertex carries the data the
    /// Voxel Glow shader needs: face UV, two random numbers for its voxel, and the voxel centre.
    /// </summary>
    public static class VoxelMesher
    {
        // For each face direction, two axes u and v with Cross(u, v) == normal. Corners go
        // (-u-v), (+u-v), (+u+v), (-u+v), which Unity treats as front-facing (clockwise).
        static readonly Vector3Int[] Normals =
        {
            Vector3Int.right, Vector3Int.left, Vector3Int.up,
            Vector3Int.down, new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1),
        };

        static readonly Vector3[] AxisU =
        {
            Vector3.up, Vector3.forward, Vector3.forward,
            Vector3.right, Vector3.right, Vector3.up,
        };

        static readonly Vector3[] AxisV =
        {
            Vector3.forward, Vector3.up, Vector3.right,
            Vector3.forward, Vector3.up, Vector3.right,
        };

        static readonly Vector2[] FaceUVs =
        {
            new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1),
        };

        public struct Stats
        {
            public int voxels;
            public int faces;
        }

        public static Mesh Build(VoxelShape shape, float voxelSize, int seed, Mesh mesh, out Stats stats)
        {
            var bounds = shape.Bounds;
            var origin = bounds.min - Vector3.one * voxelSize;
            var size = Vector3Int.CeilToInt(bounds.size / voxelSize) + Vector3Int.one * 2;

            var filled = new bool[size.x * size.y * size.z];
            var colors = new Color[filled.Length];
            int Index(int x, int y, int z) => x + size.x * (y + size.y * z);

            stats = default;
            for (int z = 0; z < size.z; z++)
            for (int y = 0; y < size.y; y++)
            for (int x = 0; x < size.x; x++)
            {
                var center = origin + new Vector3(x + 0.5f, y + 0.5f, z + 0.5f) * voxelSize;
                int i = Index(x, y, z);
                filled[i] = shape.Sample(center, out colors[i]);
                if (filled[i]) stats.voxels++;
            }

            bool IsFilled(int x, int y, int z) =>
                x >= 0 && y >= 0 && z >= 0 && x < size.x && y < size.y && z < size.z && filled[Index(x, y, z)];

            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var faceUVs = new List<Vector2>();
            var randoms = new List<Vector2>();
            var centers = new List<Vector3>();
            var vertexColors = new List<Color>();
            var triangles = new List<int>();
            float half = voxelSize * 0.5f;

            for (int z = 0; z < size.z; z++)
            for (int y = 0; y < size.y; y++)
            for (int x = 0; x < size.x; x++)
            {
                if (!filled[Index(x, y, z)]) continue;

                var center = origin + new Vector3(x + 0.5f, y + 0.5f, z + 0.5f) * voxelSize;
                var random = new Vector2(Hash(x, y, z, seed), Hash(x, y, z, seed + 7919));
                var color = colors[Index(x, y, z)];

                for (int f = 0; f < 6; f++)
                {
                    var n = Normals[f];
                    if (IsFilled(x + n.x, y + n.y, z + n.z)) continue;

                    var faceCenter = center + (Vector3)n * half;
                    var u = AxisU[f] * half;
                    var v = AxisV[f] * half;
                    int start = positions.Count;

                    positions.Add(faceCenter - u - v);
                    positions.Add(faceCenter + u - v);
                    positions.Add(faceCenter + u + v);
                    positions.Add(faceCenter - u + v);
                    for (int c = 0; c < 4; c++)
                    {
                        normals.Add(n);
                        faceUVs.Add(FaceUVs[c]);
                        randoms.Add(random);
                        centers.Add(center);
                        vertexColors.Add(color);
                    }

                    triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
                    triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 3);
                    stats.faces++;
                }
            }

            if (mesh == null) mesh = new Mesh { name = "Voxel Mesh" };
            mesh.Clear();
            mesh.indexFormat = positions.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, faceUVs);
            mesh.SetUVs(1, randoms);
            mesh.SetUVs(2, centers);
            mesh.SetColors(vertexColors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Stable 0..1 random number for a voxel, so the shimmer pattern never changes between rebuilds.</summary>
        static float Hash(int x, int y, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)seed * 0x9E3779B9u;
                h ^= (uint)x * 0x85EBCA6Bu;
                h = (h << 13) | (h >> 19);
                h ^= (uint)y * 0xC2B2AE35u;
                h = (h << 13) | (h >> 19);
                h ^= (uint)z * 0x27D4EB2Fu;
                h ^= h >> 16;
                h *= 0x7FEB352Du;
                h ^= h >> 15;
                h *= 0x846CA68Bu;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }
    }
}
