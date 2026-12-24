using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Lumivore.EditorTools
{
    /// <summary>Command-line builds: Unity -batchmode -quit -projectPath . -executeMethod Lumivore.EditorTools.Builds.Playtest</summary>
    public static class Builds
    {
        static readonly string[] Scenes = { "Assets/Lumivore/Scenes/Main.unity" };
        static void Make(string path, BuildTarget t, BuildOptions o) { Directory.CreateDirectory(Path.GetDirectoryName(path)); var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = Scenes, locationPathName = path, target = t, options = o }); Debug.Log($"[Lumivore] build {r.summary.result} {r.summary.totalSize / 1048576} MB {r.summary.totalTime}"); if (r.summary.result != BuildResult.Succeeded) throw new Exception("Build failed"); }
        [MenuItem("Lumivore/Build/Windows playtest")] public static void Playtest() => Make("Build/Playtest/Emberfin.exe", BuildTarget.StandaloneWindows64, BuildOptions.Development);
        /// <summary>Release player with the bot, for store screenshots without the development watermark.</summary>
        public static void DeepAndCapture() { ProjectBuilder.RunDeep(); Capture(); }
        public static void Capture() { var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = Scenes, locationPathName = "Build/Capture/Emberfin.exe", target = BuildTarget.StandaloneWindows64, extraScriptingDefines = new[] { "LUMI_CAPTURE" } }); Debug.Log($"[Lumivore] build {r.summary.result} capture"); }
        public static void Setup() => ProjectBuilder.Run();
        /// <summary>Content only; a player build after it runs in its own process, which keeps memory low.</summary>
        public static void Deep() => ProjectBuilder.RunDeep();
        public static void DeepAndPlaytest() { ProjectBuilder.RunDeep(); Playtest(); }
        public static void SetupAndPlaytest() { ProjectBuilder.Run(); Playtest(); }
        static void NdkPath(string p) { var ty = Type.GetType("UnityEditor.Android.AndroidExternalToolsSettings, UnityEditor.Android.Extensions"); ty?.GetProperty("ndkRootPath")?.SetValue(null, p); }
        /// <summary>Builds with a newer SDK (Play needs API 36) and puts Unity's own setting back, since other projects share it.</summary>
        static void WithSdk(Action build)
        {
            var root = Type.GetType("UnityEditor.Android.AndroidExternalToolsSettings, UnityEditor.Android.Extensions")?.GetProperty("sdkRootPath");
            string sdk = Environment.GetEnvironmentVariable("LUMIVORE_SDK");
            if (string.IsNullOrEmpty(sdk) || root == null) { build(); return; }
            string old = root.GetValue(null) as string; if (old != null && old.Contains("PlaybackEngines")) old = null; // null = the SDK that ships with Unity
            root.SetValue(null, sdk); try { build(); } finally { root.SetValue(null, old); }
        }
        static void Ndk() { string p = Environment.GetEnvironmentVariable("LUMIVORE_NDK"); if (!string.IsNullOrEmpty(p)) NdkPath(p); }
        [MenuItem("Lumivore/Build/Android APK")] public static void Apk() { Ndk(); EditorUserBuildSettings.buildAppBundle = false; WithSdk(() => Make("Build/Android/Emberfin.apk", BuildTarget.Android, BuildOptions.None)); }
        /// <summary>Store bundle. Signing comes from the environment so no key ever sits in the project.</summary>
        [MenuItem("Lumivore/Build/Android App Bundle")] public static void Aab() { Ndk(); string ks = Environment.GetEnvironmentVariable("LUMIVORE_KEYSTORE"); if (!string.IsNullOrEmpty(ks)) { PlayerSettings.Android.useCustomKeystore = true; PlayerSettings.Android.keystoreName = ks; PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable("LUMIVORE_KEYSTORE_PASS"); PlayerSettings.Android.keyaliasName = Environment.GetEnvironmentVariable("LUMIVORE_KEY_ALIAS"); PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable("LUMIVORE_KEY_PASS"); } EditorUserBuildSettings.buildAppBundle = true; WithSdk(() => Make("Build/Android/Emberfin.aab", BuildTarget.Android, BuildOptions.None)); }
        /// <summary>A clean Windows game with a launcher that opens two windows side by side, to play against yourself.</summary>
        [MenuItem("Lumivore/Build/Windows desktop")] public static void Desktop()
        {
            bool was = PlayerSettings.resizableWindow; PlayerSettings.resizableWindow = true;
            try { Make("Build/Desktop/Emberfin.exe", BuildTarget.StandaloneWindows64, BuildOptions.None); } finally { PlayerSettings.resizableWindow = was; }
            System.IO.File.WriteAllText("Build/Desktop/Play against yourself.bat", "@echo off\r\ncd /d \"%~dp0\"\r\nstart \"\" Emberfin.exe -screen-fullscreen 0 -seat 0\r\nstart \"\" Emberfin.exe -screen-fullscreen 0 -seat 1\r\n");
        }
        public static void DesktopAndPlaytest() { Desktop(); Playtest(); }
        [MenuItem("Lumivore/Build/iOS Xcode project")] public static void Ios() => Make("Build/iOS/Emberfin", BuildTarget.iOS, BuildOptions.None);
    }
}
