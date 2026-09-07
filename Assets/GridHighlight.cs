using UnityEngine;
using UnityEngine.InputSystem;

public class GridHighlight : MonoBehaviour
{
    public GridManager gridManager;
    public Camera mainCamera;

    public GridPlayer player;

    private Vector2Int currentGridPosition;


    private void Update()
    {

        UpdateHighlight();

        if (Mouse.current.leftButton.wasPressedThisFrame)
            SelectTile();
    }

    private void UpdateHighlight()
    {
        Vector2 mousePosition = Mouse.current.position.ReadValue();

        Ray ray = mainCamera.ScreenPointToRay(mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            currentGridPosition = gridManager.WorldToGrid(hit.point);

            Vector3 worldPosition = gridManager.GridToWorld(currentGridPosition.x, currentGridPosition.y);

            transform.position = new Vector3(worldPosition.x, 0.02f, worldPosition.z);
        }

    }

    private void SelectTile()
    {
        // Debug.Log("Selected tile: " + currentGritPosition);
        player.MoveToGridPosition(currentGridPosition);
    }

}
