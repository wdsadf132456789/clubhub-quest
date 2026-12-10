using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEngine.Rendering;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.Hands.OpenXR;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace ClubHub.Editor
{
    internal static class ClubHubQuestBuild
    {
        public static void Build()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                throw new BuildFailedException("Android Build Support is required.");

            var xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
            if (!xr || !xr.Manager || !xr.Manager.activeLoaders.Any(loader => loader is OpenXRLoader))
                throw new BuildFailedException("Enable the Android OpenXR loader for Quest.");
            var openXR = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            var quest = openXR ? openXR.GetFeature<MetaQuestFeature>() : null;
            var touch = openXR ? openXR.GetFeature<OculusTouchControllerProfile>() : null;
            if (!quest || !quest.enabled || !touch || !touch.enabled)
                throw new BuildFailedException("Enable Meta Quest Support and Oculus Touch Controller Profile.");
            quest.ForceRemoveInternetPermission = false;
            var hands = openXR.GetFeature<HandTracking>();
            if (!hands) throw new BuildFailedException("Android OpenXR Hand Tracking Subsystem is missing.");
            hands.enabled = true;

            xr.InitManagerOnStart = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.clubhub.quest");
            EditorUserBuildSettings.buildAppBundle = false;

            const string output = "Build/Android/ClubHub-Quest.apk";
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.Android
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Quest APK build " + report.summary.result);
        }
    }
}
