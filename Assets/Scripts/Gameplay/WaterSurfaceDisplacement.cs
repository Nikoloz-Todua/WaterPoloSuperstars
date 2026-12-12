using System;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.Profiling;

namespace ToduStudios.WaterPolo
{
    /// <summary>Rebuilds the visual water height from a bounded set of recent contact stamps.</summary>
    internal sealed class WaterSurfaceDisplacement
    {
        private const int StampBudget = 24;
        private const float MaximumRise = .155f;
        private static readonly ProfilerMarker UpdateMarker = new("WPS.Water.DisplaceSurface");
        private readonly Transform surface;
        private readonly MeshFilter filter;
        private readonly Mesh original, grid;
        private readonly Vector3[] rest, positions, normals;
        private readonly float[] heights;
        private readonly int stride, rows, worldUpSign;
        private readonly float minX, minZ, stepX, stepZ, metresX, metresY, metresZ;
        private int applied;
        private bool raised;

        internal WaterSurfaceDisplacement(MeshFilter filter)
        {
            this.filter = filter;
            surface = filter.transform;
            original = filter.sharedMesh;
            Bounds bounds = original.bounds;
            metresX = surface.TransformVector(Vector3.right).magnitude;
            metresY = surface.TransformVector(Vector3.up).magnitude;
            metresZ = surface.TransformVector(Vector3.forward).magnitude;
            worldUpSign = surface.TransformVector(Vector3.up).y < 0f ? -1 : 1;
            int columns = Mathf.Clamp(Mathf.CeilToInt(bounds.size.x * metresX / .145f), 1, 192);
            rows = Mathf.Clamp(Mathf.CeilToInt(bounds.size.z * metresZ / .145f), 1, 224);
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

        internal void Begin()
        {
            if (raised)
            {
                Array.Clear(heights, 0, heights.Length);
                Array.Copy(rest, positions, rest.Length);
                Array.Fill(normals, Vector3.up);
            }
            applied = 0;
        }

        internal void Add(in WaterContactStamp stamp, float age, int budget)
        {
            if (applied >= Mathf.Min(budget, StampBudget)) return;
            bool wash = stamp.Kind == WaterContactKind.ShoulderWash;
            if (!wash && stamp.Kind != WaterContactKind.BodySurge) return;
            float life = wash ? .37f : .44f;
            if (age >= life) return;
            applied++;
            float progress = age / life;
            float envelope = Mathf.SmoothStep(.43f, 1f, Mathf.Clamp01(progress * 5f)) *
                             (1f - Mathf.SmoothStep(0f, 1f, progress));
            Vector3 direction = stamp.Velocity;
            direction.y = 0f;
            direction.Normalize();
            Vector3 centre = surface.InverseTransformPoint(stamp.Point + direction * (progress * (wash ? .27f : .13f)));
            Vector3 axis = surface.InverseTransformDirection(direction);
            Vector3 right = Vector3.Cross(Vector3.up, axis);
            float length = stamp.Radius * (.9f + progress * .4f);
            float width = length * (wash ? .69f : .94f);
            float amplitude = stamp.Strength * envelope * (wash ? .115f : .065f);
            int x0 = Mathf.Max(1, Mathf.FloorToInt((centre.x - length / metresX - minX) / stepX));
            int x1 = Mathf.Min(stride - 2, Mathf.CeilToInt((centre.x + length / metresX - minX) / stepX));
            int z0 = Mathf.Max(1, Mathf.FloorToInt((centre.z - length / metresZ - minZ) / stepZ));
            int z1 = Mathf.Min(rows - 1, Mathf.CeilToInt((centre.z + length / metresZ - minZ) / stepZ));
            for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                int i = z * stride + x;
                Vector3 offset = rest[i] - centre;
                offset.y = 0f;
                offset.x *= metresX;
                offset.z *= metresZ;
                float along = Vector3.Dot(offset, axis) / length;
                float across = Vector3.Dot(offset, right) / width;
                float falloff = 1f - along * along - across * across;
                if (falloff <= 0f) continue;
                float height = heights[i] + amplitude * falloff * falloff;
                heights[i] = Mathf.Min(MaximumRise, height);
                positions[i].y = rest[i].y + heights[i] * worldUpSign / metresY;
                if (height >= MaximumRise) { normals[i] = Vector3.up; continue; }
                Vector3 gradient = 4f * amplitude * falloff * (axis * (along / length) + right * (across / width));
                normals[i] += new Vector3(gradient.x * metresX, 0f, gradient.z * metresZ) * worldUpSign / metresY;
            }
        }

        internal void Flush()
        {
            if (filter == null || grid == null) { raised = false; return; }
            using var marker = UpdateMarker.Auto();
            raised = applied > 0;
            if (!raised)
            {
                if (filter.sharedMesh == grid) filter.sharedMesh = original;
                return;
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
            Begin();
            Flush();
        }

        internal void Dispose()
        {
            if (filter != null && filter.sharedMesh == grid) filter.sharedMesh = original;
            UnityEngine.Object.Destroy(grid);
        }
    }
}
