using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor.Build;

// Adds the native Android dependencies to the Gradle project exported by Unity, replacing what the
// External Dependency Manager used to do. Edits are wrapped in marker comments, so repeated runs
// (e.g. building into an existing folder) replace the previous block instead of duplicating it.
internal static class AndroidGradlePatcher
{
    private const string DependenciesTag = "dependencies";
    private const string RepositoriesTag = "repositories";

    internal static string AddDependencies(string buildGradle, IEnumerable<string> coordinates)
    {
        var lines = coordinates.Select(coordinate => $"implementation '{coordinate}'");
        var cleaned = RemoveBlock(buildGradle, DependenciesTag);
        // Only the top-level block: a "dependencies" block nested in e.g. buildscript declares classpath dependencies
        var brace = FindTopLevelBlock(cleaned, "dependencies");
        if (brace < 0)
        {
            throw new BuildFailedException("unityLibrary/build.gradle: top-level dependencies block not found.");
        }
        return InsertAfterOpeningBrace(cleaned, brace, Block(DependenciesTag, lines));
    }

    internal static string AddRepositories(string settingsGradle, IEnumerable<string> urls)
    {
        var resolutionManagement = Regex.Match(settingsGradle, @"dependencyResolutionManagement\s*\{");
        if (!resolutionManagement.Success)
        {
            throw new BuildFailedException(
                "settings.gradle: dependencyResolutionManagement block not found. The Playwire plugin requires Unity 6 Gradle templates.");
        }

        var lines = urls.Select(url => $"maven {{ url '{url}' }}");
        // Insert into the first repositories block that follows dependencyResolutionManagement.
        var repositories = new Regex(@"repositories\s*\{");
        var cleaned = RemoveBlock(settingsGradle, RepositoriesTag);
        var start = Regex.Match(cleaned, @"dependencyResolutionManagement\s*\{").Index;
        var match = repositories.Match(cleaned, start);
        if (!match.Success)
        {
            throw new BuildFailedException("settings.gradle: repositories block inside dependencyResolutionManagement not found.");
        }
        return InsertAfterOpeningBrace(cleaned, match.Index + match.Length, Block(RepositoriesTag, lines));
    }

    // Returns the index right after the opening brace of the first block with the given name that is not nested in another
    // block, or -1. The name may be indented. Braces in comments and strings are ignored.
    private static int FindTopLevelBlock(string text, string name)
    {
        var opening = new Regex(@"\G" + Regex.Escape(name) + @"\s*\{");
        var depth = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            var next = i + 1 < text.Length ? text[i + 1] : '\0';

            if (c == '/' && next == '/')
            {
                i = LineEnd(text, i);
            }
            else if (c == '/' && next == '*')
            {
                var close = text.IndexOf("*/", i + 2, StringComparison.Ordinal);
                i = close < 0 ? text.Length : close + 1;
            }
            else if (c == '\'' || c == '"')
            {
                i = StringEnd(text, i);
            }
            else if (c == '{')
            {
                depth++;
            }
            else if (c == '}')
            {
                depth = Math.Max(0, depth - 1);
            }
            else if (depth == 0 && c == name[0] && (i == 0 || !IsIdentifierPart(text[i - 1])))
            {
                var match = opening.Match(text, i);
                if (match.Success)
                {
                    return match.Index + match.Length;
                }
            }
        }
        return -1;
    }

    private static int LineEnd(string text, int from)
    {
        var end = text.IndexOf('\n', from);
        return end < 0 ? text.Length : end;
    }

    // Index of the last character of the string literal that starts at the given quote (single, double or triple quoted)
    private static int StringEnd(string text, int start)
    {
        var quote = text[start];
        var triple = string.Concat(quote, quote, quote);
        var isTriple = string.CompareOrdinal(text, start, triple, 0, 3) == 0;
        var i = start + (isTriple ? 3 : 1);
        while (i < text.Length)
        {
            if (text[i] == '\\')
            {
                i += 2;
            }
            else if (isTriple ? string.CompareOrdinal(text, i, triple, 0, 3) == 0 : text[i] == quote)
            {
                return i + (isTriple ? 2 : 0);
            }
            else if (!isTriple && text[i] == '\n')
            {
                return i;
            }
            else
            {
                i++;
            }
        }
        return text.Length;
    }

    private static bool IsIdentifierPart(char c)
    {
        return char.IsLetterOrDigit(c) || c == '_' || c == '.';
    }

    // The block goes right after the opening brace. When the brace ends its line the line break is kept in front of the block,
    // otherwise (e.g. "dependencies { implementation 'a:b:1' }") the rest of the line must stay inside the braces.
    private static string InsertAfterOpeningBrace(string text, int index, string block)
    {
        var lineEnd = Regex.Match(text.Substring(index), @"^[ \t]*\r?\n");
        return lineEnd.Success
            ? text.Insert(index + lineEnd.Length, block)
            : text.Insert(index, "\n" + block);
    }

    private static string Block(string tag, IEnumerable<string> lines)
    {
        var body = string.Join("", lines.Select(line => $"    {line}\n"));
        return $"    // Playwire {tag} start\n{body}    // Playwire {tag} end\n";
    }

    private static string RemoveBlock(string text, string tag)
    {
        var pattern = $@"[ \t]*// Playwire {tag} start.*?// Playwire {tag} end\r?\n";
        return Regex.Replace(text, pattern, string.Empty, RegexOptions.Singleline);
    }
}
