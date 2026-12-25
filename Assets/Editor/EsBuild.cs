using System;
using System.IO;
using EnigmaSnake;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Entry points for the command line (-executeMethod):
///   EsBuild.Tour     plays the whole game in the editor and saves pictures in Screenshots/. Run it WITHOUT -quit and without -nographics.
///   EsBuild.TestApk  APK with the debug key, ARM64 + x86_64 (emulator). BB_OUTPUT is optional.
///   EsBuild.Release  signed AAB, ARM64 + ARMv7. Needs BB_KEYSTORE, BB_KEYSTORE_PASS, BB_KEY_ALIAS, BB_KEY_PASS,
///                    BB_VERSION_CODE, BB_VERSION_NAME and BB_OUTPUT.
/// Keys come only from these variables and are never written in the project.
/// </summary>
public static class EsBuild
{
    public const string PackageName = "com.MaarcoDev.EnigmaSnake";
    private const string ProductName = "Enigma Snake";
    private const string ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("Enigma Snake/Build scene")]
    public static void BuildScene()
    {
        // The scene stays empty on purpose: App starts by itself and creates everything.
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new Exception("Scene not saved");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }

    [MenuItem("Enigma Snake/Tour")]
    public static void Tour()
    {
        try
        {
            Configure();
            BuildScene();
            SessionState.SetBool(EnigmaSnake.Tour.Flag, true);
            EditorApplication.EnterPlaymode();
        }
        catch (Exception e)
        {
            Debug.LogError("[bb] " + e);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }

    public static void TestApk()
    {
        Run(() =>
        {
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64;
            PlayerSettings.Android.useCustomKeystore = false;
            EditorUserBuildSettings.buildAppBundle = false;
            Build(Env("BB_OUTPUT", "Builds/enigma-snake-test.apk"));
        });
    }

    public static void Release()
    {
        Run(() =>
        {
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.bundleVersionCode = int.Parse(Env("BB_VERSION_CODE"));
            PlayerSettings.bundleVersion = Env("BB_VERSION_NAME");
            string output = Env("BB_OUTPUT");
            string keystore = Env("BB_KEYSTORE");
            if (!File.Exists(keystore)) throw new Exception("BB_KEYSTORE: file not found");
            try
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = keystore;
                PlayerSettings.Android.keystorePass = Env("BB_KEYSTORE_PASS");
                PlayerSettings.Android.keyaliasName = Env("BB_KEY_ALIAS");
                PlayerSettings.Android.keyaliasPass = Env("BB_KEY_PASS");
                EditorUserBuildSettings.buildAppBundle = true;
                Build(output);
            }
            finally
            {
                PlayerSettings.Android.useCustomKeystore = false;
                PlayerSettings.Android.keystoreName = "";
                PlayerSettings.Android.keystorePass = "";
                PlayerSettings.Android.keyaliasName = "";
                PlayerSettings.Android.keyaliasPass = "";
            }
        });
    }

    private static void Run(Action build)
    {
        int code = 1;
        try
        {
            Configure();
            BuildScene();
            build();
            code = 0;
        }
        catch (Exception e) { Debug.LogError("[bb] " + e); }
        AssetDatabase.SaveAssets();
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }

    private static string Env(string name, string fallback = null)
    {
        string v = Environment.GetEnvironmentVariable(name);
        if (!string.IsNullOrEmpty(v)) return v;
        if (fallback != null) return fallback;
        throw new Exception("Missing environment variable " + name);
    }

    private static void Build(string output)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = output,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None
        });
        Debug.Log("[bb] Build " + report.summary.result + " -> " + output);
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Build failed, errors: " + report.summary.totalErrors);
    }

    /// <summary>All the project settings that matter, so that they do not depend on what is stored in ProjectSettings.</summary>
    private static void Configure()
    {
        var android = NamedBuildTarget.Android;
        PlayerSettings.companyName = "MaarcoDev";
        PlayerSettings.productName = ProductName;
        PlayerSettings.SetApplicationIdentifier(android, PackageName);
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Low);
        PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)24;
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
        PlayerSettings.Android.forceInternetPermission = false;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3, GraphicsDeviceType.Vulkan });
        PlayerSettings.colorSpace = ColorSpace.Gamma;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.statusBarHidden = true;
        PlayerSettings.SplashScreen.backgroundColor = Theme.All[0].Sky;
        GraphicsSettings.defaultRenderPipeline = null;
        SetIcons();
        AssetDatabase.SaveAssets();
    }

    private static void SetIcons()
    {
        var full = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/icon.png");
        var back = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/icon_background.png");
        var front = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/icon_foreground.png");
        if (full == null || back == null || front == null)
        {
            Debug.LogWarning("[bb] Icon files missing: the Unity icon stays.");
            return;
        }
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { full }, IconKind.Any);
        foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
        {
            var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (var icon in icons)
            {
                if (icon.maxLayerCount >= 2)
                {
                    icon.SetTexture(back, 0);
                    icon.SetTexture(front, 1);
                }
                else icon.SetTexture(full, 0);
            }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        }
    }
}
