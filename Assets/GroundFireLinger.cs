using UnityEngine;

public class GroundFireLinger : MonoBehaviour
{
    public float lifeTime = 3f;
    public int damagePerTick = 5;

    void Start()
    {
        Destroy(gameObject, lifeTime);

        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Player") || other.transform.root.CompareTag("Player"))
        {
            var stats = other.GetComponent<PlayerStats>();
            if (stats == null) stats = other.transform.root.GetComponentInChildren<PlayerStats>();

            if (stats != null)
            {
                int calculatedDamage = Mathf.RoundToInt(damagePerTick * Time.deltaTime * 2);

                if (calculatedDamage > 0)
                {
                    stats.TakeDamage(calculatedDamage);
                }
            }
        }
    }
}