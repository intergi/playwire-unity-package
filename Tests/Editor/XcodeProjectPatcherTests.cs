using NUnit.Framework;

namespace Tests
{
    public class XcodeProjectPatcherTests
    {
        private const string Url = "https://github.com/intergi/playwire-ios-spm.git";

        private static string Reference(string url, string versionValue)
        {
            return "/* Begin XCRemoteSwiftPackageReference section */\n" +
                   "\t\tABC /* XCRemoteSwiftPackageReference \"playwire-ios-spm\" */ = {\n" +
                   "\t\t\tisa = XCRemoteSwiftPackageReference;\n" +
                   "\t\t\trepositoryURL = \"" + url + "\";\n" +
                   "\t\t\trequirement = {\n" +
                   "\t\t\t\tkind = exactVersion;\n" +
                   "\t\t\t\tversion = " + versionValue + ";\n" +
                   "\t\t\t};\n" +
                   "\t\t};\n" +
                   "/* End XCRemoteSwiftPackageReference section */\n";
        }

        [Test]
        public void ExistingVersionIsReplaced()
        {
            string result = XcodeProjectPatcher.SetExactPackageVersion(Reference(Url, "13.2.1"), Url, "13.3.0");

            Assert.AreEqual(Reference(Url, "13.3.0"), result);
        }

        [Test]
        public void PrereleaseVersionsAreQuoted()
        {
            string result = XcodeProjectPatcher.SetExactPackageVersion(Reference(Url, "13.2.1"), Url, "13.3.0-alpha.1");

            Assert.AreEqual(Reference(Url, "\"13.3.0-alpha.1\""), result);
        }

        [Test]
        public void QuotedVersionIsReplacedAndPatchingIsIdempotent()
        {
            string once = XcodeProjectPatcher.SetExactPackageVersion(Reference(Url, "\"13.3.0-alpha.1\""), Url, "13.3.0");
            string twice = XcodeProjectPatcher.SetExactPackageVersion(once, Url, "13.3.0");

            Assert.AreEqual(Reference(Url, "13.3.0"), once);
            Assert.AreEqual(once, twice);
        }

        [Test]
        public void OtherPackagesAreNotTouched()
        {
            string other = Reference("https://github.com/example/other.git", "1.0.0");

            Assert.AreEqual(other, XcodeProjectPatcher.SetExactPackageVersion(other, Url, "13.3.0"));
        }

        private static string Phase(string name, string escapedScript)
        {
            return "\t\tAAA /* " + name + " */ = {\n" +
                   "\t\t\tisa = PBXShellScriptBuildPhase;\n" +
                   "\t\t\tbuildActionMask = 2147483647;\n" +
                   "\t\t\tfiles = (\n\t\t\t);\n" +
                   "\t\t\tname = \"" + name + "\";\n" +
                   "\t\t\trunOnlyForDeploymentPostprocessing = 0;\n" +
                   "\t\t\tshellPath = /bin/sh;\n" +
                   "\t\t\tshellScript = \"" + escapedScript + "\";\n" +
                   "\t\t};\n";
        }

        [Test]
        public void ShellScriptOfTheNamedPhaseIsReplacedAndEscaped()
        {
            string script = "set -e\nDST=\"${TARGET_BUILD_DIR}/x\"\nchmod -R u+w \"$DST\"\n";
            string project = Phase("Embed", "old script") + Phase("Other", "echo \\\"keep\\\"\\n");

            string result = XcodeProjectPatcher.SetShellScript(project, "Embed", script);

            Assert.AreEqual(Phase("Embed", "set -e\\nDST=\\\"${TARGET_BUILD_DIR}/x\\\"\\nchmod -R u+w \\\"$DST\\\"\\n") + Phase("Other", "echo \\\"keep\\\"\\n"), result);
        }

        [Test]
        public void ShellScriptPatchingIsIdempotent()
        {
            string once = XcodeProjectPatcher.SetShellScript(Phase("Embed", "old"), "Embed", "echo \"a\"\n");

            Assert.AreEqual(once, XcodeProjectPatcher.SetShellScript(once, "Embed", "echo \"a\"\n"));
        }

        [Test]
        public void ShellScriptOfUnknownPhaseIsNotTouched()
        {
            string project = Phase("Other", "echo hi");

            Assert.AreEqual(project, XcodeProjectPatcher.SetShellScript(project, "Embed", "echo changed"));
        }
    }
}
