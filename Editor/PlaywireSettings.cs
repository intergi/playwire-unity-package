using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Per-project plugin configuration. Stored in ProjectSettings/PlaywireSettings.asset because the package
// itself is read-only when installed through the Package Manager.
[FilePath("ProjectSettings/PlaywireSettings.asset", FilePathAttribute.Location.ProjectFolder)]
internal class PlaywireSettings : ScriptableSingleton<PlaywireSettings>
{
    internal const string DefaultUserTrackingDescription = "This identifier will be used to deliver personalized ads to you.";

    public string androidGamAppId = "";
    public string iosGamAppId = "";
    public bool iosUserTrackingEnabled = true;
    public string iosUserTrackingDescription = DefaultUserTrackingDescription;

    internal void SaveSettings()
    {
        Save(true);
    }
}

internal static class PlaywireSettingsProvider
{
    [SettingsProvider]
    public static SettingsProvider CreateProvider()
    {
        return new SettingsProvider("Project/Playwire", SettingsScope.Project)
        {
            label = "Playwire",
            keywords = new HashSet<string>(new[] { "Playwire", "GAM", "Ad Manager", "App ID", "SKAdNetwork" }),
            guiHandler = _ =>
            {
                var settings = PlaywireSettings.instance;
                EditorGUI.BeginChangeCheck();

                EditorGUILayout.LabelField("Google Ad Manager", EditorStyles.boldLabel);
                settings.androidGamAppId = EditorGUILayout.TextField("Android App ID", settings.androidGamAppId);
                settings.iosGamAppId = EditorGUILayout.TextField("iOS App ID", settings.iosGamAppId);
                EditorGUILayout.HelpBox(
                    "Format: ca-app-pub-XXXXXXXXXXXXXXXX~YYYYYYYYYY. Builds fail when the ID of the target platform is empty.",
                    MessageType.Info);

                EditorGUILayout.Space();
                EditorGUILayout.LabelField("iOS App Tracking Transparency", EditorStyles.boldLabel);
                settings.iosUserTrackingEnabled = EditorGUILayout.Toggle("Add tracking description", settings.iosUserTrackingEnabled);
                using (new EditorGUI.DisabledScope(!settings.iosUserTrackingEnabled))
                {
                    settings.iosUserTrackingDescription = EditorGUILayout.TextField("Description", settings.iosUserTrackingDescription);
                }

                if (EditorGUI.EndChangeCheck())
                {
                    settings.SaveSettings();
                }
            }
        };
    }
}
