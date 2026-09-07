using UnityEngine;

public class GridManager : MonoBehaviour
{
    public int width = 10;
    public int height = 10;

    // 1 Unity unit/meter
    public float cellsize = 1f;

    private bool[,] blockedcells;

    private void Start()
    {
        blockedcells = new bool[width, height];

        // Testing block
        SetBlocked(4, 4, true);
        SetBlocked(4, 5, true);
        SetBlocked(4, 6, true);
        SetBlocked(5, 6, true);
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

    public bool IsBlocked(int x, int y)
    {
        // Checks whatever is even inside the grid before anything else
        if (!IsValidGridPosition(x, y))
            return true;

        return blockedcells[x, y];
    }

    public void SetBlocked(int x, int y, bool blocked)
    {
        if (!IsValidGridPosition(x, y))
            return;

        blockedcells[x, y] = blocked;
    }

}
