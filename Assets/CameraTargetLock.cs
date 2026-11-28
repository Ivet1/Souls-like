using UnityEngine;
using UnityEngine.InputSystem; 

public class CameraTargetLock : MonoBehaviour
{
    [Header("Settings for locking the camera")]
    public string enemyTag = "Enemy";
    public float lockRadius = 30f;

    [Header("Input System Settings")]
    public InputActionAsset inputActions;
    private InputAction lockAction;

    [Header("Smoothness")]
    public float lockSpeed = 5f;

    private Transform currentTarget;
    private bool isLocked = false;

    void Awake()
    {
        if (inputActions != null)
        {
            lockAction = inputActions.FindActionMap("Player")?.FindAction("LockOn");
        }
    }

    void OnEnable()
    {
        if (lockAction != null)
        {
            lockAction.Enable();
            lockAction.performed += OnLockPressed;
        }
    }

    void OnDisable()
    {
        if (lockAction != null)
        {
            lockAction.performed -= OnLockPressed;
            lockAction.Disable();
        }
    }

    private void OnLockPressed(InputAction.CallbackContext context)
    {
        if (isLocked)
        {
            UnlockTarget();
        }
        else
        {
            TryLockTarget();
        }
    }

    void Update()
    {
        if (isLocked && currentTarget != null)
        {
            if (transform.childCount == 0) return;
            Transform mainCameraTransform = transform.GetChild(0);

            if (Vector3.Distance(mainCameraTransform.position, currentTarget.position) > lockRadius)
            {
                UnlockTarget();
                return;
            }

            Vector3 direction = currentTarget.position - mainCameraTransform.position;
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            mainCameraTransform.rotation = Quaternion.Slerp(mainCameraTransform.rotation, targetRotation, lockSpeed * Time.deltaTime);
        }
    }

    void TryLockTarget()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag(enemyTag);
        float closestDistance = Mathf.Infinity;
        Transform closestEnemy = null;

        foreach (GameObject enemy in enemies)
        {
            float distance = Vector3.Distance(transform.position, enemy.transform.position);
            if (distance < closestDistance && distance <= lockRadius)
            {
                closestDistance = distance;
                closestEnemy = enemy.transform;
            }
        }

        if (closestEnemy != null)
        {
            currentTarget = closestEnemy;
            isLocked = true;
            Debug.Log($" Camera is locked on: {currentTarget.name}");
        }
    }

    public void UnlockTarget()
    {
        isLocked = false;
        currentTarget = null;
        Debug.Log(" Camera is unlocked.");
    }

    public bool IsLockedOnTarget()
    {
        return isLocked && currentTarget != null;
    }
}