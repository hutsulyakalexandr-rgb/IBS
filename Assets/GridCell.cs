using UnityEngine;


public class GridCell
{
    public bool walkable;
    public int movementCost;

    public GridCell(bool walkable = true, int movementCost = 1)
    {
        this.walkable = walkable;
        this.movementCost = movementCost;
    }
}
