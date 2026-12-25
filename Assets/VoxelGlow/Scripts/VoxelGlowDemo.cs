using UnityEngine;

namespace VoxelGlow
{
    /// <summary>
    /// Drives the demo scene on a seamless loop: the creatures build themselves out of cubes,
    /// hold while the camera sways around them, then break apart again.
    /// Evaluate(time) is public so DemoCapture can render exact frames for a GIF.
    /// </summary>
    public class VoxelGlowDemo : MonoBehaviour
    {
        [SerializeField] Camera demoCamera;
        [SerializeField] Renderer[] creatures;

        [Header("Loop")]
        [SerializeField] float loopLength = 8f;
        [SerializeField] float assembleTime = 1.6f;
        [SerializeField] float breakTime = 1.2f;
        [SerializeField] float emptyTime = 0.4f;

        [Header("Camera")]
        [SerializeField] Vector3 target = new Vector3(0f, 2.5f, 0f);
        [SerializeField] float distance = 12f;
        [SerializeField] float height = 1.8f;
        [SerializeField] float baseAngle = 40f;
        [SerializeField] float swayAngle = 20f;

        MaterialPropertyBlock block;
        static readonly int AssembleId = Shader.PropertyToID("_Assemble");

        public float LoopLength => loopLength;

        void Update() => Evaluate(Time.time);

        void OnDisable() => SetAssemble(1f);

        public void Evaluate(float time)
        {
            float t = Mathf.Repeat(time, loopLength);
            float breakStart = loopLength - emptyTime - breakTime;

            float assemble;
            if (t < assembleTime) assemble = t / assembleTime;
            else if (t < breakStart) assemble = 1f;
            else assemble = 1f - Mathf.Clamp01((t - breakStart) / breakTime);
            SetAssemble(assemble);

            if (demoCamera != null)
            {
                float angle = baseAngle + Mathf.Sin(t / loopLength * Mathf.PI * 2f) * swayAngle;
                var offset = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, height, distance);
                demoCamera.transform.position = target + offset;
                demoCamera.transform.LookAt(target);
            }
        }

        void SetAssemble(float value)
        {
            if (creatures == null) return;
            block ??= new MaterialPropertyBlock();
            foreach (var r in creatures)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetFloat(AssembleId, value);
                r.SetPropertyBlock(block);

                // The glow spilling on the floor fades with the creature.
                var spill = r.GetComponentInChildren<Light>();
                if (spill == null) continue;
                if (!lightIntensities.TryGetValue(spill, out float full))
                    lightIntensities[spill] = full = spill.intensity;
                spill.intensity = full * value;
            }
        }

        readonly System.Collections.Generic.Dictionary<Light, float> lightIntensities =
            new System.Collections.Generic.Dictionary<Light, float>();
    }
}
