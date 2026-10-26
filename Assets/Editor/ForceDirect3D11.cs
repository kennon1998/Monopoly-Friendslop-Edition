using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The Direct3D 12 editor backend flickers black on this machine (NVIDIA, several monitors), so this switches the
/// Windows graphics API to Direct3D 11 through PlayerSettings, which Unity saves itself, and offers a restart.
/// Does nothing once the setting is in place.
/// </summary>
[InitializeOnLoad]
static class ForceDirect3D11
{
    static ForceDirect3D11() => EditorApplication.delayCall += Apply;

    static void Apply()
    {
        const BuildTarget target = BuildTarget.StandaloneWindows64;
        var apis = PlayerSettings.GetGraphicsAPIs(target);
        bool configured = !PlayerSettings.GetUseDefaultGraphicsAPIs(target) && apis.Length > 0 && apis[0] == GraphicsDeviceType.Direct3D11;
        if (configured)
        {
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D11)
                Debug.LogWarning("Windows is set to Direct3D 11, but the editor is still running " + SystemInfo.graphicsDeviceType + ". Restart Unity to apply it.");
            return;
        }

        PlayerSettings.SetUseDefaultGraphicsAPIs(target, false);
        PlayerSettings.SetGraphicsAPIs(target, new[] { GraphicsDeviceType.Direct3D11 });
        AssetDatabase.SaveAssets();
        Debug.Log("Switched the Windows graphics API to Direct3D 11 to stop the editor flickering.");

        if (EditorUtility.DisplayDialog("Direct3D 11",
                "Switched Windows to Direct3D 11 to stop the screen flickering. Unity needs to restart to use it. Restart now?",
                "Restart", "Later"))
            EditorApplication.OpenProject(Directory.GetCurrentDirectory());
    }
}
