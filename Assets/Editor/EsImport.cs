using UnityEditor;
using UnityEngine;

/// <summary>Import settings by folder, so that a replaced picture or sound needs no work in the editor.</summary>
public sealed class EsImport : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        bool art = assetPath.StartsWith("Assets/Resources/Art/");
        if (!art && !assetPath.StartsWith("Assets/Icon/")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = true;
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = art ? FilterMode.Trilinear : FilterMode.Bilinear;
        t.mipmapEnabled = art && !assetPath.Contains("/bg_");
        t.maxTextureSize = 2048;
        t.textureCompression = art ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
    }

    private void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/Resources/Audio/")) return;
        var a = (AudioImporter)assetImporter;
        bool music = assetPath.Contains("/music_");
        var s = a.defaultSampleSettings;
        s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        s.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
        s.quality = 0.6f;
        a.defaultSampleSettings = s;
    }
}
