using UnityEngine;

// Its only function is to be an obstacle in life
public class GridObstacle : MonoBehaviour
{

    public GridManager gridManager;

    public int gridX;
    public int gridY;

    private void Start()
    {
        gridManager.SetBlocked(gridX, gridY, true);

        Vector3 worldPosition = gridManager.GridToWorld(gridX, gridY);

        transform.position = new Vector3(worldPosition.x, transform.position.y, worldPosition.z);
    }
}
