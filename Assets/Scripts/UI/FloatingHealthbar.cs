using UnityEngine;

public class FloatingHealthbar : MonoBehaviour
{
    [SerializeField]
    public Character Owner;

    [SerializeField]
    float OffsetY = 2f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        // If the target character was never set or has been removed from the scene, then remove self
        if (Owner == null)
        {
            Destroy(gameObject);
            return;
        }

        // Get owner's position, add some Y
        Vector3 pos = Owner.transform.position;
        pos.y += OffsetY;

        gameObject.transform.position = Camera.main.WorldToScreenPoint(pos);
    }
}
