#if UNITY_IOS
using UnityEngine;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;

internal class PostBuildProcessoriOS: PostBuildProcessorBase
{
    [PostProcessBuildAttribute(0)]
    public static void OnPostrocessBuild(BuildTarget target, string pathToBuiltProject) 
    {
        if (target == BuildTarget.iOS)
        {
            // Get project into C#
            var projectPath = PBXProject.GetPBXProjectPath(pathToBuiltProject);
            var project = new PBXProject();
            project.ReadFromFile(projectPath);

            var settings = PlaywireSettings.instance;
            string gamAppId = RequireGamAppId(settings.iosGamAppId, "iOS");

            // Define path with iOS resources
            string iOSResourcesPath = ConfigPath("iOS");

            var plistPath = Path.Combine(pathToBuiltProject, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);

            // Update Info.plist to include necessary parameters
            plist.root.SetString("GADApplicationIdentifier", gamAppId);
            plist.root.SetBoolean("GADIsAdManagerApp", true);
            if (settings.iosUserTrackingEnabled)
            {
                plist.root.SetString("NSUserTrackingUsageDescription", settings.iosUserTrackingDescription);
            }

            // Update Info.plist to include list of required SKAdNetworkIds
            string skAdNetworkIdsPath = Path.Combine(iOSResourcesPath, "skadnetworkids.plist");
            AddSKAdNetworkIds(plist, skAdNetworkIdsPath);

            plist.WriteToFile(plistPath);

            // Get targetGuids
            var unityFrameworkTargetGuid = project.GetUnityFrameworkTargetGuid();
            var unityMainTargetGuid = project.GetUnityMainTargetGuid();

            // The static AppLovin MAX adapters need -ObjC to load their Objective-C classes
            project.AddBuildProperty(unityMainTargetGuid, "OTHER_LDFLAGS", "-ObjC");
            project.AddBuildProperty(unityFrameworkTargetGuid, "OTHER_LDFLAGS", "-ObjC");

            AddPlaywireSwiftPackage(project, projectPath, unityFrameworkTargetGuid, unityMainTargetGuid);
            EnableSwiftInFramework(project, pathToBuiltProject, unityFrameworkTargetGuid);

            // Save all changes
            project.WriteToFile(projectPath);

            // PBXProject can't change an existing package reference or build phase, so do it on the saved file. Needed
            // when appending to an Xcode project that was exported by a previous plugin version.
            var saved = File.ReadAllText(projectPath);
            saved = XcodeProjectPatcher.SetExactPackageVersion(saved, PlaywireNativeDependencies.IosPackageUrl, PlaywireNativeDependencies.IosPackageVersion);
            saved = XcodeProjectPatcher.SetShellScript(saved, EmbedPhaseName, EmbedPlaywireResourcesScript);
            File.WriteAllText(projectPath, saved);
        }
    }

    #region iOS

    // Replaces the CocoaPods integration. The static SDK is linked into UnityFramework only: linking it into the app
    // as well would duplicate every Objective-C/Swift class in the process ("Class X is implemented in both ...").
    private static void AddPlaywireSwiftPackage(PBXProject project, string projectPath, string unityFrameworkTargetGuid, string unityMainTargetGuid)
    {
        // Building into an existing folder (Append) keeps the previous reference, linkage and build phase;
        // its version is updated after the project is saved
        if (File.ReadAllText(projectPath).Contains(PlaywireNativeDependencies.IosPackageUrl))
        {
            return;
        }

        var packageGuid = project.AddRemotePackageReferenceAtVersion(
            PlaywireNativeDependencies.IosPackageUrl,
            PlaywireNativeDependencies.IosPackageVersion);
        project.AddRemotePackageFrameworkToProject(unityFrameworkTargetGuid, PlaywireNativeDependencies.IosPackageProduct, packageGuid, false);

        project.AddShellScriptBuildPhase(unityMainTargetGuid, EmbedPhaseName, "/bin/sh", EmbedPlaywireResourcesScript);
    }

    private const string EmbedPhaseName = "Embed Playwire resources";

    // The package is linked into UnityFramework only, so Xcode embeds nothing from it into the app. This phase adds:
    // - Every dynamic framework UnityFramework links against (and theirs, recursively), e.g. DTBiOSSDK or AppLovinSDK;
    //   without them the app fails to launch with "Library not loaded".
    // - The resource bundles of the static SDKs (PlaywireAssets.bundle, PAGAdSDK.bundle, GoogleMobileAdsResources.bundle...)
    //   copied to the app root, like CocoaPods did; some SDKs abort when theirs is missing (Pangle's checkBundleVersion).
    //   The Playwire.framework wrapper that holds them can't be embedded: its binary is a static archive, which the
    //   installer rejects.
    private const string EmbedPlaywireResourcesScript =
        "set -e\n" +
        "BUILT=\"${BUILT_PRODUCTS_DIR}\"\n" +
        "APP_RESOURCES=\"${TARGET_BUILD_DIR}/${UNLOCALIZED_RESOURCES_FOLDER_PATH}\"\n" +
        "APP_FRAMEWORKS=\"${TARGET_BUILD_DIR}/${FRAMEWORKS_FOLDER_PATH}\"\n" +
        "SIGN=\"\"\n" +
        "if [ \"${CODE_SIGNING_ALLOWED}\" = \"YES\" ] && [ -n \"${EXPANDED_CODE_SIGN_IDENTITY}\" ]; then SIGN=\"${EXPANDED_CODE_SIGN_IDENTITY}\"; fi\n" +
        "\n" +
        "if [ ! -d \"$BUILT/Playwire.framework/PlaywireAssets.bundle\" ]; then\n" +
        "  echo \"error: $BUILT/Playwire.framework/PlaywireAssets.bundle not found. The Playwire Swift package did not produce its resource bundle.\"\n" +
        "  exit 1\n" +
        "fi\n" +
        // Remove what earlier plugin versions embedded
        "rm -rf \"$APP_FRAMEWORKS/Playwire.framework\"\n" +
        "\n" +
        "mkdir -p \"$APP_FRAMEWORKS\"\n" +
        "QUEUE=\"$(mktemp)\"\n" +
        "SEEN=\"$(mktemp)\"\n" +
        "echo \"$BUILT/UnityFramework.framework/UnityFramework\" > \"$QUEUE\"\n" +
        "echo UnityFramework > \"$SEEN\"\n" +
        "while [ -s \"$QUEUE\" ]; do\n" +
        "  BIN=\"$(head -n 1 \"$QUEUE\")\"\n" +
        "  tail -n +2 \"$QUEUE\" > \"$QUEUE.next\" && mv \"$QUEUE.next\" \"$QUEUE\"\n" +
        "  otool -L \"$BIN\" | sed -n 's|^[[:space:]]*@rpath/\\([^/]*\\)\\.framework/.*|\\1|p' | sort -u > \"$QUEUE.names\"\n" +
        "  while read -r NAME; do\n" +
        "    if grep -qx \"$NAME\" \"$SEEN\"; then continue; fi\n" +
        "    echo \"$NAME\" >> \"$SEEN\"\n" +
        "    if [ ! -d \"$BUILT/$NAME.framework\" ]; then continue; fi\n" +
        // cp -L: archive builds link package outputs (e.g. <Package>_<Target>.bundle) into the intermediates folder, and a copied symlink would dangle
        "    rm -rf \"$APP_FRAMEWORKS/$NAME.framework\"\n" +
        "    cp -RL \"$BUILT/$NAME.framework\" \"$APP_FRAMEWORKS/\"\n" +
        // Package binaries are read-only, which makes codesign fail with "Permission denied"
        "    chmod -R u+w \"$APP_FRAMEWORKS/$NAME.framework\"\n" +
        "    if [ -n \"$SIGN\" ]; then /usr/bin/codesign --force --sign \"$SIGN\" --preserve-metadata=identifier,entitlements \"$APP_FRAMEWORKS/$NAME.framework\"; fi\n" +
        "    echo \"$APP_FRAMEWORKS/$NAME.framework/$NAME\" >> \"$QUEUE\"\n" +
        "  done < \"$QUEUE.names\"\n" +
        "done\n" +
        "rm -f \"$QUEUE\" \"$QUEUE.names\" \"$SEEN\"\n" +
        "\n" +
        // Frameworks that were not embedded above are the static ones; SwiftPM's own <Package>_<Target>.bundle are copied too
        "for FW in \"$BUILT\"/*.framework; do\n" +
        "  if [ -d \"$APP_FRAMEWORKS/$(basename \"$FW\")\" ]; then continue; fi\n" +
        "  for BUNDLE in \"$FW\"/*.bundle; do\n" +
        "    if [ -d \"$BUNDLE\" ]; then rm -rf \"$APP_RESOURCES/$(basename \"$BUNDLE\")\"; cp -RL \"$BUNDLE\" \"$APP_RESOURCES/\"; chmod -R u+w \"$APP_RESOURCES/$(basename \"$BUNDLE\")\"; fi\n" +
        "  done\n" +
        "done\n" +
        "for BUNDLE in \"$BUILT\"/*_*.bundle; do\n" +
        "  if [ -d \"$BUNDLE\" ]; then rm -rf \"$APP_RESOURCES/$(basename \"$BUNDLE\")\"; cp -RL \"$BUNDLE\" \"$APP_RESOURCES/\"; chmod -R u+w \"$APP_RESOURCES/$(basename \"$BUNDLE\")\"; fi\n" +
        "done\n";

    // The bridge imports <UnityFramework/UnityFramework-Swift.h>, so UnityFramework needs to be a Swift-enabled
    // framework. A placeholder Swift file makes Xcode generate the header and embed the Swift runtime.
    private static void EnableSwiftInFramework(PBXProject project, string pathToBuiltProject, string unityFrameworkTargetGuid)
    {
        const string dummyFileName = "PlaywireSwiftSupport.swift";
        var dummyPath = Path.Combine(pathToBuiltProject, dummyFileName);
        if (!File.Exists(dummyPath))
        {
            File.WriteAllText(dummyPath, "// Generated by the Playwire Unity plugin. Enables Swift in UnityFramework.\nimport Foundation\n");
        }

        if (!project.ContainsFileByProjectPath(dummyFileName))
        {
            var fileGuid = project.AddFile(dummyFileName, dummyFileName, PBXSourceTree.Source);
            project.AddFileToBuild(unityFrameworkTargetGuid, fileGuid);
        }

        project.SetBuildProperty(unityFrameworkTargetGuid, "SWIFT_VERSION", "5.0");
        project.SetBuildProperty(unityFrameworkTargetGuid, "DEFINES_MODULE", "YES");
        project.SetBuildProperty(unityFrameworkTargetGuid, "CLANG_ENABLE_MODULES", "YES");
    }

    private static HashSet<string> ReadSKAdNetworkIds(string path) 
    {
        // Get "SKAdNetworkItems" array from the Resources directory
        var plist = new PlistDocument();
        plist.ReadFromFile(path);

        PlistElement skAdNetworkItems;
        plist.root.values.TryGetValue("SKAdNetworkItems", out skAdNetworkItems);
        var skAdNetworkIds = new HashSet<string>();
 
        if (skAdNetworkItems != null && skAdNetworkItems.GetType() == typeof(PlistElementArray))
        {
            var plistElementDictionaries = skAdNetworkItems.AsArray().values
                                                            .Where(plistElement => plistElement.GetType() == typeof(PlistElementDict));
            // Collect unique "SKAdNetworkIdentifier" from the array                                      
            foreach (var plistElement in plistElementDictionaries)
            {
                PlistElement skAdNetworkId;
                plistElement.AsDict().values.TryGetValue("SKAdNetworkIdentifier", out skAdNetworkId);
                if (skAdNetworkId == null || skAdNetworkId.GetType() != typeof(PlistElementString) || string.IsNullOrEmpty(skAdNetworkId.AsString())) continue;
                skAdNetworkIds.Add(skAdNetworkId.AsString());
            }
        }
        return skAdNetworkIds;
    }

    private static void AddSKAdNetworkIds(PlistDocument plist, string skAdNetworkIdsPlistPath)
    {
        // Read identifiers from the plist in the Resources directory
        var skAdNetworkIds = ReadSKAdNetworkIds(skAdNetworkIdsPlistPath);
        if (skAdNetworkIds == null || skAdNetworkIds.Count < 1)
        {
            return;
        }

        // Get current identifiers from the Info.plist
        PlistElement skAdNetworkItems;
        plist.root.values.TryGetValue("SKAdNetworkItems", out skAdNetworkItems);

        // Check if "SKAdNetworkItems" array is already in the Info.plist and collect "SKAdNetworkIdentifier" that are already present.
        var existingSkAdNetworkIds = new HashSet<string>();
        if (skAdNetworkItems != null && skAdNetworkItems.GetType() == typeof(PlistElementArray))
        {
            var plistElementDictionaries = skAdNetworkItems.AsArray().values.Where(plistElement => plistElement.GetType() == typeof(PlistElementDict));
            foreach (var plistElement in plistElementDictionaries)
            {
                PlistElement existingId;
                plistElement.AsDict().values.TryGetValue("SKAdNetworkIdentifier", out existingId);
                if (existingId == null || existingId.GetType() != typeof(PlistElementString) || string.IsNullOrEmpty(existingId.AsString())) continue;
                existingSkAdNetworkIds.Add(existingId.AsString());
            }
        }
        // The Info.plist doesn't contain "SKAdNetworkItems" array, create a new one
        else
        {
            skAdNetworkItems = plist.root.CreateArray("SKAdNetworkItems");
        }

        foreach (var skAdNetworkId in skAdNetworkIds)
        {
            // Skip existing "SKAdNetworkIdentifier"
            if (existingSkAdNetworkIds.Contains(skAdNetworkId)) continue;
            var skAdNetworkItemDict = skAdNetworkItems.AsArray().AddDict();
            skAdNetworkItemDict.SetString("SKAdNetworkIdentifier", skAdNetworkId);
        }
    }

    #endregion
}
#endif