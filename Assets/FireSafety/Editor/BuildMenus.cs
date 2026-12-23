using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;

namespace FireSafety.EditorTools
{
    /// <summary>Player settings and builds for iPhone (ARKit, Xcode project) and Android (ARCore, APK).</summary>
    public static class BuildMenus
    {
        const string BundleId = "com.tranducanh.firesafetyar";
        const string ProductName = "Dien tap PCCC AR";

        [MenuItem("Fire Safety/iOS/Apply build settings")]
        public static void ApplyIos()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.cameraUsageDescription = "Ứng dụng dùng camera để đặt đám cháy và lối thoát ảo lên sàn nhà cho buổi diễn tập PCCC.";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            EnableLoader(BuildTargetGroup.iOS, "UnityEngine.XR.ARKit.ARKitLoader");
            AssetDatabase.SaveAssets();
            Debug.Log("[FireSafety] iOS settings applied (ARKit, IL2CPP, iOS 15, portrait).");
        }

        [MenuItem("Fire Safety/iOS/Build Xcode project")]
        public static void BuildIos()
        {
            ApplyIos();
            Build(BuildTarget.iOS, "Builds/iOS");
        }

        [MenuItem("Fire Safety/Android/Apply build settings")]
        public static void ApplyAndroid()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            // The project template asks for Android 14; the v1.0 APK built by Unity 6000.6 needs Android 8.0 (API 26).
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            EnableLoader(BuildTargetGroup.Android, "UnityEngine.XR.ARCore.ARCoreLoader");
            AssetDatabase.SaveAssets();
            Debug.Log("[FireSafety] Android settings applied (ARCore, IL2CPP, ARM64, OpenGLES3, portrait).");
        }

        [MenuItem("Fire Safety/Android/Build APK")]
        public static void BuildAndroid()
        {
            ApplyAndroid();
            Build(BuildTarget.Android, "Builds/FireSafetyAR.apk");
        }

        static void Build(BuildTarget target, string output)
        {
            var scenes = new List<string>();
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.enabled) scenes.Add(s.path);
            }
            if (scenes.Count == 0)
            {
                throw new BuildFailedException("[FireSafety] No scene in Build Settings. Run Fire Safety > Build Scenario 1 Scene first.");
            }

            Directory.CreateDirectory("Builds");
            // Append to an Xcode project that is already there: it keeps the signing team chosen in Xcode.
            BuildOptions options = target == BuildTarget.iOS && BuildPipeline.BuildCanBeAppended(target, output) == CanAppendBuild.Yes
                ? BuildOptions.AcceptExternalModificationsToPlayer : BuildOptions.None;
            Debug.Log("[FireSafety] Building " + output + (options == BuildOptions.None ? " (new)" : " (append)"));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = output,
                target = target,
                options = options
            });
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException("[FireSafety] Build failed: " + report.summary.result);
            }
            Debug.Log("[FireSafety] Build written to " + output);
        }

        static void EnableLoader(BuildTargetGroup group, string loaderType)
        {
#pragma warning disable 0618
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget) || perTarget == null)
#pragma warning restore 0618
            {
                Debug.LogWarning("[FireSafety] Open Project Settings > XR Plug-in Management once, then apply the settings again.");
                return;
            }
            if (!perTarget.HasSettingsForBuildTarget(group)) perTarget.CreateDefaultSettingsForBuildTarget(group);
            if (!perTarget.HasManagerSettingsForBuildTarget(group)) perTarget.CreateDefaultManagerSettingsForBuildTarget(group);

            XRGeneralSettings settings = perTarget.SettingsForBuildTarget(group);
            settings.InitManagerOnStart = true;
            XRManagerSettings manager = perTarget.ManagerSettingsForBuildTarget(group);
            if (!XRPackageMetadataStore.AssignLoader(manager, loaderType, group))
            {
                Debug.Log("[FireSafety] Loader already enabled or could not be assigned: " + loaderType);
            }
            EditorUtility.SetDirty(perTarget);
        }
    }
}
