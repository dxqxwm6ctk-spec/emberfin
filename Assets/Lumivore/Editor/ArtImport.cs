using UnityEditor;
using UnityEngine;

namespace Lumivore.EditorTools
{
    /// <summary>Import rules by folder, so new art only has to be dropped in the right place.</summary>
    public sealed class ArtImport : AssetPostprocessor
    {
        const string Root = "Assets/Lumivore/";
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root + "Art/")) return;
            var t = (TextureImporter)assetImporter; string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            t.textureCompression = TextureImporterCompression.CompressedHQ; t.npotScale = TextureImporterNPOTScale.None; t.wrapMode = TextureWrapMode.Clamp;
            if (assetPath.Contains("/Fish/"))
            {
                bool data = file.EndsWith("_n"); t.sRGBTexture = !data; t.alphaSource = data ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false; t.mipmapEnabled = true; t.anisoLevel = 2; Mobile(t, 1024, TextureImporterFormat.ASTC_6x6);
            }
            else if (assetPath.Contains("/Deep/"))
            {
                bool data = file.EndsWith("_n"), tile = file.StartsWith("tile_"); t.sRGBTexture = !data; t.alphaSource = data ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false; t.mipmapEnabled = true; t.anisoLevel = tile ? 4 : 2; t.wrapMode = tile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; Mobile(t, file.Contains("whale") || file.StartsWith("humpback") || file.StartsWith("squid") || file == "sleeper_shark" ? 2048 : 1024, TextureImporterFormat.ASTC_6x6);
            }
            else if (assetPath.Contains("/Env/"))
            {
                t.alphaIsTransparency = true; t.mipmapEnabled = true; t.mipMapsPreserveCoverage = false; t.wrapModeU = TextureWrapMode.Clamp; Mobile(t, 2048, TextureImporterFormat.ASTC_6x6);
            }
            else if (file is "caustics" or "noise") { t.sRGBTexture = false; t.wrapMode = TextureWrapMode.Repeat; t.mipmapEnabled = true; Mobile(t, 512, TextureImporterFormat.ASTC_6x6); }
            else if (file.StartsWith("shore_")) { bool far = file == "shore_far"; t.sRGBTexture = !far; t.alphaIsTransparency = !far; t.maxTextureSize = 4096; t.wrapModeU = TextureWrapMode.Repeat; t.mipmapEnabled = true; t.anisoLevel = 1; Mobile(t, 4096, TextureImporterFormat.ASTC_6x6); }
            else if (file is "dot" or "bubble") { t.alphaIsTransparency = true; t.mipmapEnabled = true; }
            else if (assetPath.Contains("/Portraits/")) { t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; t.alphaIsTransparency = true; t.mipmapEnabled = true; Mobile(t, 512, TextureImporterFormat.ASTC_5x5); }
            else if (assetPath.Contains("/Tex/"))
            {
                t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; t.alphaIsTransparency = true; t.mipmapEnabled = true; t.textureCompression = TextureImporterCompression.Uncompressed; if (file == "round") t.spriteBorder = Vector4.one * 48;
                var s = new TextureImporterSettings(); t.ReadTextureSettings(s); s.spriteMeshType = SpriteMeshType.FullRect; t.SetTextureSettings(s);
            }
            else if (assetPath.Contains("/Icon/")) { t.textureCompression = TextureImporterCompression.Uncompressed; t.mipmapEnabled = false; }
        }
        static void Mobile(TextureImporter t, int max, TextureImporterFormat f)
        {
            foreach (var p in new[] { "Android", "iPhone" }) { var s = t.GetPlatformTextureSettings(p); s.overridden = true; s.maxTextureSize = max; s.format = f; s.compressionQuality = 60; t.SetPlatformTextureSettings(s); }
        }
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Root)) return; var a = (AudioImporter)assetImporter; var s = a.defaultSampleSettings; bool music = assetPath.Contains("mus_");
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM; s.quality = .55f; a.defaultSampleSettings = s; a.forceToMono = !music;
        }
    }
}
