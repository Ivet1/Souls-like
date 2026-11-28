using UnityEngine;

public class DragonFire : MonoBehaviour
{
    private DragonExample dragonScript;

    [Header("Fire remains")]
    public GameObject groundFirePrefab;
    private float spawnTimer = 0f;
    [Tooltip("How fast to spawn ground fire. Lower values = way more fires!")]
    public float spawnRate = 0.04f;

    void Start()
    {
        dragonScript = transform.root.GetComponentInChildren<DragonExample>();

        var myCollider = GetComponent<Collider>();
        if (myCollider != null)
        {
            myCollider.isTrigger = true;
        }
        else
        {
            Debug.LogError($"[DragonFire] MISSING COLLIDER on {gameObject.name}! Please add a BoxCollider or CapsuleCollider to this object and check 'Is Trigger'.");
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (dragonScript == null || !dragonScript.IsCurrentlyAttacking()) return;

        if (other.CompareTag("Player") || other.transform.root.CompareTag("Player"))
        {
            PlayerStats playerStats = other.GetComponent<PlayerStats>();
            if (playerStats == null)
                playerStats = other.transform.root.GetComponentInChildren<PlayerStats>();

            if (playerStats != null)
            {
                playerStats.TakeDamage(dragonScript.dragonDamage);
                Debug.Log($"[DragonFire] Dealing fire breath damage: {dragonScript.dragonDamage} to player!");
            }
        }

        if (other.CompareTag("Ground") || other.name.ToLower().Contains("floor") || other.gameObject.layer == 0)
        {
            spawnTimer += Time.deltaTime;
            if (spawnTimer >= spawnRate)
            {
                spawnTimer = 0f;

                float randomX = Random.Range(-2.5f, 2.5f);
                float randomZ = Random.Range(-2.5f, 2.5f);

                Vector3 spawnPos = new Vector3(
                    transform.position.x + randomX,
                    other.bounds.max.y + 0.05f,
                    transform.position.z + randomZ
                );

                if (groundFirePrefab != null)
                {
                    Instantiate(groundFirePrefab, spawnPos, Quaternion.identity);
                }
            }
        }
    }
}