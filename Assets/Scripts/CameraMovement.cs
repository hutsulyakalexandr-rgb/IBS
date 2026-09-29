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
    private Camera cam;
    void Start()
    {
        cam = GetComponent<Camera>();
    }
    void Update()
    {
        Vector3 right = transform.right;
        Vector3 up = transform.up;

        right.y = 0f;
        up.y = 0f;
        right.Normalize();
        up.Normalize();

        // Handle Camera Movement (Keyboard Input)
        float moveX = Input.GetAxisRaw("Horizontal"); //A/D or Left/Right
        float moveZ = Input.GetAxisRaw("Vertical"); // W/S or Up/Down
        if (moveX != 0f || moveZ != 0f)
        {
            Vector3 moveDir = (right * moveX + up * moveZ).normalized;
            transform.Translate(moveDir * moveSpeed * Time.deltaTime, Space.World);
        }
        // 2. Handle Camera Zoom (Scroll Input)
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Keyboard.current != null)
        {
            if (Keyboard.current.commaKey.wasPressedThisFrame)
                scroll += 0.1f;
            if (Keyboard.current.periodKey.wasPressedThisFrame)
                scroll -= 0.1f;
        }

        if (scroll != 0f)
        {
            // For 3D Perspective (FOV) or 2D Orthographic (Size)
            if (cam.orthographic)
                cam.orthographicSize =Mathf.Clamp(cam.orthographicSize - (scroll *zoomSpeed), minZoom, maxZoom);
            else
                cam.fieldOfView = Mathf.Clamp(cam.fieldOfView - (scroll *zoomSpeed), minZoom, maxZoom);
        }
    }
}