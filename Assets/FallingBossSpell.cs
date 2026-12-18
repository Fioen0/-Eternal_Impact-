using UnityEngine;

// The clip draws the portal and strike in place. Only the strike frames deal damage.
public class FallingBossSpell : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float impactStart = 0.6875f;
    [SerializeField, Range(0f, 1f)] private float impactEnd = 0.8125f;
    [SerializeField, Min(0f)] private float preImpactHold = 0.35f;
    private Animator spellAnimator;
    private const float HoldTime = 1.1f;
    private LayerMask playerLayer;
    private int damage;
    private float elapsed;
    private float duration;
    private bool initialized;
    private bool hit;
    private SpriteRenderer spriteRenderer;

    public void Launch(LayerMask layer, int amount)
    {
        playerLayer = layer;
        damage = amount;
        spriteRenderer = GetComponent<SpriteRenderer>();
        Animator animator = GetComponent<Animator>();
        if (animator == null || animator.runtimeAnimatorController == null ||
            animator.runtimeAnimatorController.animationClips.Length == 0)
        {
            Destroy(gameObject);
            return;
        }
        duration = animator.runtimeAnimatorController.animationClips[0].length;
        spellAnimator = animator;
        animator.speed = 0f;
        animator.Play("Spell", 0, 0f);
        initialized = true;
    }

    private void Update()
    {
        if (!initialized) return;
        elapsed += Time.deltaTime;
        // 1.1초 프레임에서 잠시 멈춘 뒤 원래 속도로 재생합니다.
        float holdAt = Mathf.Min(HoldTime, duration);
        float held = Mathf.Clamp(elapsed - holdAt, 0f, preImpactHold);
        float clipTime = elapsed - held;
        float progress = clipTime / Mathf.Max(duration, 0.01f);
        if (spellAnimator != null)
            spellAnimator.Play("Spell", 0, Mathf.Clamp01(progress));
        if (!hit && progress >= impactStart && progress <= impactEnd)
        {
            // Pixel bounds of the visible strike in frames 59 and 60 of the source sheet.
            // The other frames show the portal or its disappearance.
            int frame = 48 + Mathf.FloorToInt(clipTime * 10f + 0.0001f);
            if (frame == 59 || frame == 60)
            {
                Rect pixels = frame == 59
                    ? Rect.MinMaxRect(50f, 1f, 86f, 56f)
                    : Rect.MinMaxRect(49f, 1f, 83f, 58f);
                // The sprite cell is 140 x 93 pixels, centered, at 100 pixels per unit.
                Vector2 pivot = new Vector2(70f, 46.5f);
                Vector2 a = (pixels.min - pivot) / 100f;
                Vector2 b = (pixels.max - pivot) / 100f;
                Vector2 worldA = transform.TransformPoint(a);
                Vector2 worldB = transform.TransformPoint(b);
                Vector2 min = Vector2.Min(worldA, worldB);
                Vector2 max = Vector2.Max(worldA, worldB);
                foreach (Collider2D overlap in Physics2D.OverlapAreaAll(min, max, playerLayer))
                {
                    CharacterStats target = overlap.GetComponentInParent<CharacterStats>();
                    if (target == null || !target.CompareTag("Player") || target.isDead) continue;
                    hit = true;
                    target.TakeDamage(damage);
                    break;
                }
            }
        }
        if (progress >= 1f) Destroy(gameObject);
    }
}
