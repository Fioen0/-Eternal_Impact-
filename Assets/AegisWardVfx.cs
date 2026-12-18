using UnityEngine;

public static class AegisWardVfx
{
    private static GameObject prefab;

    public static GameObject Show(Transform player)
    {
        if (player == null) return null;
        if (prefab == null) prefab = Resources.Load<GameObject>("AegisWardVFX");
        if (prefab == null)
        {
            Debug.LogWarning("Aegis ward VFX prefab is missing. Wait for Unity's asset setup to finish.");
            return null;
        }

        GameObject effect = Object.Instantiate(prefab, player);
        Collider2D bodyCollider = player.GetComponent<Collider2D>();
        if (bodyCollider == null) bodyCollider = player.GetComponentInChildren<Collider2D>();
        effect.transform.localPosition = bodyCollider != null
            ? player.InverseTransformPoint(bodyCollider.bounds.center)
            : Vector3.zero;
        effect.transform.localRotation = Quaternion.identity;
        effect.transform.localScale = Vector3.one;
        return effect;
    }
}
