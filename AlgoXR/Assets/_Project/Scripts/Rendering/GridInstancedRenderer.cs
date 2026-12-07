using System;
using System.Collections.Generic;
using AlgoXR.Algorithms;
using AlgoXR.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace AlgoXR.Rendering
{
    /// <summary>
    /// Draws up to 50×50 = 2500 voxels with GPU instancing and NO GameObjects per cell.
    ///
    /// Cells are bucketed by tag (colour). Each bucket is drawn with one
    /// Graphics.RenderMeshInstanced call: the GPU receives the mesh once plus an array
    /// of per-instance 4×4 model matrices, and draws every copy in a single draw call.
    /// So the cost is ~one draw call per visible colour (≈10), instead of 2500.
    /// Matrices are rebuilt only when the grid changes or the board moves, so there
    /// are no per-frame allocations (arrays are reused).
    /// </summary>
    public sealed class GridInstancedRenderer : IDisposable
    {
        /// <summary>Max instances per call for older APIs; we chunk to stay portable.</summary>
        private const int BatchSize = 1023;

        private sealed class Bucket
        {
            public Matrix4x4[] matrices = new Matrix4x4[64];
            public int count;
            public Material material;
        }

        private readonly AppConfig _config;
        private readonly Mesh _mesh;
        private readonly Dictionary<CellTag, Bucket> _buckets = new Dictionary<CellTag, Bucket>();
        private readonly List<Bucket> _active = new List<Bucket>();
        private readonly int _baseColorId = Shader.PropertyToID("_BaseColor");
        private readonly int _colorId = Shader.PropertyToID("_Color");

        public GridInstancedRenderer(AppConfig config)
        {
            _config = config;
            _mesh = config.cellMesh != null ? config.cellMesh : ProceduralMeshes.Cube();
        }

        /// <summary>Rebuilds every instance matrix from the composed grid state.</summary>
        public void Rebuild(GridModel model, Matrix4x4 localToWorld)
        {
            foreach (Bucket b in _active) b.count = 0;
            _active.Clear();

            int size = model.Size;
            float cell = 1f / size;                    // board is 1×1 in local space
            float footprint = cell * (1f - _config.cellGap);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    CellTag tag = model.Compose(y * size + x);
                    CellStyle style = _config.StyleFor(tag);
                    float h = Mathf.Max(0.01f, style.height) * cell;
                    var localPos = new Vector3((x + 0.5f) * cell - 0.5f, h * 0.5f, (y + 0.5f) * cell - 0.5f);
                    Matrix4x4 local = Matrix4x4.TRS(localPos, Quaternion.identity, new Vector3(footprint, h, footprint));

                    Bucket bucket = GetBucket(tag, style);
                    if (bucket.count == 0) _active.Add(bucket);
                    if (bucket.count == bucket.matrices.Length)
                    {
                        Array.Resize(ref bucket.matrices, bucket.matrices.Length * 2);
                    }
                    bucket.matrices[bucket.count++] = localToWorld * local;
                }
            }
        }

        public void Draw(Bounds worldBounds, int layer)
        {
            foreach (Bucket bucket in _active)
            {
                var rp = new RenderParams(bucket.material)
                {
                    worldBounds = worldBounds,
                    layer = layer,
                    shadowCastingMode = ShadowCastingMode.On,
                    receiveShadows = true,
                };
                for (int start = 0; start < bucket.count; start += BatchSize)
                {
                    int n = Mathf.Min(BatchSize, bucket.count - start);
                    Graphics.RenderMeshInstanced(rp, _mesh, 0, bucket.matrices, n, start);
                }
            }
        }

        private Bucket GetBucket(CellTag tag, CellStyle style)
        {
            if (_buckets.TryGetValue(tag, out Bucket bucket))
            {
                return bucket;
            }
            var material = new Material(_config.cellMaterial) { name = "Cell " + tag, enableInstancing = true };
            material.SetColor(_baseColorId, style.color);
            material.SetColor(_colorId, style.color);
            bucket = new Bucket { material = material };
            _buckets[tag] = bucket;
            return bucket;
        }

        public void Dispose()
        {
            foreach (Bucket b in _buckets.Values)
            {
                if (b.material != null) UnityEngine.Object.Destroy(b.material);
            }
            _buckets.Clear();
            _active.Clear();
        }
    }
}
