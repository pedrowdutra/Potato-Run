//using System.Numerics;
using Mono.Cecil;
using UnityEngine;
//using UnityEngine.UIElements;

public class PlayerController : MonoBehaviour
{
    [Header("Moviemnto")]
    public float moveSpeed = 5f;

    [Header("Mouse")]
    public float mouseSensitivity = 2f;
    public float verticalClamp = 60f; // visão do player

    [Header("Referências")]
    public Transform cameraContainer;

    [Header("Tiro")]
    public GameObject bulletPrefab;
    public Transform muzzle;

    private float verticalRotation = 0f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked; 
    }

    // Update is called once per frame
    void Update()
    {
        // --- Rotação horizontal do player (eixo y) ---
        float mouseX = Input.GetAxis("Mouse X"); // movimento do mouse
        transform.Rotate(0f, mouseX, 0f);

        // --- Rotação vertical da Camera (eixo X local) ---
        float mousey = Input.GetAxis("Mouse Y");
        verticalRotation -= mousey;
        verticalRotation = Mathf.Clamp(verticalRotation, -verticalClamp, verticalClamp);
        cameraContainer.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);


        // --- Moviemnto WASD / Setas --- 
        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");
        Vector3 direction = transform.right * h + transform.forward * v;
        transform.position += direction * moveSpeed * Time.deltaTime;

        // --- Tiro ---
        if (Input.GetButtonDown("Fire1"))
        {
            Instantiate(bulletPrefab, muzzle.position, muzzle.rotation);
        }
    }
}
