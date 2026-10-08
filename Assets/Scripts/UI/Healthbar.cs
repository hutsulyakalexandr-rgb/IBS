using System;
using UnityEngine;

public class Healthbar : MonoBehaviour
{
    [SerializeField]
    public Character Owner;

    RectTransform fillRect = null;
    TMPro.TMP_Text text = null;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        fillRect = transform.Find("Fill").GetComponent<RectTransform>();
        text = transform.Find("Text").GetComponent<TMPro.TMP_Text>();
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

        // Make sure we always have the accurate health value
        int current = Owner.CurrentHP;
        int max = Owner.MaxHP;

        // Update fill
        float percentHealthRemaining = 1.0f * current / max;
        fillRect.anchorMax = new Vector2(percentHealthRemaining, 1.0f);

        // Update text
        if (text != null)
        {
            percentHealthRemaining = (float)Math.Round(percentHealthRemaining * 100.0f, 1);
            text.text = $"{current} / {max} ({percentHealthRemaining}%)";
        }
    }
}
