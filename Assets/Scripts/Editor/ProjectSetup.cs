using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Simulation.Map;

namespace Simulation.EditorTools
{
    /// <summary>
    /// First-open setup, run automatically when something is missing (and from the Simulation menu):
    ///  * URP pipeline asset (Forward, HDR, MSAA, soft cascaded shadows) on Graphics and every Quality level
    ///  * linear colour space
    ///  * Assets/Scenes/World.unity with the WorldBootstrap object, added to the build and opened
    /// </summary>
    [InitializeOnLoad]
    static class ProjectSetup
    {
        const string SettingsFolder = "Assets/Settings";
        const string PipelinePath = SettingsFolder + "/SimulationURP.asset";
        const string RendererPath = SettingsFolder + "/SimulationURP_Renderer.asset";
        public const string ScenePath = "Assets/Scenes/World.unity";
        const string SessionKey = "Simulation.SetupChecked";

        static ProjectSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (SessionState.GetBool(SessionKey, false)) return;
                SessionState.SetBool(SessionKey, true);
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                try
                {
                    if (GraphicsSettings.defaultRenderPipeline == null || !File.Exists(PipelinePath)) SetupPipeline();
                    if (!File.Exists(ScenePath)) CreateScene();
                    CheckWorldTextures();
                    var active = SceneManager.GetActiveScene();
                    if (string.IsNullOrEmpty(active.path) && !active.isDirty) EditorSceneManager.OpenScene(ScenePath);
                }
                catch (Exception e) { Debug.LogException(e); }
            };
        }

        /// <summary>
        /// On a fresh clone a texture can be imported before this editor code has compiled, with Unity's defaults
        /// (sRGB, 2048 px). Data textures must be linear and full size, so reimport any that slipped through.
        /// </summary>
        [MenuItem("Simulation/Graphics/Fix World Texture Imports")]
        public static void CheckWorldTextures()
        {
            foreach (var name in new[] { "albedo", "parchment", "splat", "lakedepth", "water" })
            {
                foreach (var guid in AssetDatabase.FindAssets(name + " t:Texture2D", new[] { "Assets/Resources/World" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (Path.GetFileNameWithoutExtension(path).ToLowerInvariant() != name) continue;
                    var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (ti == null) continue;
                    bool wantSrgb = name == "albedo" || name == "parchment";
                    if (ti.sRGBTexture != wantSrgb || ti.maxTextureSize < 8192)
                    {
                        Debug.Log("[Simulation] Re-importing " + path + " with world-map settings.");
                        ti.SaveAndReimport();
                    }
                }
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Map" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is TextureImporter ti &&
                    (ti.npotScale != TextureImporterNPOTScale.None || ti.maxTextureSize < 4096 || ti.sRGBTexture))
                {
                    Debug.Log("[Simulation] Re-importing " + path + " with map-icon settings.");
                    ti.SaveAndReimport();
                }
            }
        }

        [MenuItem("Simulation/Open World Scene", priority = 0)]
        public static void OpenScene()
        {
            if (!File.Exists(ScenePath)) CreateScene();
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Simulation/Rebuild World Scene")]
        public static void CreateScene()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("World");
            go.AddComponent<WorldBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[Simulation] Created " + ScenePath + " — press Play to open the world map.");
        }

        [MenuItem("Simulation/Graphics/Set Up URP Pipeline")]
        public static void SetupPipeline()
        {
            Directory.CreateDirectory(SettingsFolder);
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);
            }
            var rso = new SerializedObject(renderer);
            SetInt(rso, "m_RenderingMode", 0);          // Forward
            SetInt(rso, "m_DepthPrimingMode", 0);
            rso.ApplyModifiedPropertiesWithoutUndo();

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }
            var pso = new SerializedObject(pipeline);
            SetBool(pso, "m_SupportsHDR", true);
            SetInt(pso, "m_MSAA", 4);
            SetFloat(pso, "m_RenderScale", 1f);
            SetBool(pso, "m_RequireDepthTexture", false);
            SetBool(pso, "m_RequireOpaqueTexture", false);
            SetBool(pso, "m_MainLightShadowsSupported", true);
            SetInt(pso, "m_MainLightShadowmapResolution", 4096);
            SetFloat(pso, "m_ShadowDistance", 1000f);
            SetInt(pso, "m_ShadowCascadeCount", 4);
            SetFloat(pso, "m_ShadowDepthBias", 1f);
            SetFloat(pso, "m_ShadowNormalBias", 1f);
            SetBool(pso, "m_SoftShadowsSupported", true);
            SetInt(pso, "m_SoftShadowQuality", 2);
            SetBool(pso, "m_AdditionalLightShadowsSupported", false);
            pso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);
            PlayerSettings.colorSpace = ColorSpace.Linear;
            AssetDatabase.SaveAssets();
            Debug.Log("[Simulation] URP pipeline configured (Forward, HDR, MSAA 4x, cascaded soft shadows).");
        }

        static void SetInt(SerializedObject so, string name, int v) { var p = so.FindProperty(name); if (p != null) p.intValue = v; }
        static void SetFloat(SerializedObject so, string name, float v) { var p = so.FindProperty(name); if (p != null) p.floatValue = v; }
        static void SetBool(SerializedObject so, string name, bool v) { var p = so.FindProperty(name); if (p != null) p.boolValue = v; }
    }

    /// <summary>Import settings for the baked world textures in Assets/Resources/World.</summary>
    sealed class WorldTextureImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (assetPath.StartsWith("Assets/Resources/Map/"))
            {
                // map icon atlases: white RGB, coverage in alpha (Tools/scripts/make_icons.py)
                var mi = (TextureImporter)assetImporter;
                mi.textureType = TextureImporterType.Default;
                mi.sRGBTexture = false;
                mi.alphaSource = TextureImporterAlphaSource.FromInput;
                mi.alphaIsTransparency = true;
                mi.mipmapEnabled = true;
                mi.wrapMode = TextureWrapMode.Clamp;
                mi.filterMode = FilterMode.Trilinear;
                mi.maxTextureSize = 4096;
                mi.npotScale = TextureImporterNPOTScale.None;
                mi.textureCompression = TextureImporterCompression.Uncompressed;
                mi.isReadable = false;
                return;
            }
            if (!assetPath.StartsWith("Assets/Resources/World/")) return;
            var ti = (TextureImporter)assetImporter;
            string name = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
            ti.mipmapEnabled = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Trilinear;
            ti.anisoLevel = 4;
            ti.maxTextureSize = 8192;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.isReadable = false;
            switch (name)
            {
                case "albedo":
                case "parchment":
                    ti.textureType = TextureImporterType.Default;
                    ti.sRGBTexture = true;
                    ti.alphaSource = TextureImporterAlphaSource.None;
                    ti.textureCompression = TextureImporterCompression.CompressedHQ;
                    break;
                case "water":
                    ti.textureType = TextureImporterType.Default;
                    ti.sRGBTexture = false;
                    ti.alphaSource = TextureImporterAlphaSource.None;
                    ti.textureCompression = TextureImporterCompression.CompressedHQ;
                    ti.filterMode = FilterMode.Bilinear;
                    break;
                case "splat":
                    ti.textureType = TextureImporterType.Default;
                    ti.sRGBTexture = false;
                    ti.alphaSource = TextureImporterAlphaSource.FromInput;
                    ti.alphaIsTransparency = false;
                    ti.textureCompression = TextureImporterCompression.CompressedHQ;
                    break;
                case "lakedepth":
                    ti.textureType = TextureImporterType.SingleChannel;
                    var s = new TextureImporterSettings();
                    ti.ReadTextureSettings(s);
                    s.singleChannelComponent = TextureImporterSingleChannelComponent.Red;
                    ti.SetTextureSettings(s);
                    ti.sRGBTexture = false;
                    ti.alphaSource = TextureImporterAlphaSource.None;
                    ti.textureCompression = TextureImporterCompression.Uncompressed;
                    ti.filterMode = FilterMode.Bilinear;
                    ti.isReadable = true;   // the map inspector reads lake depths on the CPU
                    break;
            }
        }
    }
}
