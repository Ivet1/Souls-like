using UnityEngine;

public class DragonExample : MonoBehaviour
{
    private Animator anim;
    private CharacterController controller;
    private string currentAnimationState = "";

    [Header("AI Settings")]
    public Transform player;
    public float chaseRange = 30f;
    public float attackRange = 12f;
    public float speed = 3f;
    public float baseRotationSpeed = 5f;

    [Header("Flight Settings")]
    public float flyHeight = 6f;
    private bool isFlying = false;
    private bool isTransitioning = false;
    private float flyTimer = 0f;
    private float transitionTimer = 0f;
    private float flyAttackTimer = 0f;

    [Header("Combat Settings")]
    public int dragonDamage = 15;
    public int landingDamage = 30;
    public float landingShockwaveRadius = 8f;
    public Collider airFireCollider;
    public ParticleSystem fireParticles;

    private float attackTimer = 0f;
    private bool isDead = false;
    private bool hasDealtLandingDamage = false;
    private bool isSpittingFire = false;

    void Start()
    {
        anim = GetComponent<Animator>();
        controller = GetComponent<CharacterController>();

        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
        }

        SetFireActive(false);
    }

    void Update()
    {
        if (isDead) return;

        AnimatorStateInfo currentState = anim.GetCurrentAnimatorStateInfo(0);
        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        float currentRotSpeed = (currentAnimationState == "Drakaris") ? baseRotationSpeed * 2.5f : baseRotationSpeed;
        RotateTowardsPlayer(currentRotSpeed);

        if (currentAnimationState == "Drakaris")
        {
            if (currentState.IsName("Drakaris") && currentState.normalizedTime > 0.15f && currentState.normalizedTime < 0.85f)
            {
                isSpittingFire = true;
                SetFireActive(true);
            }
            else if (currentState.IsName("Drakaris") && currentState.normalizedTime >= 0.85f)
            {
                isSpittingFire = false;
                SetFireActive(false);
                PlayAnimation("IdleSimple");
            }
        }

        if (isTransitioning)
        {
            controller.detectCollisions = true;
            transitionTimer += Time.deltaTime;

            float targetY = isFlying ? player.position.y + flyHeight : player.position.y;
            Vector3 currentPos = transform.position;

            float newY = Mathf.MoveTowards(currentPos.y, targetY, speed * 1.5f * Time.deltaTime);
            Vector3 moveDiff = new Vector3(0, newY - currentPos.y, 0);

            CollisionFlags flags = controller.Move(moveDiff);

            if (!isFlying)
            {
                if ((flags & CollisionFlags.Below) != 0 || (flags & CollisionFlags.Sides) != 0)
                {
                    if (!hasDealtLandingDamage) CheckLandingShockwave();
                    EndTransition();
                    return;
                }

                float currentDistFromGround = currentPos.y - player.position.y;
                if (currentDistFromGround <= 1.2f && !hasDealtLandingDamage) CheckLandingShockwave();

                if (currentDistFromGround <= 0.05f || transitionTimer > 3.0f)
                {
                    if (!hasDealtLandingDamage) CheckLandingShockwave();
                    EndTransition();
                }
            }
            else
            {
                if (Mathf.Abs(currentPos.y - targetY) < 0.2f || transitionTimer > 3.0f)
                {
                    EndTransition();
                }
            }
            return;
        }
        if (isFlying)
        {
            controller.detectCollisions = false;
            flyTimer += Time.deltaTime;

            float currentTargetHeight = isSpittingFire ? flyHeight - 1.5f : flyHeight;
            float targetY = player.position.y + currentTargetHeight;
            float currentY = transform.position.y;
            float yVelocity = (targetY - currentY) * 2f;

            Vector3 moveDirection = Vector3.zero;

            if (distanceToPlayer > attackRange + 2f)
            {
                moveDirection = transform.forward * speed;
                PlayAnimation("FlyingFWD");
                flyAttackTimer = 0f;
                isSpittingFire = false;
                SetFireActive(false);
            }
            else
            {
                PlayAnimation("FlyingAttack");
                flyAttackTimer += Time.deltaTime;

                if (flyAttackTimer < 3.5f)
                {
                    isSpittingFire = true;
                    SetFireActive(true);
                }
                else
                {
                    isSpittingFire = false;
                    SetFireActive(false);
                }
            }

            moveDirection.y = yVelocity;
            controller.Move(moveDirection * Time.deltaTime);

            if (flyTimer > 8f)
            {
                isFlying = false;
                isTransitioning = true;
                transitionTimer = 0f;
                flyTimer = 0f;
                flyAttackTimer = 0f;
                isSpittingFire = false;
                SetFireActive(false);
                PlayAnimation("Lands");
            }
            return;
        }
        controller.detectCollisions = true;
        Vector3 gravityMove = new Vector3(0, -9.81f, 0);
        controller.Move(gravityMove * Time.deltaTime);

        if (distanceToPlayer <= attackRange)
        {
            if (currentAnimationState == "Drakaris" || currentAnimationState == "Bite")
            {
                if (currentState.normalizedTime >= 0.95f)
                {
                    PlayAnimation("IdleSimple");
                }
                return;
            }

            PlayAnimation("IdleSimple");
            attackTimer += Time.deltaTime;

            if (attackTimer > 0.5f)
            {
                attackTimer = 0f;
                float decision = Random.value;

                if (decision < 0.2f) 
                {
                    isFlying = true;
                    isTransitioning = true;
                    transitionTimer = 0f;
                    PlayAnimation("TakeOff");
                }
                else if (decision < 0.6f) 
                {
                    PlayAnimation("Drakaris");
                }
                else 
                {
                    PlayAnimation("Bite");
                }
            }
        }
        else if (distanceToPlayer <= chaseRange)
        {
            if ((currentAnimationState == "Drakaris" || currentAnimationState == "Bite") && currentState.normalizedTime < 0.85f)
            {
                return;
            }

            Vector3 walkDirection = transform.forward * (speed * 1.3f);
            controller.Move(walkDirection * Time.deltaTime);
            isSpittingFire = false;
            SetFireActive(false);
            PlayAnimation("Walk");
            attackTimer = 0f;
        }
        else
        {
            if (currentAnimationState != "Drakaris" && currentAnimationState != "Bite")
            {
                isSpittingFire = false;
                SetFireActive(false);
                PlayAnimation("IdleSimple");
            }
            attackTimer = 0f;
        }
    }

    void EndTransition()
    {
        isTransitioning = false;
        transitionTimer = 0f;
        controller.detectCollisions = true;

        if (!isFlying)
        {
            PlayAnimation("IdleSimple");
            hasDealtLandingDamage = false;
            isSpittingFire = false;
            SetFireActive(false);
        }
    }

    void SetFireActive(bool active)
    {
        if (airFireCollider != null)
        {
            airFireCollider.enabled = active;
        }

        if (fireParticles != null)
        {
            if (active && !fireParticles.isPlaying)
            {
                fireParticles.Play();
            }
            else if (!active && fireParticles.isPlaying)
            {
                fireParticles.Stop();
            }
        }
    }

    void CheckLandingShockwave()
    {
        hasDealtLandingDamage = true;
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, landingShockwaveRadius);
        foreach (var hitCollider in hitColliders)
        {
            if (hitCollider.CompareTag("Player") || hitCollider.transform.root.CompareTag("Player"))
            {
                var playerStats = hitCollider.GetComponent<PlayerStats>();
                if (playerStats == null)
                {
                    playerStats = hitCollider.transform.root.GetComponentInChildren<PlayerStats>();
                }

                if (playerStats != null)
                {
                    playerStats.TakeDamage(landingDamage);
                    Debug.Log("Dragon dealt landing shockwave damage to player!");
                }
            }
        }
    }

    void RotateTowardsPlayer(float rotSpeed)
    {
        Vector3 direction = (player.position - transform.position).normalized;
        direction.y = 0;
        if (direction != Vector3.zero)
        {
            Quaternion lookRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * rotSpeed);
        }
    }

    void PlayAnimation(string stateName)
    {
        if (currentAnimationState == stateName) return;
        anim.CrossFadeInFixedTime(stateName, 0.2f);
        currentAnimationState = stateName;
    }

    public void TriggerDeath()
    {
        if (isDead) return;
        isDead = true;

        isSpittingFire = false;
        SetFireActive(false);

        if (controller != null)
        {
            controller.enabled = false;
        }

        PlayAnimation("Die");
    }

    public bool IsBitingRightNow()
    {
        if (anim == null) return false;
        return anim.GetCurrentAnimatorStateInfo(0).IsName("Bite");
    }

    public bool IsCurrentlyAttacking()
    {
        return isSpittingFire;
    }

    public bool IsFlyingEnemy()
    {
        return isFlying;
    }
}