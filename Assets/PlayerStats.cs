using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class PlayerStats : MonoBehaviour
{
    [Header("Health Settings")]
    public float maxHealth = 150f;
    private float currentHealth;
    public Slider healthSlider;

    [Header("Mana Settings (For Future Use)")]
    public float maxMana = 100f;
    private float currentMana;
    public Slider manaSlider;

    [Header("Stamina Settings")]
    public float maxStamina = 100f;
    private float currentStamina;
    public float staminaRegenRate = 25f;
    public float regenDelay = 1f;
    public Slider staminaSlider;

    private float regenCooldownTimer;

    [Header("Hit I-Frames & Visuals")]
    public float postHitInvincibilityDuration = 0.5f;
    private bool isPostHitInvincible = false;
    public Renderer playerRenderer;
    public float flashDuration = 0.15f;
    private Color originalColor = Color.white;
    private string colorPropertyName = "_Color";

    [Header("Potion & Inventory Settings")]
    public int potionCount = 2;
    public float potionHealAmount = 30f;
    public TMPro.TMP_Text potionTextUI;
    public ParticleSystem healParticleEffect;

    [Header("UI References")]
    public GameOverManager gameOverManager;

    private playerMovement movementScript;
    private bool isDead = false;

    public float CurrentStamina => currentStamina;
    public float CurrentMana => currentMana;

    void Start()
    {
        currentHealth = maxHealth;
        currentStamina = maxStamina;
        currentMana = maxMana;

        movementScript = GetComponent<playerMovement>();

        if (playerRenderer == null) playerRenderer = GetComponentInChildren<SkinnedMeshRenderer>();
        if (playerRenderer == null) playerRenderer = GetComponentInChildren<MeshRenderer>();

        if (playerRenderer != null)
        {
            if (playerRenderer.material.HasProperty("_BaseColor")) colorPropertyName = "_BaseColor";
            else if (playerRenderer.material.HasProperty("_Color")) colorPropertyName = "_Color";
            originalColor = playerRenderer.material.GetColor(colorPropertyName);
        }

        if (healthSlider != null) { healthSlider.maxValue = maxHealth; healthSlider.value = currentHealth; }
        if (staminaSlider != null) { staminaSlider.maxValue = maxStamina; staminaSlider.value = currentStamina; }
        if (manaSlider != null) { manaSlider.maxValue = maxMana; manaSlider.value = currentMana; }

        UpdatePotionUI();
    }

    void Update()
    {
        if (isDead) return;

        if (regenCooldownTimer > 0f)
        {
            regenCooldownTimer -= Time.deltaTime;
        }
        if (movementScript != null && !movementScript.IsRolling && !movementScript.IsSprinting && !movementScript.IsAttacking && regenCooldownTimer <= 0f)
        {
            float finalRegenRate = movementScript.IsBlocking ? (staminaRegenRate * 0.4f) : staminaRegenRate;
            currentStamina = Mathf.MoveTowards(currentStamina, maxStamina, finalRegenRate * Time.deltaTime);
            UpdateStaminaUI();
        }
    }

    public void TakeDamage(float damageAmount)
    {
        if (isDead) return;

        if (movementScript != null && movementScript.IsInvincible) return;

        if (healParticleEffect != null)
        {
            healParticleEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            healParticleEffect.Clear();
        }

        currentHealth -= damageAmount;
        if (currentHealth < 0) currentHealth = 0;

        if (healthSlider != null) healthSlider.value = currentHealth;
        if (playerRenderer != null) StartCoroutine(FlashRedEffect());

        if (currentHealth > 0) StartCoroutine(TriggerPostHitIFrames());
        else Die();
    }

    public void UsePotion()
    {
        Debug.Log("UsePotion called. Health: " + currentHealth + "/" + maxHealth + ", Potions: " + potionCount);

        if (isDead || potionCount <= 0 || currentHealth >= maxHealth)
        {
            Debug.Log("UsePotion blocked by conditions.");
            return;
        }

        potionCount--;
        currentHealth += potionHealAmount;

        if (currentHealth > maxHealth) currentHealth = maxHealth;

        if (healthSlider != null) healthSlider.value = currentHealth;
        UpdatePotionUI();

        if (healParticleEffect != null)
        {
            healParticleEffect.Play();
        }
    }

    public void AddPotions(int amount)
    {
        potionCount += amount;
        UpdatePotionUI();
    }

    void UpdatePotionUI()
    {
        if (potionTextUI != null)
        {
            potionTextUI.text = "x" + potionCount;
        }
    }

    public bool UseStamina(float amount)
    {
        if (currentStamina >= amount)
        {
            currentStamina -= amount;
            if (currentStamina < 0f) currentStamina = 0f;

            regenCooldownTimer = regenDelay;
            UpdateStaminaUI();
            return true;
        }
        return false;
    }

    public bool UseMana(float amount)
    {
        if (currentMana >= amount)
        {
            currentMana -= amount;
            if (currentMana < 0f) currentMana = 0f;
            UpdateManaUI();
            return true;
        }
        return false;
    }

    public void ReduceSprintStamina(float amount)
    {
        currentStamina -= amount * Time.deltaTime;
        if (currentStamina < 0f) currentStamina = 0f;
        regenCooldownTimer = regenDelay;
        UpdateStaminaUI();
    }

    void UpdateStaminaUI()
    {
        if (staminaSlider != null) staminaSlider.value = currentStamina;
    }

    void UpdateManaUI()
    {
        if (manaSlider != null) manaSlider.value = currentMana;
    }

    private IEnumerator FlashRedEffect()
    {
        playerRenderer.material.SetColor(colorPropertyName, Color.red);
        yield return new WaitForSeconds(flashDuration);
        playerRenderer.material.SetColor(colorPropertyName, originalColor);
    }

    private IEnumerator TriggerPostHitIFrames()
    {
        isPostHitInvincible = true;
        if (movementScript != null) movementScript.IsInvincible = true;

        yield return new WaitForSeconds(postHitInvincibilityDuration);

        isPostHitInvincible = false;
        if (movementScript != null && !movementScript.IsRolling)
        {
            movementScript.IsInvincible = false;
        }
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        if (healParticleEffect != null)
        {
            healParticleEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            healParticleEffect.Clear();
        }

        Animator anim = GetComponentInChildren<Animator>();
        if (anim != null)
        {
            if (HasParameter(anim, "Speed")) anim.SetFloat("Speed", 0f);
            anim.CrossFadeInFixedTime("Die", 0.1f);
        }

        if (movementScript != null)
        {
            movementScript.enabled = false;
        }

        CharacterController cc = GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        if (gameOverManager != null)
        {
            Invoke("TriggerGameOverUI", 1.5f);
        }
    }

    private void TriggerGameOverUI()
    {
        gameOverManager.ShowGameOverScreen();
    }

    private bool HasParameter(Animator animator, string paramName)
    {
        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            if (param.name == paramName) return true;
        }
        return false;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.name.Contains("Trap")) TakeDamage(20f);
    }
}