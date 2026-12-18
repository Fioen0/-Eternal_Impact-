using System;
using UnityEngine;

public class BossPhaseVisual : MonoBehaviour
{
    [Serializable] private class Manifest { public float[] pivot; public Frame[] frames; }
    [Serializable] private class Frame { public int frame; public Duration duration; public float[] visible_bounds; }
    [Serializable] private class Duration { public float numerator_ms, denominator; }
    public static BossPhaseVisual PlayWave(Vector3 position, Transform follow, bool rune)
    {
        string path = "BossPhaseVfx/" + (rune ? "Rune" : "Wave");
        Sprite[] sprites = Resources.LoadAll<Sprite>(path);
        TextAsset json = Resources.Load<TextAsset>(path);
        if (sprites.Length == 0 || json == null) return null;
        var obj = new GameObject(rune ? "Phase Two Rune" : "Phase Two Wave");
        var fx = obj.AddComponent<BossPhaseVisual>();
        fx.Setup(position, follow, rune, sprites, JsonUtility.FromJson<Manifest>(json.text));
        return fx;
    }
    private Transform follow;
    private SpriteRenderer sr;
    private Sprite[] frames;
    private float[] times;
    private float elapsed, total;
    private bool loop;
    private Vector3 followOffset;
    private void Setup(Vector3 position, Transform target, bool repeat, Sprite[] sprites, Manifest manifest)
    {
        transform.position = position;
        follow = target;
        if (target != null) followOffset = position - target.position;
        loop = repeat;
        float scale = repeat ? 2f : 2.5f;
        transform.localScale = Vector3.one * scale;
        // Align the lowest visible pixel to the ground anchor.
        float bottom = 0f;
        foreach (var f in manifest.frames)
            if (f.visible_bounds != null && f.visible_bounds.Length >= 4)
                bottom = Mathf.Max(bottom, f.visible_bounds[3]);
        float lift = (bottom - manifest.pivot[1]) / 32f * scale;
        transform.position += Vector3.up * lift;
        if (target != null) followOffset = transform.position - target.position;
        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.color = new Color(0.72f, 0.42f, 1f, 0.9f);
        sr.sortingOrder = -1;
        frames = new Sprite[manifest.frames.Length];
        times = new float[frames.Length];
        Array.Sort(sprites, (a,b) => string.CompareOrdinal(a.name, b.name));
        for (int i = 0; i < frames.Length; i++)
        {
            var f = manifest.frames[i];
            frames[i] = Array.Find(sprites, s => s.name == f.frame.ToString("D3"));
            total += Mathf.Max(0.01f, f.duration.numerator_ms / Mathf.Max(1f, f.duration.denominator) / 1000f);
            times[i] = total;
        }
        if (frames.Length > 0) sr.sprite = frames[0];
    }
    public void SetVisible(bool visible)
    {
        if (sr != null) sr.enabled = visible;
    }
    private void Update()
    {
        if (loop && follow == null) { Destroy(gameObject); return; }
        if (follow != null) transform.position = follow.position + followOffset;
        elapsed += Time.deltaTime;
        if (total <= 0f || (!loop && elapsed >= total)) { Destroy(gameObject); return; }
        float t = loop ? elapsed % total : elapsed;
        for (int i = 0; i < times.Length; i++)
            if (t < times[i]) { sr.sprite = frames[i]; break; }
    }
}
