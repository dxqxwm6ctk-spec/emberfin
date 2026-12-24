using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Lumivore.EditorTools
{
    /// <summary>Tells each store that phones, tablets and computers are all welcome.</summary>
    public sealed class Stores : IPostprocessBuildWithReport, IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 50;
        public void OnPostprocessBuild(BuildReport r)
        {
            if (r.summary.platform != BuildTarget.iOS) return; string p = Path.Combine(r.summary.outputPath, "Info.plist"), s = File.ReadAllText(p); string add = "";
            void Key(string k, string v) { if (!s.Contains($"<key>{k}</key>")) add += $"    <key>{k}</key>\n    {v}\n"; }
            Key("GADDelayAppMeasurementInit", "<true/>"); /* the ad library stays quiet until an offer is tapped */ Key("UISupportsTrueScreenSizeOnMac", "<true/>"); Key("UIApplicationSupportsIndirectInputEvents", "<true/>"); Key("GCSupportsControllerUserInteraction", "<true/>"); Key("GCSupportedGameControllers", "<array><dict><key>ProfileName</key><string>ExtendedGamepad</string></dict></array>"); Key("CFBundleLocalizations", "<array><string>en</string><string>ar</string></array>");
            int end = s.LastIndexOf("</dict>", System.StringComparison.Ordinal); File.WriteAllText(p, s.Insert(end, add));
        }
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string p = Path.Combine(path, "src/main/AndroidManifest.xml"), s = File.ReadAllText(p), add = "";
            foreach (var f in new[] { "android.hardware.type.pc", "android.hardware.gamepad", "android.hardware.touchscreen" }) if (!s.Contains($"\"{f}\"")) add += $"  <uses-feature android:name=\"{f}\" android:required=\"false\" />\n";
            const string quiet = "com.google.android.gms.ads.DELAY_APP_MEASUREMENT_INIT"; if (!s.Contains(quiet)) s = s.Insert(s.LastIndexOf("</application>", System.StringComparison.Ordinal), $"<meta-data android:name=\"{quiet}\" android:value=\"true\" />\n"); File.WriteAllText(p, s.Insert(s.LastIndexOf("</manifest>", System.StringComparison.Ordinal), add));
        }
    }
}
