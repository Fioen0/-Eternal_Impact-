using UnityEngine;

public static class PotionDrinkVfx
{
    private const string PrefabResourcePath = "PotionDrinkVFX";
    private static GameObject prefab;

    public static void PlayAt(Transform player)
    {
        if (player == null) return;
        if (prefab == null) prefab = Resources.Load<GameObject>(PrefabResourcePath);
        if (prefab == null)
        {
            Debug.LogWarning("Potion drink VFX prefab is missing. Wait for Unity's asset setup to finish.");
            return;
        }

        Collider2D bodyCollider = player.GetComponent<Collider2D>();
        if (bodyCollider == null) bodyCollider = player.GetComponentInChildren<Collider2D>();
        Vector3 spawnPosition = bodyCollider != null
            ? new Vector3(bodyCollider.bounds.center.x, bodyCollider.bounds.min.y + 0.15f, player.position.z)
            : player.position;

        GameObject effect = Object.Instantiate(prefab, spawnPosition, Quaternion.identity);
        effect.transform.localScale = Vector3.one;
        AnimationClip clip = effect.GetComponent<Animator>().runtimeAnimatorController.animationClips[0];
        Object.Destroy(effect, clip.length + 0.1f);
    }
}
