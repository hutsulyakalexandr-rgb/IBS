using UnityEngine;
using UnityEngine.InputSystem;

public class CameraMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float zoomSpeed = 20f;
    [SerializeField] private float minZoom = 2f;
    [SerializeField] private float maxZoom = 20f;

    [SerializeField] private Camera cameraComponent;
    [SerializeField] private PlayerInput playerInput;

    private InputAction moveAction;
    private InputAction zoomAction;

    private void Awake()
    {
        moveAction = playerInput?.actions.FindAction("Player/Move");
        zoomAction = playerInput?.actions.FindAction("UI/ScrollWheel");
    }

    private void OnEnable()
    {
        moveAction?.Enable();
        if (zoomAction != null)
        {
            zoomAction.performed += OnZoom;
            zoomAction.Enable();
        }
    }

    private void OnDisable()
    {
        if (zoomAction != null)
        {
            zoomAction.performed -= OnZoom;
            zoomAction.Disable();
        }
    }

    private void OnZoom(InputAction.CallbackContext context)
    {
        float scroll = context.ReadValue<Vector2>().y;
        if (Mathf.Abs(scroll) < 0.01f)
            return;

        if (cameraComponent == null || !cameraComponent.orthographic)
            return;

        cameraComponent.orthographicSize = Mathf.Clamp(
            cameraComponent.orthographicSize - Mathf.Sign(scroll) * zoomSpeed,
            minZoom,
            maxZoom);
    }

    void Update()
    {
        Vector2 input = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;

        // Use the camera's screen-space right direction so horizontal movement stays horizontal.
        Vector3 movement = transform.right * input.x + Vector3.up * input.y;

        // Move the camera position over time
        transform.Translate(movement * moveSpeed * Time.deltaTime, Space.World);

    }
}