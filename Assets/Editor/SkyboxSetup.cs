using UnityEditor;
using UnityEngine;

/// <summary>
/// Sets up the day sky over the miniature world: imports the HDRI (Poly Haven "sunflowers_puresky", 4K, a clear
/// sky with no ground or buildings in it, so it never clashes with the stylized city) as a 4K panorama without
/// mipmaps (they cause a seam), and makes Resources/Environment/Sky.mat use it with the Skybox/Panoramic shader.
/// BoardView loads that material at runtime; it being a real asset is also what makes the skybox shader ship in
/// builds (a shader only found by name at runtime gets stripped). Does nothing once both are in place.
/// </summary>
[InitializeOnLoad]
static class SkyboxSetup
{
    const string Folder = "Assets/Resources/Environment";
    const string Hdri = Folder + "/sunflowers_puresky_4k.exr";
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
        if (texture == null) return;
        var sky = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (sky != null)
        {
            // An older Sky.mat (the park photo) is pointed at this sky.
            if (sky.GetTexture("_MainTex") == texture) return;
            sky.SetTexture("_MainTex", texture);
            EditorUtility.SetDirty(sky);
            AssetDatabase.SaveAssets();
            return;
        }

        var shader = Shader.Find("Skybox/Panoramic");
        if (shader == null)
        {
            Debug.LogWarning("Skybox/Panoramic shader not found; the board keeps its dark backdrop.");
            return;
        }
        sky = new Material(shader) { name = "Sky" };
        sky.SetTexture("_MainTex", texture);
        sky.SetFloat("_Mapping", 1f);   // latitude-longitude layout
        sky.SetFloat("_ImageType", 0f); // full 360 degrees
        sky.SetFloat("_Exposure", 1f);
        AssetDatabase.CreateAsset(sky, MaterialPath);
        AssetDatabase.SaveAssets();
        Debug.Log("Created " + MaterialPath + " from the day HDRI.");
    }
}
