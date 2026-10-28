using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Makes Assets/Art/Icon/AppIcon.png the game's icon (the default icon every platform uses, so the Windows exe,
/// taskbar and desktop shortcut show it) through PlayerSettings, which Unity saves itself. Does nothing once set.
/// </summary>
[InitializeOnLoad]
static class AppIconSetup
{
    const string IconPath = "Assets/Art/Icon/AppIcon.png";

    static AppIconSetup() => EditorApplication.delayCall += Apply;

    static void Apply()
    {
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (icon == null) return;
        var current = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
        if (current.Length > 0 && current[0] == icon) return;

        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        AssetDatabase.SaveAssets();
        Debug.Log("Set the app icon to " + IconPath + ".");
    }
}
