using UnityEngine;
using UnityEngine.InputSystem;

public class playerMovement : MonoBehaviour
{
    [Header("Movement Speeds")]
    public float speed = 5f;
    public float sprintSpeed = 9f;
    public float rotationSpeed = 10f;
    public float blockMoveSpeedMultiplier = 0.5f;

    [Header("Roll Settings")]
    public float rollSpeed = 12f;
    public float rollDuration = 0.22f;
    [Tooltip("How many seconds after the roll ends the player remains invincible")]
    public float extraRollIFrames = 0.15f;

    [Header("Stamina Costs")]
    [SerializeField] private float rollStaminaCost = 25f;
    [SerializeField] private float lightAttackStaminaCost = 15f;
    [SerializeField] private float heavyAttackStaminaCost = 30f;
    [SerializeField] private float sprintStaminaCostPerSecond = 20f;

    private PlayerStats playerStats;

    [Header("Combat & Flags")]
    private bool isInvincible = false;
    public bool IsInvincible { get => isInvincible; set => isInvincible = value; }

    private bool isAttacking = false;
    public bool IsAttacking => isAttacking;

    private bool isBlocking = false;
    public bool IsBlocking => isBlocking;

    private Vector3 moveDirection;

    private bool isRolling = false;
    public bool IsRolling => isRolling;

    private float rollTimer;
    private float iFrameTimer;

    private bool isSprinting = false;
    public bool IsSprinting => isSprinting;

    private float attackCooldownTimer;
    private Rigidbody rb;

    [Header("Animation")]
    public Animator animator;

    private PlayerInput playerInput;

    private InputAction moveAction, sprintAction, rollAction, lightAttackAction, heavyAttackAction, blockAction, healAction;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        playerInput = GetComponent<PlayerInput>();
        playerStats = GetComponent<PlayerStats>();

        if (playerInput != null)
        {
            moveAction = playerInput.actions["Move"];
            sprintAction = playerInput.actions["Sprint"];
            rollAction = playerInput.actions["Roll"];
            lightAttackAction = playerInput.actions["LightAttack"];
            heavyAttackAction = playerInput.actions["HeavyAttack"];
            blockAction = playerInput.actions["Block"];
            healAction = playerInput.actions["Heal"];
        }
    }

    void Start()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.applyRootMotion = false;
            animator.updateMode = AnimatorUpdateMode.Fixed;
        }
    }

    void Update()
    {
        if (healAction != null && healAction.triggered && playerStats != null)
        {
            playerStats.UsePotion();
        }

        if (blockAction != null && !isRolling && !isAttacking)
        {
            isBlocking = blockAction.IsPressed();
            if (animator != null) animator.SetBool("IsBlocking", isBlocking);
        }
        else
        {
            isBlocking = false;
            if (animator != null) animator.SetBool("IsBlocking", false);
        }

        if (animator != null)
        {
            if (isAttacking || isBlocking) animator.SetLayerWeight(1, 1f);
            else
            {
                float currentLayerWeight = animator.GetLayerWeight(1);
                animator.SetLayerWeight(1, Mathf.MoveTowards(currentLayerWeight, 0f, Time.deltaTime * 10f));
            }
        }

        if (isAttacking)
        {
            attackCooldownTimer -= Time.deltaTime;
            if (attackCooldownTimer <= 0f)
            {
                isAttacking = false;
                if (animator != null) animator.SetBool("IsAttacking", false);
            }
        }

        Vector2 inputVector = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;

        if (!isRolling && !isAttacking && !isBlocking && playerStats != null)
        {
            if (heavyAttackAction != null && heavyAttackAction.triggered && playerStats.UseStamina(heavyAttackStaminaCost))
            {
                ExecuteRandomHeavyAttack();
                return;
            }

            if (lightAttackAction != null && lightAttackAction.triggered && playerStats.UseStamina(lightAttackStaminaCost))
            {
                ExecuteRandomLightAttack();
                return;
            }
        }

        bool rollPressed = rollAction != null && rollAction.triggered;
        if (rollPressed && !isRolling && !isAttacking && playerStats != null && playerStats.UseStamina(rollStaminaCost))
        {
            StartRoll();
            return;
        }

        if (isRolling) ExecuteRoll();

        if (!isRolling && iFrameTimer > 0f)
        {
            iFrameTimer -= Time.deltaTime;
            if (iFrameTimer <= 0f)
            {
                isInvincible = false;
            }
        }

        bool wantsToSprint = sprintAction != null && sprintAction.IsPressed() && !isBlocking;
        bool isMoving = inputVector.magnitude > 0.1f;

        if (wantsToSprint && isMoving && playerStats != null && playerStats.CurrentStamina > 0f && !isAttacking && !isRolling)
        {
            isSprinting = true;
            playerStats.ReduceSprintStamina(sprintStaminaCostPerSecond);
        }
        else
        {
            isSprinting = false;
        }

        CalculateMoveDirection(inputVector);

        if (animator != null && !isAttacking && !isRolling)
        {
            if (isMoving)
            {
                float targetSpeed = isSprinting ? 2f : 1f;
                if (isBlocking) targetSpeed *= blockMoveSpeedMultiplier;
                float currentAnimSpeed = animator.GetFloat("Speed");
                animator.SetFloat("Speed", Mathf.MoveTowards(currentAnimSpeed, targetSpeed, Time.deltaTime * 8f));
            }
            else
            {
                float currentAnimSpeed = animator.GetFloat("Speed");
                animator.SetFloat("Speed", Mathf.MoveTowards(currentAnimSpeed, 0f, Time.deltaTime * 8f));
            }
        }
    }

    void ExecuteRandomLightAttack()
    {
        isAttacking = true;
        isSprinting = false;
        attackCooldownTimer = 1.3f;
        moveDirection = Vector3.zero;
        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);

        if (animator != null)
        {
            animator.SetBool("IsAttacking", true);
            animator.SetFloat("AttackIndex", (float)Random.Range(0, 3));
            animator.SetTrigger("LightAttack");
        }
    }

    void ExecuteRandomHeavyAttack()
    {
        isAttacking = true;
        isSprinting = false;
        attackCooldownTimer = 1.8f;
        moveDirection = Vector3.zero;
        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);

        if (animator != null)
        {
            animator.SetBool("IsAttacking", true);
            animator.SetFloat("AttackIndex", (float)Random.Range(0, 3));
            animator.SetTrigger("HeavyAttack");
        }
    }

    void CalculateMoveDirection(Vector2 input)
    {
        if (isAttacking || isRolling) return;
        moveDirection = new Vector3(input.x, 0f, input.y);

        if (moveDirection.magnitude > 0.1f)
        {
            if (moveDirection.magnitude > 1f) moveDirection.Normalize();
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up);
            rb.MoveRotation(Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime));
        }
        else moveDirection = Vector3.zero;
    }

    void FixedUpdate()
    {
        if (isRolling)
        {
            rb.linearVelocity = new Vector3(moveDirection.x * rollSpeed, rb.linearVelocity.y, moveDirection.z * rollSpeed);
            return;
        }
        if (isAttacking)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            return;
        }

        float currentSpeed = isSprinting ? sprintSpeed : speed;
        if (isBlocking) currentSpeed *= blockMoveSpeedMultiplier;

        Vector3 targetVelocity = new Vector3(moveDirection.x * currentSpeed, rb.linearVelocity.y, moveDirection.z * currentSpeed);
        Vector3 velocityChange = targetVelocity - rb.linearVelocity;
        velocityChange.x = Mathf.Clamp(velocityChange.x, -10f, 10f);
        velocityChange.z = Mathf.Clamp(velocityChange.z, -10f, 10f);

        rb.AddForce(velocityChange, ForceMode.VelocityChange);
    }

    void StartRoll()
    {
        isRolling = true;
        rollTimer = rollDuration;
        isInvincible = true;
        iFrameTimer = 0f;

        if (moveDirection.magnitude > 0.1f) moveDirection.Normalize();
        else moveDirection = transform.forward;

        if (animator != null) animator.SetTrigger("Roll");
    }

    void ExecuteRoll()
    {
        rollTimer -= Time.deltaTime;
        if (moveDirection != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up);
            rb.MoveRotation(Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * 2f * Time.deltaTime));
        }

        if (rollTimer <= 0)
        {
            isRolling = false;
            iFrameTimer = extraRollIFrames;

            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            if (animator != null) animator.SetFloat("Speed", 0f);
        }
    }
}