using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace VoxelGlow.Editor
{
    /// <summary>
    /// Renders one loop of the demo to numbered PNGs in Recordings/ (ignored by git), at an exact
    /// frame rate, without entering Play mode. Turn the frames into a GIF or WebP afterwards.
    /// Menu: Tools > Voxel Glow > Capture Demo Frames.
    /// </summary>
    public static class DemoCapture
    {
        static readonly int TimeId = Shader.PropertyToID("_VoxelGlowTime");
        static readonly int TimeSetId = Shader.PropertyToID("_VoxelGlowTimeSet");

        [MenuItem("Tools/Voxel Glow/Capture Demo Frames")]
        public static void CaptureMenu() => Capture(960, 540, 20);

        public static string Capture(int width, int height, int fps)
        {
            var demo = Object.FindFirstObjectByType<VoxelGlowDemo>();
            var camera = Camera.main;
            if (demo == null || camera == null)
                throw new System.InvalidOperationException("Open the Voxel Glow demo scene first.");

            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Recordings", "VoxelGlowDemo"));
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);

            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            var readback = new Texture2D(width, height, TextureFormat.RGB24, false);
            int frames = Mathf.RoundToInt(demo.LoopLength * fps);
            var request = new RenderPipeline.StandardRequest { destination = target };

            try
            {
                Shader.SetGlobalFloat(TimeSetId, 1f);
                for (int i = 0; i < frames; i++)
                {
                    float time = i / (float)fps;
                    Shader.SetGlobalFloat(TimeId, time);
                    demo.Evaluate(time);

                    if (RenderPipeline.SupportsRenderRequest(camera, request))
                        RenderPipeline.SubmitRenderRequest(camera, request);
                    else
                    {
                        camera.targetTexture = target;
                        camera.Render();
                        camera.targetTexture = null;
                    }

                    var previous = RenderTexture.active;
                    RenderTexture.active = target;
                    readback.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    readback.Apply();
                    RenderTexture.active = previous;
                    File.WriteAllBytes(Path.Combine(folder, $"frame_{i:D4}.png"), readback.EncodeToPNG());
                }
            }
            finally
            {
                Shader.SetGlobalFloat(TimeSetId, 0f);
                demo.Evaluate(4f);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(readback);
            }

            Debug.Log($"Captured {frames} frames to {folder}");
            return folder;
        }
    }
}
