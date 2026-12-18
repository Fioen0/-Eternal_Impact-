using UnityEngine;

public static class CounterHitBurstVfx
{
    private static GameObject prefab;

    public static void PlayAt(Vector3 position)
    {
        if (prefab == null) prefab = Resources.Load<GameObject>("CounterHitBurstVFX");
        if (prefab == null)
        {
            Debug.LogWarning("Counter hit burst VFX prefab is missing. Wait for Unity's asset setup to finish.");
            return;
        }

        GameObject effect = Object.Instantiate(prefab, position, Quaternion.identity);
        effect.transform.localScale = Vector3.one * 0.25f;
        Animator animator = effect.GetComponent<Animator>();
        AnimationClip clip = animator != null && animator.runtimeAnimatorController != null
            ? animator.runtimeAnimatorController.animationClips[0]
            : null;
        Object.Destroy(effect, clip != null ? clip.length + 0.1f : 1f);
    }
}
