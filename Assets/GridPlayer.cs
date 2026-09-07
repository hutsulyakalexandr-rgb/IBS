using UnityEngine;

public class GridPlayer : MonoBehaviour
{
    public GridManager gridManager;

    public int gridX = 0;
    public int gridY = 0;

    public float moveSpeed = 5f;

    private Vector3 targetWorldPosition;
    private bool isMoving = false;


    private void Start()
    {
        targetWorldPosition = transform.position;
        UpdateWorldPosition();
    }

    private void Update()
    {
        if (isMoving)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetWorldPosition, moveSpeed * Time.deltaTime);

            if (transform.position == targetWorldPosition)
                isMoving = false;
        }
    }

    public void MoveToGridPosition(Vector2Int position)
    {
        gridX = position.x;
        gridY = position.y;

        targetWorldPosition = gridManager.GridToWorld(gridX, gridY);

        // Heeps the player current height
        targetWorldPosition.y = transform.position.y;

        isMoving = true;
    }

    public void UpdateWorldPosition()
    {
        Vector3 worldPosition = gridManager.GridToWorld(gridX, gridY);

        transform.position = new Vector3(worldPosition.x, transform.position.y, worldPosition.z);
    }
}
