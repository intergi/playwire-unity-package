// Single source of truth for the native SDKs the plugin links against. The release workflow bumps these values.
internal static class PlaywireNativeDependencies
{
    internal const string AndroidSdk = "com.intergi.playwire:playwiresdk_total:13.2.0";
    internal const string AndroidGson = "com.google.code.gson:gson:2.8.8";

    // Maven repositories hosting the transitive mediation SDKs of the Android SDK
    // (kept in sync with settings.gradle.kts of playwire-android-sdk). Google and Maven Central are already
    // part of every Unity-generated Gradle project.
    internal static readonly string[] AndroidMavenRepositories =
    {
        "https://artifact.bytedance.com/repository/pangle/",
        "https://cboost.jfrog.io/artifactory/chartboost-ads/",
        "https://repo.pubmatic.com/artifactory/public-repos",
        "https://maven.ogury.co",
        "https://s3.amazonaws.com/smaato-sdk-releases/",
        "https://verve.jfrog.io/artifactory/verve-gradle-release",
    };

    internal const string IosPackageUrl = "https://github.com/intergi/playwire-ios-spm.git";
    internal const string IosPackageVersion = "13.2.1";
    internal const string IosPackageProduct = "Playwire";
}
