using UnityEngine;
using UnityEngine.Rendering;

namespace ToduStudios.WaterPolo
{
    // One low-resolution batch of soft sole contacts for the fourteen actors and two coaches.
    internal sealed class PrematchDeckShadows
    {
        const int Capacity = 32;
        readonly GameObject surface;
        readonly Mesh mesh;
        readonly Vector3[] vertices = new Vector3[Capacity * 4];
        readonly Color32[] colors = new Color32[Capacity * 4];
        readonly int[] indices = new int[Capacity * 6];
        int count;

        public PrematchDeckShadows(Transform owner, Material material)
        {
            surface = new GameObject("Ceremony deck contact shadows");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(surface, owner.gameObject.scene);
            mesh = new Mesh { name = surface.name };
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            var uv = new Vector2[Capacity * 4];
            for (int i = 0; i < Capacity; i++)
            {
                int v = i * 4;
                uv[v] = Vector2.zero;
                uv[v + 1] = Vector2.right;
                uv[v + 2] = Vector2.one;
                uv[v + 3] = Vector2.up;
                int t = i * 6;
                indices[t] = v;
                indices[t + 1] = v + 1;
                indices[t + 2] = v + 2;
                indices[t + 3] = v;
                indices[t + 4] = v + 2;
                indices[t + 5] = v + 3;
            }
            mesh.uv = uv;
            mesh.bounds = new Bounds(new Vector3(0f,.73f,-34f), new Vector3(25f,2f,22f));
            surface.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = surface.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public void Begin() => count = 0;

        public void Place(Transform ankle, Vector3 forward, float deck, float soleDepth)
        {
            if (ankle == null || count >= Capacity) return;
            float lift = Mathf.Max(0f, ankle.position.y - deck - soleDepth);
            float weight = 1f - Mathf.InverseLerp(0f, .21f, lift);
            if (weight < .02f) return;
            var centre = ankle.position + forward * .055f;
            centre.y = deck + .011f;
            Vector3 halfWidth = Vector3.Cross(Vector3.up,forward) * Mathf.Lerp(.150f,.210f,1f-weight);
            Vector3 halfLength = forward * .225f;
            int start = count++ * 4;
            vertices[start] = centre - halfWidth - halfLength;
            vertices[start + 1] = centre + halfWidth - halfLength;
            vertices[start + 2] = centre + halfWidth + halfLength;
            vertices[start + 3] = centre - halfWidth + halfLength;
            byte opacity = (byte)(105f * weight);
            for (int i = 0; i < 4; i++) colors[start + i] = new Color32(0,0,0,opacity);
        }

        public void Flush()
        {
            surface.SetActive(count > 0);
            if (count == 0) return;
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices,0,count*6,0,false);
        }

        public void Dispose()
        {
            if (surface != null)
            {
                surface.SetActive(false);
                Object.Destroy(surface);
            }
            if (mesh != null) Object.Destroy(mesh);
        }
    }
}
