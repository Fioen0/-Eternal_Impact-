using System;
using UnityEngine;

public class HitFlashVfx : MonoBehaviour
{
    [Serializable] private class Manifest { public Frame[] frames; }
    [Serializable] private class Frame { public int frame; public Duration duration; }
    [Serializable] private class Duration { public float numerator_ms, denominator; }
    private SpriteRenderer sprite;
    private Sprite[] frames;
    private float[] ends;
    private float elapsed, duration;
    public static void Play(Vector3 position)
    {
        Sprite[] sprites = Resources.LoadAll<Sprite>("HitFlash/Ring");
        TextAsset json = Resources.Load<TextAsset>("HitFlash/Ring");
        if (sprites.Length == 0 || json == null) return;
        var obj = new GameObject("Super Flash Ring");
        obj.transform.position = position;
        obj.transform.localScale = Vector3.one * 1f;
        var effect = obj.AddComponent<HitFlashVfx>();
        effect.sprite = obj.AddComponent<SpriteRenderer>();
        effect.sprite.sortingOrder = 20;
        var manifest = JsonUtility.FromJson<Manifest>(json.text);
        effect.frames = new Sprite[manifest.frames.Length];
        effect.ends = new float[manifest.frames.Length];
        for (int i = 0; i < manifest.frames.Length; i++)
        {
            var f = manifest.frames[i];
            effect.frames[i] = Array.Find(sprites, s => s.name == f.frame.ToString("D3"));
            effect.duration += Mathf.Max(0.01f, f.duration.numerator_ms / Mathf.Max(1f, f.duration.denominator) / 1000f);
            effect.ends[i] = effect.duration;
        }
        if (effect.frames.Length > 0) effect.sprite.sprite = effect.frames[0];
    }
    private void Update()
    {
        elapsed += Time.deltaTime * 4f;
        if (elapsed >= duration) { Destroy(gameObject); return; }
        for (int i = 0; i < ends.Length; i++)
            if (elapsed < ends[i]) { sprite.sprite = frames[i]; break; }
    }
}
