using System;
using System.IO;
using ByteDance.PICO.XR;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HighStrung.Editor
{
    /// <summary>
    /// Everything the APK needs, from the command line:
    /// Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod HighStrung.Editor.Build.Apk -out build/high-strung.apk
    /// </summary>
    public static class Build
    {
        public const string ScenePath = "Assets/HighStrung/High Strung.unity";

        [MenuItem("High Strung/Set Up Project")]
        public static void SetUp()
        {
            PlayerSettings.companyName = "Marc Donovici";
            PlayerSettings.productName = "High Strung";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "io.github.marcdvci.highstrung");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
            PlayerSettings.SetStackTraceLogType(LogType.Warning, StackTraceLogType.None);

            var pico = PXR_ProjectSetting.GetProjectConfig();
            pico.videoSeeThrough = true;
            pico.spatialMesh = true;
            pico.planeDetection = true;
            pico.sceneCapture = true;
            pico.handTracking = true;
            pico.eyeTracking = false;
            pico.handTrackingSupportType = HandTrackingSupport.ControllersAndHands;
            pico.meshLod = PxrMeshLod.Medium;
            pico.openMRC = false;
            EditorUtility.SetDirty(pico);

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            var p = new SerializedObject(pipeline);
            p.FindProperty("m_SupportsHDR").boolValue = false;
            p.FindProperty("m_MSAA").intValue = 4;
            p.FindProperty("m_RenderScale").floatValue = 1;
            p.FindProperty("m_AdditionalLightsRenderingMode").intValue = (int)LightRenderingMode.PerPixel;
            p.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
            p.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 2048;
            p.FindProperty("m_AdditionalLightsShadowResolutionTierHigh").intValue = 1024;
            p.FindProperty("m_AdditionalLightsShadowResolutionTierMedium").intValue = 512;
            p.FindProperty("m_SoftShadowsSupported").boolValue = true;
            p.FindProperty("m_ShadowDistance").floatValue = 12;
            p.ApplyModifiedPropertiesWithoutUndo();
            GraphicsSettings.defaultRenderPipeline = pipeline;
            for (int i = 0; i < QualitySettings.count; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(0, false);
            Include("High Strung/Room Light", "High Strung/Link", "High Strung/Solid", "High Strung/Opal", "High Strung/Glow", "TextMeshPro/Mobile/Distance Field");
            AssetDatabase.SaveAssets();
        }

        /// <summary>Shaders that are only named in code have to be listed, or the build leaves them out.</summary>
        static void Include(params string[] names)
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            var list = settings.FindProperty("m_AlwaysIncludedShaders");
            foreach (string name in names)
            {
                var shader = Shader.Find(name);
                if (shader == null) throw new BuildFailedException($"Shader not found: {name}");
                bool there = false;
                for (int i = 0; i < list.arraySize; i++) there |= list.GetArrayElementAtIndex(i).objectReferenceValue == shader;
                if (there) continue;
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void MakeScene(Type root)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.05f, 0.055f, 0.075f);
            RenderSettings.skybox = null;
            new GameObject("High Strung").AddComponent(root);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        public static void Apk() => Make(typeof(App.Game));

        static void Make(Type root)
        {
            SetUp();
            MakeScene(root);
            string output = Argument("-out") ?? "build/high-strung.apk";
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            });
            Debug.Log($"[HighStrung] build {report.summary.result}, {report.summary.totalSize / 1e6:0} MB, {report.summary.totalTime.TotalSeconds:0} s, {report.summary.totalErrors} errors");
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("The APK was not built.");
        }

        public static string Argument(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
