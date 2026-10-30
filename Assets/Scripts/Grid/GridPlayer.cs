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

    private readonly List<Vector2Int> movementTrail = new List<Vector2Int>();
    private Vector2Int undoCheckpointPosition;
    private int undoCheckpointMovementPoints;
    private bool isUndoingMovement;
    private PlayerController playerController;

    public bool CanUndoMovement => !isMoving
        && !isUndoingMovement
        && movementTrail.Count > 1
        && playerController != null
        && playerController.IsMyTurn();

    private Vector2Int targetGridPosition;
    private Vector3 targetWorldPosition;
    private List<Vector2Int> path;
    private Pathfinder pathfinder;

    private bool isMoving = false;

    public PathVisualizer pathVisualizer;


    private void Start()
    {
        pathfinder = new Pathfinder(gridManager);
        playerController = GetComponent<PlayerController>();

        movementPoints = movementPointsPerTurn;
        SetUndoCheckpoint();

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

                if (!isUndoingMovement)
                {
                    movementPoints--;
                    movementTrail.Add(new Vector2Int(gridX, gridY));
                }

                isMoving = false;

                MoveAlongPath();
            }
        }
    }

    public void MoveToGridPosition(Vector2Int position)
    {
        if (isMoving || isUndoingMovement)
            return;

        // Contricts turn movement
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

    // This get the action cost; not A* search cost
    private int GetPathCost(List<Vector2Int> path)
    {
        return path.Count;
    }

    private void MoveAlongPath()
    {
        // If path is/become empty
        if (path == null || path.Count == 0)
        {
            if (isUndoingMovement)
                FinishUndoMovement();
            return;
        }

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
        SetUndoCheckpoint();
    }

    public void UndoMovement()
    {
        if (!CanUndoMovement)
            return;

        path = new List<Vector2Int>();
        for (int i = movementTrail.Count - 2; i >= 0; i--)
            path.Add(movementTrail[i]);

        isUndoingMovement = true;

        if (pathVisualizer != null)
            pathVisualizer.ShowPath(path);

        MoveAlongPath();
    }

    private void SetUndoCheckpoint()
    {
        undoCheckpointPosition = new Vector2Int(gridX, gridY);
        undoCheckpointMovementPoints = movementPoints;
        movementTrail.Clear();
        movementTrail.Add(undoCheckpointPosition);
    }

    private void FinishUndoMovement()
    {
        isUndoingMovement = false;
        movementPoints = undoCheckpointMovementPoints;
        path = null;
        movementTrail.Clear();
        movementTrail.Add(undoCheckpointPosition);

        if (pathVisualizer != null)
            pathVisualizer.ClearPath();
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
        // An action commits the movement before it; later movement starts a new undo segment.
        SetUndoCheckpoint();
        return true;
    }
}
