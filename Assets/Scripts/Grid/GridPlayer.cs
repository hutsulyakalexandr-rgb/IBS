using UnityEngine;
using System.Collections.Generic;

public enum MovementRangeStatus
{
    Normal,
    Borrowed,
    BeyondBorrowed,
    Unreachable
}

public class GridPlayer : MonoBehaviour
{
    public GridManager gridManager;

    public int gridX = 0;
    public int gridY = 0;

    public Vector2Int GridPosition => new Vector2Int(gridX, gridY);

    public float moveSpeed = 5;
    public float turnSpeed = 720f; // Degrees per second when turning to face the next step. 0 or less snaps instantly
    private int movementPoints;
    public int movementPointsPerTurn = 5;

    public int MovementPoints => movementPoints;

    // Everything this character could spend this turn: base + status bonus, plus borrowed double-action
    // movement and mid-turn buffs. Used for UI
    public int MaxMovementPoints => Mathf.Max(movementPoints, movementBudget);
    private int movementBudget;
    public int NormalMovementPointsRemaining => Mathf.Max(0, movementPointsPerTurn - GetMovementPointsSpent());

    private int actionPoints;
    public int actionPointsPerTurn = 1;

    public int ActionPoints => actionPoints;
    public bool IsDoubleActionActive { get; private set; }

    private readonly List<Vector2Int> movementTrail = new List<Vector2Int>();
    private Vector2Int undoCheckpointPosition;
    private int undoCheckpointMovementPoints;
    private int undoCheckpointMovementBudget;
    private int undoCheckpointActionPoints;
    private bool undoCheckpointDoubleAction;
    private Quaternion undoCheckpointRotation;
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

    private Quaternion targetRotation;
    private bool isTurning;

    public PathVisualizer pathVisualizer;


    private void Start()
    {
        pathfinder = new Pathfinder(gridManager);
        playerController = GetComponent<PlayerController>();

        movementPoints = movementPointsPerTurn;
        movementBudget = movementPoints;
        SetUndoCheckpoint();

        targetGridPosition = new Vector2Int(gridX, gridY);

        targetWorldPosition = transform.position;
        UpdateWorldPosition();
    }

    private void Update()
    {
        if (isTurning)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
            if (transform.rotation == targetRotation)
                isTurning = false;
        }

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


        path = pathfinder.FindPath(new Vector2Int(gridX, gridY), position, GetComponent<Character>());

        int pathCost = GetPathCost(path);
        if (pathCost > movementPoints)
        {
            if (!CanBorrowMovement(pathCost))
            {
                Debug.Log("Not enough movement points!");
                return;
            }

            ActivateDoubleAction();
        }

        // First move since the last checkpoint: remember the facing from right before it, which
        // includes any turn made by an action after the checkpoint was taken (attacks face their target)
        if (movementTrail.Count <= 1)
            undoCheckpointRotation = transform.rotation;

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
        {
            if (isUndoingMovement)
                FinishUndoMovement();
            else
                FinishTurning();
            return;
        }

        targetGridPosition = path[0];

        targetWorldPosition = gridManager.GridToWorld(targetGridPosition.x, targetGridPosition.y);

        // Keeps the player current height
        targetWorldPosition.y = transform.position.y;

        FaceTowards(targetWorldPosition);

        isMoving = true;

        path.RemoveAt(0);
    }

    public bool IsMoving()
    {
        return isMoving;
    }

    // Starts turning to face a world position on the horizontal plane
    private void FaceTowards(Vector3 worldPosition)
    {
        Vector3 direction = worldPosition - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f)
            return;

        targetRotation = Quaternion.LookRotation(direction);
        isTurning = true;

        if (turnSpeed <= 0f)
            FinishTurning();
    }

    // Snaps to the facing the character was turning towards. Called when movement ends so the
    // final facing is exact and a leftover turn can't override something else rotating the character (attacks, etc)
    private void FinishTurning()
    {
        if (!isTurning)
            return;

        transform.rotation = targetRotation;
        isTurning = false;
    }

    public void ResetMovementPoints()
    {
        Character character = GetComponent<Character>();
        int bonus = character != null && character.Statuses != null ? character.Statuses.BonusMovementPoints : 0;

        movementPoints = Mathf.Max(0, movementPointsPerTurn + bonus);
        movementBudget = movementPoints;
        actionPoints = actionPointsPerTurn;
        IsDoubleActionActive = false;
        SetUndoCheckpoint();
    }

    public MovementRangeStatus GetMovementRangeStatus(Vector2Int position)
    {
        return GetMovementRangeStatus(position, out _);
    }

    public MovementRangeStatus GetMovementRangeStatus(Vector2Int position, out List<Vector2Int> candidatePath)
    {
        candidatePath = null;
        if (!CanUseDoubleAction() || pathfinder == null)
            return MovementRangeStatus.Unreachable;

        candidatePath = pathfinder.FindPath(
            new Vector2Int(gridX, gridY), position, GetComponent<Character>());
        int pathCost = GetPathCost(candidatePath);

        if (pathCost == 0 && position != new Vector2Int(gridX, gridY))
            return MovementRangeStatus.Unreachable;

        int projectedMovementSpent = GetMovementPointsSpent() + pathCost;
        if (projectedMovementSpent <= movementPointsPerTurn)
            return MovementRangeStatus.Normal;
        if (projectedMovementSpent <= movementPointsPerTurn * 2)
            return MovementRangeStatus.Borrowed;
        return MovementRangeStatus.BeyondBorrowed;
    }

    // For mid-turn movement buffs. Also raises the undo checkpoint so undoing doesn't take the points back
    public void AddMovementPoints(int amount)
    {
        movementPoints = Mathf.Max(0, movementPoints + amount);
        undoCheckpointMovementPoints = Mathf.Max(0, undoCheckpointMovementPoints + amount);
        movementBudget = Mathf.Max(0, movementBudget + amount);
        undoCheckpointMovementBudget = Mathf.Max(0, undoCheckpointMovementBudget + amount);
    }

    // Instantly moves to a cell without walking or spending movement points (blinks, knockbacks, etc).
    // The caller is responsible for checking that the cell is free
    public bool Teleport(Vector2Int cell)
    {
        if (isMoving || isUndoingMovement || !gridManager.IsWalkable(cell.x, cell.y))
            return false;

        path = null;
        isTurning = false;
        gridX = cell.x;
        gridY = cell.y;
        targetGridPosition = cell;
        UpdateWorldPosition();
        targetWorldPosition = transform.position;

        // The old trail no longer leads anywhere sensible
        SetUndoCheckpoint();

        if (pathVisualizer != null)
            pathVisualizer.ClearPath();

        return true;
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
        undoCheckpointMovementBudget = movementBudget;
        undoCheckpointActionPoints = actionPoints;
        undoCheckpointDoubleAction = IsDoubleActionActive;
        undoCheckpointRotation = transform.rotation;
        movementTrail.Clear();
        movementTrail.Add(undoCheckpointPosition);
    }

    private void FinishUndoMovement()
    {
        isUndoingMovement = false;
        movementPoints = undoCheckpointMovementPoints;
        movementBudget = undoCheckpointMovementBudget;
        actionPoints = undoCheckpointActionPoints;
        IsDoubleActionActive = undoCheckpointDoubleAction;
        path = null;
        movementTrail.Clear();

        // Undoing a move also undoes the turn, so it can't be used to change facing for free
        isTurning = false;
        transform.rotation = undoCheckpointRotation;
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
        if (actionPoints <= 0 && CanUseDoubleAction())
            ActivateDoubleAction();

        if (actionPoints <= 0)
            return false;

        actionPoints--;
        // An action commits the movement before it; later movement starts a new undo segment.
        SetUndoCheckpoint();
        return true;
    }

    private bool CanBorrowMovement(int pathCost)
    {
        return !IsDoubleActionActive
            && CanUseDoubleAction()
            && pathCost > movementPoints
            && pathCost <= movementPoints + movementPointsPerTurn;
    }

    private int GetMovementPointsSpent()
    {
        int totalMovementPoints = movementPointsPerTurn * (IsDoubleActionActive ? 2 : 1);
        return totalMovementPoints - movementPoints;
    }

    private bool CanUseDoubleAction()
    {
        return playerController != null && playerController.IsMyTurn();
    }

    private void ActivateDoubleAction()
    {
        if (IsDoubleActionActive || !CanUseDoubleAction())
            return;

        IsDoubleActionActive = true;
        movementPoints += movementPointsPerTurn;
        movementBudget += movementPointsPerTurn;
        actionPoints += actionPointsPerTurn;
    }
}
