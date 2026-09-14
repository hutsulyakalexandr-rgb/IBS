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
            Vector2Int GridPosition = gridManager.WorldToGrid(hit.point);
            Vector3 worldPosition = gridManager.GridToWorld(GridPosition.x, GridPosition.y);
            transform.position = new Vector3(worldPosition.x, 0.02f, worldPosition.z);

            // Checks whatever position is inside grid or not
            if (!gridManager.IsValidGridPosition(GridPosition.x, GridPosition.y)) // If position is outside grid
                SetHightlightColor(Color.red);
            else if (!gridManager.IsWalkable(GridPosition.x, GridPosition.y))       // If position is blocked
                SetHightlightColor(Color.red);
            else
                SetHightlightColor(Color.green);

            currentGridPosition = GridPosition;
        }
    }

    // What happens when you select the tile
    private void SelectTile()
    {
        // Debug.Log("Selected tile: " + currentGritPosition);
        if (player.IsMoving())
            return;
        if (!gridManager.IsValidGridPosition(currentGridPosition.x, currentGridPosition.y))
            return;
        if (!gridManager.IsWalkable(currentGridPosition.x, currentGridPosition.y))
            return;


        player.MoveToGridPosition(currentGridPosition);

    }

    private void SetHightlightColor(Color color)
    {
        Renderer renderer = GetComponent<Renderer>();
        renderer.material.color = color;
    }

}
