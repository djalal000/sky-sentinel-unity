#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SkySentinel.EditorTools
{
    /// <summary>
    /// Applies the player settings the game needs (name, Android package id, landscape, IL2CPP/ARM64)
    /// whenever the project opens and right before every build, so Unity Cloud Build gets them too.
    /// </summary>
    [InitializeOnLoad]
    public class BuildSetup : IPreprocessBuildWithReport
    {
        public const string ScenePath = "Assets/Scenes/Main.unity";
        public const string IconPath = "Assets/Art/Icon.png";
        static BuildSetup() { EditorApplication.delayCall += Apply; }

        public int callbackOrder => 0;
        public void OnPreprocessBuild(BuildReport report) { Apply(); }

        [MenuItem("Sky Sentinel/Apply Project Settings")]
        public static void Apply()
        {
            PlayerSettings.companyName = "Djalal";
            PlayerSettings.productName = "Sky Sentinel";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.djalal.skysentinel");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.runInBackground = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color(0.02f, 0.02f, 0.03f);

            // app icon from the game logo
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            var scenes = EditorBuildSettings.scenes;
            if (scenes.Length == 0 || scenes[0].path != ScenePath)
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
#endif
