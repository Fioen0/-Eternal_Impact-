using System;
using UnityEditor;
using UnityEngine;

public class BossPhaseVfxImporter : AssetPostprocessor
{
    [Serializable] private class Manifest { public float[] pivot; public Frame[] frames; }
    [Serializable] private class Frame { public int frame; public Sheet sheet; }
    [Serializable] private class Sheet { public float x, y, width, height; }
    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/BossPhaseVfx/") || !assetPath.EndsWith(".png")) return;
        string json = System.IO.Path.ChangeExtension(assetPath, ".json");
        if (!System.IO.File.Exists(json)) return;
        Manifest m = JsonUtility.FromJson<Manifest>(System.IO.File.ReadAllText(json));
        TextureImporter t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Sprite;
        t.spriteImportMode = SpriteImportMode.Multiple;
        t.spritePixelsPerUnit = 32;
        t.filterMode = FilterMode.Point;
        t.textureCompression = TextureImporterCompression.Uncompressed;
        t.mipmapEnabled = false;
        t.GetSourceTextureWidthAndHeight(out int width, out int height);
        var frames = new SpriteMetaData[m.frames.Length];
        for (int i = 0; i < frames.Length; i++)
        {
            var f = m.frames[i];
            frames[i] = new SpriteMetaData {
                name = f.frame.ToString("D3"),
                rect = new Rect(f.sheet.x, height - f.sheet.y - f.sheet.height, f.sheet.width, f.sheet.height),
                alignment = (int)SpriteAlignment.Custom,
                pivot = new Vector2(m.pivot[0] / f.sheet.width, 1f - m.pivot[1] / f.sheet.height)
            };
        }
#pragma warning disable 618
        t.spritesheet = frames;
#pragma warning restore 618
    }
}
