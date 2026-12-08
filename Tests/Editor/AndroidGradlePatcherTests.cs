using NUnit.Framework;
using UnityEditor.Build;

namespace Tests
{
    public class AndroidGradlePatcherTests
    {
        private const string UnityLibraryGradle = "apply plugin: 'com.android.library'\n\ndependencies {\n    implementation fileTree(dir: 'libs', include: ['*.jar'])\n}\n";

        private const string SettingsGradle =
            "pluginManagement {\n    repositories {\n        gradlePluginPortal()\n    }\n}\n\n" +
            "dependencyResolutionManagement {\n    repositoriesMode.set(RepositoriesMode.PREFER_SETTINGS)\n    repositories {\n        google()\n        mavenCentral()\n    }\n}\n";

        [Test]
        public void DependenciesAreInsertedAtTopOfDependenciesBlock()
        {
            string result = AndroidGradlePatcher.AddDependencies(UnityLibraryGradle, new[] { "a:b:1.0", "c:d:2.0" });

            StringAssert.Contains("dependencies {\n    // Playwire dependencies start\n    implementation 'a:b:1.0'\n    implementation 'c:d:2.0'\n    // Playwire dependencies end\n    implementation fileTree", result);
        }

        [Test]
        public void DependenciesPatchingIsIdempotentAndReplacesOldVersions()
        {
            string first = AndroidGradlePatcher.AddDependencies(UnityLibraryGradle, new[] { "a:b:1.0" });
            string second = AndroidGradlePatcher.AddDependencies(first, new[] { "a:b:2.0" });

            Assert.AreEqual(AndroidGradlePatcher.AddDependencies(UnityLibraryGradle, new[] { "a:b:2.0" }), second);
            StringAssert.DoesNotContain("a:b:1.0", second);
        }

        [Test]
        public void DependenciesWithoutDependenciesBlockFailTheBuild()
        {
            Assert.Throws<BuildFailedException>(() => AndroidGradlePatcher.AddDependencies("apply plugin: 'com.android.library'\n", new[] { "a:b:1.0" }));
        }

        [Test]
        public void RepositoriesAreAddedOnlyToDependencyResolutionManagement()
        {
            string result = AndroidGradlePatcher.AddRepositories(SettingsGradle, new[] { "https://example.com/maven" });

            int block = result.IndexOf("// Playwire repositories start");
            Assert.Greater(block, result.IndexOf("dependencyResolutionManagement"));
            StringAssert.Contains("maven { url 'https://example.com/maven' }", result);
            Assert.AreEqual(1, result.Split(new[] { "https://example.com/maven" }, System.StringSplitOptions.None).Length - 1);
        }

        [Test]
        public void RepositoriesPatchingIsIdempotent()
        {
            string once = AndroidGradlePatcher.AddRepositories(SettingsGradle, new[] { "https://example.com/maven" });
            string twice = AndroidGradlePatcher.AddRepositories(once, new[] { "https://example.com/maven" });

            Assert.AreEqual(once, twice);
        }

        [Test]
        public void SingleLineDependenciesBlockKeepsPlaywireDeclarationsInsideTheBraces()
        {
            string result = AndroidGradlePatcher.AddDependencies("dependencies { implementation 'existing:library:1.0' }\nandroid { }\n", new[] { "a:b:1.0" });

            Assert.Less(result.IndexOf("implementation 'a:b:1.0'"), result.IndexOf("}"));
            Assert.Less(result.IndexOf("// Playwire dependencies end"), result.IndexOf("implementation 'existing:library:1.0'"));
            StringAssert.Contains("android { }", result);
        }

        [Test]
        public void SingleLineRepositoriesBlockKeepsPlaywireRepositoriesInsideTheBraces()
        {
            string settings = "dependencyResolutionManagement {\n    repositories { google() }\n}\n";

            string result = AndroidGradlePatcher.AddRepositories(settings, new[] { "https://example.com/maven" });

            Assert.Less(result.IndexOf("maven { url 'https://example.com/maven' }"), result.IndexOf("google() }"));
            Assert.AreEqual(result, AndroidGradlePatcher.AddRepositories(result, new[] { "https://example.com/maven" }));
        }

        [Test]
        public void CrLfLineEndingsAreSupportedAndIdempotent()
        {
            string gradle = UnityLibraryGradle.Replace("\n", "\r\n");

            string once = AndroidGradlePatcher.AddDependencies(gradle, new[] { "a:b:1.0" });
            string twice = AndroidGradlePatcher.AddDependencies(once, new[] { "a:b:1.0" });

            StringAssert.Contains("dependencies {\r\n    // Playwire dependencies start", once);
            StringAssert.Contains("implementation fileTree", once);
            Assert.AreEqual(once, twice);
        }

        [Test]
        public void IndentedTopLevelDependenciesBlockIsFound()
        {
            string gradle = "android {\n}\n\n    dependencies {\n        implementation 'existing:library:1.0'\n    }\n";

            string result = AndroidGradlePatcher.AddDependencies(gradle, new[] { "a:b:1.0" });

            StringAssert.Contains("dependencies {\n    // Playwire dependencies start\n    implementation 'a:b:1.0'", result);
            Assert.Greater(result.IndexOf("// Playwire dependencies start"), result.IndexOf("android {"));
        }

        [Test]
        public void NestedDependenciesBlockIsSkippedInFavorOfTheTopLevelOne()
        {
            string gradle = "buildscript {\n  dependencies {\n    classpath 'x:y:1'\n  }\n}\n\ndependencies {\n  implementation 'existing:library:1.0'\n}\n";

            string result = AndroidGradlePatcher.AddDependencies(gradle, new[] { "a:b:1.0" });

            Assert.Greater(result.IndexOf("// Playwire dependencies start"), result.IndexOf("classpath 'x:y:1'"));
            Assert.Less(result.IndexOf("// Playwire dependencies start"), result.IndexOf("implementation 'existing:library:1.0'"));
            Assert.AreEqual(1, result.Split(new[] { "// Playwire dependencies start" }, System.StringSplitOptions.None).Length - 1);
        }

        [Test]
        public void OnlyNestedDependenciesBlocksFailTheBuild()
        {
            Assert.Throws<BuildFailedException>(() => AndroidGradlePatcher.AddDependencies("buildscript {\n  dependencies {\n    classpath 'x:y:1'\n  }\n}\n", new[] { "a:b:1.0" }));
        }

        [Test]
        public void BracesInCommentsAndStringsDoNotAffectBlockDetection()
        {
            string gradle = "// dependencies { not a block\n/* } dependencies { */\ndef text = \"{ dependencies {\"\ndef other = '''\n{\n'''\nandroid {\n}\n\ndependencies {\n  implementation 'existing:library:1.0'\n}\n";

            string result = AndroidGradlePatcher.AddDependencies(gradle, new[] { "a:b:1.0" });

            Assert.Less(result.IndexOf("// Playwire dependencies start"), result.IndexOf("implementation 'existing:library:1.0'"));
            Assert.Greater(result.IndexOf("// Playwire dependencies start"), result.IndexOf("android {"));
        }

        [Test]
        public void IdentifiersEndingInDependenciesAreNotBlocks()
        {
            Assert.Throws<BuildFailedException>(() => AndroidGradlePatcher.AddDependencies("subdependencies {\n}\nproject.dependencies {\n}\n", new[] { "a:b:1.0" }));
        }

        [Test]
        public void RepositoriesWithoutDependencyResolutionManagementFailTheBuild()
        {
            Assert.Throws<BuildFailedException>(() => AndroidGradlePatcher.AddRepositories("include ':launcher'\n", new[] { "https://example.com/maven" }));
        }
    }
}
