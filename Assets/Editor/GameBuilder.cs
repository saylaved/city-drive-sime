using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// Prepares URP, base materials and the start scene, then builds the player.
public static class GameBuilder
{
    const string ScenePath = "Assets/Generated/Main.unity";

    [MenuItem("Zarechye/Prepare project")]
    public static void Prepare()
    {
        Directory.CreateDirectory("Assets/Generated");
        Directory.CreateDirectory("Assets/Resources");
        AssetDatabase.Refresh();

        SetupPipeline();
        CreateMaterial("Assets/Resources/BaseLit.mat", false);
        CreateMaterial("Assets/Resources/BaseEmissive.mat", true);
        CreateGlass("Assets/Resources/BaseGlass.mat");
        if (AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Sky.mat") == null)
            AssetDatabase.CreateAsset(new Material(Shader.Find("Skybox/Procedural")), "Assets/Resources/Sky.mat");
        UsePhysicalKeys();
        DriveTest.Run();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // Fog in the saved scene keeps the fog shader variants in the build.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        CityImporter.AddToScene();
        new GameObject("Game").AddComponent<GameBootstrap>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
    }

    public static void Build()
    {
        Prepare();
        PlayerSettings.productName = "Zarechye";
        PlayerSettings.companyName = "Zarechye Project";
        PlayerSettings.colorSpace = ColorSpace.Linear;

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = GetArgument("-customBuildPath") ?? "build/Zarechye.exe",
            target = BuildTarget.StandaloneWindows64
        });
        bool succeeded = report.summary.result == BuildResult.Succeeded;
        Debug.Log($"Build result: {report.summary.result}, errors: {report.summary.totalErrors}");
        if (Application.isBatchMode) EditorApplication.Exit(succeeded ? 0 : 1);
    }

    // Key positions instead of letters, so WASD works with the Russian layout too.
    static void UsePhysicalKeys()
    {
        var input = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/InputManager.asset")[0]);
        input.FindProperty("m_UsePhysicalKeys").boolValue = true;
        input.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetupPipeline()
    {
        const string pipelinePath = "Assets/Generated/Pipeline.asset";
        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
        if (pipeline == null)
        {
            var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            rendererData.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            rendererData.renderingMode = RenderingMode.ForwardPlus;
            AssetDatabase.CreateAsset(rendererData, "Assets/Generated/Renderer.asset");
            pipeline = UniversalRenderPipelineAsset.Create(rendererData);
            pipeline.shadowDistance = 110f;
            pipeline.shadowCascadeCount = 3;
            pipeline.msaaSampleCount = 2;
            pipeline.supportsHDR = true;
            AssetDatabase.CreateAsset(pipeline, pipelinePath);
        }

        GraphicsSettings.defaultRenderPipeline = pipeline;
        int activeLevel = QualitySettings.GetQualityLevel();
        for (int level = 0; level < QualitySettings.names.Length; level++)
        {
            QualitySettings.SetQualityLevel(level, false);
            QualitySettings.renderPipeline = pipeline;
        }
        QualitySettings.SetQualityLevel(activeLevel, false);
    }

    static void CreateMaterial(string path, bool emissive)
    {
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        if (emissive)
        {
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            material.SetColor("_EmissionColor", Color.white);
        }
        AssetDatabase.CreateAsset(material, path);
    }

    static void CreateGlass(string path)
    {
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        material.SetFloat("_Cull", (float)CullMode.Off);
        material.SetFloat("_Smoothness", 0.95f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetOverrideTag("RenderType", "Transparent");
        material.renderQueue = (int)RenderQueue.Transparent;
        material.SetShaderPassEnabled("ShadowCaster", false);
        AssetDatabase.CreateAsset(material, path);
    }

    static string GetArgument(string name)
    {
        string[] arguments = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(arguments, name);
        return index >= 0 && index + 1 < arguments.Length ? arguments[index + 1] : null;
    }
}
