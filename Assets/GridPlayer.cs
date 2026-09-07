using UnityEngine;

public class GridPlayer : MonoBehaviour
{
    public GridManager gridManager;

    public int gridX = 0;
    public int gridY = 0;


    private void Start()
    {
        UpdateWorldPosition();
    }

    public void MoveToGridPosition(Vector2Int position)
    {
        gridX = position.x;
        gridY = position.y;

        UpdateWorldPosition();
    }

    public void UpdateWorldPosition()
    {
        Vector3 worldPosition = gridManager.GridToWorld(gridX, gridY);

        transform.position = new Vector3(worldPosition.x, transform.position.y, worldPosition.z);
    }
}
