using UnityEngine;
using System.Collections;

public class EnemyBrain : MonoBehaviour
{
    public Transform player;

    [Header("Movement & Vision")]
    public float moveSpeed = 5.0f;
    public float attackRange = 2.0f;
    public float detectionRange = 15.0f;

    [Header("Damage Settings")]
    [Tooltip("How much damage the normal attack deals.")]
    public float normalDamage = 15f;
    [Tooltip("How much damage the critical attack deals.")]
    public float critDamage = 30f;
    [Tooltip("How many seconds after the beginning of the animation the damage is applied.")]
    public float damageDelay = 0.5f;

    [Header("Stamina & Attack Cooldown")]
    public float stamina = 100f;
    public float maxStamina = 100f;
    public float staminaRegen = 15f;
    public float runCostPerSecond = 8f;
    public float attackCost = 25f;
    public float attackCooldown = 1.5f;

    private Animator anim;
    private Rigidbody rb;
    private bool isDead = false;
    private float nextAttackTime = 0f;

    private bool isResting = false;
    private bool isCurrentlyAttacking = false;

    private PlayerStats playerStats;

    void Awake()
    {
        anim = GetComponent<Animator>();
        if (anim == null)
        {
            anim = GetComponentInChildren<Animator>();
        }

        rb = GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.isKinematic = false;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        }
    }

    void Start()
    {
        if (player == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null)
            {
                player = playerObj.transform;
            }
            else
            {
                Debug.LogWarning($"Enemy with name '{gameObject.name}' failed to find an object with tag 'Player'!");
            }
        }

        if (player != null)
        {
            playerStats = player.GetComponent<PlayerStats>();
        }
    }

    void Update()
    {
        if (isDead || player == null) return;
        if (anim == null) return;

        isCurrentlyAttacking = anim.GetCurrentAnimatorStateInfo(0).IsName("Attack") ||
                               anim.GetCurrentAnimatorStateInfo(0).IsName("CritAttack");

        float distance = Vector3.Distance(transform.position, player.position);

        if (stamina <= 0)
        {
            isResting = true;
        }
        else if (stamina >= maxStamina * 0.15f)
        {
            isResting = false;
        }

        if (distance <= detectionRange)
        {
            RotateTowardsPlayer();

            float currentSpeedParam = anim.GetFloat("Speed");
            bool isMovingAnim = currentSpeedParam > 0.1f;

            float activeThreshold = isMovingAnim ? attackRange : (attackRange + 0.5f);

            if (distance > activeThreshold && !isResting && !isCurrentlyAttacking)
            {
                MoveTowardsPlayer();
                anim.SetFloat("Speed", Mathf.MoveTowards(currentSpeedParam, 1.0f, Time.deltaTime * 5f));
                stamina -= runCostPerSecond * Time.deltaTime;
            }
            else
            {
                anim.SetFloat("Speed", Mathf.MoveTowards(currentSpeedParam, 0.0f, Time.deltaTime * 8f));
                stamina += staminaRegen * Time.deltaTime;

                if (rb != null)
                {
                    rb.linearVelocity = Vector3.zero;
                }

                if (distance <= attackRange && !isResting && !isCurrentlyAttacking && stamina >= attackCost && Time.time >= nextAttackTime)
                {
                    PerformAttack();
                }
            }
        }
        else
        {
            float currentSpeedParam = anim.GetFloat("Speed");
            anim.SetFloat("Speed", Mathf.MoveTowards(currentSpeedParam, 0.0f, Time.deltaTime * 8f));

            stamina += staminaRegen * Time.deltaTime;
            if (rb != null) rb.linearVelocity = Vector3.zero;
        }

        stamina = Mathf.Clamp(stamina, 0, maxStamina);
    }

    void RotateTowardsPlayer()
    {
        if (isCurrentlyAttacking) return;

        Vector3 targetPos = new Vector3(player.position.x, transform.position.y, player.position.z);
        transform.LookAt(targetPos);
    }

    void MoveTowardsPlayer()
    {
        Vector3 direction = (player.position - transform.position).normalized;
        direction.y = 0;

        if (rb != null)
        {
            Vector3 targetPosition = transform.position + direction * moveSpeed * Time.deltaTime;
            rb.MovePosition(targetPosition);
        }
        else
        {
            transform.position += direction * moveSpeed * Time.deltaTime;
        }
    }

    void PerformAttack()
    {
        stamina -= attackCost;
        nextAttackTime = Time.time + attackCooldown;
        anim.ResetTrigger("Attack");
        anim.ResetTrigger("CritAttack");

        bool isCrit = Random.value < 0.2f;

        if (isCrit)
        {
            anim.SetTrigger("CritAttack");
        }
        else
        {
            anim.SetTrigger("Attack");
        }

        StartCoroutine(DamageDelayCoroutine(isCrit));
    }

    private IEnumerator DamageDelayCoroutine(bool isCritical)
    {
        yield return new WaitForSeconds(damageDelay);

        if (isDead || player == null || playerStats == null) yield break;

        float currentDistance = Vector3.Distance(transform.position, player.position);

        if (currentDistance <= attackRange + 0.8f)
        {
            float damageToDeal = isCritical ? critDamage : normalDamage;
            Debug.Log($"[EnemyBrain] CODE-ATTACK! Hit Player for {damageToDeal} damage!");

            playerStats.TakeDamage(damageToDeal);
        }
        else
        {
            Debug.Log($"[EnemyBrain] CODE-ATTACK! Enemy swung but Player dodged (Distance: {currentDistance:F2}m)");
        }
    }

    public void Die()
    {
        isDead = true;
        if (anim != null) anim.SetTrigger("Death");
        if (GetComponent<Collider>() != null) GetComponent<Collider>().enabled = false;
        if (rb != null) rb.isKinematic = true;
    }
}