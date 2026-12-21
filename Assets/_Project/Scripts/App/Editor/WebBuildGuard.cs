using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace SynapseWorld.App.Editor
{
    // The web player's C++ is compiled for the shortest build unless asked otherwise, and that choice is kept with the
    // editor's own files, outside the versioned settings: a release made that way is slower and does not say so.
    internal sealed class WebBuildGuard : IPreprocessBuildWithReport
    {
        private const string Platform = "WebGL";
        private const string Setting = "CodeOptimization";
        private const string ForSpeed = "RuntimeSpeedLTO";

        public int callbackOrder => 0;

        public static void CompileForSpeed() => EditorUserBuildSettings.SetPlatformSettings(Platform, Setting, ForSpeed);

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.WebGL || (report.summary.options & BuildOptions.Development) != 0) return;
            if (EditorUserBuildSettings.GetPlatformSettings(Platform, Setting) == ForSpeed) return;
            throw new BuildFailedException("The web player is not set to be compiled for runtime speed. Run SynapseWorld > Rebuild Project Setup, then build again.");
        }
    }
}
