using UnityEngine;

public class PlayerSword : MonoBehaviour
{
    [Header("Damage Settings")]
    public float baseDamageAmount = 25f;
    [Tooltip("With how much to multiply the damage for a heavy attack.")]
    public float heavyDamageMultiplier = 2f;

    private Collider swordCollider;
    private Animator playerAnimator;
    private bool hasHitSomethingThisSwing = false;
    private bool wasAttackingLastFrame = false;

    private void Start()
    {
        swordCollider = GetComponent<Collider>();
        if (swordCollider != null)
        {
            swordCollider.isTrigger = true;
            swordCollider.enabled = false;
        }
        else
        {
            Debug.LogError($"[PlayerSword] No Collider found on {gameObject.name}! Please add a BoxCollider or CapsuleCollider.");
        }

        playerAnimator = GetComponentInParent<Animator>();
        if (playerAnimator == null)
        {
            Debug.LogError($"[PlayerSword] Could not find Animator in parents of {gameObject.name}!");
        }
    }

    private void Update()
    {
        if (playerAnimator == null) return;

        bool isCurrentlyAttacking = false;
        try
        {
            isCurrentlyAttacking = playerAnimator.GetBool("IsAttacking");
        }
        catch (System.Exception)
        {
            return;
        }

        if (isCurrentlyAttacking)
        {
            if (!wasAttackingLastFrame)
            {
                Debug.Log("[PlayerSword] Attack started! Enabling sword collider.");
                hasHitSomethingThisSwing = false;
                if (swordCollider != null) swordCollider.enabled = true;
            }
        }
        else
        {
            if (wasAttackingLastFrame)
            {
                Debug.Log("[PlayerSword] Attack ended. Disabling sword collider.");
            }
            if (swordCollider != null) swordCollider.enabled = false;
        }

        wasAttackingLastFrame = isCurrentlyAttacking;
    }

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log($"[SUPER-DEBUG] Sword touched object: '{other.name}' | Tag: '{other.tag}' | Parent: '{other.transform.root.name}'");

        if (other.CompareTag("Player") || other.transform.root.CompareTag("Player"))
        {
            return;
        }

        if (hasHitSomethingThisSwing) return;
        bool isEnemy = other.CompareTag("Enemy") || other.transform.root.CompareTag("Enemy");

        if (isEnemy)
        {
            EnemyHealth enemy = other.GetComponent<EnemyHealth>();

            if (enemy == null)
            {
                enemy = other.transform.root.GetComponentInChildren<EnemyHealth>();
            }

            if (enemy != null)
            {
                float finalDamage = baseDamageAmount;

                if (playerAnimator != null)
                {
                    AnimatorStateInfo stateInfo = playerAnimator.GetCurrentAnimatorStateInfo(1);
                    if (stateInfo.IsName("HeavyAttack") || stateInfo.shortNameHash == Animator.StringToHash("HeavyAttack"))
                    {
                        finalDamage = baseDamageAmount * heavyDamageMultiplier;
                    }
                }

                enemy.TakeDamage(finalDamage);
                hasHitSomethingThisSwing = true;
                Debug.Log($"[PlayerSword] Successfully hit! Damage dealt: {finalDamage} to {other.transform.root.name}");
            }
            else
            {
                Debug.LogError($"[PlayerSword] Hit an object related to an Enemy ({other.name}), but could not find EnemyHealth script anywhere on the hierarchy!");
            }
        }
    }
}