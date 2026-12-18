using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

[InitializeOnLoad]
public static class PerfectParryFlashVfxAssetSetup
{
    private const string Folder = "Assets/Effects/PerfectParryFlash";
    private const string SheetPath = Folder + "/perfect-parry-flash.png";
    private const string ManifestPath = Folder + "/manifest.json";
    private const string ClipPath = Folder + "/PerfectParryFlash.anim";
    private const string ControllerPath = Folder + "/PerfectParryFlash.controller";
    private const string PrefabPath = "Assets/Resources/PerfectParryFlashVFX.prefab";

    [Serializable] private class Manifest { public float[] source_size; public float[] pivot; public Frame[] frames; }
    [Serializable] private class Frame { public int frame; public Duration duration; public Sheet sheet; }
    [Serializable] private class Duration { public float numerator_ms; public float denominator; }
    [Serializable] private class Sheet { public float x; public float y; public float width; public float height; }

    static PerfectParryFlashVfxAssetSetup()
    {
        EditorApplication.delayCall += GenerateAssets;
    }

    private static void GenerateAssets()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(ManifestPath) || !File.Exists(SheetPath)) return;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null) return;

        AssetDatabase.ImportAsset(SheetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(SheetPath) as TextureImporter;
        Manifest manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
        if (importer == null || manifest == null || manifest.frames == null || manifest.frames.Length == 0) return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.spritePixelsPerUnit = 16f;
        int textureHeight;
        int textureWidth;
        importer.GetSourceTextureWidthAndHeight(out textureWidth, out textureHeight);
        var metadata = new List<SpriteMetaData>();
        foreach (Frame f in manifest.frames)
        {
            float width = Mathf.Max(1f, f.sheet.width);
            float height = Mathf.Max(1f, f.sheet.height);
            metadata.Add(new SpriteMetaData
            {
                name = "perfect-parry-flash_" + f.frame.ToString("D3"),
                rect = new Rect(f.sheet.x, textureHeight - f.sheet.y - height, width, height),
                alignment = (int)SpriteAlignment.Custom,
                pivot = new Vector2(manifest.pivot[0] / width, 1f - manifest.pivot[1] / height)
            });
        }
#pragma warning disable 618
        importer.spritesheet = metadata.ToArray();
#pragma warning restore 618
        importer.SaveAndReimport();

        var spriteMap = AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().ToDictionary(s => s.name);
        var clip = new AnimationClip { frameRate = 60f };
        var keys = new List<ObjectReferenceKeyframe>();
        float time = 0f;
        foreach (Frame f in manifest.frames.OrderBy(frame => frame.frame))
        {
            string spriteName = "perfect-parry-flash_" + f.frame.ToString("D3");
            if (!spriteMap.TryGetValue(spriteName, out Sprite sprite)) continue;
            keys.Add(new ObjectReferenceKeyframe { time = time, value = sprite });
            time += f.duration.numerator_ms / Mathf.Max(1f, f.duration.denominator) / 1000f;
        }
        if (keys.Count == 0) return;
        keys.Add(new ObjectReferenceKeyframe { time = Mathf.Max(0f, time - 0.001f), value = keys[keys.Count - 1].value });
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite"), keys.ToArray());
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, ClipPath);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        AnimatorState state = controller.layers[0].stateMachine.AddState("PerfectParryFlash");
        state.motion = clip;
        controller.layers[0].stateMachine.defaultState = state;

        GameObject effect = new GameObject("PerfectParryFlashVFX", typeof(SpriteRenderer), typeof(Animator));
        SpriteRenderer renderer = effect.GetComponent<SpriteRenderer>();
        renderer.sortingOrder = 20;
        effect.GetComponent<Animator>().runtimeAnimatorController = controller;
        effect.transform.localScale = Vector3.one * 0.5f;
        PrefabUtility.SaveAsPrefabAsset(effect, PrefabPath);
        UnityEngine.Object.DestroyImmediate(effect);
        AssetDatabase.SaveAssets();
        Debug.Log("Perfect parry flash VFX imported and prefab created at " + PrefabPath);
    }
}


