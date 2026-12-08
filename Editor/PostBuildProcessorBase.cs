using UnityEngine;
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Xml.Linq;
internal abstract class PostBuildProcessorBase {

    internal static string LogTag = "PW_BuildPostProcessor";

    // Build-time configuration files, located by GUID so it doesn't matter where they live: inside a Package Manager
    // package (Editor/Config) or under Assets/Playwire when imported from a .unitypackage (Plugins/Resources).
    private const string AndroidSettingsGuid = "9976cf8f10edd44cbba16b9eaabf6a43";
    private const string IosSkAdNetworkIdsGuid = "0ce116f0caf4b4d34a467d0137347adc";

    // Absolute path of the folder with the settings of the given platform ("Android" or "iOS")
    internal static string ConfigPath(string platform)
    {
        var guid = platform == "Android" ? AndroidSettingsGuid : IosSkAdNetworkIdsGuid;
        var assetPath = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
        if (string.IsNullOrEmpty(assetPath))
        {
            throw new UnityEditor.Build.BuildFailedException($"[{LogTag}] Couldn't locate the Playwire {platform} configuration file. Reinstall the Playwire plugin.");
        }

        // Immutable packages (git, registry) live in Library/PackageCache, so ask the Package Manager for the real location
        var packageInfo = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(assetPath);
        var fullPath = packageInfo != null
            ? Path.Combine(packageInfo.resolvedPath, assetPath.Substring(packageInfo.assetPath.Length).TrimStart('/'))
            : Path.GetFullPath(assetPath);
        return Path.GetDirectoryName(fullPath);
    }

    internal static string RequireGamAppId(string value, string platform)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new UnityEditor.Build.BuildFailedException(
                $"[{LogTag}] The {platform} Google Ad Manager app ID is not set. Set it in Edit > Project Settings > Playwire.");
        }
        return value.Trim();
    }

    # region Helpers
    internal static void CopyAndReplaceFile(string srcPath, string dstPath, string fileName)
    {
        var fullDstPath = Path.Combine(dstPath, Path.GetFileName(fileName));
        var fullSrcPath = Path.Combine(srcPath, Path.GetFileName(fileName));

        if (File.Exists(fullDstPath))
            File.Delete(fullDstPath);
 
        File.Copy(fullSrcPath, fullDstPath);
    }

    internal static void CopyAndReplaceDirectory(string srcPath, string dstPath, string[] enableExts)
    {
        if (Directory.Exists(dstPath))
            Directory.Delete(dstPath, true);
        if (File.Exists(dstPath))
            File.Delete(dstPath);
 
        Directory.CreateDirectory(dstPath);
 
        foreach (var file in Directory.GetFiles(srcPath))
        {
            if (enableExts.Contains(System.IO.Path.GetExtension(file)))
            {
                File.Copy(file, Path.Combine(dstPath, Path.GetFileName(file)));
            }
        }
 
        foreach (var dir in Directory.GetDirectories(srcPath))
        {
            CopyAndReplaceDirectory(dir, Path.Combine(dstPath, Path.GetFileName(dir)), enableExts);
        }
    }
 
    internal static void GetDirFileList(string dirPath, ref List<string> dirs, string[] enableExts, string subPathFrom="")
    {
        foreach (string path in Directory.GetFiles(dirPath))
        {
            if (enableExts.Contains(System.IO.Path.GetExtension(path)))
            {
                if(subPathFrom != ""){
                    dirs.Add(path.Substring(path.IndexOf(subPathFrom)));
                }else{
                    dirs.Add(path);
                }
            }
        }
 
        if (Directory.GetDirectories(dirPath).Length > 0)
        {
            foreach (string path in Directory.GetDirectories(dirPath))
            {
                GetDirFileList(path, ref dirs, enableExts, subPathFrom);
            }
        }
 
    }

    # endregion Helpers

}