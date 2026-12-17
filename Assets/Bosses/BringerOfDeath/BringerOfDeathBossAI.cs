using System.Collections;
using UnityEngine;

/// <summary>Phase one: slash, then vanish and reappear behind the player.</summary>
public class BringerOfDeathBossAI : MonoBehaviour
{
    [Header("Target and movement")]
    [SerializeField] private LayerMask playerLayer;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField, Min(0f)] private float detectRange = 12f;
    [SerializeField, Min(0f)] private float attackRange = 2.4f;
    [SerializeField, Min(0f)] private float moveSpeed = 1.6f;
    [SerializeField] private Transform groundCheckPoint;
    [SerializeField, Min(0f)] private float groundCheckDistance = 0.2f;

    [Header("Basic attack")]
    [SerializeField, Min(0.1f)] private float attackDuration = 1f;
    [SerializeField, Min(0f)] private float hitDelay = 0.35f;
    [SerializeField, Min(0f)] private float attackWarningDuration = 0.45f;
    [SerializeField, Min(0f)] private float attackCooldown = 0.65f;
    [SerializeField, Min(0f)] private float teleportOutDuration = 0.9f;
    [SerializeField, Min(0f)] private float teleportInDuration = 0.9f;
    [SerializeField, Min(0f)] private float teleportBehindDistance = 2.8f;
    [SerializeField, Min(0f)] private float teleportInterval = 1.2f;
    [SerializeField, Min(0f)] private float teleportAttackRange = 3.5f;
    [SerializeField, Min(0)] private int goldDropAmount = 100;
    [SerializeField] private Transform attackPoint;
    [SerializeField] private Transform visual;

    private Rigidbody2D body;
    private CharacterAttack characterAttack;
    private CharacterStats stats;
    private Animator animator;
    private Transform player;
    private bool isAttacking;
    private float attackPointDistance;
    private Vector3 visualBaseScale;
    private Vector3 visualBasePosition;
    private int attacksSinceTeleport;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        characterAttack = GetComponent<CharacterAttack>();
        stats = GetComponent<CharacterStats>();

        animator = visual != null ? visual.GetComponent<Animator>() : GetComponentInChildren<Animator>();
        if (visual != null)
            visualBaseScale = visual.localScale;
        if (visual != null)
            visualBasePosition = visual.localPosition;
        if (attackPoint != null)
            attackPointDistance = Mathf.Abs(attackPoint.localPosition.x);
    }

    private void OnEnable()
    {
        if (stats != null)
            stats.Died += HandleDeath;
    }

    private void OnDisable()
    {
        if (stats != null)
            stats.Died -= HandleDeath;
    }

    private void Update()
    {
        if (stats != null && stats.isDead)
        {
            StopMoving();
            return;
        }

        if (isAttacking)
        {
            StopMoving();
            return;
        }

        FindPlayer();
        if (player == null)
        {
            StopMoving();
            return;
        }

        float distance = Vector2.Distance(transform.position, player.position);
        if (distance > detectRange)
        {
            StopMoving();
            return;
        }

        FacePlayer();
        if (distance <= attackRange)
        {
            StopMoving();
            if (characterAttack != null && characterAttack.CanAttack())
            {
                if (attacksSinceTeleport >= 1 && distance <= teleportAttackRange)
                    StartCoroutine(TeleportAttack());
                else
                    StartCoroutine(PerformAttack());
            }
            return;
        }

        if (IsGrounded())
        {
            float direction = Mathf.Sign(player.position.x - transform.position.x);
            body.velocity = new Vector2(direction * moveSpeed, body.velocity.y);
        }
        else
        {
            body.velocity = new Vector2(0f, body.velocity.y);
        }

        if (animator != null)
            animator.SetBool("isMoving", Mathf.Abs(body.velocity.x) > 0.1f);
    }

    private void FindPlayer()
    {
        Collider2D[] playerColliders = Physics2D.OverlapCircleAll(transform.position, detectRange, playerLayer);
        foreach (Collider2D playerCollider in playerColliders)
        {
            CharacterStats playerStats = playerCollider.GetComponentInParent<CharacterStats>();
            if (playerStats != null && !playerStats.isDead)
            {
                player = playerStats.transform;
                return;
            }
        }

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        player = playerObject != null ? playerObject.transform : null;
    }

    private bool IsGrounded()
    {
        return groundCheckPoint == null ||
               Physics2D.Raycast(groundCheckPoint.position, Vector2.down, groundCheckDistance, groundLayer);
    }

    private void FacePlayer()
    {
        if (player == null)
            return;

        float direction = Mathf.Sign(player.position.x - transform.position.x);
        if (direction == 0f)
            return;

        if (visual != null)
        {
            visual.localScale = new Vector3(visualBaseScale.x * direction, visualBaseScale.y, visualBaseScale.z);
            Vector3 visualPosition = visualBasePosition;
            visualPosition.x *= direction;
            visual.localPosition = visualPosition;
        }
        if (attackPoint != null)
        {
            Vector3 position = attackPoint.localPosition;
            position.x = attackPointDistance * direction;
            attackPoint.localPosition = position;
        }
    }

    private IEnumerator PerformAttack()
    {
        isAttacking = true;
        StopMoving();

        ShowAttackWarning();
        yield return new WaitForSeconds(attackWarningDuration);
        if (stats != null && stats.isDead) yield break;
        FacePlayer();
        if (animator != null) animator.Play("Bringer_Attack", 0, 0f);
        characterAttack.DoAttack();

        yield return new WaitForSeconds(hitDelay);
        if (stats == null || !stats.isDead)
            characterAttack.HitCheck();
        yield return new WaitForSeconds(Mathf.Max(0f, attackDuration - hitDelay) + attackCooldown);
        attacksSinceTeleport++;
        yield return new WaitForSeconds(teleportInterval);
        isAttacking = false;
    }

    private IEnumerator TeleportAttack()
    {
        isAttacking = true;
        StopMoving();

        if (animator != null)
            animator.Play("Bringer_Death", 0, 0f);
        yield return new WaitForSeconds(teleportOutDuration);
        if (stats != null && stats.isDead) yield break;

        float playerFacing = Mathf.Sign(player.localScale.x);
        if (Mathf.Approximately(playerFacing, 0f)) playerFacing = 1f;
        float behindPlayerX = player.position.x - playerFacing * teleportBehindDistance;
        Vector2 groundProbe = new Vector2(behindPlayerX, player.position.y + 2f);
        RaycastHit2D groundHit = Physics2D.Raycast(groundProbe, Vector2.down, 4f, groundLayer);
        if (groundHit.collider == null)
        {
            float otherSideX = player.position.x + playerFacing * teleportBehindDistance;
            RaycastHit2D otherSideGround = Physics2D.Raycast(new Vector2(otherSideX, player.position.y + 2f), Vector2.down, 4f, groundLayer);
            if (otherSideGround.collider != null)
                behindPlayerX = otherSideX;
        }
        transform.position = new Vector3(behindPlayerX, transform.position.y, transform.position.z);
        FacePlayer();

        float reverseElapsed = 0f;
        while (reverseElapsed < teleportInDuration)
        {
            if (stats != null && stats.isDead) yield break;
            float normalizedTime = 1f - reverseElapsed / Mathf.Max(teleportInDuration, 0.01f);
            if (animator != null)
                animator.Play("Bringer_Death", 0, normalizedTime);
            reverseElapsed += Time.deltaTime;
            yield return null;
        }
        if (animator != null) animator.Play("Bringer_Death", 0, 0f);
        if (stats != null && stats.isDead) yield break;

        ShowAttackWarning();
        yield return new WaitForSeconds(attackWarningDuration);
        if (stats != null && stats.isDead) yield break;
        FacePlayer();
        if (animator != null) animator.Play("Bringer_Attack", 0, 0f);
        characterAttack.DoAttack();
        yield return new WaitForSeconds(hitDelay);
        if (stats == null || !stats.isDead)
            characterAttack.HitCheck();
        yield return new WaitForSeconds(Mathf.Max(0f, attackDuration - hitDelay) + attackCooldown);
        attacksSinceTeleport = 0;
        isAttacking = false;
    }

    private void ShowAttackWarning()
    {
        float facingDirection = player != null && player.position.x < transform.position.x ? -1f : 1f;
        Collider2D bossCollider = GetComponent<Collider2D>();
        Vector3 warningPosition = transform.position + new Vector3(facingDirection * 0.4f, 1.2f, -0.1f);
        if (bossCollider != null)
        {
            Bounds bounds = bossCollider.bounds;
            warningPosition = new Vector3(
                bounds.center.x + facingDirection * bounds.extents.x * 0.5f,
                bounds.max.y + 0.15f,
                transform.position.z - 0.1f);
        }
        RadiantBurstVfx.PlayAt(warningPosition);
    }
    private void StopMoving()
    {
        if (body != null)
            body.velocity = new Vector2(0f, body.velocity.y);
        if (animator != null)
            animator.SetBool("isMoving", false);
    }

    private void HandleDeath()
    {
        isAttacking = false;
        StopAllCoroutines();
        StopMoving();

        if (animator != null)
        {
            animator.speed = 1f;
            animator.ResetTrigger("Attack");
            animator.SetBool("isMoving", false);
        }

        if (goldDropAmount > 0)
            GoldCoinPickup.Spawn(transform.position, goldDropAmount);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        if (groundCheckPoint != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(groundCheckPoint.position, groundCheckPoint.position + Vector3.down * groundCheckDistance);
        }
    }
}
