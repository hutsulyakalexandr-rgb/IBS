using UnityEngine;
using System.Collections.Generic;

public class PathVisualizer : MonoBehaviour
{
    public GridManager gridManager;
    public LineRenderer lineRenderer;

    private LineRenderer normalPreviewLineRenderer;
    private LineRenderer borrowedPreviewLineRenderer;

    private void Awake()
    {
        if (lineRenderer == null)
            return;

        // Keep the hover preview separate so the committed movement trail stays visible.
        normalPreviewLineRenderer = CreatePreviewLineRenderer(
            "Normal Movement Preview", new Color(0.25f, 1f, 0.35f, 0.75f));
        borrowedPreviewLineRenderer = CreatePreviewLineRenderer(
            "Borrowed Movement Preview", new Color(1f, 0.82f, 0.12f, 0.85f));
    }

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
        ClearPreviewPath();
    }

    public void ShowPreviewPath(Vector3 startPosition, List<Vector2Int> path, int normalSteps)
    {
        if (normalPreviewLineRenderer == null || borrowedPreviewLineRenderer == null
            || gridManager == null || path == null || path.Count == 0)
        {
            ClearPreviewPath();
            return;
        }

        normalSteps = Mathf.Clamp(normalSteps, 0, path.Count);
        startPosition.y = 0.16f;

        if (normalSteps > 0)
        {
            normalPreviewLineRenderer.positionCount = normalSteps + 1;
            normalPreviewLineRenderer.SetPosition(0, startPosition);
            for (int i = 0; i < normalSteps; i++)
                normalPreviewLineRenderer.SetPosition(i + 1, GridPositionToWorld(path[i]));
        }
        else
            normalPreviewLineRenderer.positionCount = 0;

        int borrowedSteps = path.Count - normalSteps;
        if (borrowedSteps > 0)
        {
            borrowedPreviewLineRenderer.positionCount = borrowedSteps + 1;
            Vector3 borrowedStart = normalSteps > 0
                ? GridPositionToWorld(path[normalSteps - 1])
                : startPosition;
            borrowedPreviewLineRenderer.SetPosition(0, borrowedStart);
            for (int i = 0; i < borrowedSteps; i++)
                borrowedPreviewLineRenderer.SetPosition(i + 1, GridPositionToWorld(path[normalSteps + i]));
        }
        else
            borrowedPreviewLineRenderer.positionCount = 0;
    }

    public void ClearPreviewPath()
    {
        if (normalPreviewLineRenderer != null)
            normalPreviewLineRenderer.positionCount = 0;
        if (borrowedPreviewLineRenderer != null)
            borrowedPreviewLineRenderer.positionCount = 0;
    }

    private LineRenderer CreatePreviewLineRenderer(string objectName, Color color)
    {
        GameObject previewObject = new GameObject(objectName);
        previewObject.transform.SetParent(transform, false);
        LineRenderer previewLineRenderer = previewObject.AddComponent<LineRenderer>();
        if (previewLineRenderer == null)
        {
            Destroy(previewObject);
            return null;
        }

        previewLineRenderer.useWorldSpace = true;
        previewLineRenderer.sharedMaterial = lineRenderer.sharedMaterial;
        previewLineRenderer.widthMultiplier = 1f;
        previewLineRenderer.widthCurve = AnimationCurve.Constant(0f, 1f, 0.12f);
        previewLineRenderer.numCapVertices = 4;
        previewLineRenderer.sortingOrder = lineRenderer.sortingOrder + 1;
        previewLineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        previewLineRenderer.receiveShadows = false;
        previewLineRenderer.startColor = color;
        previewLineRenderer.endColor = color;
        previewLineRenderer.positionCount = 0;
        return previewLineRenderer;
    }

    private Vector3 GridPositionToWorld(Vector2Int position)
    {
        Vector3 worldPosition = gridManager.GridToWorld(position.x, position.y);
        worldPosition.y += 0.16f;
        return worldPosition;
    }
}
