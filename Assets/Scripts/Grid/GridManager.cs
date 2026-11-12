using UnityEngine;
using System.Collections.Generic;

public class GridManager : MonoBehaviour
{
    public int width = 10;
    public int height = 10;

    // 1 Unity unit/meter
    public float cellsize = 1f;

    private GridCell[,] cells;

    // Awake go before start
    private void Awake()
    {
        cells = new GridCell[width, height];

        // Pupulates the grid with cells
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                cells[x, y] = new GridCell();
    }

    // Does the translation of coordinates from grid to world
    public Vector3 GridToWorld(int x, int y)
    {
        return new Vector3(x * cellsize + cellsize / 2f, 0, y * cellsize + cellsize / 2f); // Return vector [x, y, z]
    }

    // Oposite what the upper function does
    public Vector2Int WorldToGrid(Vector3 worldPosition)
    {
        int x = Mathf.FloorToInt(worldPosition.x / cellsize);
        int y = Mathf.FloorToInt(worldPosition.z / cellsize);

        return new Vector2Int(x, y);
    }

    // Draw grid
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.white;

        // Draw the lines along z dimension
        for (int x = 0; x <= width; x++)
        {
            Vector3 start = GridToWorld(x, 0);
            Vector3 end = GridToWorld(x, height);

            Gizmos.DrawLine(start, end);
        }

        // Draw the lines along x dimmension
        for (int y = 0; y <= height; y++)
        {
            Vector3 start = GridToWorld(0, y);
            Vector3 end = GridToWorld(width, y);

            Gizmos.DrawLine(start, end);
        }
    }

    // Return true if position is inside grid's bounds
    public bool IsValidGridPosition(int x, int y)
    {
        return x >= 0 && x < width && y >= 0 && y < height;
    }

    public bool IsWalkable(int x, int y)
    {
        // Checks whatever is even inside the grid before anything else
        if (!IsValidGridPosition(x, y))
            return false;

        return cells[x, y].walkable;
    }

    public void SetWalkable(int x, int y, bool walkable)
    {
        if (!IsValidGridPosition(x, y))
            return;

        cells[x, y].walkable = walkable;
    }

    public GridCell GetCell(int x, int y)
    {
        if (!IsWalkable(x, y))
            return null;

        return cells[x, y];
    }

    // Detects its neighbor tiles
    public List<Vector2Int> GetNeighbors(int x, int y)
    {
        List<Vector2Int> neighbors = new List<Vector2Int>();

        Vector2Int[] directions =    
        { 
            new Vector2Int(1, 0),   // Right
            new Vector2Int(-1, 0),  // Left
            new Vector2Int(0, 1),   // Up
            new Vector2Int(0, -1),  // Down
            new Vector2Int(-1, -1), // Down-left
            new Vector2Int(-1, 1),  // Up-left
            new Vector2Int(1, -1),  // Down-right
            new Vector2Int(1, 1)
        };

        foreach (Vector2Int direction in directions)
        {
            int neighborX = x + direction.x;
            int neighborY = y + direction.y;

            // Make sure destination is inside the grid and walkable
            if (!IsValidGridPosition(neighborX, neighborY) || !IsWalkable(neighborX, neighborY))
                continue;

            // If movement is diagonal: prevents corner cutting
            if (direction.x != 0 && direction.y != 0)
            { 
                bool side1Walkable = IsWalkable(x + direction.x, y);
                bool side2Walkable = IsWalkable(x, y + direction.y);

                if (!side1Walkable || !side2Walkable)
                    continue;
            }
                
            neighbors.Add(new Vector2Int(neighborX, neighborY));
        }

        return neighbors;
    }

    // Returns the living character standing on a tile, or null if it is empty
    public Character GetCharacterAt(int x, int y)
    {
        GridPlayer[] gridPlayers = FindObjectsByType<GridPlayer>();

        foreach (GridPlayer gridPlayer in gridPlayers)
        {
            if (gridPlayer.gridX != x || gridPlayer.gridY != y)
                continue;

            Character character = gridPlayer.GetComponent<Character>();

            if (character != null && !character.IsDefeated)
                return character;
        }

        return null;
    }

    // This checks whether another character occupies a tile while allowing to exclude a particular character from the check.
    public bool IsOccupied(int x, int y, Character excludeCharacter = null)
    {
        GridPlayer[] gridPlayers = FindObjectsByType<GridPlayer>();

        foreach (GridPlayer gridPlayer in gridPlayers)
        {
            Character character = gridPlayer.GetComponent<Character>();

            if (character == null || character == excludeCharacter || character.IsDefeated)
                continue;
            if (gridPlayer.gridX == x && gridPlayer.gridY == y)
                return true;
        }

        return false;
    }
}