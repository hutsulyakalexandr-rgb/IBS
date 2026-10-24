using UnityEngine;
using System.Collections.Generic;

public class GridPlayer : MonoBehaviour
{
    public GridManager gridManager;

    public int gridX = 0;
    public int gridY = 0;

    public float moveSpeed = 5;
    private int movementPoints;
    public int movementPointsPerTurn = 5;

    public int MovementPoints => movementPoints;

    private int actionPoints;
    public int actionPointsPerTurn = 1;

    public int ActionPoints => 1;

    private Vector2Int targetGridPosition;
    private Vector3 targetWorldPosition;
    private List<Vector2Int> path;
    private Pathfinder pathfinder;

    private bool isMoving = false;

    public PathVisualizer pathVisualizer;


    private void Start()
    {
        pathfinder = new Pathfinder(gridManager);

        movementPoints = movementPointsPerTurn;

        targetGridPosition = new Vector2Int(gridX, gridY);

        targetWorldPosition = transform.position;
        UpdateWorldPosition();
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

                movementPoints--;

                isMoving = false;

                MoveAlongPath();
            }
        }
    }

    public void MoveToGridPosition(Vector2Int position)
    {
        // Contricts turn movement
        PlayerController playerController = GetComponent<PlayerController>();

        if (playerController != null && !playerController.IsMyTurn())
        {
            Debug.Log("It is not this character's turn!");
            return;
        }


        path = pathfinder.FindPath(new Vector2Int(gridX, gridY), position);

        if (GetPathCost(path) > movementPoints) // if out of movement/action points
        {
            Debug.Log("Not enough movement points!");
            return;
        }

        if (pathVisualizer != null)
            pathVisualizer.ShowPath(path);

        MoveAlongPath();
    }

    public List<Vector2Int> GetReachablePositions()
    {
        List<Vector2Int> reachablePositions = new List<Vector2Int>();
        if (movementPoints <= 0)
            return reachablePositions;

        Vector2Int startPosition = new Vector2Int(gridX, gridY);
        for (int x = Mathf.Max(0, gridX - movementPoints); x <= Mathf.Min(gridManager.width - 1, gridX + movementPoints); x++)
        {
            for (int y = Mathf.Max(0, gridY - movementPoints); y <= Mathf.Min(gridManager.height - 1, gridY + movementPoints); y++)
            {
                Vector2Int destination = new Vector2Int(x, y);
                if (destination == startPosition)
                    continue;

                List<Vector2Int> path = pathfinder.FindPath(startPosition, destination);
                if (path.Count > 0 && path.Count <= movementPoints)
                    reachablePositions.Add(destination);
            }
        }

        return reachablePositions;
    }

    // This get the action cost; not A* search cost
    private int GetPathCost(List<Vector2Int> path)
    {
        return path.Count;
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

    public void ResetMovementPoints()
    {
        movementPoints = movementPointsPerTurn;
        actionPoints = actionPointsPerTurn;
    }

    public void UpdateWorldPosition()
    {
        Vector3 worldPosition = gridManager.GridToWorld(gridX, gridY);

        transform.position = new Vector3(worldPosition.x, transform.position.y, worldPosition.z);
    }

    public bool SpendActionPoint()
    {
        if (actionPoints <= 0)
            return false;

        actionPoints--;
        return true;
    }
}
