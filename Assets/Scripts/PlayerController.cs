using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Movimento")]
    public float moveSpeed = 5f;

    [Header("Camera")]
    public float mouseSensitivity = 2f;
    public float verticalClamp = 60f;

    [Header("Referencias")]
    public Transform cameraContainer;

    [Header("Bastao")]
    [SerializeField] private Color withBatonColor = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private Color withoutBatonColor = Color.white;

    private float verticalRotation;
    private Renderer[] cachedRenderers;
    private bool hasBaton;
    private bool inputEnabled = true;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (cameraContainer == null && Camera.main != null)
        {
            cameraContainer = Camera.main.transform.parent != null ? Camera.main.transform.parent : Camera.main.transform;
        }

        ResetCameraLook();
        cachedRenderers = GetComponentsInChildren<Renderer>();
        UpdateVisualState();
    }

    void Update()
    {
        if (!inputEnabled)
        {
            return;
        }

        HandleCameraLook();
        HandleMovement();
    }

    private void HandleCameraLook()
    {
        if (cameraContainer == null)
        {
            return;
        }

        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        transform.Rotate(0f, mouseX, 0f);

        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;
        verticalRotation -= mouseY;
        verticalRotation = Mathf.Clamp(verticalRotation, -verticalClamp, verticalClamp);
        cameraContainer.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);
    }

    private void HandleMovement()
    {
        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");
        Vector3 direction = (transform.right * h + transform.forward * v).normalized;
        transform.position += direction * moveSpeed * Time.deltaTime;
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

    public void SetInputEnabled(bool value)
    {
        inputEnabled = value;

        if (value)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    public void ResetCameraLook()
    {
        verticalRotation = 0f;

        if (cameraContainer != null)
        {
            cameraContainer.localRotation = Quaternion.identity;
        }
    }

    private void UpdateVisualState()
    {
        if (cachedRenderers == null)
        {
            return;
        }

        Color targetColor = hasBaton ? withBatonColor : withoutBatonColor;

        foreach (Renderer currentRenderer in cachedRenderers)
        {
            currentRenderer.material.color = targetColor;
        }
    }
}
