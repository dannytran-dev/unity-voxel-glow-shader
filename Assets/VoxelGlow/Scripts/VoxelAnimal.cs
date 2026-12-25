using UnityEngine;

namespace VoxelGlow
{
    /// <summary>
    /// Builds one of the example creatures as a voxel mesh when enabled, in the Editor and at
    /// runtime. The mesh is generated, not saved, so the code is the source of truth.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class VoxelAnimal : MonoBehaviour
    {
        public enum Kind { Elephant, Giraffe }

        [SerializeField] Kind kind = Kind.Elephant;
        [SerializeField, Range(0.04f, 0.25f)] float voxelSize = 0.08f;
        [SerializeField] int seed = 1;

        [Tooltip("Writes the creature's body centre into the material's Glow Origin, so the glow is hottest in the middle.")]
        [SerializeField] bool autoGlowOrigin = true;
        [SerializeField] Vector3 glowOriginOffset;

        Mesh mesh;
        bool dirty;
        MaterialPropertyBlock block;
        static readonly int GlowOriginId = Shader.PropertyToID("_GlowOrigin");

        public VoxelMesher.Stats Stats { get; private set; }

        void OnEnable() => Rebuild();

        void OnValidate() => dirty = true;

        void Update()
        {
            if (dirty) Rebuild();
        }

        void OnDisable()
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
            mesh = null;
        }

        public void Rebuild()
        {
            dirty = false;
            var shape = kind == Kind.Giraffe ? VoxelAnimals.Giraffe() : VoxelAnimals.Elephant();

            if (mesh == null) mesh = new Mesh { hideFlags = HideFlags.DontSave };
            mesh.name = $"Voxel {kind}";
            mesh = VoxelMesher.Build(shape, voxelSize, seed, mesh, out var stats);
            Stats = stats;
            GetComponent<MeshFilter>().sharedMesh = mesh;

            if (autoGlowOrigin)
            {
                var renderer = GetComponent<MeshRenderer>();
                block ??= new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                block.SetVector(GlowOriginId, GlowCenter() + glowOriginOffset);
                renderer.SetPropertyBlock(block);
            }
        }

        // Roughly the middle of the torso, where the light should come from.
        Vector3 GlowCenter() => kind == Kind.Giraffe ? new Vector3(0f, 3.1f, 0.5f) : new Vector3(0f, 1.9f, 0.3f);
    }
}
