using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

namespace Stardust.EditorTools
{
    public class GradleCompileSdkFix : IPostGenerateGradleAndroidProject
    {
        const int MinCompileSdk = 35, Fallback = 36;
        static readonly Regex CompileSdk = new(@"(compileSdk(?:Version)?\s*=?\s*)(\d+)");

        public int callbackOrder => 999;

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            var root = Path.GetDirectoryName(unityLibraryPath.TrimEnd('/', '\\'));
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) return;
            int sdk = NewestPlatform();
            foreach (var file in Directory.GetFiles(root, "build.gradle", SearchOption.AllDirectories))
            {
                if (file.Contains($"{Path.DirectorySeparatorChar}build{Path.DirectorySeparatorChar}")) continue;
                var text = File.ReadAllText(file);
                var fixedText = CompileSdk.Replace(text, m =>
                    int.Parse(m.Groups[2].Value) < MinCompileSdk ? m.Groups[1].Value + sdk : m.Value);
                if (fixedText == text) continue;
                File.WriteAllText(file, fixedText);
                Debug.Log($"[QuestBuild] compileSdk -> {sdk} in {file.Substring(root.Length + 1)} (targetSdk unchanged)");
            }
        }

        static int NewestPlatform()
        {
            var sdkRoot = EditorPrefs.GetString("AndroidSdkRoot");
            if (string.IsNullOrEmpty(sdkRoot) || !Directory.Exists(sdkRoot))
                sdkRoot = Path.Combine(BuildPipeline.GetPlaybackEngineDirectory(BuildTarget.Android, BuildOptions.None), "SDK");
            var platforms = Path.Combine(sdkRoot, "platforms");
            if (!Directory.Exists(platforms)) return Fallback;
            var levels = Directory.GetDirectories(platforms)
                .Select(d => Regex.Match(Path.GetFileName(d), @"^android-(\d+)$"))
                .Where(m => m.Success).Select(m => int.Parse(m.Groups[1].Value))
                .Where(n => n >= MinCompileSdk).ToList();
            return levels.Count > 0 ? levels.Max() : Fallback;
        }
    }
}
