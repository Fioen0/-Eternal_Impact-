using System;
using UnityEngine;

public class PendulumVfx : MonoBehaviour
{
    [Serializable] private class Manifest { public Frame[] frames; }
    [Serializable] private class Frame { public int frame; public Duration duration; }
    [Serializable] private class Duration { public float numerator_ms, denominator; }
    private SpriteRenderer sprite;
    private Sprite[] frames;
    private float[] ends;
    private float elapsed, duration, facing;
    private Vector3 center;
    private bool lower;

    public static void Play(Transform player, float direction, bool lower)
    {
        if (player == null) return;
        Sprite[] sprites = Resources.LoadAll<Sprite>("Pendulum/Whoosh");
        TextAsset json = Resources.Load<TextAsset>("Pendulum/Whoosh");
        if (sprites.Length == 0 || json == null) return;
        var manifest = JsonUtility.FromJson<Manifest>(json.text);
        if (manifest == null || manifest.frames == null || manifest.frames.Length == 0) return;
        var obj = new GameObject("Pendulum Whoosh");
        var effect = obj.AddComponent<PendulumVfx>();
        effect.center = player.position;
        effect.facing = direction < 0f ? -1f : 1f;
        effect.lower = lower;
        effect.sprite = obj.AddComponent<SpriteRenderer>();
        effect.sprite.sortingOrder = 20;
        obj.transform.localScale = new Vector3(effect.facing * 1.6f, lower ? -1.6f : 1.6f, 1f);
        effect.frames = new Sprite[manifest.frames.Length];
        effect.ends = new float[manifest.frames.Length];
        for (int i = 0; i < manifest.frames.Length; i++)
        {
            var f = manifest.frames[i];
            effect.frames[i] = Array.Find(sprites, s => s.name == f.frame.ToString("D3"));
            effect.duration += Mathf.Max(0.01f, f.duration.numerator_ms / Mathf.Max(1f, f.duration.denominator) / 1000f);
            effect.ends[i] = effect.duration;
        }
        effect.sprite.sprite = effect.frames[0];
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / Mathf.Max(duration, 0.01f));
        float angle = Mathf.Lerp(125f, -35f, t) * Mathf.Deg2Rad;
        transform.position = center + new Vector3(facing * Mathf.Cos(angle) * 1.1f,
            (lower ? -1f : 1f) * Mathf.Sin(angle) * 1.1f, 0f);
        if (elapsed >= duration) { Destroy(gameObject); return; }
        for (int i = 0; i < ends.Length; i++)
            if (elapsed < ends[i]) { sprite.sprite = frames[i]; break; }
    }
}