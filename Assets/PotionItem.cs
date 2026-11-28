using UnityEngine;

public class PotionPickup : MonoBehaviour
{
    [Header("Pickup Settings")]
    [SerializeField] private int potionsToAdd = 1;
    [SerializeField] private ParticleSystem pickupEffect;

    private void OnTriggerEnter(Collider other)
    {
        PlayerStats playerStats = other.GetComponentInParent<PlayerStats>();

        if (playerStats != null)
        {
            playerStats.AddPotions(potionsToAdd);

            if (pickupEffect != null)
            {
                Instantiate(pickupEffect, transform.position, Quaternion.identity);
            }

            Destroy(gameObject);
        }
    }
}