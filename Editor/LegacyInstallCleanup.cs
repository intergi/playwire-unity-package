using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Projects that upgrade from the old .unitypackage (which used a different layout and depended on the External
// Dependency Manager) are left with files that now break the build. Importing a .unitypackage never deletes
// anything, so remove them once. Does nothing for Package Manager installs.
//
// It runs when the Editor loads (delayed, because assets can't be deleted while the plugin is still being imported) and
// again before every build: batch-mode runs such as "-batchmode -quit" exit before the delayed call fires.
[InitializeOnLoad]
internal class LegacyInstallCleanup : IPreprocessBuildWithReport
{
    private static readonly string[] LegacyAssets =
    {
        // Declared the native SDKs to EDM4U; they are now added by the plugin and a leftover pod would duplicate the iOS SDK
        "Assets/Playwire/Editor/PlaywireDependencies.xml",
        // Bridge AAR of the previous versions (the AAR is now PlaywireUnityPlugin.aar); keeping both duplicates classes
        "Assets/Playwire/Plugins/Android/PlaywireUnityPlugin-debug.aar",
        // XCTest sources that used to be excluded from the Xcode build by the post-processor
        "Assets/Playwire/Plugins/iOS/Tests",
    };

    static LegacyInstallCleanup()
    {
        EditorApplication.delayCall += RemoveLegacyAssets;
    }

    // Before the other build preprocessors, so the leftovers are gone before anything collects plugins or dependencies
    public int callbackOrder => int.MinValue;

    public void OnPreprocessBuild(BuildReport report)
    {
        RemoveLegacyAssets();
    }

    internal static void RemoveLegacyAssets()
    {
        var removed = new List<string>();
        foreach (var path in LegacyAssets)
        {
            if (AssetDatabase.AssetPathToGUID(path).Length > 0 && AssetDatabase.DeleteAsset(path))
            {
                removed.Add(path);
            }
        }

        if (removed.Count > 0)
        {
            Debug.Log("[Playwire] Removed files left over from a previous Playwire version:\n" + string.Join("\n", removed));
        }
    }
}
