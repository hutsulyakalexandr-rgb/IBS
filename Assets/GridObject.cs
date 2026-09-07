using UnityEngine;

public class GridObject : MonoBehaviour
{
    public int gridX;
    public int gridY;

    public GridManager gridManager;

    private void Start()
    {
        transform.position = gridManager.GridToWorld(gridX, gridY);
    }
}
