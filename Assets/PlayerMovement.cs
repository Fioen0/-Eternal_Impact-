using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("이동 설정")]
    [SerializeField] private float moveSpeed = 7.0f;
    [SerializeField] private float jumpForce = 12.0f;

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

        groundContactFilter = new ContactFilter2D();
        groundContactFilter.SetLayerMask(~0);
        groundContactFilter.useTriggers = false;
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

        Collider2D groundCollider = FindGroundCollider();
        isGrounded = groundCollider != null;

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
            if (candidate == null)
                continue;

            // One-way platforms count as ground even when their GameObject is on a
            // layer that was not included in the regular groundLayer mask.
            if (candidate.GetComponentInParent<OneWayPlatform>() != null)
                return candidate;

            int candidateLayer = 1 << candidate.gameObject.layer;
            if (firstValidGround == null && (groundLayer.value & candidateLayer) != 0)
                firstValidGround = candidate;
        }

        return firstValidGround;
    }
    private IEnumerator DropThroughPlatform(Collider2D platformCollider)
    {
        if (playerCollider == null || platformCollider == null || rb == null)
            yield break;

        // Use the player's starting feet height as the local platform surface.
        // The TilemapCollider2D bounds may include many other platforms.
        float platformSurfaceY = playerCollider.bounds.min.y;

        isDroppingThrough = true;
        Physics2D.IgnoreCollision(playerCollider, platformCollider, true);
        rb.velocity = new Vector2(rb.velocity.x, -Mathf.Abs(dropThroughFallSpeed));

        // Keep ignoring the platform until the player's center has passed below
        // the surface. If the player lands on regular ground first, release then.
        while (playerCollider != null && platformCollider != null &&
               playerCollider.bounds.center.y >= platformSurfaceY && !HasSolidGroundContact())
        {
            yield return null;
        }

        yield return new WaitForFixedUpdate();

        if (playerCollider != null && platformCollider != null)
            Physics2D.IgnoreCollision(playerCollider, platformCollider, false);

        isDroppingThrough = false;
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
