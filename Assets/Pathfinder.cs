using UnityEngine;
using System.Collections.Generic;

public class Pathfinder
{
    private GridManager gridManager;

    public Pathfinder(GridManager gridManager)
    { 
        this.gridManager = gridManager;
    }

    public List<Vector2Int> FindPath(Vector2Int start, Vector2Int target)
    {
        List<Vector2Int> path = new List<Vector2Int>();

        Vector2Int current = start;

        while (current.x != target.x)
        {
            if (target.x > current.x)
                current.x++;
            else
                current.x--;

            path.Add(current);
        }

        while (current.y != target.y)
        {
            if (target.y > current.y)
                current.y++;
            else
                current.y--;

            path.Add(current);
        }

        return path;
    }
}
