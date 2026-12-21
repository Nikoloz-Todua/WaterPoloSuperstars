using System;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.Profiling;

namespace ToduStudios.WaterPolo
{
    /// <summary>Propagates a shared, damped height field on the visual pool surface.</summary>
    internal sealed class WaterSurfaceDisplacement
    {
        internal const float Step = 1f / 40f;
        private const float MaximumRise = .105f;
        private static readonly ProfilerMarker UpdateMarker = new("WPS.Water.DisplaceSurface");
        private readonly Transform surface;
        private readonly MeshFilter filter;
        private readonly Mesh original, grid;
        private readonly Vector3[] rest, positions, normals;
        private readonly float[] heights, velocities;
        private readonly int stride, rows, worldUpSign;
        private readonly float minX, minZ, stepX, stepZ, metresX, metresY, metresZ;
        private readonly float inverseX, inverseZ, waveSpeedSquared;
        private bool raised;

        internal WaterSurfaceDisplacement(MeshFilter filter, float spacing)
        {
            this.filter = filter;
            surface = filter.transform;
            original = filter.sharedMesh;
            Bounds bounds = original.bounds;
            metresX = surface.TransformVector(Vector3.right).magnitude;
            metresY = surface.TransformVector(Vector3.up).magnitude;
            metresZ = surface.TransformVector(Vector3.forward).magnitude;
            worldUpSign = surface.TransformVector(Vector3.up).y < 0f ? -1 : 1;
            int columns = Mathf.Clamp(Mathf.CeilToInt(bounds.size.x * metresX / spacing), 2, 144);
            rows = Mathf.Clamp(Mathf.CeilToInt(bounds.size.z * metresZ / spacing), 2, 224);
            stride = columns + 1;
            minX = bounds.min.x;
            minZ = bounds.min.z;
            stepX = bounds.size.x / columns;
            stepZ = bounds.size.z / rows;
            int count = stride * (rows + 1);
            rest = new Vector3[count];
            positions = new Vector3[count];
            normals = new Vector3[count];
            heights = new float[count];
            velocities = new float[count];
            inverseX = 1f / (stepX * metresX);
            inverseZ = 1f / (stepZ * metresZ);
            // CFL bound for the smallest supported mesh spacing.
            float speed = Mathf.Min(2.65f, .85f / (Step * Mathf.Sqrt(inverseX * inverseX + inverseZ * inverseZ)));
            waveSpeedSquared = speed * speed;
            var uv = new Vector2[count];
            var tangent = new Vector4[count];
            var indices = new int[columns * rows * 6];
            Vector3 anchor = original.vertices[0];
            Vector2 anchorUV = original.uv[0];
            Vector4 tangentValue = original.tangents[0];
            for (int z = 0; z <= rows; z++)
            for (int x = 0; x <= columns; x++)
            {
                int i = z * stride + x;
                Vector3 p = new(minX + x * stepX, anchor.y, minZ + z * stepZ);
                rest[i] = positions[i] = p;
                normals[i] = Vector3.up;
                uv[i] = anchorUV + new Vector2(p.x - anchor.x, p.z - anchor.z);
                tangent[i] = tangentValue;
                if (x == columns || z == rows) continue;
                int j = (z * columns + x) * 6;
                indices[j] = i;
                indices[j + 1] = i + stride;
                indices[j + 2] = i + 1;
                indices[j + 3] = i + 1;
                indices[j + 4] = i + stride;
                indices[j + 5] = i + stride + 1;
            }
            grid = new Mesh { name = "Interactive competition water grid" };
            grid.MarkDynamic();
            grid.vertices = positions;
            grid.normals = normals;
            grid.tangents = tangent;
            grid.uv = uv;
            grid.SetTriangles(indices, 0, false);
            bounds.Expand(new Vector3(0f, .4f / metresY, 0f));
            grid.bounds = bounds;
        }

        // A compact, zero-mean pressure pulse gives a crest and a trough.
        // Motion stretches the pulse along the path and offsets the trough.
        internal void Impulse(in WaterContactStamp stamp)
        {
            if (stamp.Kind is WaterContactKind.Release or WaterContactKind.Exit) return;
            bool wake = stamp.Kind is WaterContactKind.Wake or WaterContactKind.Bow or WaterContactKind.Turn;
            bool wash = stamp.Kind == WaterContactKind.ShoulderWash;
            bool impact = stamp.Kind is WaterContactKind.Impact or WaterContactKind.SkipImpact or WaterContactKind.CeremonyImpact;
            float depth = Mathf.Max(0f, surface.position.y - stamp.Point.y);
            float strength = stamp.Strength * Mathf.Exp(-depth * 4f);
            float amplitude = strength * (stamp.Kind == WaterContactKind.CeremonyImpact ? 1.25f :
                impact ? 1.28f : wash ? 1.36f : wake ? 1.32f :
                stamp.Kind == WaterContactKind.BodySurge ? .94f :
                stamp.Kind == WaterContactKind.Entry ? 1.32f :
                stamp.Kind == WaterContactKind.Tread ? 1.12f : .82f);
            Vector3 direction = surface.InverseTransformDirection(stamp.Velocity);
            direction.y = 0f;
            direction = direction.sqrMagnitude > .001f ? direction.normalized : Vector3.forward;
            Vector3 centre = surface.InverseTransformPoint(stamp.Point);
            float radius = Mathf.Max(1.2f / Mathf.Min(inverseX, inverseZ), stamp.Radius * (wash ? .83f : .76f));
            float length = radius * (wake ? 1.65f : 1f);
            int x0 = Mathf.Max(1, Mathf.FloorToInt((centre.x - length * 2f / metresX - minX) / stepX));
            int x1 = Mathf.Min(stride - 2, Mathf.CeilToInt((centre.x + length * 2f / metresX - minX) / stepX));
            int z0 = Mathf.Max(1, Mathf.FloorToInt((centre.z - length * 2f / metresZ - minZ) / stepZ));
            int z1 = Mathf.Min(rows - 1, Mathf.CeilToInt((centre.z + length * 2f / metresZ - minZ) / stepZ));
            for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                int i = z * stride + x;
                float dx = (rest[i].x - centre.x) * metresX;
                float dz = (rest[i].z - centre.z) * metresZ;
                float along = (dx * direction.x + dz * direction.z) / length;
                float across = (dx * direction.z - dz * direction.x) / radius;
                float r2 = along * along + across * across;
                if (r2 >= 4f) continue;
                float falloff = Mathf.Exp(-r2 * 2f);
                float pulse = (1f - 2f * r2) * falloff;
                if (wake) pulse += .72f * along * falloff;
                velocities[i] = Mathf.Clamp(velocities[i] + amplitude * pulse, -1.25f, 1.25f);
                // A displaced bow/shoulder starts covering the body immediately.
                if (wash || wake)
                    heights[i] = Mathf.Clamp(heights[i] + .034f * strength * pulse, -MaximumRise, MaximumRise);
            }
            raised = true;
        }

        internal void Advance()
        {
            if (!raised) return;
            using var marker = UpdateMarker.Auto();
            float cx = waveSpeedSquared * inverseX * inverseX * Step;
            float cz = waveSpeedSquared * inverseZ * inverseZ * Step;
            const float damping = .993f;
            float peak = 0f;
            for (int z = 1; z < rows; z++)
            for (int x = 1; x < stride - 1; x++)
            {
                int i = z * stride + x;
                float h = heights[i];
                float v = (velocities[i] + cx * (heights[i-1] + heights[i+1] - 2f*h) +
                    cz * (heights[i-stride] + heights[i+stride] - 2f*h) - .7f * Step * h) * damping;
                // Absorb energy in the last few cells at the coping.
                if (x < 4 || x > stride - 5 || z < 4 || z > rows - 4)
                {
                    int edge = Mathf.Min(Mathf.Min(x,stride-1-x),Mathf.Min(z,rows-z));
                    v *= .75f + edge * .055f;
                }
                velocities[i] = v;
            }
            for (int i = 0; i < heights.Length; i++)
            {
                heights[i] = Mathf.Clamp(heights[i] + velocities[i] * Step, -MaximumRise, MaximumRise);
                peak = Mathf.Max(peak, Mathf.Max(Mathf.Abs(heights[i]), Mathf.Abs(velocities[i]) * Step));
            }
            if (peak < .00015f) Clear();
        }

        internal void Flush()
        {
            if (filter == null || grid == null) return;
            if (!raised)
            {
                if (filter.sharedMesh == grid) filter.sharedMesh = original;
                return;
            }
            for (int z = 1; z < rows; z++)
            for (int x = 1; x < stride - 1; x++)
            {
                int i = z * stride + x;
                positions[i].y = rest[i].y + heights[i] * worldUpSign / metresY;
                normals[i] = new Vector3(
                    (heights[i-1] - heights[i+1]) * .5f * worldUpSign / (stepX * metresY),
                    1f,
                    (heights[i-stride] - heights[i+stride]) * .5f * worldUpSign / (stepZ * metresY)).normalized;
            }
            const MeshUpdateFlags flags = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
            grid.SetVertices(positions, 0, positions.Length, flags);
            grid.SetNormals(normals, 0, normals.Length, flags);
            if (filter.sharedMesh != grid) filter.sharedMesh = grid;
        }
        internal float Height(Vector3 point)
        {
            if (!raised) return 0f;
            Vector3 local = surface.InverseTransformPoint(point);
            float x = (local.x - minX) / stepX, z = (local.z - minZ) / stepZ;
            int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z);
            if (ix < 0 || ix >= stride - 1 || iz < 0 || iz >= rows) return 0f;
            int i = iz * stride + ix;
            float u = x - ix, v = z - iz;
            return u + v <= 1f
                ? heights[i] * (1f - u - v) + heights[i + 1] * u + heights[i + stride] * v
                : heights[i + stride + 1] * (u + v - 1f) + heights[i + stride] * (1f - u) + heights[i + 1] * (1f - v);
        }

        internal void Clear()
        {
            Array.Clear(heights, 0, heights.Length);
            Array.Clear(velocities, 0, velocities.Length);
            raised = false;
            Flush();
        }

        internal void Dispose()
        {
            if (filter != null && filter.sharedMesh == grid) filter.sharedMesh = original;
            UnityEngine.Object.Destroy(grid);
        }
    }
}




