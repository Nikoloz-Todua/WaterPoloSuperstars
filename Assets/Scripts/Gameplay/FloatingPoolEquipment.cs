using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ToduStudios.WaterPolo
{
    /// <summary>Samples the existing visual water field. All rope and goal collision geometry remains on its authoritative transforms.</summary>
    [DefaultExecutionOrder(340), DisallowMultipleComponent]
    public sealed class FloatingPoolEquipment : MonoBehaviour
    {
        public WaterInteractionEffects water;
        public PrototypeMatch match;
        public PoolBounds pool;
        public MeshFilter[] ropes;
        public Transform[] goalVisuals;

        private const float CellSize = .40f;
        private sealed class Rope
        {
            public MeshFilter filter;
            public Mesh original, mesh;
            public Vector3[] rest, points;
            public int[] sample;
            public float[] weight;
        }
        private Rope[] batches;
        private Vector3[] samplePoints;
        private float[] levels;
        private Vector3[] goalRest;
        private Quaternion[] goalRotations;
        private float nextSample;

        private void Awake()
        {
            var keys = new Dictionary<Vector2Int, int>();
            var points = new List<Vector3>();
            int Sample(int x, int z)
            {
                var key = new Vector2Int(x,z);
                if (keys.TryGetValue(key,out int index)) return index;
                index = points.Count;
                keys.Add(key,index);
                points.Add(new Vector3(x * CellSize, pool.Waterline, z * CellSize));
                return index;
            }
            batches = new Rope[ropes.Length];
            for (int i = 0; i < ropes.Length; i++)
            {
                var filter = ropes[i];
                if (filter == null || filter.sharedMesh == null) continue;
                var mesh = Instantiate(filter.sharedMesh);
                mesh.MarkDynamic();
                var bounds = mesh.bounds;
                bounds.Expand(.08f);
                mesh.bounds = bounds;
                var rest = mesh.vertices;
                var rope = new Rope {
                    filter = filter, original = filter.sharedMesh, mesh = mesh, rest = rest,
                    points = new Vector3[rest.Length], sample = new int[rest.Length * 4],
                    weight = new float[rest.Length * 4]
                };
                for (int v = 0; v < rest.Length; v++)
                {
                    Vector3 world = filter.transform.TransformPoint(rest[v]);
                    float x = world.x / CellSize, z = world.z / CellSize;
                    int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z);
                    float u = x - ix, w = z - iz;
                    int at = v * 4;
                    rope.sample[at] = Sample(ix,iz);
                    rope.sample[at+1] = Sample(ix+1,iz);
                    rope.sample[at+2] = Sample(ix,iz+1);
                    rope.sample[at+3] = Sample(ix+1,iz+1);
                    // A single coherent displacement at shared coordinates.
                    rope.weight[at] = (1-u)*(1-w);
                    rope.weight[at+1] = u*(1-w);
                    rope.weight[at+2] = (1-u)*w;
                    rope.weight[at+3] = u*w;
                }
                batches[i] = rope;
                filter.sharedMesh = mesh;
            }
            samplePoints = points.ToArray();
            levels = new float[points.Count];
            goalRest = new Vector3[goalVisuals.Length];
            goalRotations = new Quaternion[goalVisuals.Length];
            for (int i = 0; i < goalVisuals.Length; i++)
            {
                goalRest[i] = goalVisuals[i].localPosition;
                goalRotations[i] = goalVisuals[i].localRotation;
            }
        }

        private float WaterOffset(Vector3 point, float now)
        {
            float activity = water.VisualSurfaceHeight(point) - pool.Waterline;
            float ambient = .003f * Mathf.Sin(point.x*1.6f+point.z*.8f+now*1.5f) +
                .002f * Mathf.Sin(point.z*2.1f-point.x*.4f-now*1.2f);
            return Mathf.Clamp(activity*.55f+ambient,-.025f,.025f);
        }

        private void LateUpdate()
        {
            if (water == null || match == null || match.IsPaused) return;
            float now = match.IsPreMatchPresentation ? Time.time : match.PresentationTime;
            if (now < nextSample-.15f) nextSample = now;
            if (now >= nextSample)
            {
                nextSample = now + (water.Quality == WaterEffectsQuality.Low ? .10f : .067f);
                for (int i = 0; i < levels.Length; i++) levels[i] = WaterOffset(samplePoints[i], now);
                foreach (var batch in batches)
                {
                    if (batch == null) continue;
                    Vector3 localUp = batch.filter.transform.InverseTransformVector(Vector3.up);
                    for (int i = 0; i < batch.rest.Length; i++)
                    {
                        int at = i * 4;
                        float lift = 0f;
                        for (int j = 0; j < 4; j++) lift += levels[batch.sample[at+j]]*batch.weight[at+j];
                        batch.points[i] = batch.rest[i] + localUp * lift;
                    }
                    batch.mesh.SetVertices(batch.points,0,batch.points.Length,
                        MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
                }
            }
            for (int i = 0; i < goalVisuals.Length; i++)
            {
                Transform visual = goalVisuals[i];
                Vector3 center = visual.parent.TransformPoint(goalRest[i]);
                float left = WaterOffset(center-visual.right*1.5f,now);
                float right = WaterOffset(center+visual.right*1.5f,now);
                float rear = WaterOffset(center+visual.forward,now);
                float lift = Mathf.Clamp((left+right+rear)/3f,-.009f,.009f);
                visual.localPosition = goalRest[i] + visual.parent.InverseTransformVector(Vector3.up*lift);
                float roll = Mathf.Clamp((right-left)*12f,-.25f,.25f);
                float pitch = Mathf.Clamp((rear-(left+right)*.5f)*20f,-.25f,.25f);
                visual.localRotation = goalRotations[i]*Quaternion.Euler(-pitch,0f,roll);
            }
        }

        private void OnDestroy()
        {
            if (batches == null) return;
            foreach (var batch in batches)
            {
                if (batch == null) continue;
                if (batch.filter != null && batch.filter.sharedMesh == batch.mesh) batch.filter.sharedMesh = batch.original;
                Destroy(batch.mesh);
            }
        }
    }
}
