using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Moviemnto")]
    public float moveSpeed = 5f;

    [Header("Mouse")]
    public float mouseSensitivity = 2f;
    public float verticalClamp = 60f;

    [Header("Referencias")]
    public Transform cameraContainer;

    [Header("Tiro")]
    public GameObject bulletPrefab;
    public Transform muzzle;

    [Header("Bastao")]
    [SerializeField] private Color withBatonColor = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private Color withoutBatonColor = Color.white;

    private float verticalRotation;
    private Renderer[] cachedRenderers;
    private bool hasBaton;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        cachedRenderers = GetComponentsInChildren<Renderer>();
        UpdateVisualState();
    }

    void Update()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        transform.Rotate(0f, mouseX, 0f);

        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;
        verticalRotation -= mouseY;
        verticalRotation = Mathf.Clamp(verticalRotation, -verticalClamp, verticalClamp);
        cameraContainer.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);

        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");
        Vector3 direction = transform.right * h + transform.forward * v;
        transform.position += direction * moveSpeed * Time.deltaTime;

        if (bulletPrefab != null && muzzle != null && Input.GetButtonDown("Fire1"))
        {
            Instantiate(bulletPrefab, muzzle.position, muzzle.rotation);
        }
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
