using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Idempotent project setup for the jam kit: layers, collision matrix, kit URP assets,
/// quality mapping, player and editor settings. Safe to run again at any time.
/// </summary>
public static class JamKitProjectSetup
{
    public const string SettingsFolder = "Assets/_JamKit/Settings";
    public const string PipelinePath = SettingsFolder + "/JamKit_URP.asset";
    public const string RendererPath = SettingsFolder + "/JamKit_Renderer.asset";
    public const string WebPipelinePath = SettingsFolder + "/JamKit_URP_Web.asset";
    public const string WebRendererPath = SettingsFolder + "/JamKit_Renderer_Web.asset";
    public const string VolumePath = SettingsFolder + "/JamKit_DefaultVolume.asset";

    private const string SourcePipeline = "Assets/Settings/PC_RPAsset.asset";
    private const string SourceRenderer = "Assets/Settings/PC_Renderer.asset";
    private const string SourceVolume = "Assets/Settings/SampleSceneProfile.asset";

    [MenuItem("Tools/Hadebameyi/Kurulum/Proje ayarlarını uygula")]
    public static void ApplyAll()
    {
        EnsureLayers();
        ConfigureCollisions();
        EnsurePipelines();
        ApplyPlayerSettings();
        ApplyEditorSettings();
        JamKitInputSetup.Apply();
        JamKitAudioSetup.Apply();
        JamKitVfxAssets.Build();
        AssetDatabase.SaveAssets();
        Debug.Log("JAMKIT_SETUP_READY");
    }

    public static void EnsureLayers()
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");
        for (int i = 0; i < GameLayers.Names.Length; i++)
        {
            int slot = GameLayers.First + i;
            SerializedProperty layer = layers.GetArrayElementAtIndex(slot);
            string wanted = GameLayers.Names[i];
            if (layer.stringValue == wanted) continue;
            if (!string.IsNullOrEmpty(layer.stringValue))
                throw new InvalidOperationException(
                    $"Katman {slot} başka bir adla dolu: '{layer.stringValue}'. Beklenen: '{wanted}'.");
            layer.stringValue = wanted;
        }
        tagManager.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void ConfigureCollisions()
    {
        for (int layer = 0; layer < 32; layer++)
            Physics.IgnoreLayerCollision(GameLayers.Viewmodel, layer, true);
        Physics.IgnoreLayerCollision(GameLayers.Projectile, GameLayers.Projectile, true);
        Physics.IgnoreLayerCollision(GameLayers.Projectile, GameLayers.Trigger, true);
        Physics.IgnoreLayerCollision(GameLayers.Ragdoll, GameLayers.Player, true);
        Physics.IgnoreLayerCollision(GameLayers.Pickup, GameLayers.Enemy, true);
        Physics.IgnoreLayerCollision(GameLayers.Pickup, GameLayers.Pickup, true);
    }

    public static void EnsurePipelines()
    {
        var volume = CopyOnce<VolumeProfile>(SourceVolume, VolumePath);
        var renderer = CopyOnce<UniversalRendererData>(SourceRenderer, RendererPath);
        EnsureDecalFeature(renderer);
        var pipeline = CopyOnce<UniversalRenderPipelineAsset>(SourcePipeline, PipelinePath);
        ConfigurePipeline(pipeline, renderer, volume, 4);

        var webRenderer = CopyOnce<UniversalRendererData>(RendererPath, WebRendererPath);
        RemoveFeature<ScreenSpaceAmbientOcclusion>(webRenderer);
        var webPipeline = CopyOnce<UniversalRenderPipelineAsset>(PipelinePath, WebPipelinePath);
        ConfigurePipeline(webPipeline, webRenderer, volume, 1);

        GraphicsSettings.defaultRenderPipeline = pipeline;
        int current = QualitySettings.GetQualityLevel();
        string[] names = QualitySettings.names;
        for (int i = 0; i < names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = names[i] == "Mobile" ? webPipeline : pipeline;
            if (names[i] == "PC") QualitySettings.vSyncCount = 1;
        }
        QualitySettings.SetQualityLevel(current, false);
    }

    private static T CopyOnce<T>(string source, string target) where T : UnityEngine.Object
    {
        if (AssetDatabase.LoadAssetAtPath<T>(target) == null && !AssetDatabase.CopyAsset(source, target))
            throw new InvalidOperationException($"Kopyalanamadı: {source} → {target}");
        return AssetDatabase.LoadAssetAtPath<T>(target);
    }

    private static void ConfigurePipeline(UniversalRenderPipelineAsset pipeline, ScriptableRendererData renderer,
        VolumeProfile volume, int msaa)
    {
        var so = new SerializedObject(pipeline);
        SerializedProperty list = so.FindProperty("m_RendererDataList");
        list.arraySize = 1;
        list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
        so.FindProperty("m_DefaultRendererIndex").intValue = 0;
        so.FindProperty("m_VolumeProfile").objectReferenceValue = volume;
        so.FindProperty("m_RequireDepthTexture").boolValue = true;
        so.FindProperty("m_MSAA").intValue = msaa;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(pipeline);
    }

    private static void EnsureDecalFeature(ScriptableRendererData renderer)
    {
        if (renderer.rendererFeatures.Exists(f => f is DecalRendererFeature)) return;
        var feature = ScriptableObject.CreateInstance<DecalRendererFeature>();
        feature.name = "Decal";
        AssetDatabase.AddObjectToAsset(feature, renderer);
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);

        var featureSo = new SerializedObject(feature);
        SerializedProperty technique = featureSo.FindProperty("m_Settings.technique");
        technique.enumValueIndex = Array.IndexOf(technique.enumNames, "ScreenSpace");
        featureSo.ApplyModifiedPropertiesWithoutUndo();

        var so = new SerializedObject(renderer);
        SerializedProperty features = so.FindProperty("m_RendererFeatures");
        SerializedProperty map = so.FindProperty("m_RendererFeatureMap");
        features.arraySize++;
        features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;
        map.arraySize++;
        map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(renderer);
    }

    private static void RemoveFeature<T>(ScriptableRendererData renderer) where T : ScriptableRendererFeature
    {
        var so = new SerializedObject(renderer);
        SerializedProperty features = so.FindProperty("m_RendererFeatures");
        SerializedProperty map = so.FindProperty("m_RendererFeatureMap");
        for (int i = features.arraySize - 1; i >= 0; i--)
        {
            if (!(features.GetArrayElementAtIndex(i).objectReferenceValue is T feature)) continue;
            features.GetArrayElementAtIndex(i).objectReferenceValue = null;
            features.DeleteArrayElementAtIndex(i);
            map.DeleteArrayElementAtIndex(i);
            so.ApplyModifiedPropertiesWithoutUndo();
            UnityEngine.Object.DestroyImmediate(feature, true);
            so.Update();
        }
        EditorUtility.SetDirty(renderer);
    }

    public static void ApplyPlayerSettings()
    {
        PlayerSettings.companyName = "Hadebameyi";
        PlayerSettings.productName = "Hadebameyi";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.hadebameyi.jam");
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
    }

    public static void ApplyEditorSettings()
    {
        EditorSettings.assetNamingUsesSpace = false;
    }
}
