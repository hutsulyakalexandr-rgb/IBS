using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ReachableTileOverlay : MonoBehaviour
{
    private Mesh reachableMesh;
    private MeshRenderer overlayRenderer;
    private GridManager gridManager;
    private GridPlayer player;
    private PlayerController playerController;
    private readonly HashSet<Vector2Int> reachablePositions = new HashSet<Vector2Int>();
    private Vector3Int lastMovementState;
    private bool lastCanMove;
    private bool hasMovementState;

    private void Awake()
    {
        reachableMesh = new Mesh();
        reachableMesh.MarkDynamic();
        GetComponent<MeshFilter>().sharedMesh = reachableMesh;
        overlayRenderer = GetComponent<MeshRenderer>();
        overlayRenderer.enabled = false;
    }

    public void Initialize(GridManager gridManager, GridPlayer player)
    {
        this.gridManager = gridManager;
        this.player = player;
        playerController = player.GetComponent<PlayerController>();
    }

    public void Refresh()
    {
        Vector3Int movementState = new Vector3Int(player.gridX, player.gridY, player.MovementPoints);
        bool canMove = (playerController == null || playerController.IsMyTurn()) && !player.IsMoving();
        if (hasMovementState && lastMovementState == movementState && lastCanMove == canMove)
            return;

        hasMovementState = true;
        lastMovementState = movementState;
        lastCanMove = canMove;
        reachablePositions.Clear();
        if (canMove)
            reachablePositions.UnionWith(player.GetReachablePositions());
        UpdateMesh();
    }

    public bool IsReachable(Vector2Int position)
    {
        return reachablePositions.Contains(position);
    }

    private void UpdateMesh()
    {
        reachableMesh.Clear();
        if (reachablePositions.Count == 0)
        {
            overlayRenderer.enabled = false;
            return;
        }

        List<Vector3> vertices = new List<Vector3>(reachablePositions.Count * 4);
        List<int> triangles = new List<int>(reachablePositions.Count * 6);
        float halfCellSize = gridManager.cellsize * 0.41f;

        foreach (Vector2Int position in reachablePositions)
        {
            Vector3 center = gridManager.GridToWorld(position.x, position.y);
            int firstVertex = vertices.Count;
            vertices.Add(transform.InverseTransformPoint(center + new Vector3(-halfCellSize, 0.025f, -halfCellSize)));
            vertices.Add(transform.InverseTransformPoint(center + new Vector3(-halfCellSize, 0.025f, halfCellSize)));
            vertices.Add(transform.InverseTransformPoint(center + new Vector3(halfCellSize, 0.025f, halfCellSize)));
            vertices.Add(transform.InverseTransformPoint(center + new Vector3(halfCellSize, 0.025f, -halfCellSize)));

            triangles.Add(firstVertex);
            triangles.Add(firstVertex + 1);
            triangles.Add(firstVertex + 2);
            triangles.Add(firstVertex);
            triangles.Add(firstVertex + 2);
            triangles.Add(firstVertex + 3);
        }

        reachableMesh.SetVertices(vertices);
        reachableMesh.SetTriangles(triangles, 0);
        reachableMesh.RecalculateNormals();
        reachableMesh.RecalculateBounds();
        overlayRenderer.enabled = true;
    }

    public void Hide()
    {
        hasMovementState = false;
        overlayRenderer.enabled = false;
    }

    private void OnDestroy()
    {
        Destroy(reachableMesh);
    }

    private void OnDisable()
    {
        hasMovementState = false;
        Hide();
    }
}