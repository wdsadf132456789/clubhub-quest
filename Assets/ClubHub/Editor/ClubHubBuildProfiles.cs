using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.Management;
using UnityEditor.Build.Profile;
using UnityEngine;

namespace ClubHub.Editor
{
    internal static class ClubHubBuildProfiles
    {
        static readonly string[] SceneNames = { "DormRoom", "ClubCenter", "PracticeRoom", "LoungeRoom", "LoftDorm" };

        [MenuItem("ClubHub/Create Desktop Build Profile")]
        public static void Desktop() => Create(BuildTarget.StandaloneLinux64, "ClubHub Desktop", false);

        [MenuItem("ClubHub/Create PCVR Build Profile")]
        public static void PCVR() => Create(BuildTarget.StandaloneWindows64, "ClubHub PCVR", true);

        [MenuItem("ClubHub/Create Web Build Profile")]
        public static void Web()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                Debug.LogWarning("Install Web Build Support for this Editor version before creating the ClubHub Web profile.");
                return;
            }

            PlayerSettings.WebGL.template = "PROJECT:ClubHub";
            PlayerSettings.WebGL.decompressionFallback = true;
            var existing = BuildProfile.GetAllBuildProfiles().FirstOrDefault(profile => profile.name == "ClubHub Web");
            if (existing)
            {
                ConfigureDesktop(existing);
                return;
            }

            foreach (var platform in BuildProfile.GetInstalledPlatformModules())
            {
                if (!platform.displayName.StartsWith("Web", StringComparison.OrdinalIgnoreCase)) continue;
                BuildProfile.CreateBuildProfile(platform.platformGuid, "ClubHub Web", ConfigureDesktop);
                return;
            }
            Debug.LogWarning("The Web platform is missing from Unity's installed build modules.");
        }

        static void Create(BuildTarget target, string name, bool xr)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
            {
                Debug.LogWarning(name + " requires its Unity build support module.");
                return;
            }

            var existing = BuildProfile.GetAllBuildProfiles().FirstOrDefault(profile => profile.name == name);
            if (existing)
            {
                Configure(existing, xr);
                return;
            }

            var platformName = xr ? "Windows" : "Linux";
            foreach (var platform in BuildProfile.GetInstalledPlatformModules())
            {
                if (!platform.displayName.StartsWith(platformName, StringComparison.OrdinalIgnoreCase) ||
                    platform.displayName.Contains("Server", StringComparison.OrdinalIgnoreCase)) continue;
                BuildProfile.CreateBuildProfile(platform.platformGuid, name, xr ? ConfigurePCVR : ConfigureDesktop);
                return;
            }
            Debug.LogWarning("No installed platform module was found for " + platformName + ".");
        }

        [InitializeOnLoadMethod]
        static void QueueOpenXRSettingsRepair() => EditorApplication.delayCall += RepairOpenXRSettings;

        [MenuItem("ClubHub/Repair OpenXR Settings")]
        static void RepairOpenXRSettings()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            int removed = 0;
            foreach (var target in new[] { BuildTargetGroup.Standalone, BuildTargetGroup.Android })
            {
                var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(target);
                if (!settings) continue;
                using var serialized = new SerializedObject(settings);
                var features = serialized.FindProperty("features");
                if (features == null) continue;

                bool changed = false;
                for (int i = features.arraySize - 1; i >= 0; i--)
                {
                    if (features.GetArrayElementAtIndex(i).objectReferenceValue != null) continue;

                    // An unresolved object reference can take one delete to clear and a second to remove.
                    int size = features.arraySize;
                    features.DeleteArrayElementAtIndex(i);
                    if (features.arraySize == size) features.DeleteArrayElementAtIndex(i);
                    changed = true;
                    removed++;
                }

                if (!changed) continue;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssetIfDirty(settings);
            }

            if (removed > 0) Debug.Log($"ClubHub removed {removed} missing OpenXR feature references.");
        }

        [MenuItem("ClubHub/Build Desktop")]
        static void BuildDesktop()
        {
            var profile = BuildProfile.GetAllBuildProfiles().FirstOrDefault(item => item.name == "ClubHub Desktop");
            if (!profile)
            {
                Debug.LogWarning("Create the ClubHub Desktop profile before building.");
                return;
            }

            RepairOpenXRSettings();
            string folder = EditorUtility.SaveFolderPanel("ClubHub Desktop output", "", "");
            if (string.IsNullOrEmpty(folder)) return;
            var settings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
            var manager = settings ? settings.Manager : null;
            var loaders = manager ? new List<XRLoader>(manager.activeLoaders) : null;
            bool initialize = settings && settings.InitManagerOnStart;
            try
            {
                if (manager && !manager.TrySetLoaders(new List<XRLoader>()))
                    throw new InvalidOperationException("Exit Play Mode before building ClubHub Desktop.");
                if (settings) settings.InitManagerOnStart = false;
                BuildPipeline.BuildPlayer(new BuildPlayerWithProfileOptions
                {
                    buildProfile = profile,
                    locationPathName = System.IO.Path.Combine(folder, "ClubHub.x86_64")
                });
            }
            finally
            {
                if (manager) manager.TrySetLoaders(loaders);
                if (settings) settings.InitManagerOnStart = initialize;
            }
        }

        static void ConfigureDesktop(BuildProfile profile) => Configure(profile, false);
        static void ConfigurePCVR(BuildProfile profile) => Configure(profile, true);

        static void Configure(BuildProfile profile, bool xr)
        {
            profile.overrideGlobalScenes = true;
            profile.scenes = System.Array.ConvertAll(SceneNames,
                name => new EditorBuildSettingsScene("Assets/ClubHub/Scenes/" + name + ".unity", true));
            profile.scriptingDefines = xr ? new[] { "CLUBHUB_PCVR" } : System.Array.Empty<string>();
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }
    }
}
