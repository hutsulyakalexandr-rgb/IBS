using System.Collections.Generic;
using UnityEngine;

public enum AreaShape
{
    Single, // Only the target cell
    Square, // Square around the target cell. Size 1 is 3x3, 2 is 5x5, etc
    Ring,   // Square around the target cell without the center
    Line,   // Straight line out from the caster towards the target cell. Size is the length
    Sweep,  // 90 degree cone out from the caster towards the target cell. Size 1 is the 3 cells in front
    QueenLines // One cardinal or diagonal ray from the caster to the edge of the grid
}

// Works out which cells a skill hits.
// Line and Sweep are aimed from the caster, snapped to the nearest of the 8 grid directions
public static class SkillArea
{
    public static List<Vector2Int> GetCells(AreaShape shape, int size, Vector2Int casterCell, Vector2Int targetCell, GridManager gridManager)
    {
        List<Vector2Int> cells = new List<Vector2Int>();

        switch (shape)
        {
            case AreaShape.Single:
                cells.Add(targetCell);
                break;

            case AreaShape.Square:
            case AreaShape.Ring:
                for (int dx = -size; dx <= size; ++dx)
                {
                    for (int dy = -size; dy <= size; ++dy)
                    {
                        if (shape == AreaShape.Ring && dx == 0 && dy == 0)
                            continue;

                        cells.Add(targetCell + new Vector2Int(dx, dy));
                    }
                }
                break;

            case AreaShape.Line:
            {
                Vector2Int direction = GetDirection(casterCell, targetCell);

                for (int i = 1; i <= size; ++i)
                    cells.Add(casterCell + direction * i);
                break;
            }

            case AreaShape.Sweep:
            {
                Vector2 direction = ((Vector2)GetDirection(casterCell, targetCell)).normalized;

                for (int dx = -size; dx <= size; ++dx)
                {
                    for (int dy = -size; dy <= size; ++dy)
                    {
                        if (dx == 0 && dy == 0)
                            continue;

                        // Small tolerance so cells exactly on the 45 degree edge are included
                        if (Vector2.Angle(direction, new Vector2(dx, dy)) <= 45.01f)
                            cells.Add(casterCell + new Vector2Int(dx, dy));
                    }
                }
                break;
            }

            case AreaShape.QueenLines:
            {
                int dx = Mathf.Abs(targetCell.x - casterCell.x);
                int dy = Mathf.Abs(targetCell.y - casterCell.y);
                if (dx != 0 && dy != 0 && dx != dy)
                    break;

                Vector2Int direction = GetDirection(casterCell, targetCell);
                if (direction == Vector2Int.zero)
                    break;
                Vector2Int cell = casterCell + direction;
                while (gridManager.IsValidGridPosition(cell.x, cell.y))
                {
                    cells.Add(cell);
                    cell += direction;
                }
                break;
            }
        }

        cells.RemoveAll(cell => !gridManager.IsValidGridPosition(cell.x, cell.y));
        return cells;
    }

    // Grid distance where diagonal steps count as one, matching skill range
    public static int ChebyshevDistance(Vector2Int a, Vector2Int b)
    {
        return Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
    }

    // Snaps the direction from one cell to another to the nearest of the 8 grid directions
    public static Vector2Int GetDirection(Vector2Int from, Vector2Int to)
    {
        return SnapToGridDirection(to - from);
    }

    // Snaps any grid-space vector (x = world x, y = world z) to the nearest of the 8 grid directions
    public static Vector2Int SnapToGridDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.0001f)
            return Vector2Int.zero;

        float angle = Mathf.Atan2(direction.y, direction.x);
        int octant = Mathf.RoundToInt(angle / (Mathf.PI / 4f));

        return new Vector2Int(
            Mathf.RoundToInt(Mathf.Cos(octant * Mathf.PI / 4f)),
            Mathf.RoundToInt(Mathf.Sin(octant * Mathf.PI / 4f))
        );
    }
}
