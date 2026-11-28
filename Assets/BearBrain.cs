using UnityEngine;
using System.Collections;

public class BearBrain : MonoBehaviour
{
    public Transform player;

    [Header("Movement & Vision")]
    public float moveSpeed = 4.0f;
    public float attackRange = 2.5f;
    public float detectionRange = 20.0f;

    [Header("Stamina & Attack Cooldown")]
    public float stamina = 120f;
    public float maxStamina = 120f;
    public float staminaRegen = 20f;
    public float runCostPerSecond = 6f;
    public float attackCost = 20f;
    public float attackCooldown = 1.8f;

    [Header("Behavior Settings")]
    [Tooltip("Chance for the bear to perform an ambient action when idle")]
    public float ambientActionChance = 0.15f;

    [Header("Animator State Names (Configure in Inspector)")]
    public string idleStateName = "Idle";
    public string combatIdleStateName = "Combat Idle";
    public string runStateName = "RunForward";
    public string hitStateName = "Hit Front";
    public string stunStateName = "Stunned Loop";
    public string eatStateName = "Eat";
    public string sleepStateName = "Sleep";
    public string sitStateName = "Sit";
    public string buffStateName = "Buff";
    public string deathStateName = "Death";

    private Animator anim;
    private Rigidbody rb;
    private bool isDead = false;
    private float nextAttackTime = 0f;

    private bool isResting = false;
    private float behaviorTimer = 0f;
    private bool hasBuffed = false;
    private bool isAttacking = false;

    private PlayerStats playerStats;
    private playerMovement playerMovementScript;

    private string[] attackStates = {
        "Attack1", "Attack2", "Attack3", "Attack5"
    };

    void Awake()
    {
        anim = GetComponent<Animator>();
        if (anim == null)
        {
            anim = GetComponentInChildren<Animator>();
        }

        rb = GetComponent<Rigidbody>();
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
        }

        if (player != null)
        {
            playerStats = player.GetComponent<PlayerStats>();
            playerMovementScript = player.GetComponent<playerMovement>();
        }
    }

    void Update()
    {
        if (isDead) return;
        if (anim == null) return;

        stamina = Mathf.Clamp(stamina, 0, maxStamina);

        if (isAttacking)
        {
            if (rb != null) rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);
            return;
        }

        if (stamina <= 0 && !isResting)
        {
            isResting = true;
            PlayAnimation(stunStateName);
        }
        else if (isResting && stamina >= maxStamina * 0.3f) 
        {
            isResting = false;
        }

        if (isResting)
        {
            stamina += staminaRegen * Time.deltaTime; 
            if (rb != null) rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);
            PlayAnimation(stunStateName);
            return;
        }

        bool isDoingImportantAction = IsPlayingImportantAnimation();

        if (player == null || Vector3.Distance(transform.position, player.position) > detectionRange)
        {
            hasBuffed = false;
            if (!isDoingImportantAction)
            {
                HandleAmbientBehavior();
            }
            return;
        }

        float distance = Vector3.Distance(transform.position, player.position);

        anim.SetBool(eatStateName, false);
        anim.SetBool(sleepStateName, false);
        anim.SetBool(sitStateName, false);

        if (!hasBuffed && distance <= detectionRange)
        {
            hasBuffed = true;
            PlayAnimation(buffStateName);
            if (rb != null) rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);
            return;
        }

        if (isDoingImportantAction)
        {
            if (rb != null) rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);
            return;
        }

        RotateTowardsPlayer();

        if (distance > attackRange)
        {
            MoveTowardsPlayer();
            stamina -= runCostPerSecond * Time.deltaTime;
        }
        else
        {
            if (rb != null)
            {
                rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);
            }

            PlayAnimation(combatIdleStateName);
            stamina += staminaRegen * Time.deltaTime;

            if (stamina >= attackCost && Time.time >= nextAttackTime)
            {
                StartCoroutine(PerformAttackRoutine());
            }
        }
    }
    bool IsPlayingImportantAnimation()
    {
        if (anim.IsInTransition(0)) return true; 

        AnimatorStateInfo stateInfo = anim.GetCurrentAnimatorStateInfo(0);

        if (stateInfo.IsName(buffStateName) && stateInfo.normalizedTime < 0.95f) return true;
        if (stateInfo.IsName(hitStateName) && stateInfo.normalizedTime < 0.95f) return true;

        return false;
    }

    IEnumerator PerformAttackRoutine()
    {
        isAttacking = true;
        stamina -= attackCost;
        nextAttackTime = Time.time + attackCooldown;

        int randomIndex = Random.Range(0, attackStates.Length);
        string chosenAttack = attackStates[randomIndex];

        PlayAnimation(chosenAttack);

        yield return new WaitForSeconds(0.5f);

        if (player != null && playerStats != null)
        {
            float currentDistance = Vector3.Distance(transform.position, player.position);
            Vector3 directionToPlayer = (player.position - transform.position).normalized;
            float angle = Vector3.Angle(transform.forward, directionToPlayer);

            if (currentDistance <= attackRange + 0.5f && angle < 60f)
            {
                if (playerMovementScript != null && playerMovementScript.IsInvincible)
                {
                    Debug.Log("[BearBrain] Player dodged with roll.");
                }
                else if (playerMovementScript != null && playerMovementScript.IsBlocking)
                {
                    Debug.Log("[BearBrain] Attack blocked by shield.");
                    playerStats.TakeDamage(3f);
                }
                else
                {
                    playerStats.TakeDamage(15f);
                }
            }
        }

        yield return new WaitForSeconds(0.7f);

        isAttacking = false;
    }

    void HandleAmbientBehavior()
    {
        if (rb != null)
        {
            rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);
        }

        stamina += staminaRegen * Time.deltaTime;

        if (anim.IsInTransition(0)) return;

        AnimatorStateInfo stateInfo = anim.GetCurrentAnimatorStateInfo(0);
        if (stateInfo.IsName(eatStateName) || stateInfo.IsName(sleepStateName) || stateInfo.IsName(sitStateName))
        {
            if (stateInfo.normalizedTime < 0.95f) return;
        }

        behaviorTimer += Time.deltaTime;
        if (behaviorTimer >= 8f)
        {
            behaviorTimer = 0f;

            if (Random.value < ambientActionChance)
            {
                float decision = Random.value;
                if (decision < 0.33f) PlayAnimation(eatStateName);
                else if (decision < 0.66f) PlayAnimation(sleepStateName);
                else PlayAnimation(sitStateName);
            }
            else
            {
                PlayAnimation(idleStateName);
            }
        }
        else
        {
            if (!stateInfo.IsName(eatStateName) && !stateInfo.IsName(sleepStateName) && !stateInfo.IsName(sitStateName))
            {
                PlayAnimation(idleStateName);
            }
        }
    }

    void RotateTowardsPlayer()
    {
        if (isDead || player == null) return;

        Vector3 targetPos = new Vector3(player.position.x, transform.position.y, player.position.z);

        if (Vector3.Distance(transform.position, targetPos) > 0.1f)
        {
            transform.LookAt(targetPos);
        }
    }

    void MoveTowardsPlayer()
    {
        if (player == null) return;

        Vector3 direction = (player.position - transform.position).normalized;
        direction.y = 0;

        PlayAnimation(runStateName);

        if (rb != null)
        {
            Vector3 targetPosition = transform.position + direction * moveSpeed * Time.deltaTime;
            targetPosition.y = transform.position.y;
            rb.MovePosition(targetPosition);
        }
        else
        {
            transform.position += direction * moveSpeed * Time.deltaTime;
        }
    }

    void PlayAnimation(string stateName)
    {
        if (anim == null || string.IsNullOrEmpty(stateName) || !anim.isActiveAndEnabled) return;
        if (anim.runtimeAnimatorController == null || anim.layerCount <= 0) return;

        if (!anim.HasState(0, Animator.StringToHash(stateName)))
        {
            Debug.LogWarning($"[BearBrain] Attempted to play missing animation state: '{stateName}'.");
            return;
        }

        AnimatorStateInfo stateInfo = anim.GetCurrentAnimatorStateInfo(0);
        if (!stateInfo.IsName(stateName) && !anim.IsInTransition(0))
        {
            anim.Play(stateName);
        }
    }

    public void TakeDamage()
    {
        if (isDead) return;
        Debug.Log("[BearBrain] Bear took damage.");
        PlayAnimation(hitStateName);
    }

    public void Die()
    {
        isDead = true;
        isAttacking = false;
        isResting = false;
        StopAllCoroutines();

        anim.SetBool(eatStateName, false);
        anim.SetBool(sleepStateName, false);
        anim.SetBool(sitStateName, false);

        PlayAnimation(deathStateName);

        if (GetComponent<Collider>() != null) GetComponent<Collider>().enabled = false;
        if (rb != null) rb.isKinematic = true;
    }
}