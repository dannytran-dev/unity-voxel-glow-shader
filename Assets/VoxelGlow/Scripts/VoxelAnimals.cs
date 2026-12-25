using UnityEngine;

namespace VoxelGlow
{
    /// <summary>
    /// Example creatures built from a handful of ellipsoids and capsules.
    /// Units are metres; +Z is forward and the feet stand on y = 0.
    /// Vertex colour is a tint on top of the material's glow colours.
    /// </summary>
    public static class VoxelAnimals
    {
        static readonly Color Body = Color.white;
        static readonly Color Eye = new Color(0.04f, 0.04f, 0.04f, 1f);
        static readonly Color Hoof = new Color(0.45f, 0.45f, 0.45f, 1f);
        static readonly Color Ivory = new Color(2f, 2f, 2f, 0f); // alpha 0 = washed out to white

        public static VoxelShape Elephant()
        {
            var s = new VoxelShape();

            // Body, head and the big round back.
            s.Ellipsoid(new Vector3(0f, 1.8f, -0.1f), new Vector3(1.0f, 0.88f, 1.45f), Body);
            s.Ellipsoid(new Vector3(0f, 2.3f, 1.45f), new Vector3(0.68f, 0.7f, 0.6f), Body);

            // Legs and feet.
            foreach (var x in new[] { -0.55f, 0.55f })
            foreach (var z in new[] { -0.85f, 0.8f })
            {
                s.Capsule(new Vector3(x, 1.5f, z), new Vector3(x, 0.3f, z), 0.33f, 0.35f, Body);
                s.Ellipsoid(new Vector3(x, 0.2f, z + 0.03f), new Vector3(0.38f, 0.2f, 0.4f), Body);
            }

            // Trunk, curling forward at the tip.
            s.Chain(
                new[]
                {
                    new Vector3(0f, 2.15f, 1.9f), new Vector3(0f, 1.65f, 2.25f),
                    new Vector3(0f, 1.05f, 2.35f), new Vector3(0f, 0.62f, 2.5f),
                    new Vector3(0f, 0.55f, 2.75f),
                },
                new[] { 0.3f, 0.24f, 0.19f, 0.16f, 0.15f }, Body);

            // Ears: flat ovals either side of the head.
            foreach (var side in new[] { -1f, 1f })
                s.Ellipsoid(new Vector3(side * 0.78f, 2.3f, 1.15f), new Vector3(0.14f, 0.72f, 0.58f), Body);

            // Tail with a tuft.
            s.Capsule(new Vector3(0f, 2.0f, -1.45f), new Vector3(0f, 1.05f, -1.78f), 0.09f, 0.08f, Body);
            s.Ellipsoid(new Vector3(0f, 0.98f, -1.8f), new Vector3(0.12f, 0.16f, 0.12f), Body);

            // Tusks (added as solid parts in ivory so they stick out of the head).
            foreach (var side in new[] { -1f, 1f })
                s.Capsule(new Vector3(side * 0.32f, 1.9f, 1.85f), new Vector3(side * 0.36f, 1.35f, 2.45f), 0.08f, 0.06f, Ivory);

            // Details that recolour the surface.
            foreach (var side in new[] { -1f, 1f })
                s.Detail(p => VoxelShape.EllipsoidDistance(p, new Vector3(side * 0.43f, 2.5f, 1.93f), new Vector3(0.12f, 0.14f, 0.12f)), Eye);
            foreach (var x in new[] { -0.55f, 0.55f })
            foreach (var z in new[] { -0.85f, 0.8f })
                s.Detail(p => p.y < 0.16f && VoxelShape.EllipsoidDistance(p, new Vector3(x, 0.2f, z + 0.03f), new Vector3(0.4f, 0.2f, 0.42f)) <= 0f ? -1f : 1f, Hoof);

            return s;
        }

        public static VoxelShape Giraffe()
        {
            var s = new VoxelShape();
            VoxelShape.Paint spots = GiraffeSpots;

            // Body: a slightly raised chest and a lower rump.
            s.Ellipsoid(new Vector3(0f, 2.55f, -0.35f), new Vector3(0.5f, 0.55f, 0.85f), Body, spots);
            s.Ellipsoid(new Vector3(0f, 2.75f, 0.45f), new Vector3(0.55f, 0.62f, 0.75f), Body, spots);

            // Long legs with hooves.
            foreach (var x in new[] { -0.28f, 0.28f })
            foreach (var z in new[] { -0.75f, 0.75f })
            {
                s.Capsule(new Vector3(x, 2.4f, z), new Vector3(x, 1.25f, z), 0.15f, 0.12f, Body, spots);
                s.Capsule(new Vector3(x, 1.25f, z), new Vector3(x, 0.15f, z + 0.03f), 0.12f, 0.1f, Body);
                s.Ellipsoid(new Vector3(x, 0.1f, z + 0.05f), new Vector3(0.14f, 0.1f, 0.16f), Hoof);
            }

            // Neck, head and muzzle.
            s.Capsule(new Vector3(0f, 3.0f, 0.85f), new Vector3(0f, 4.6f, 1.45f), 0.33f, 0.17f, Body, spots);
            s.Ellipsoid(new Vector3(0f, 4.75f, 1.72f), new Vector3(0.22f, 0.23f, 0.42f), Body);
            s.Ellipsoid(new Vector3(0f, 4.6f, 2.05f), new Vector3(0.17f, 0.16f, 0.2f), Body);

            // Mane down the back of the neck.
            s.Capsule(new Vector3(0f, 3.2f, 0.62f), new Vector3(0f, 4.65f, 1.28f), 0.09f, 0.07f, Hoof);

            // Ossicones (the horns) and ears.
            foreach (var side in new[] { -1f, 1f })
            {
                s.Capsule(new Vector3(side * 0.1f, 4.9f, 1.6f), new Vector3(side * 0.12f, 5.2f, 1.55f), 0.07f, 0.07f, Body);
                s.Ellipsoid(new Vector3(side * 0.12f, 5.24f, 1.55f), new Vector3(0.1f, 0.1f, 0.1f), Hoof);
                s.Capsule(new Vector3(side * 0.2f, 4.88f, 1.55f), new Vector3(side * 0.42f, 4.98f, 1.45f), 0.07f, 0.06f, Body);
            }

            // Tail with a dark tuft.
            s.Capsule(new Vector3(0f, 2.75f, -1.15f), new Vector3(0f, 1.8f, -1.4f), 0.07f, 0.06f, Body);
            s.Ellipsoid(new Vector3(0f, 1.72f, -1.42f), new Vector3(0.1f, 0.16f, 0.1f), Hoof);

            foreach (var side in new[] { -1f, 1f })
                s.Detail(p => VoxelShape.EllipsoidDistance(p, new Vector3(side * 0.2f, 4.83f, 1.82f), new Vector3(0.08f, 0.09f, 0.09f)), Eye);

            return s;
        }

        /// <summary>
        /// Giraffe patches: darker cells separated by bright lines, from 3D cellular noise.
        /// A voxel is a line where its two nearest cell points are almost equally far away.
        /// </summary>
        static Color GiraffeSpots(Vector3 p, Color baseColor)
        {
            const float cellSize = 0.38f;
            var q = p / cellSize;
            var cell = Vector3Int.FloorToInt(q);
            float nearest = float.MaxValue, second = float.MaxValue;

            for (int z = -1; z <= 1; z++)
            for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
            {
                var c = cell + new Vector3Int(x, y, z);
                var point = (Vector3)c + CellOffset(c);
                float d = (q - point).sqrMagnitude;
                if (d < nearest) { second = nearest; nearest = d; }
                else if (d < second) second = d;
            }

            float gap = Mathf.Sqrt(second) - Mathf.Sqrt(nearest);
            return gap < 0.22f ? baseColor : baseColor * new Color(0.42f, 0.42f, 0.42f, 1f);
        }

        static Vector3 CellOffset(Vector3Int c)
        {
            float Rand(int salt)
            {
                unchecked
                {
                    uint h = (uint)(c.x * 73856093 ^ c.y * 19349663 ^ c.z * 83492791 ^ salt * 2654435761);
                    h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                    return (h & 0xFFFF) / 65535f;
                }
            }
            return new Vector3(Rand(1), Rand(2), Rand(3)) * 0.8f + Vector3.one * 0.1f;
        }
    }
}
