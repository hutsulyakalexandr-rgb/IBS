using UnityEngine.InputSystem;
using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 10f;
    [Header("Zoom")]
    public float zoomSpeed = 20f;
    public float minZoom = 5f;
    public float maxZoom = 45f;
    [Header("Rotation")]
    public GridManager gridManager;
    public float rotationAngle = 90f;
    private Camera cam;
    void Start()
    {
        cam = GetComponent<Camera>();
        if (gridManager == null)
            gridManager = FindObjectOfType<GridManager>();

        if (GetComponent<CursorObstacleXRay>() == null)
            gameObject.AddComponent<CursorObstacleXRay>();
    }
    void Update()
    {
        Vector3 right = transform.right;
        Vector3 up = transform.up;

        right.y = 0f;
        up.y = 0f;
        right.Normalize();
        up.Normalize();

        // Handle Camera Movement
        float moveX = 0f;
        float moveZ = 0f;

        if (Keyboard.current != null)
        {
            // Rotations
            if (Keyboard.current.qKey.wasPressedThisFrame)
                RotateCamera(-rotationAngle);
            if (Keyboard.current.eKey.wasPressedThisFrame)
                RotateCamera(rotationAngle);

            // Transformations
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
                moveX -= 1f; // If "A" key is pressend, or "<-" key it transforms/moves to the left
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
                moveX += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
                moveZ -= 1f;
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
                moveZ += 1f;

            if (moveX != 0f || moveZ != 0f)
            {
                Vector3 moveDir = (right * moveX + up * moveZ).normalized;
                transform.Translate(moveDir * moveSpeed * Time.deltaTime, Space.World);
            }

            // Zoom system
            float scroll = 0f;

            if (Mouse.current != null)    // Wheel
                scroll = Mouse.current.scroll.ReadValue().y / 60f; // <- Lower number for zoom speed; increase for slowness.
            if (Keyboard.current != null) // Keyboard
            {
                if (Keyboard.current.commaKey.wasPressedThisFrame)
                    scroll += 0.1f;
                if (Keyboard.current.periodKey.wasPressedThisFrame)
                    scroll -= 0.1f;
            }

            // For 3D Perspective (FOV) or 2D Orthographic (Size)
            if (scroll != 0f)
            {
                if (cam.orthographic)
                    cam.orthographicSize = Mathf.Clamp(cam.orthographicSize - scroll * zoomSpeed, minZoom, maxZoom);
                else
                    cam.fieldOfView = Mathf.Clamp(cam.fieldOfView - scroll * zoomSpeed, minZoom, maxZoom);
            }
        }
    }
    private void RotateCamera(float angle)
    {
        if (gridManager == null)
            gridManager = FindObjectOfType<GridManager>();
        if (gridManager == null)
        {
            Debug.LogWarning("Camera rotation requires an active GridManager.", this);
            return;
        }

        // Find the center of the grid
        Vector3 center = gridManager.transform.position + new Vector3(gridManager.width * gridManager.cellsize / 2f, 0f, gridManager.height * gridManager.cellsize / 2f);

        // Rotate the camera around the center of the map
        transform.RotateAround(center, Vector3.up, angle);
    }

    public void RotateRight()
    {
        RotateCamera(rotationAngle);
    }

    public void RotateLeft()
    {
        RotateCamera(-rotationAngle);
    }
}
