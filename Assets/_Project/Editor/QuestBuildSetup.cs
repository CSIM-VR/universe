using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Stardust.EditorTools
{
    // Android build: controllers only
    public class QuestBuildSetup : IPreprocessBuildWithReport
    {
        public int callbackOrder => -100;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform == BuildTarget.Android) ControllersOnly();
        }

        static void ControllersOnly()
        {
            var cfg = OVRProjectConfig.CachedProjectConfig;
            if (!cfg || cfg.handTrackingSupport == OVRProjectConfig.HandTrackingSupport.ControllersOnly) return;
            cfg.handTrackingSupport = OVRProjectConfig.HandTrackingSupport.ControllersOnly;
            OVRProjectConfig.CommitProjectConfig(cfg);
            Debug.Log("[QuestBuild] Hand tracking support -> Controllers Only");
        }
    }
}
