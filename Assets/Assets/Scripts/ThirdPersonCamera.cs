using UnityEngine;
using UnityEngine.InputSystem;

public class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;
    public float distance = 4f;
    public float height = 1.5f;
    public float sensitivity = 0.12f;

    private float yaw;
    private float pitch = 15f;

    void Start()
    {
        yaw = transform.eulerAngles.y;
        Cursor.lockState = CursorLockMode.Locked;
    }

    void LateUpdate()
    {
        if (target == null) return;

        var mouse = Mouse.current;

        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
            Cursor.lockState = CursorLockMode.None;

        if (mouse != null &&
            mouse.leftButton.wasPressedThisFrame)
            Cursor.lockState = CursorLockMode.Locked;

        if (Cursor.lockState == CursorLockMode.Locked && mouse != null)
        {
            Vector2 delta = mouse.delta.ReadValue();

            yaw += delta.x * sensitivity;
            pitch -= delta.y * sensitivity;
            pitch = Mathf.Clamp(pitch, -30f, 70f);
        }

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 pivot = target.position + Vector3.up * height;

        Vector3 backwards = -(rotation * Vector3.forward);
        float cameraDistance = distance;
        RaycastHit[] hits = Physics.SphereCastAll(pivot, 0.18f, backwards, distance,
            ~0, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform.IsChildOf(target)) continue;
            cameraDistance = Mathf.Min(cameraDistance, Mathf.Max(0.3f, hit.distance - 0.12f));
        }
        transform.position = pivot + backwards * cameraDistance;
        transform.rotation = rotation;
    }
}