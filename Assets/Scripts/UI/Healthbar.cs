using System;
using UnityEngine;

// A fill bar with a "current / max" label that tracks one of the owner's stats.
// Used by the floating bars over characters and by the info panel
public class Healthbar : MonoBehaviour
{
    public enum Stat
    {
        Health,
        Movement
    }

    [SerializeField]
    public Character Owner;

    [SerializeField]
    Stat stat = Stat.Health;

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
        // Nothing to show until an owner is assigned. Floating bars are cleaned up by FloatingHealthbar
        if (Owner == null)
            return;

        if (!TryGetValues(out int current, out int max))
            return;

        // Update fill
        float percentRemaining = max > 0 ? Mathf.Clamp01(1.0f * current / max) : 0f;
        fillRect.anchorMax = new Vector2(percentRemaining, 1.0f);

        // Update text
        if (text != null)
        {
            if (stat == Stat.Health)
            {
                float percent = (float)Math.Round(percentRemaining * 100.0f, 1);
                text.text = $"{current} / {max} ({percent}%)";
            }
            else
            {
                text.text = $"{current} / {max} Movement Points";
            }
        }
    }

    private bool TryGetValues(out int current, out int max)
    {
        switch (stat)
        {
            case Stat.Movement:
                GridPlayer gridPlayer = Owner.GetComponent<GridPlayer>();
                current = gridPlayer != null ? gridPlayer.MovementPoints : 0;
                max = gridPlayer != null ? gridPlayer.MaxMovementPoints : 0;
                return gridPlayer != null;

            default:
                current = Owner.CurrentHP;
                max = Owner.MaxHP;
                return true;
        }
    }
}
