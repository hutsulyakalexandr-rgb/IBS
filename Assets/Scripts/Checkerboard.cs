using UnityEngine;

public class Checkerboard : MonoBehaviour
{
    [SerializeField] private GameObject cellOne = null;
    [SerializeField] private GameObject cellTwo = null;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (cellOne == null || cellTwo == null)
        {
            Debug.LogError("Checkboard init needs two cell types to instantiate");
            Destroy(gameObject);
            return;
        }

        GridManager gm = FindAnyObjectByType<GridManager>();

        for (int x = 0; x < gm.width; ++x)
        {
            for (int y = 0; y < gm.height; ++y)
            {
                GameObject desiredPrefab = (x + y) % 2 == 0 ? cellOne : cellTwo;
                GameObject go = Instantiate(desiredPrefab);

                Vector3 pos = gm.GridToWorld(x, y);
                // shift it down to the ground
                pos.y = -0.5f;
                go.transform.position = pos;
            }
        }

        // grid is instantiated. we dont need this anymore
        Destroy(gameObject);
    }
}
