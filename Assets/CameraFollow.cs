using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0, 5, -5);

    private CameraTargetLock targetLock;

    void Start()
    {
        targetLock = GetComponent<CameraTargetLock>();
    }

    void LateUpdate()
    {
        if (target != null)
        {
            transform.position = target.position + offset;
            bool isLockedOnEnemy = targetLock != null && targetLock.IsLockedOnTarget();
            if (!isLockedOnEnemy)
            {
                if (transform.childCount > 0)
                {
                    transform.GetChild(0).LookAt(target);
                }
            }
        }
    }
}