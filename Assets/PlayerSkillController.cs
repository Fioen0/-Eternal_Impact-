using System.Collections;
using UnityEngine;

public class PlayerSkillController : MonoBehaviour
{
    private Animator visualAnimator;
    private CharacterStats characterStats;
    private float parryDuration;
    private float parryCooldown;
    private float nextParryTime;
    private Coroutine parryRoutine;
    private GameObject activeWard;

    public bool IsParrying { get; private set; }
    public float ParryCooldownRemaining => Mathf.Max(0f, nextParryTime - Time.time);
    public float ParryCooldownFraction => parryCooldown > 0f ? ParryCooldownRemaining / parryCooldown : 0f;

    private void Awake()
    {
        characterStats = GetComponent<CharacterStats>();
        visualAnimator = GetComponentInChildren<Animator>();
    }

    public void ConfigureParry(float duration, float cooldown)
    {
        parryDuration = Mathf.Max(0f, duration);
        parryCooldown = Mathf.Max(parryDuration, cooldown);
        SkillQuickSlotUI.Create(this);
    }

    public bool TryUseParry()
    {
        if (IsParrying || Time.time < nextParryTime ||
            (characterStats != null && characterStats.isDead))
        {
            return false;
        }

        nextParryTime = Time.time + parryCooldown;
        if (parryRoutine != null) StopCoroutine(parryRoutine);
        parryRoutine = StartCoroutine(ParryRoutine());
        Debug.Log($"패링 발동! {parryDuration:0.0}초 동안 적 투사체를 막습니다.", this);
        return true;
    }

    private IEnumerator ParryRoutine()
    {
        IsParrying = true;
        if (visualAnimator != null) visualAnimator.Play("Player_Parry", 0, 0f);
        activeWard = AegisWardVfx.Show(transform);
        yield return new WaitForSeconds(parryDuration);
        IsParrying = false;
        if (visualAnimator != null && (characterStats == null || !characterStats.isDead))
            visualAnimator.Play("Player_Idle", 0, 0f);
        if (activeWard != null) Destroy(activeWard);
        activeWard = null;
        parryRoutine = null;
    }

    private void OnDisable()
    {
        if (parryRoutine != null)
        {
            StopCoroutine(parryRoutine);
            parryRoutine = null;
        }

        IsParrying = false;
        if (activeWard != null) Destroy(activeWard);
        activeWard = null;
    }
}
