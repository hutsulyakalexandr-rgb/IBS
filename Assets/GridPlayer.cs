using UnityEngine;
using System.Collections.Generic;

public class GridPlayer : MonoBehaviour
{
    public GridManager gridManager;

    public int gridX = 0;
    public int gridY = 0;

    public float moveSpeed = 5f;

    private Vector2Int targetGridPosition;
    private Vector3 targetWorldPosition;
    private List<Vector2Int> path;

    private bool isMoving = false;


    private void Start()
    {
        targetGridPosition = new Vector2Int(gridX, gridY);

        targetWorldPosition = transform.position;
        UpdateWorldPosition();

        // Testing block
        List<Vector2Int> neighbors = gridManager.GetNeighbors(gridX, gridY);
        
        foreach (Vector2Int neighbor in neighbors)
            Debug.Log("Neighbors: " + neighbor);
    }

    private void Update()
    {
        if (isMoving)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetWorldPosition, moveSpeed * Time.deltaTime);

            if (transform.position == targetWorldPosition)
            {
                gridX = targetGridPosition.x;
                gridY = targetGridPosition.y;

                isMoving = false;

                MoveAlongPath();
            }
        }
    }

    public void MoveToGridPosition(Vector2Int position)
    {
        path = new List<Vector2Int>();

        // path.Add(position);
        path.Add(new Vector2Int(gridX + 1, gridY));
        path.Add(new Vector2Int(gridX + 2, gridY));
        path.Add(new Vector2Int(gridX + 2, gridY + 1));
        path.Add(new Vector2Int(gridX + 2, gridY + 1));

        MoveAlongPath();
    }

    private void MoveAlongPath()
    {
        // If path is/become empty
        if (path == null || path.Count == 0)
            return;

        targetGridPosition = path[0];

        targetWorldPosition = gridManager.GridToWorld(targetGridPosition.x, targetGridPosition.y);

        // Keeps the player current height
        targetWorldPosition.y = transform.position.y;

        isMoving = true;

        path.RemoveAt(0);
    }

    public bool IsMoving()
    {
        return isMoving;
    }

    public void UpdateWorldPosition()
    {
        Vector3 worldPosition = gridManager.GridToWorld(gridX, gridY);

        transform.position = new Vector3(worldPosition.x, transform.position.y, worldPosition.z);
    }
}
