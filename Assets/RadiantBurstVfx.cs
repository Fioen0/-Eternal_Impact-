using UnityEngine;

public static class RadiantBurstVfx
{
    private static GameObject prefab;

    public static void PlayAt(Vector3 position)
    {
        if (prefab == null) prefab = Resources.Load<GameObject>("RadiantBurstVFX");
        if (prefab == null)
        {
            Debug.LogWarning("Radiant burst VFX prefab is missing. Wait for Unity's asset setup to finish.");
            return;
        }

        GameObject effect = Object.Instantiate(prefab, position, Quaternion.identity);
        AnimationClip clip = effect.GetComponent<Animator>().runtimeAnimatorController.animationClips[0];
        Object.Destroy(effect, clip.length + 0.1f);
    }
}
