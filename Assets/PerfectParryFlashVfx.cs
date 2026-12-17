using UnityEngine;

public static class PerfectParryFlashVfx
{
    private static GameObject prefab;

    public static void PlayAt(Vector3 position)
    {
        if (prefab == null) prefab = Resources.Load<GameObject>("PerfectParryFlashVFX");
        if (prefab == null)
        {
            Debug.LogWarning("Perfect parry flash prefab is missing. Wait for Unity's asset setup to finish.");
            return;
        }

        GameObject effect = Object.Instantiate(prefab, position, Quaternion.identity);
        effect.transform.localScale = Vector3.one * 0.25f;
        AnimationClip clip = effect.GetComponent<Animator>().runtimeAnimatorController.animationClips[0];
        Object.Destroy(effect, clip.length + 0.1f);
    }
}
