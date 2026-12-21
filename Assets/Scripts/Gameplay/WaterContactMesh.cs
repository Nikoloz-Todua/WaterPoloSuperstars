using System.Runtime.InteropServices;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;

namespace ToduStudios.WaterPolo
{
    /// <summary>One transparent batch for surface detail and deterministic spray. No physics or Unity particle simulation.</summary>
    internal sealed class WaterContactMesh
    {
        internal const int MaximumSurfaces = 112, MaximumParticles = 192;
        internal const float LongestLifetime = 1.36f;
        private const float SurfaceOffset = .024f;
        private const int Capacity = MaximumSurfaces + MaximumParticles;
        private const MeshUpdateFlags Upload = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
        private static readonly ProfilerMarker DrawMarker = new("WPS.Water.UploadContactMesh");
        private static readonly VertexAttributeDescriptor[] Layout =
        {
            new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2),
            new(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 2)
        };

        [StructLayout(LayoutKind.Sequential)]
        private struct Vertex
        {
            public Vector3 Position;
            public Color32 Color;
            public Vector2 UV, Shape;
        }

        private readonly Vertex[] vertices = new Vertex[Capacity * 4];
        private readonly Mesh mesh;
        private readonly MeshRenderer renderer;
        private Camera camera;
        private Vector3 eye, right, up;
        private float rangeSquared, line;
        private int count, surfaceBudget, particleBudget;
        private WaterEffectsQuality quality;
        private WaterSurfaceDisplacement displacement;
        internal int SurfaceCount { get; private set; }
        internal int ParticleCount { get; private set; }
        internal int ImpactSurfaceCount { get; private set; }

        internal WaterContactMesh(Transform parent, Material material)
        {
            var root = new GameObject("Batched pool contacts", typeof(MeshFilter), typeof(MeshRenderer));
            root.transform.SetParent(parent, true);
            renderer = root.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.enabled = false;
            mesh = new Mesh { name = "Pooled water surface and spray" };
            mesh.MarkDynamic();
            mesh.SetVertexBufferParams(vertices.Length, Layout);
            var indices = new ushort[Capacity * 6];
            for (int i = 0; i < Capacity; i++)
            {
                int v = 4 * i, t = 6 * i;
                indices[t] = (ushort)v;
                indices[t + 1] = (ushort)(v + 1);
                indices[t + 2] = (ushort)(v + 2);
                indices[t + 3] = (ushort)v;
                indices[t + 4] = (ushort)(v + 2);
                indices[t + 5] = (ushort)(v + 3);
            }
            mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt16);
            mesh.SetIndexBufferData(indices, 0, 0, indices.Length, Upload);
            mesh.subMeshCount = 1;
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(200f, 30f, 200f));
            root.GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        internal void Begin(Camera view, int surfaces, int particles, float range, float waterline, WaterEffectsQuality tier, WaterSurfaceDisplacement displacement)
        {
            count = SurfaceCount = ParticleCount = ImpactSurfaceCount = 0;
            camera = view;
            var lens = view.transform;
            eye = lens.position;
            right = lens.right;
            up = lens.up;
            quality = tier;
            this.displacement = displacement;
            surfaceBudget = surfaces;
            particleBudget = particles;
            rangeSquared = range * range;
            line = waterline;
        }

        internal void Append(in WaterContactStamp stamp, int seed, float age)
        {
            if (stamp.Kind is WaterContactKind.ShoulderWash or WaterContactKind.BodySurge) return;
            if (SurfaceCount >= surfaceBudget && ParticleCount >= particleBudget) return;
            bool low = quality == WaterEffectsQuality.Low;
            if (low && stamp.Kind == WaterContactKind.Pull) return;
            bool ballImpact = stamp.Kind == WaterContactKind.Impact || stamp.Kind == WaterContactKind.SkipImpact;
            bool impact = ballImpact || stamp.Kind == WaterContactKind.CeremonyImpact;
            bool wake = stamp.Kind == WaterContactKind.Wake || stamp.Kind == WaterContactKind.Bow ||
                stamp.Kind == WaterContactKind.Turn || stamp.Kind == WaterContactKind.SkipImpact;
            float variation = Random01(seed + 23);
            float lifetime = wake ? Mathf.Lerp(.96f, LongestLifetime, variation) :
                impact ? Mathf.Lerp(1.05f, 1.28f, variation) : Mathf.Lerp(.56f, .92f, variation);
            if (age >= lifetime) return;
            float distance = (stamp.Point - eye).sqrMagnitude;
            if (distance > rangeSquared) return;
            var viewport = camera.WorldToViewportPoint(stamp.Point);
            if (viewport.z <= 0f || viewport.x < -.12f || viewport.x > 1.12f || viewport.y < -.12f || viewport.y > 1.12f) return;

            Vector3 travel = stamp.Velocity;
            travel.y = 0f;
            Vector3 axis = travel.sqrMagnitude > .03f ? travel.normalized : Vector3.forward;
            Vector3 across = Vector3.Cross(Vector3.up, axis);
            float progress = age / lifetime;

            float localLine = line + (displacement?.Height(stamp.Point) ?? 0f);
            bool kick = stamp.Kind == WaterContactKind.Kick;
            bool nearKick = kick && stamp.Point.y > localLine - .16f && stamp.Point.y < localLine + .10f;
            bool bubble = stamp.Kind == WaterContactKind.Pull || kick && !nearKick;
            bool submerged = bubble && stamp.Point.y < localLine - .24f;
            bool entry = stamp.Kind == WaterContactKind.Entry;
            bool surge = stamp.Kind is WaterContactKind.Keeper or WaterContactKind.ActionSplash;
            // One visible-area multiplier per splash component, leaving contact
            // strength, footprints, flight timing and underwater bubbles intact.
            float splashArea = entry ? 1.25f : nearKick ? 1.125f : stamp.Kind == WaterContactKind.ActionSplash ? 1.18f : 1f;
            bool sheetContact = impact || entry || nearKick || surge;
            float sheetLife = impact ? .48f : .40f;
            if (sheetContact && age < sheetLife && SurfaceCount < surfaceBudget)
            {
                // Adjacent segments share their base and raised lip, producing a
                // connected crown for impacts or a directional fan for limbs.
                int sheets = impact ? (low ? 6 : 9) : (low ? 3 : 5);
                float arc = impact ? 2f * Mathf.PI : 2.5f;
                float launch = (.95f + 1.85f * stamp.Strength) * (stamp.Kind == WaterContactKind.CeremonyImpact ? 1.35f : 1f);
                if (entry) launch *= 1.10f;
                if (nearKick) launch *= .83f;
                float opacity = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(sheetLife*.40f, sheetLife, age));
                for (int i = 0; i < sheets && SurfaceCount < surfaceBudget; i++)
                {
                    float angleA = arc * (i / (float)sheets - .5f);
                    float angleB = arc * ((i + 1) / (float)sheets - .5f);
                    int keyA = seed * 31 + i * 137;
                    int keyB = seed * 31 + (impact ? (i + 1) % sheets : i + 1) * 137;
                    Vector3 outwardA = Mathf.Cos(angleA) * axis + Mathf.Sin(angleA) * across;
                    Vector3 outwardB = Mathf.Cos(angleB) * axis + Mathf.Sin(angleB) * across;
                    float forceA = .50f + .65f * Random01(keyA);
                    float forceB = .50f + .65f * Random01(keyB);
                    if (impact && travel.sqrMagnitude > 1f)
                    {
                        forceA *= .80f + .32f * Mathf.Max(0f, Vector3.Dot(outwardA, axis));
                        forceB *= .80f + .32f * Mathf.Max(0f, Vector3.Dot(outwardB, axis));
                    }
                    float heightA = Mathf.Max(0f, launch * forceA * age - 4.9f * age * age);
                    float heightB = Mathf.Max(0f, launch * forceB * age - 4.9f * age * age);
                    if (Mathf.Max(heightA, heightB) < .014f) continue;
                    heightA *= splashArea;
                    heightB *= splashArea;
                    float radius = stamp.Radius * (impact ? .30f : .20f) + age * (.22f + .30f * stamp.Strength);
                    Vector3 drift = axis * (impact && travel.sqrMagnitude > 1f ? age * .65f : age * .24f);
                    Vector3 baseA = stamp.Point + drift + outwardA * radius;
                    Vector3 baseB = stamp.Point + drift + outwardB * radius;
                    baseA.y = line + (displacement?.Height(baseA) ?? 0f) + .018f;
                    baseB.y = line + (displacement?.Height(baseB) ?? 0f) + .018f;
                    float spread = .045f + age * (.38f + .38f * stamp.Strength);
                    Vector3 tipA = baseA + outwardA * spread + Vector3.up * heightA;
                    Vector3 tipB = baseB + outwardB * spread + Vector3.up * heightB;
                    Sheet(baseA, baseB, tipA, tipB, Tint(new Color32(207,244,252,255), opacity), Random01(keyA+3));
                    SurfaceCount++;
                }
            }
            // Aerated water adheres to the moving surface immediately below
            // the fan and spreads a little before fading into the pool.
            if (sheetContact && age < .57f && SurfaceCount < surfaceBudget)
            {
                float size = stamp.Radius * (.49f + age * .80f);
                var center = stamp.Point + axis * (age * .18f);
                center.y = line + SurfaceOffset;
                Quad(center, across * size, axis * size * (impact ? 1f : 1.25f),
                    Tint(new Color32(209,241,250,255), stamp.Strength * (1f-age/.57f) * (impact ? .95f : .84f)),
                    0f, progress, true);
                SurfaceCount++;
            }
            if (ballImpact) ImpactSurfaceCount++;
            if (ParticleCount >= particleBudget) return;
            bool wet = nearKick || impact || stamp.Kind == WaterContactKind.Entry || stamp.Kind == WaterContactKind.Exit ||
                       surge || stamp.Kind == WaterContactKind.Gather || stamp.Kind == WaterContactKind.Release ||
                       stamp.Kind == WaterContactKind.Celebration;
            if (!wet && !bubble) return;
            if (low && bubble && !kick) return;
            if (!bubble && !impact && Mathf.Abs(stamp.Point.y-localLine) > .20f) return;
            if (age >= (bubble ? .54f : .55f) || distance > rangeSquared * .54f) return;

            int density = quality == WaterEffectsQuality.High ? 16 : quality == WaterEffectsQuality.Standard ? 10 : 5;
            int particles = bubble ? (submerged ? Mathf.Max(2,density/3) : 3) : Mathf.RoundToInt(density * (.57f + stamp.Strength * .9f));
            if (impact || stamp.Kind == WaterContactKind.Keeper) particles += density;
            if (stamp.Kind == WaterContactKind.Exit || stamp.Kind == WaterContactKind.Release) particles = (particles + 1) / 2;
            for (int i = 0; i < particles && ParticleCount < particleBudget; i++)
            {
                int key = seed * 27 + i * 117;
                float t = age - Random01(key + 4) * .064f;
                if (t < 0f) continue;
                var direction = across * (Random01(key + 1) * 2f - 1f) + axis * (Random01(key + 7) * 1.5f - .34f);
                if (stamp.Kind == WaterContactKind.SkipImpact) direction += axis * .95f;
                float emphasis = impact || stamp.Kind == WaterContactKind.Keeper || stamp.Kind == WaterContactKind.Entry ? 1.2f : 1f;
                float height = (.82f + Random01(key + 9) * 1.9f) * (.45f + stamp.Strength * .8f) * emphasis;
                if (nearKick) height *= .82f;
                if (stamp.Kind == WaterContactKind.Exit) height *= .63f;
                Vector3 position = stamp.Point + direction * ((.28f + stamp.Strength * 1.4f) * t + .025f);
                if (bubble)
                    position.y = Mathf.Min(line - .012f, stamp.Point.y + t * (.33f + .32f * Random01(key + 6)));
                else
                {
                    position.y = Mathf.Max(localLine,stamp.Point.y) + .018f + height * t - 4.9f * t * t;
                    if (position.y < line + (displacement?.Height(position) ?? 0f) + .016f) continue;
                }
                float size = (.009f + .024f * Random01(key + 18)) * (.82f + stamp.Strength * .83f) * emphasis;
                if (!bubble) size *= Mathf.Sqrt(splashArea) * Mathf.Lerp(1f,1.32f,Mathf.InverseLerp(6f,30f,Mathf.Sqrt(distance)));
                float opacity = Mathf.Clamp01((1f - t / (bubble ? .50f : .54f)) * (bubble ? .34f : .92f));
                Quad(position, right * size, up * size * (bubble ? 1f : 1.18f),
                    Tint(new Color32(213, 246, 252, 255), opacity), bubble ? 4f : 3f, 0f);
                ParticleCount++;
            }
        }

        private static Color32 Tint(Color32 color, float alpha)
        {
            color.a = (byte)(Mathf.Clamp01(alpha) * 255f);
            return color;
        }

        private static float Random01(int key)
        {
            uint n = (uint)key + 0x9e3779b9u;
            n = (n ^ (n >> 16)) * 0x21f0aaadu;
            n = (n ^ (n >> 15)) * 0x735a2d97u;
            return ((n ^ (n >> 15)) & 0x00ffffffu) / 16777215f;
        }

        private void Quad(Vector3 center, Vector3 x, Vector3 y, Color32 color, float mode, float age, bool followSurface = false)
        {
            int at = count++ * 4;
            var v = new Vertex { Color = color, Shape = new Vector2(mode, age) };
            v.Position = SurfacePoint(center - x - y, followSurface); v.UV = new Vector2(-1f, -1f); vertices[at] = v;
            v.Position = SurfacePoint(center + x - y, followSurface); v.UV = new Vector2( 1f, -1f); vertices[at + 1] = v;
            v.Position = SurfacePoint(center + x + y, followSurface); v.UV = new Vector2( 1f,  1f); vertices[at + 2] = v;
            v.Position = SurfacePoint(center - x + y, followSurface); v.UV = new Vector2(-1f,  1f); vertices[at + 3] = v;
        }

        private void Sheet(Vector3 baseA, Vector3 baseB, Vector3 tipA, Vector3 tipB, Color32 color, float irregularity)
        {
            int at = count++ * 4;
            var vertex = new Vertex { Color = color, Shape = new Vector2(5f, irregularity) };
            vertex.Position = baseA; vertex.UV = new Vector2(-1f,-1f); vertices[at] = vertex;
            vertex.Position = baseB; vertex.UV = new Vector2(1f,-1f); vertices[at+1] = vertex;
            vertex.Position = tipB; vertex.UV = new Vector2(1f,1f); vertices[at+2] = vertex;
            vertex.Position = tipA; vertex.UV = new Vector2(-1f,1f); vertices[at+3] = vertex;
        }

        private Vector3 SurfacePoint(Vector3 point, bool followSurface)
        {
            if (followSurface && displacement != null) point.y += displacement.Height(point);
            return point;
        }

        internal void Flush()
        {
            renderer.enabled = count > 0;
            if (count == 0) return;
            using (DrawMarker.Auto())
            {
                mesh.SetVertexBufferData(vertices, 0, 0, count * 4, 0, Upload);
                mesh.SetSubMesh(0, new SubMeshDescriptor(0, count * 6)
                {
                    firstVertex = 0, vertexCount = count * 4, bounds = mesh.bounds
                }, Upload);
            }
        }

        internal void Clear()
        {
            if (renderer != null) renderer.enabled = false;
            count = SurfaceCount = ParticleCount = ImpactSurfaceCount = 0;
        }

        internal void Dispose()
        {
            if (renderer != null) Object.Destroy(renderer.gameObject);
            Object.Destroy(mesh);
        }
    }
}




