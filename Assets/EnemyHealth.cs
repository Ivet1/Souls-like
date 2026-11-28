using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [Header("Health Settings")]
    public float maxHealth = 100f;
    private float currentHealth;

    private EnemyBrain brain;
    private BearBrain bearBrain;
    private DragonExample dragonBrain;
    private HitFlasher flasher;
    private bool isDead = false;

    void Start()
    {
        currentHealth = maxHealth;
        brain = GetComponent<EnemyBrain>();
        bearBrain = GetComponent<BearBrain>();
        dragonBrain = GetComponent<DragonExample>(); 
        flasher = GetComponent<HitFlasher>();

        if (flasher == null)
        {
            Debug.LogWarning($" [EnemyHealth] HitFlasher component is MISSING on {gameObject.name}! Red flash won't work.");
        }
    }

    public void TakeDamage(float damageAmount)
    {
        if (isDead) return;

        currentHealth -= damageAmount;
        Debug.Log($" [EnemyHealth] {gameObject.name} took {damageAmount} damage! Current health: {currentHealth}/{maxHealth}");

        if (flasher != null)
        {
            flasher.Flash();
        }
        else
        {
            Debug.LogWarning($" [EnemyHealth] Cannot flash! HitFlasher reference is null on {gameObject.name}.");
        }

        if (bearBrain != null)
        {
            bearBrain.TakeDamage();
        }

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    void Die()
    {
        isDead = true;
        Debug.Log($" [EnemyHealth] {gameObject.name} is DEAD!");

        if (bearBrain != null)
        {
            bearBrain.Die();
        }
        else if (dragonBrain != null) 
        {
            dragonBrain.TriggerDeath(); 
        }
        else if (brain != null)
        {
            brain.Die();
        }
        else
        {
            Destroy(gameObject, 2f);
        }
    }
}