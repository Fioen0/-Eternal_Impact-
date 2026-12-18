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

    [Header("Phase two")]
    [SerializeField, Range(0.1f, 0.9f)] private float phaseTwoHealth = 0.5f;
    [SerializeField, Min(0f)] private float teleportHiddenDuration = 0.5f;
    [SerializeField, Min(0.1f)] private float spellInterval = 1.4f;
    [SerializeField, Min(0.1f)] private float spellHeight = 5f;
    [SerializeField, Min(1f)] private float spellScale = 12f;
    [SerializeField, Min(1)] private int spellDamage = 2;
    [SerializeField, Min(0.1f)] private float spellCastDuration = 1.2f;
    private BossPhaseVisual phaseRune;
    private bool phaseTwo;
    private bool nextSpell;
    private Collider2D bossCollider;
    private SpriteRenderer bossRenderer;
    private RigidbodyConstraints2D originalConstraints;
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
        if (body != null) originalConstraints = body.constraints;
        bossCollider = GetComponent<Collider2D>();
        bossRenderer = visual != null ? visual.GetComponent<SpriteRenderer>() : GetComponentInChildren<SpriteRenderer>();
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
        SetTeleportHidden(false);
        if (phaseRune != null) Destroy(phaseRune.gameObject);
        if (stats != null) stats.SetDamageSuppressed(false);
        if (body != null) body.constraints = originalConstraints;
        if (stats != null)
            stats.Died -= HandleDeath;
    }

    private void FixedUpdate()
    {
        if (body == null) return;
        // Keep physics contacts from pushing the boss during a stationary attack.
        body.constraints = isAttacking ? originalConstraints | RigidbodyConstraints2D.FreezePositionX : originalConstraints;
        if (isAttacking)
            body.velocity = new Vector2(0f, body.velocity.y);
    }

    private void Update()
    {
        if (stats != null && stats.isDead)
        {
            StopMoving();
            return;
        }

        if (!phaseTwo && stats != null && stats.CurrentHealth <= stats.MaxHealth * phaseTwoHealth)
        {
            phaseTwo = true;
            StopAllCoroutines();
            StartCoroutine(EnterPhaseTwo());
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
        if (distance <= attackRange || (phaseTwo && nextSpell && distance <= detectRange))
        {
            StopMoving();
            if (characterAttack != null && characterAttack.CanAttack())
            {
                if (phaseTwo)
                    StartCoroutine(PhaseTwoAttack());
                else if (attacksSinceTeleport >= 1 && distance <= teleportAttackRange)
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
        {
            bool moving = body != null && Mathf.Abs(body.velocity.x) > 0.1f;
            animator.SetBool("isMoving", moving);
            PlayLocomotion(moving ? "Bringer_Run" : "Bringer_anim");
        }
    }

    private IEnumerator EnterPhaseTwo()
    {
        isAttacking = true;
        SetTeleportHidden(false);
        stats.SetDamageSuppressed(true);
        StopMoving();
        if (animator != null) animator.Play("Bringer_anim", 0, 0f);
        Vector3 feet = bossCollider != null ? new Vector3(bossCollider.bounds.center.x, bossCollider.bounds.min.y, transform.position.z) : transform.position;
        BossPhaseVisual.PlayWave(feet, null, false);
        phaseRune = BossPhaseVisual.PlayWave(feet, transform, true);
        yield return new WaitForSeconds(3f);
        stats.SetDamageSuppressed(false);
        isAttacking = false;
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
        if (animator != null) animator.Play("Phase1Attack", 0, 0f);
        characterAttack.DoAttack();

        yield return new WaitForSeconds(hitDelay);
        if (stats == null || !stats.isDead)
            characterAttack.HitCheck();
        yield return new WaitForSeconds(Mathf.Max(0f, attackDuration - hitDelay));
        if (animator != null) animator.Play("Bringer_anim", 0, 0f);
        yield return new WaitForSeconds(attackCooldown);
        attacksSinceTeleport++;
        yield return new WaitForSeconds(teleportInterval);
        isAttacking = false;
    }

    private IEnumerator TeleportAttack(bool enhanced = false)
    {
        isAttacking = true;
        StopMoving();

        string teleportState = enhanced ? "Phase2Death" : "Phase1Death";
        if (animator != null) animator.Play(teleportState, 0, 0f);
        yield return new WaitForSeconds(teleportOutDuration);
        if (stats != null && stats.isDead) yield break;

        SetTeleportHidden(true);
        yield return new WaitForSeconds(teleportHiddenDuration);
        if (stats != null && stats.isDead || player == null)
        {
            SetTeleportHidden(false);
            isAttacking = false;
            yield break;
        }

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
        body.position = new Vector2(behindPlayerX, body.position.y);
        FacePlayer();

        SetTeleportHidden(false);
        float reverseElapsed = 0f;
        while (reverseElapsed < teleportInDuration)
        {
            if (stats != null && stats.isDead) yield break;
            float normalizedTime = 1f - reverseElapsed / Mathf.Max(teleportInDuration, 0.01f);
            if (animator != null)
                animator.Play(teleportState, 0, normalizedTime);
            reverseElapsed += Time.deltaTime;
            yield return null;
        }
        if (animator != null) animator.Play(teleportState, 0, 0f);
        if (stats != null && stats.isDead) yield break;

        if (enhanced)
        {
            if (animator != null) animator.Play("Bringer_anim", 0, 0f);
            attacksSinceTeleport = 0;
            isAttacking = false;
            yield break;
        }

        ShowAttackWarning();
        yield return new WaitForSeconds(attackWarningDuration);
        if (stats != null && stats.isDead) yield break;
        FacePlayer();
        if (animator != null) animator.Play("Phase1Attack", 0, 0f);
        characterAttack.DoAttack();
        yield return new WaitForSeconds(hitDelay);
        if (stats == null || !stats.isDead)
            characterAttack.HitCheck();
        yield return new WaitForSeconds(Mathf.Max(0f, attackDuration - hitDelay));
        if (animator != null) animator.Play("Bringer_anim", 0, 0f);
        yield return new WaitForSeconds(attackCooldown);
        attacksSinceTeleport = 0;
        isAttacking = false;
    }

    private IEnumerator PhaseTwoAttack()
    {
        isAttacking = true;
        StopMoving();
        if (nextSpell)
        {
            // Hold position throughout the cast. The cast clip plays once.
            if (animator != null) animator.Play("Phase2Cast", 0, 0f);
            yield return new WaitForSeconds(spellCastDuration);
            int count = Random.Range(2, 4);
            for (int i = 0; i < count; i++)
            {
                if (stats != null && stats.isDead || player == null)
                {
                    isAttacking = false;
                    yield break;
                }
                SpawnFallingSpell();
                if (i + 1 < count) yield return new WaitForSeconds(spellInterval);
            }
        }
        else
        {
            ShowAttackWarning();
            yield return new WaitForSeconds(attackWarningDuration);
            if (stats != null && stats.isDead) yield break;
            FacePlayer();
            if (animator != null) animator.Play("Phase2Attack", 0, 0f);
            characterAttack.DoAttack();
            yield return new WaitForSeconds(hitDelay);
            if (stats == null || !stats.isDead) characterAttack.HitCheck();
            yield return new WaitForSeconds(Mathf.Max(0f, attackDuration - hitDelay));
            if (animator != null) animator.Play("Bringer_anim", 0, 0f);
        }
        if (stats != null && stats.isDead) yield break;
        nextSpell = !nextSpell;
        yield return TeleportAttack(true);
    }

    private void SpawnFallingSpell()
    {
        GameObject prefab = Resources.Load<GameObject>("BringerFallingSpell");
        if (prefab == null) return;
        Collider2D targetCollider = player.GetComponent<Collider2D>();
        Vector3 target = targetCollider != null ? targetCollider.bounds.center : player.position;
        RaycastHit2D ground = Physics2D.Raycast(target, Vector2.down, spellHeight + 3f, groundLayer);
        if (ground.collider != null) target.y = ground.point.y;
        // The source sprite is centered on its 140 x 93 pixel cell at 100 PPU.
        // Anchor the bottom of that cell at the sampled ground height.
        Vector3 start = target + Vector3.up * (0.465f * spellScale);
        GameObject spell = Instantiate(prefab, start, Quaternion.identity);
        spell.transform.localScale = Vector3.one * spellScale;
        spell.GetComponent<FallingBossSpell>().Launch(playerLayer, spellDamage);
    }

    private void SetTeleportHidden(bool hidden)
    {
        if (phaseRune != null) phaseRune.SetVisible(!hidden);
        if (bossCollider != null) bossCollider.enabled = !hidden;
        if (bossRenderer != null) bossRenderer.enabled = !hidden;
        if (stats != null) stats.SetDamageSuppressed(hidden);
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
    private void PlayLocomotion(string state)
    {
        if (animator == null) return;
        var current = animator.GetCurrentAnimatorStateInfo(0);
        if (!current.IsName(state))
            animator.Play(state, 0, 0f);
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
        if (phaseRune != null) Destroy(phaseRune.gameObject);
        isAttacking = false;
        SetTeleportHidden(false);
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
