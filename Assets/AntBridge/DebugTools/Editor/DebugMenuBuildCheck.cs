using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace AntBridge.DebugTools
{
    /// <summary>
    /// Keeps the debug menu out of the store. Google Play only takes app bundles (.aab), so those are stopped here;
    /// test builds (.apk, or Development Build) go on with a warning. It is deleted together with the DebugTools folder.
    /// </summary>
    public class DebugMenuBuildCheck : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            bool isTest = (report.summary.options & BuildOptions.Development) != 0;
            if (report.summary.platform == BuildTarget.Android && EditorUserBuildSettings.buildAppBundle && !isTest)
                throw new BuildFailedException("The debug menu is still in the game. Delete Assets/AntBridge/DebugTools before you build an app bundle for the store.");

            Debug.LogWarning("[Ant Bridge] This build contains the debug menu. Delete Assets/AntBridge/DebugTools before you send the game to a store or publisher.");
        }
    }
}
