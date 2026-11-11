using System.Collections.Generic;
using UnityEngine;

// Draws a set of colored grid cells as a single flat mesh.
// Colors are stored per vertex, so any number of tints can be shown with one draw call and no material asset
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class TileOverlay : MonoBehaviour
{
    public float heightOffset = 0.03f;
    [Range(0.1f, 0.5f)]
    public float tileInset = 0.45f; // Half-size of each tile as a fraction of the cell size. 0.5 fills the cell

    private GridManager gridManager;
    private Mesh mesh;
    private MeshRenderer meshRenderer;
    private Material material;

    private readonly Dictionary<Vector2Int, Color> tiles = new Dictionary<Vector2Int, Color>();
    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<Color> colors = new List<Color>();
    private readonly List<int> triangles = new List<int>();

    public static TileOverlay Create(string name, GridManager gridManager)
    {
        GameObject overlayObject = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        TileOverlay overlay = overlayObject.AddComponent<TileOverlay>();
        overlay.gridManager = gridManager;
        return overlay;
    }

    private void Awake()
    {
        mesh = new Mesh { name = "Tile Overlay" };
        mesh.MarkDynamic();
        GetComponent<MeshFilter>().sharedMesh = mesh;

        // Sprites/Default is unlit, alpha blended and uses vertex colors. It is always included in builds
        material = new Material(Shader.Find("Sprites/Default"));
        meshRenderer = GetComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = material;
        meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
        meshRenderer.enabled = false;
    }

    public void Clear()
    {
        tiles.Clear();
    }

    // Later calls overwrite the color of cells that were already added
    public void AddTiles(IEnumerable<Vector2Int> cells, Color color)
    {
        foreach (Vector2Int cell in cells)
            tiles[cell] = color;
    }

    public void AddTile(Vector2Int cell, Color color)
    {
        tiles[cell] = color;
    }

    // Rebuilds the mesh from the tiles added since the last Clear
    public void Apply()
    {
        mesh.Clear();
        if (tiles.Count == 0 || gridManager == null)
        {
            meshRenderer.enabled = false;
            return;
        }

        vertices.Clear();
        colors.Clear();
        triangles.Clear();
        float half = gridManager.cellsize * tileInset;

        foreach (KeyValuePair<Vector2Int, Color> tile in tiles)
        {
            Vector3 center = gridManager.GridToWorld(tile.Key.x, tile.Key.y);
            int first = vertices.Count;

            vertices.Add(transform.InverseTransformPoint(center + new Vector3(-half, heightOffset, -half)));
            vertices.Add(transform.InverseTransformPoint(center + new Vector3(-half, heightOffset, half)));
            vertices.Add(transform.InverseTransformPoint(center + new Vector3(half, heightOffset, half)));
            vertices.Add(transform.InverseTransformPoint(center + new Vector3(half, heightOffset, -half)));
            for (int i = 0; i < 4; ++i)
                colors.Add(tile.Value);

            triangles.Add(first);
            triangles.Add(first + 1);
            triangles.Add(first + 2);
            triangles.Add(first);
            triangles.Add(first + 2);
            triangles.Add(first + 3);
        }

        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        meshRenderer.enabled = true;
    }

    public void Hide()
    {
        tiles.Clear();
        if (mesh != null)
            mesh.Clear();
        if (meshRenderer != null)
            meshRenderer.enabled = false;
    }

    private void OnDestroy()
    {
        Destroy(mesh);
        Destroy(material);
    }
}
