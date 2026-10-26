using UnityEditor;
using UnityEngine;

/// <summary>
/// Sets up the day sky around the table: imports the HDRI (ambientCG DayEnvironmentHDRI100, 4K) as an uncompressed-
/// quality 4K panorama without mipmaps (they cause a seam), and creates Resources/Environment/Sky.mat with the
/// Skybox/Panoramic shader the first time the project opens. BoardView loads that material at runtime; it being a real
/// asset is also what makes the skybox shader ship in builds (a shader only found by name at runtime gets stripped).
/// Does nothing once both are in place.
/// </summary>
[InitializeOnLoad]
static class SkyboxSetup
{
    const string Folder = "Assets/Resources/Environment";
    const string Hdri = Folder + "/DayEnvironmentHDRI100_4K_HDR.exr";
    const string MaterialPath = Folder + "/Sky.mat";

    static SkyboxSetup() => EditorApplication.delayCall += Ensure;

    static void Ensure()
    {
        if (AssetImporter.GetAtPath(Hdri) is TextureImporter importer
            && (importer.maxTextureSize < 4096 || importer.mipmapEnabled || importer.wrapMode != TextureWrapMode.Clamp))
        {
            importer.maxTextureSize = 4096;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }

        var texture = AssetDatabase.LoadAssetAtPath<Texture>(Hdri);
        if (texture == null || AssetDatabase.LoadAssetAtPath<Material>(MaterialPath) != null) return;

        var shader = Shader.Find("Skybox/Panoramic");
        if (shader == null)
        {
            Debug.LogWarning("Skybox/Panoramic shader not found; the board keeps its dark backdrop.");
            return;
        }
        var sky = new Material(shader) { name = "Sky" };
        sky.SetTexture("_MainTex", texture);
        sky.SetFloat("_Mapping", 1f);   // latitude-longitude layout
        sky.SetFloat("_ImageType", 0f); // full 360 degrees
        sky.SetFloat("_Exposure", 1f);
        AssetDatabase.CreateAsset(sky, MaterialPath);
        AssetDatabase.SaveAssets();
        Debug.Log("Created " + MaterialPath + " from the day HDRI.");
    }
}
