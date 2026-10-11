using UnityEngine;

public class PathNode
{
    public Vector2Int position;

    public PathNode parent;

    public int gCost; // Cost
    public int hCost; // Heuristic

    public int fCost  // A* = Cost + Heuristic
    {
        get           // Do the calculation each time the var is called
        {
            return gCost + hCost;
        }
    }

    public PathNode(Vector2Int position)
    {
        this.position = position;
    }
    
}
