using System.Text.RegularExpressions;

// Edits of the exported Xcode project that the PBXProject API can't do.
internal static class XcodeProjectPatcher
{
    // Unity's PBXProject can add a Swift package reference but can't change one that already exists. When the export is
    // appended to an existing Xcode project, the reference of the previous plugin version would otherwise keep its old
    // version. Only exact-version requirements are touched, which is what the plugin adds.
    internal static string SetExactPackageVersion(string pbxproj, string repositoryUrl, string version)
    {
        var pattern = @"(repositoryURL = """ + Regex.Escape(repositoryUrl) + @""";\s*requirement = \{\s*kind = exactVersion;\s*version = )(""[^""]*""|[^;\s]+)(;)";
        return Regex.Replace(pbxproj, pattern, match => match.Groups[1].Value + QuoteIfNeeded(version) + match.Groups[3].Value);
    }

    // Same for the script of a shell script build phase, which the plugin adds once and which may change between plugin versions.
    internal static string SetShellScript(string pbxproj, string phaseName, string script)
    {
        var escaped = script.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n");
        var pattern = @"(name = """ + Regex.Escape(phaseName) + @""";[^}]*?shellScript = )""(?:[^""\\]|\\.)*""(;)";
        return Regex.Replace(pbxproj, pattern, match => match.Groups[1].Value + "\"" + escaped + "\"" + match.Groups[2].Value);
    }

    // pbxproj strings with characters other than letters, digits, '_' and '.' (e.g. the '-' of 13.3.0-alpha.1) must be quoted
    private static string QuoteIfNeeded(string value)
    {
        return Regex.IsMatch(value, @"^[A-Za-z0-9_.]+$") ? value : "\"" + value + "\"";
    }
}
