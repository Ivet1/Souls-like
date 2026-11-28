using UnityEngine;

public class DragonDamageDealer : MonoBehaviour
{
    private DragonExample dragonScript;

    void Start()
    {
        dragonScript = transform.root.GetComponentInChildren<DragonExample>();

        if (dragonScript == null)
        {
            Debug.LogError("DragonDamageDealer could not find DragonExample component on root parent!");
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (dragonScript == null) return;

        if (!dragonScript.IsBitingRightNow()) return;

        if (other.CompareTag("Player"))
        {
            Vector3 directionToPlayer = (other.transform.position - dragonScript.transform.position).normalized;
            float angle = Vector3.Angle(dragonScript.transform.forward, directionToPlayer);

            if (angle < 50f)
            {
                ExecuteDamage(other);
            }
        }
    }

    void ExecuteDamage(Collider playerCollider)
    {
        var playerStats = playerCollider.GetComponent<PlayerStats>();
        if (playerStats == null)
        {
            playerStats = playerCollider.transform.root.GetComponentInChildren<PlayerStats>();
        }

        if (playerStats != null)
        {
            playerStats.TakeDamage(dragonScript.dragonDamage);
            Debug.Log($"[fair hit] the dragon hit u physically {gameObject.name} (angle is correct)!");
        }
    }
}