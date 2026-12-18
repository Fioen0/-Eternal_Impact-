using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("이동 설정")]
    [SerializeField] private float moveSpeed = 7.0f;
    [SerializeField] private float jumpForce = 12.0f;

    [SerializeField, Range(0.1f, 1f)] private float jumpReleaseMultiplier = 0.45f;

    [Header("바닥 체크 설정")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private Vector2 boxSize = new Vector2(0.5f, 0.1f);

    [Header("일방향 발판 설정")]
    [SerializeField] private float dropThroughFallSpeed = 2f;
    
    [Header("대쉬 설정")]
    [SerializeField] private float dashSpeed = 15f;    
    [SerializeField] private float dashTime = 0.2f;     
    [SerializeField] private float dashCooldown = 1f;   
    private bool isDashing = false;                     
    private bool canDash = true;                        

    private Rigidbody2D rb;
    private Collider2D playerCollider;
    private bool isDroppingThrough;
    private Animator anim;                              
    private float horizontalInput;
    private bool isGrounded;
    private bool isFacingRight = true; 
    private bool isAttacking = false;
    private bool variableJumpActive;
    private bool jumpPoseActive;
    private PlayerSkillController skills;
    private CharacterStats myStats;
    private readonly Collider2D[] groundCheckResults = new Collider2D[8];
    private ContactFilter2D groundContactFilter;

    public bool CanAttack => !isAttacking && !isDashing;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
        // ✨ 자식 오브젝트(Visual)의 Animator를 가져옵니다.
        anim = GetComponentInChildren<Animator>();               
        myStats = GetComponent<CharacterStats>();
        skills = GetComponent<PlayerSkillController>();

        groundContactFilter = new ContactFilter2D();
        groundContactFilter.SetLayerMask(~0);
        groundContactFilter.useTriggers = true;
    }
    
    public void SetHorizontalInput(float input)
    {
        if (isDashing) return; 
        horizontalInput = input;
    }
    
    void Update()
    {
        if (ShopUI.IsOpen || (myStats != null && myStats.isDead))
            return;

        horizontalInput = Input.GetAxisRaw("Horizontal");
        
        // isMoving 파라미터 업데이트
        bool isMoving = Mathf.Abs(horizontalInput) > 0.1f && !isDashing && !isAttacking;
        if (anim != null)
        {
            anim.SetBool("isMoving", isMoving);
        }

        if (!isAttacking && horizontalInput < 0 && isFacingRight)
        {
            Flip();
        }
        else if (!isAttacking && horizontalInput > 0 && !isFacingRight)
        {
            Flip();
        }

        if (variableJumpActive && rb != null)
        {
            if (rb.velocity.y <= 0f) variableJumpActive = false;
            else if (!Input.GetButton("Jump"))
            {
                rb.velocity = new Vector2(rb.velocity.x, rb.velocity.y * jumpReleaseMultiplier);
                variableJumpActive = false;
            }
        }
        Collider2D groundCollider = FindGroundCollider();
        isGrounded = groundCollider != null;
        if (jumpPoseActive && isGrounded && rb.velocity.y <= 0f)
        {
            jumpPoseActive = false;
            if (anim != null && !isAttacking && (skills == null || !skills.IsParrying))
                anim.Play("Player_Idle", 0, 0f);
        }

        // 낙하와 발판 내려가기 동안 걷기 첫 프레임을 표시합니다.
        if (anim != null && !isAttacking && !isDashing && (skills == null || !skills.IsParrying))
        {
            bool falling = rb.velocity.y < -0.1f && (!isGrounded || isDroppingThrough);
            var state = anim.GetCurrentAnimatorStateInfo(0);
            if (falling && !state.IsName("Player_Fall"))
                anim.Play("Player_Fall", 0, 0f);
            else if (!falling && state.IsName("Player_Fall"))
                anim.Play(isGrounded && Mathf.Abs(horizontalInput) > 0.1f ? "Player_Run" : "Player_Idle", 0, 0f);
        }

        if (!isAttacking && !isDroppingThrough && Input.GetButtonDown("Jump"))
        {
            bool isDownHeld = Input.GetAxisRaw("Vertical") < -0.5f;
            OneWayPlatform oneWayPlatform = groundCollider != null
                ? groundCollider.GetComponentInParent<OneWayPlatform>()
                : null;

            if (isGrounded && isDownHeld && oneWayPlatform != null)
            {
                StartCoroutine(DropThroughPlatform(oneWayPlatform.PlatformCollider));
            }
            else if (isGrounded)
            {
                rb.velocity = new Vector2(rb.velocity.x, jumpForce);
                variableJumpActive = true;
                jumpPoseActive = true;
                if (anim != null && (skills == null || !skills.IsParrying))
                    anim.Play("Player_Jump", 0, 0f);
            }
        }
    }
    
    private Collider2D FindGroundCollider()
    {
        if (groundCheck == null)
            return null;

        int hitCount = Physics2D.OverlapBox(
            groundCheck.position, boxSize, 0f, groundContactFilter, groundCheckResults);
        Collider2D firstValidGround = null;

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D candidate = groundCheckResults[i];
            if (candidate == null || candidate == skippedPlatform || candidate.attachedRigidbody == rb)
                continue;

            // One-way platforms count as ground even when their GameObject is on a
            // layer that was not included in the regular groundLayer mask.
            if (candidate.GetComponentInParent<OneWayPlatform>() != null)
                return candidate;

            int candidateLayer = 1 << candidate.gameObject.layer;
            if (!candidate.isTrigger && firstValidGround == null && (groundLayer.value & candidateLayer) != 0)
                firstValidGround = candidate;
        }

        return firstValidGround;
    }
    private Collider2D skippedPlatform;
    private float skippedSurface;

    private IEnumerator DropThroughPlatform(Collider2D platformCollider)
    {
        if (playerCollider == null || platformCollider == null || rb == null)
            yield break;
        variableJumpActive = false;
        isDroppingThrough = true;
        skippedPlatform = platformCollider;
        skippedSurface = playerCollider.bounds.min.y;
        rb.velocity = new Vector2(rb.velocity.x, -Mathf.Abs(dropThroughFallSpeed));
        yield return null;
        // 아래 발판까지 함께 무시하지 않도록 해당 윗면 아래로 내려갈 때만 해제합니다.
        while (playerCollider != null && playerCollider.bounds.max.y >= skippedSurface &&
               !HasSolidGroundContact())
            yield return null;
        skippedPlatform = null;
        isDroppingThrough = false;
    }

    private void LandOnOneWayPlatform()
    {
        if (playerCollider == null || rb == null || rb.velocity.y > 0f || isDroppingThrough) return;
        Bounds body = playerCollider.bounds;
        float travel = Mathf.Max(0f, -rb.velocity.y * Time.fixedDeltaTime);
        const float skin = 0.04f;
        float surface = float.NegativeInfinity;
        // 발 너비를 따라 위에서 아래로 검사해 옆면 충돌을 피합니다.
        for (int i = -1; i <= 1; i++)
        {
            float x = body.center.x + i * body.extents.x * 0.75f;
            var hits = Physics2D.RaycastAll(new Vector2(x, body.min.y + skin),
                Vector2.down, skin + travel + 0.01f);
            foreach (var hit in hits)
            {
                Collider2D c = hit.collider;
                if (c == null || c == skippedPlatform || c.attachedRigidbody == rb ||
                    c.GetComponentInParent<OneWayPlatform>() == null || hit.fraction <= 0f ||
                    hit.normal.y < 0.5f) continue;
                float y = hit.point.y;
                if (y <= body.min.y + skin && y >= body.min.y - travel - 0.01f)
                    surface = Mathf.Max(surface, y);
            }
        }
        if (float.IsNegativeInfinity(surface)) return;
        rb.position += Vector2.up * (surface - body.min.y + 0.005f);
        rb.velocity = new Vector2(rb.velocity.x, 0f);
    }
    private bool HasSolidGroundContact()
    {
        if (groundCheck == null)
            return false;

        int hitCount = Physics2D.OverlapBox(
            groundCheck.position, boxSize, 0f, groundContactFilter, groundCheckResults);

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D candidate = groundCheckResults[i];
            if (candidate == null || candidate.GetComponentInParent<OneWayPlatform>() != null)
                continue;

            int candidateLayer = 1 << candidate.gameObject.layer;
            if ((groundLayer.value & candidateLayer) != 0)
                return true;
        }

        return false;
    }

    void Flip()
    {
        isFacingRight = !isFacingRight;

        Vector3 localScale = transform.localScale;
        localScale.x *= -1f;
        transform.localScale = localScale;
    }

    void FixedUpdate()
    {
        LandOnOneWayPlatform();
        if (ShopUI.IsOpen || (myStats != null && myStats.isDead))
            return;

        if (isDashing) return;

        if (isAttacking)
        {
            rb.velocity = new Vector2(0, rb.velocity.y);
        }
        else
        {
            rb.velocity = new Vector2(horizontalInput * moveSpeed, rb.velocity.y);
        }
    }

    private void OnDrawGizmos()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(groundCheck.position, boxSize);
    }

    public void SetAttacking(bool state)
    {
        isAttacking = state;
    }
    
    public void TryDash()
    {
        if (canDash && !isDashing && !isAttacking)
        {
            StartCoroutine(DashRoutine());
        }
    }
    
    private IEnumerator DashRoutine()
    {
        canDash = false;
        isDashing = true;

        float originalGravity = rb.gravityScale;
        rb.gravityScale = 0f;

        float dashDirection = horizontalInput != 0 ? horizontalInput : (transform.localScale.x >= 0 ? 1f : -1f);
        DashBurstVfx.Play(transform, dashDirection);

        if (myStats != null) myStats.isInvincible = true;

        rb.velocity = new Vector2(dashDirection * dashSpeed, 0f);

        yield return new WaitForSeconds(dashTime);

        if (myStats != null) myStats.isInvincible = false;
        rb.gravityScale = originalGravity;
        rb.velocity = Vector2.zero;
        isDashing = false;

        yield return new WaitForSeconds(dashCooldown);
        canDash = true;
    }
}
