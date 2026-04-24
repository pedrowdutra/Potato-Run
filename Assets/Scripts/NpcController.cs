using UnityEngine;

public class NpcController : MonoBehaviour
{
    [Header("Movimento")]
    [SerializeField] private float chaseSpeed = 4.5f;
    [SerializeField] private float fleeSpeed = 5.5f;
    [SerializeField] private float turnSpeed = 6f;
    [SerializeField] private float arenaRadius = 12f;

    [Header("Bastao")]
    [SerializeField] private Color withBatonColor = new Color(1f, 0.35f, 0.2f);
    [SerializeField] private Color withoutBatonColor = new Color(0.2f, 0.8f, 1f);

    private Transform playerTarget;
    private Renderer cachedRenderer;
    private Vector3 spawnPoint;
    private float lockedY;
    private float pauseUntilTime;
    private bool hasBaton;
    private bool movementEnabled = true;

    void Awake()
    {
        cachedRenderer = GetComponent<Renderer>();
        spawnPoint = transform.position;
        lockedY = transform.position.y;
        UpdateVisualState();
    }

    void Update()
    {
        if (!movementEnabled || playerTarget == null || Time.time < pauseUntilTime)
        {
            return;
        }

        Vector3 flatPlayerPosition = new Vector3(playerTarget.position.x, lockedY, playerTarget.position.z);
        Vector3 flatCurrentPosition = new Vector3(transform.position.x, lockedY, transform.position.z);

        Vector3 movementDirection = hasBaton
            ? flatPlayerPosition - flatCurrentPosition
            : flatCurrentPosition - flatPlayerPosition;

        if (movementDirection.sqrMagnitude < 0.01f)
        {
            movementDirection = transform.forward;
        }

        float speed = hasBaton ? chaseSpeed : fleeSpeed;
        Vector3 desiredPosition = flatCurrentPosition + movementDirection.normalized * speed * Time.deltaTime;
        if (!hasBaton && arenaRadius > 0f)
        {
            Vector3 offsetFromSpawn = desiredPosition - spawnPoint;
            offsetFromSpawn.y = 0f;

            if (offsetFromSpawn.sqrMagnitude > arenaRadius * arenaRadius)
            {
                Vector3 currentOffsetFromSpawn = flatCurrentPosition - spawnPoint;
                currentOffsetFromSpawn.y = 0f;

                if (currentOffsetFromSpawn.sqrMagnitude > 0.01f)
                {
                    Vector3 radialDirection = currentOffsetFromSpawn.normalized;
                    Vector3 tangentDirection = new Vector3(-radialDirection.z, 0f, radialDirection.x);

                    if (Vector3.Dot(tangentDirection, movementDirection) < 0f)
                    {
                        tangentDirection = -tangentDirection;
                    }

                    desiredPosition = flatCurrentPosition + tangentDirection * speed * Time.deltaTime;
                    Vector3 clampedOffset = desiredPosition - spawnPoint;
                    clampedOffset.y = 0f;

                    if (clampedOffset.sqrMagnitude > arenaRadius * arenaRadius)
                    {
                        desiredPosition = spawnPoint + clampedOffset.normalized * arenaRadius;
                    }
                }
                else
                {
                    desiredPosition = spawnPoint + offsetFromSpawn.normalized * arenaRadius;
                }

                desiredPosition.y = lockedY;
            }
        }

        transform.position = desiredPosition;

        Vector3 lookDirection = new Vector3(movementDirection.x, 0f, movementDirection.z);
        if (lookDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(lookDirection.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }
    }

    public void Configure(Transform playerTransform)
    {
        playerTarget = playerTransform;
    }

    public void SetHasBaton(bool value)
    {
        hasBaton = value;
        UpdateVisualState();
    }

    public bool HasBaton()
    {
        return hasBaton;
    }

    public void SetMovementEnabled(bool value)
    {
        movementEnabled = value;
    }

    public void PauseMovement(float duration)
    {
        pauseUntilTime = Mathf.Max(pauseUntilTime, Time.time + duration);
    }

    public void ResetTo(Vector3 position)
    {
        transform.position = position;
        spawnPoint = position;
        lockedY = position.y;
        pauseUntilTime = 0f;
    }

    private void UpdateVisualState()
    {
        if (cachedRenderer == null)
        {
            return;
        }

        cachedRenderer.material.color = hasBaton ? withBatonColor : withoutBatonColor;
    }
}
