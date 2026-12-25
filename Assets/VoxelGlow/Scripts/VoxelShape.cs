using System;
using System.Collections.Generic;
using UnityEngine;

namespace VoxelGlow
{
    /// <summary>
    /// A shape made of simple solid parts (ellipsoids and tapered capsules) described by
    /// signed distance: negative inside, positive outside. VoxelMesher samples it on a grid.
    /// Parts added later win when parts overlap, so details such as eyes go last.
    /// </summary>
    public class VoxelShape
    {
        public delegate Color Paint(Vector3 point, Color baseColor);

        struct Part
        {
            public Func<Vector3, float> distance;
            public Color color;
            public Paint paint;
            public bool carve;
        }

        readonly List<Part> parts = new List<Part>();
        Bounds bounds;
        bool hasBounds;

        public Bounds Bounds => bounds;

        /// <summary>Solid part. Grows the shape's bounds.</summary>
        public VoxelShape Add(Func<Vector3, float> distance, Bounds partBounds, Color color, Paint paint = null)
        {
            parts.Add(new Part { distance = distance, color = color, paint = paint });
            if (hasBounds) bounds.Encapsulate(partBounds);
            else { bounds = partBounds; hasBounds = true; }
            return this;
        }

        /// <summary>Recolours whatever solid voxels fall inside it (eyes, hooves, tusks).</summary>
        public VoxelShape Detail(Func<Vector3, float> distance, Color color)
        {
            parts.Add(new Part { distance = distance, color = color, carve = true });
            return this;
        }

        /// <summary>True if the point is inside the shape, with the colour of the last part containing it.</summary>
        public bool Sample(Vector3 point, out Color color)
        {
            bool inside = false;
            color = Color.white;
            foreach (var part in parts)
            {
                if (part.distance(point) > 0f) continue;
                if (part.carve && !inside) continue; // details only recolour existing solid
                inside = true;
                color = part.paint != null ? part.paint(point, part.color) : part.color;
            }
            return inside;
        }

        // ---- Primitives -------------------------------------------------------------

        public VoxelShape Ellipsoid(Vector3 center, Vector3 radii, Color color, Paint paint = null)
        {
            return Add(p => EllipsoidDistance(p, center, radii), new Bounds(center, radii * 2f), color, paint);
        }

        /// <summary>A capsule from a to b whose radius blends from ra to rb.</summary>
        public VoxelShape Capsule(Vector3 a, Vector3 b, float ra, float rb, Color color, Paint paint = null)
        {
            var partBounds = new Bounds(a, Vector3.one * ra * 2f);
            partBounds.Encapsulate(new Bounds(b, Vector3.one * rb * 2f));
            return Add(p => CapsuleDistance(p, a, b, ra, rb), partBounds, color, paint);
        }

        /// <summary>A chain of tapered capsules through the given points (trunks, necks, tails).</summary>
        public VoxelShape Chain(Vector3[] points, float[] radii, Color color, Paint paint = null)
        {
            for (int i = 0; i < points.Length - 1; i++)
                Capsule(points[i], points[i + 1], radii[i], radii[i + 1], color, paint);
            return this;
        }

        public static float EllipsoidDistance(Vector3 p, Vector3 center, Vector3 radii)
        {
            var q = p - center;
            var scaled = new Vector3(q.x / radii.x, q.y / radii.y, q.z / radii.z);
            float minRadius = Mathf.Min(radii.x, Mathf.Min(radii.y, radii.z));
            return (scaled.magnitude - 1f) * minRadius;
        }

        public static float CapsuleDistance(Vector3 p, Vector3 a, Vector3 b, float ra, float rb)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            var closest = a + ab * t;
            return Vector3.Distance(p, closest) - Mathf.Lerp(ra, rb, t);
        }

        /// <summary>Mirrors a point across the creature's centre line (x = 0).</summary>
        public static Vector3 Mirror(Vector3 v) => new Vector3(-v.x, v.y, v.z);
    }
}
