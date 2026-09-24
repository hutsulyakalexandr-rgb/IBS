using UnityEngine;
using UnityEngine.InputSystem;

public class CameraMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    private const float ZoomSpeed = 3f;
    [SerializeField] private float minZoom = 2f;
    [SerializeField] private float maxZoom = 20f;

    private Camera cameraComponent;
    private InputAction zoomAction;

    private void Awake()
    {
        cameraComponent = GetComponent<Camera>();
        zoomAction = new InputAction("Zoom", InputActionType.Value, "<Mouse>/scroll/y");
        zoomAction.performed += OnZoom;
    }

    private void OnEnable()
    {
        zoomAction?.Enable();
    }

    private void OnDisable()
    {
        zoomAction?.Disable();
    }

    private void OnDestroy()
    {
        if (zoomAction != null)
        {
            zoomAction.performed -= OnZoom;
            zoomAction.Dispose();
        }
    }

    private void OnZoom(InputAction.CallbackContext context)
    {
        if (cameraComponent == null || !cameraComponent.orthographic)
            return;

        float scroll = context.ReadValue<float>();
        cameraComponent.orthographicSize = Mathf.Clamp(
            cameraComponent.orthographicSize - Mathf.Sign(scroll) * ZoomSpeed,
            minZoom,
            maxZoom);
    }

    void Update()
    {
        float moveHorizontal = 0f;
        float moveVertical = 0f;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
                moveHorizontal -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
                moveHorizontal += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
                moveVertical -= 1f;
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
                moveVertical += 1f;
        }

        // Use the camera's screen-space right direction so horizontal movement stays horizontal.
        Vector3 movement = transform.right * moveHorizontal + Vector3.up * moveVertical;

        // Move the camera position over time
        transform.Translate(movement * moveSpeed * Time.deltaTime, Space.World);

    }
}