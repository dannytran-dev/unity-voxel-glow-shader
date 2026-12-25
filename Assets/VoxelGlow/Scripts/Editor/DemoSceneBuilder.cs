using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace VoxelGlow.Editor
{
    /// <summary>
    /// Rebuilds the demo scene, its materials and its post-processing from scratch.
    /// Menu: Tools > Voxel Glow > Build Demo Scene.
    /// </summary>
    public static class DemoSceneBuilder
    {
        const string Root = "Assets/VoxelGlow";
        const string ScenePath = Root + "/Scenes/VoxelGlowDemo.unity";

        [MenuItem("Tools/Voxel Glow/Build Demo Scene")]
        public static void Build()
        {
            EnsureFolder(Root, "Materials");
            EnsureFolder(Root, "Scenes");
            EnsureFolder(Root, "Settings");

            var shader = Shader.Find("Voxel Glow/VoxelGlowGraph");
            var giraffeMat = GlowMaterial("M_VoxelGlow_Amber", shader,
                center: new Color(1f, 0.84f, 0f), rim: new Color(1f, 0.43f, 0f), intensity: 1.6f);
            var elephantMat = GlowMaterial("M_VoxelGlow_Cyan", shader,
                center: new Color(0f, 0.69f, 1f), rim: new Color(0f, 0.12f, 1f), intensity: 1.6f);
            var floorMat = FloorMaterial();
            var profile = VolumeProfileAsset();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.02f, 0.02f, 0.03f);
            RenderSettings.skybox = null;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = null;
            RenderSettings.reflectionIntensity = 0f;

            // Camera with HDR and post-processing, so the HDR colours bloom.
            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.008f, 0.008f, 0.015f);
            camera.fieldOfView = 35f;
            camera.allowHDR = true;
            var cameraData = cameraGo.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            var volumeGo = new GameObject("Post Processing");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;

            // Dark, slightly glossy floor so the creatures' light pools underneath them.
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.localScale = new Vector3(4f, 1f, 4f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = floorMat;
            Object.DestroyImmediate(floor.GetComponent<MeshCollider>());

            var elephant = Creature("Voxel Elephant", VoxelAnimal.Kind.Elephant, elephantMat,
                new Vector3(-2.3f, 0f, 0f), 20f, new Color(0.1f, 0.55f, 1f));
            var giraffe = Creature("Voxel Giraffe", VoxelAnimal.Kind.Giraffe, giraffeMat,
                new Vector3(2.2f, 0f, -0.4f), -20f, new Color(1f, 0.6f, 0.1f));

            var demoGo = new GameObject("Voxel Glow Demo");
            var demo = demoGo.AddComponent<VoxelGlowDemo>();
            var so = new SerializedObject(demo);
            so.FindProperty("demoCamera").objectReferenceValue = camera;
            var list = so.FindProperty("creatures");
            list.arraySize = 2;
            list.GetArrayElementAtIndex(0).objectReferenceValue = elephant.GetComponent<MeshRenderer>();
            list.GetArrayElementAtIndex(1).objectReferenceValue = giraffe.GetComponent<MeshRenderer>();
            so.ApplyModifiedPropertiesWithoutUndo();
            demo.Evaluate(4f); // place the camera at a nice mid-loop frame in the Editor

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"Voxel Glow demo scene built: {ScenePath}");
        }

        static GameObject Creature(string name, VoxelAnimal.Kind kind, Material material, Vector3 position, float yaw, Color lightColor)
        {
            var go = new GameObject(name);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            go.AddComponent<MeshFilter>();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var animal = go.AddComponent<VoxelAnimal>();
            var so = new SerializedObject(animal);
            so.FindProperty("kind").enumValueIndex = (int)kind;
            so.ApplyModifiedPropertiesWithoutUndo();
            animal.Rebuild();

            // The shader is unlit, so a real light underneath fakes the glow spilling onto the floor.
            var lightGo = new GameObject("Glow Spill Light");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.2f, 0.2f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = lightColor;
            light.range = 6f;
            light.intensity = 12f;
            light.shadows = LightShadows.None;
            return go;
        }

        static Material GlowMaterial(string name, Shader shader, Color center, Color rim, float intensity)
        {
            var mat = LoadOrCreate(name, shader);
            // A hot centre and a dimmer rim: the middle blooms towards white, the edges keep their colour.
            mat.SetColor("_CenterColor", center * intensity * 1.6f);
            mat.SetColor("_RimColor", rim * intensity * 0.55f);
            mat.SetColor("_LineColor", Color.white * 1.5f);
            mat.SetFloat("_GlowStrength", 0.35f);
            mat.SetFloat("_GlowSpread", 3.2f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material FloorMaterial()
        {
            var mat = LoadOrCreate("M_Floor", Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", new Color(0.035f, 0.035f, 0.045f));
            mat.SetFloat("_Smoothness", 0.4f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material LoadOrCreate(string name, Shader shader)
        {
            string path = $"{Root}/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            return mat;
        }

        static VolumeProfile VolumeProfileAsset()
        {
            string path = $"{Root}/Settings/VoxelGlowVolume.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null) AssetDatabase.DeleteAsset(path);
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.9f);
            bloom.intensity.Override(1.8f);
            bloom.scatter.Override(0.72f);
            bloom.highQualityFiltering.Override(true);

            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES); // pushes the hottest voxels towards white

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.3f);

            foreach (var component in profile.components)
                AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{child}"))
                AssetDatabase.CreateFolder(parent, child);
        }
    }
}
