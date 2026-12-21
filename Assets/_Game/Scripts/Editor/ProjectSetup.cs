using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace Gclone.EditorTools
{
    /// <summary>
    /// Ställer in projektet för Meta Quest (OpenXR). Kan köras flera gånger utan problem.
    /// Meny: gclone → Ställ in projektet för Quest
    /// Batch: Unity.exe -batchmode -quit -projectPath . -executeMethod Gclone.EditorTools.ProjectSetup.Run
    /// </summary>
    public static class ProjectSetup
    {
        public const string GroundLayerName = "Ground";
        public const string PlayerLayerName = "Player";
        public const int GroundLayer = 8;
        public const int PlayerLayer = 9;

        const string OpenXRLoader = "UnityEngine.XR.OpenXR.OpenXRLoader";
        const string XRSettingsPath = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";

        [MenuItem("gclone/Ställ in projektet för Quest", true)]
        static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("gclone/Ställ in projektet för Quest")]
        public static void Run()
        {
            SetupLayers();
            SetupPlayerSettings();
            SetupXR(BuildTargetGroup.Standalone);
            SetupXR(BuildTargetGroup.Android);
            AssetDatabase.SaveAssets();
            Debug.Log("[gclone] Projektet är inställt för Quest.");
        }

        static void SetupLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            layers.GetArrayElementAtIndex(GroundLayer).stringValue = GroundLayerName;
            layers.GetArrayElementAtIndex(PlayerLayer).stringValue = PlayerLayerName;
            tagManager.ApplyModifiedProperties();

            // Spelarens egna kolliderare ska inte krocka med varandra
            Physics.IgnoreLayerCollision(PlayerLayer, PlayerLayer, true);
        }

        static void SetupPlayerSettings()
        {
            PlayerSettings.companyName = "gclone";
            PlayerSettings.productName = "gclone";
            PlayerSettings.colorSpace = ColorSpace.Linear;

            // Både gamla och nya input-systemet (OpenXR använder det nya)
            var playerSettings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            playerSettings.FindProperty("activeInputHandler").intValue = 2;
            playerSettings.ApplyModifiedProperties();

            // Android / Quest-krav
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.gclone.game");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
        }

        static void SetupXR(BuildTargetGroup group)
        {
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget))
            {
                perTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(XRSettingsPath);
                if (perTarget == null)
                {
                    if (!AssetDatabase.IsValidFolder("Assets/XR")) AssetDatabase.CreateFolder("Assets", "XR");
                    perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                    AssetDatabase.CreateAsset(perTarget, XRSettingsPath);
                }
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
            }

            if (!perTarget.HasManagerSettingsForBuildTarget(group))
                perTarget.CreateDefaultManagerSettingsForBuildTarget(group);

            var settings = perTarget.SettingsForBuildTarget(group);
            settings.InitManagerOnStart = true;
            XRPackageMetadataStore.AssignLoader(settings.Manager, OpenXRLoader, group);
            EditorUtility.SetDirty(perTarget);

            // OpenXR-features
            FeatureHelpers.RefreshFeatures(group);
            var openxr = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            if (openxr == null)
            {
                Debug.LogError($"[gclone] Hittade inga OpenXR-inställningar för {group}");
                return;
            }

            openxr.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
            openxr.depthSubmissionMode = OpenXRSettings.DepthSubmissionMode.Depth16Bit;

            var touch = openxr.GetFeature<OculusTouchControllerProfile>();
            if (touch != null) touch.enabled = true;

            if (group == BuildTargetGroup.Android)
            {
                var quest = openxr.GetFeature<MetaQuestFeature>();
                if (quest != null) quest.enabled = true;
            }

            EditorUtility.SetDirty(openxr);
        }
    }
}
