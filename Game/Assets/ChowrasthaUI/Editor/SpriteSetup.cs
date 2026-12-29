using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Chowrastha.UI.Editor
{
    /// Imports everything under ChowrasthaUI/Sprites as a crisp UI sprite and sets its stretch borders from sprites.json.
    public sealed class SpriteSetup : AssetPostprocessor
    {
        [Serializable] sealed class Entry { public string name; public float left, bottom, right, top; }
        [Serializable] sealed class Manifest { public float pixelsPerUnit; public Entry[] sprites; }
        const string Folder = "/ChowrasthaUI/Sprites/";

        void OnPreprocessTexture()
        {
            int at = assetPath.IndexOf(Folder,StringComparison.Ordinal);
            if (at<0) return;
            string file = assetPath.Substring(0,at)+"/ChowrasthaUI/sprites.json";
            if (!File.Exists(file)) return;
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(file));
            string name = assetPath.Substring(at+Folder.Length).Replace(".png","");
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = manifest.pixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            var entry = Array.Find(manifest.sprites,e => e.name==name);
            if (entry!=null) settings.spriteBorder = new Vector4(entry.left,entry.bottom,entry.right,entry.top);
            importer.SetTextureSettings(settings);
        }
    }
}
