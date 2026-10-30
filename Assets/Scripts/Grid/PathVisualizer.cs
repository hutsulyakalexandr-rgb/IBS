using UnityEngine;
using System.Collections.Generic;

public class PathVisualizer : MonoBehaviour
{
    public GridManager gridManager;
    public LineRenderer lineRenderer;

    public void ShowPath(List<Vector2Int> path)
    {
        lineRenderer.positionCount = path.Count;

        for (int i = 0; i < path.Count; i++)
        {
            Vector3 worldPosition = gridManager.GridToWorld(path[i].x, path[i].y);
            worldPosition.y += 0.1f;

            lineRenderer.SetPosition(i, worldPosition);
        }
    }

    public void ClearPath()
    {
        lineRenderer.positionCount = 0;
    }
}
