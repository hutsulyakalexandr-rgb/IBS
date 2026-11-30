using System.Collections.Generic;
using System.Linq;
using Assets.Scripts;
using UnityEngine;

public class TimelineController : MonoBehaviour
{
    [Header("UI Structure Settings")]
    [SerializeField] private RectTransform barContainer = null;
    [SerializeField] private RectTransform notchContainer = null;
    [SerializeField] private RectTransform notchPrefab = null;
    [SerializeField] private TimelineIconUI iconPrefab = null;
    [SerializeField] private Transform iconContainer = null;

    [Header("Scale & Spacing Settings")]
    [SerializeField] private float maxInitiative = 100f;
    [SerializeField] private float overlapThresholdPixels = 28f; // Distance threshold to consider as overlapping
    [SerializeField] private float stackedYOffset = 32f;           // Vertical staggering when overlapping resting
    [SerializeField] private float hoverSpreadDistance = 48f;       // Spread distance on hover expansion

    private readonly Dictionary<Character, TimelineIconUI> activeIcons = new();
    private TimelineIconUI currentlyHoveredIcon = null;

    private CharacterManager characterManager = null;

    private void Awake()
    {
        characterManager = FindAnyObjectByType<CharacterManager>();

        // 0% to 100% notch marks
        for (int i = 0; i <= 10; ++i)
        {
            var notch = Instantiate(notchPrefab, notchContainer);
            float percentage = 0.1f * i;

            notch.anchorMin = new Vector2(percentage, 0);
            notch.anchorMax = new Vector2(percentage, 0);
            notch.anchoredPosition = Vector2.zero;

            notch.GetComponentInChildren<TMPro.TMP_Text>().text = "" + 10 * i;
        }
    }

    public void Refresh()
    {

        List<Character> currentCharacters = characterManager.ActiveCharacters;
        float barWidth = barContainer.rect.width;

        // 1. Cleanup defeated units
        List<Character> toRemove = activeIcons.Keys.Where(c => !currentCharacters.Contains(c) || c == null).ToList();
        foreach (var character in toRemove)
        {
            Destroy(activeIcons[character].gameObject);
            activeIcons.Remove(character);
        }

        // 2. Create / Update Target Positions
        foreach (var character in currentCharacters)
        {
            if (!activeIcons.TryGetValue(character, out TimelineIconUI icon))
            {
                icon = Instantiate(iconPrefab, iconContainer);
                icon.Initialize(character, this);
                activeIcons.Add(character, icon);
            }

            float normalizedVal = Mathf.Clamp01(character.Initiative / maxInitiative);
            icon.SetTarget(character.Initiative, normalizedVal * barWidth);
        }

        // 3. Resolve Overlaps and Stacking
        ResolveOverlaps();
    }

    public void SetInitiativePreview(Character character, bool doubleAction)
    {
        if (character == null || !activeIcons.TryGetValue(character, out TimelineIconUI icon))
            return;

        int previewInitiative = doubleAction ? Constants.ExhaustedInitiative : Constants.BaseInitiative;
        float normalizedVal = Mathf.Clamp01(previewInitiative / maxInitiative);
        icon.SetTarget(previewInitiative, normalizedVal * barContainer.rect.width);
        ResolveOverlaps();
    }

    private void ResolveOverlaps()
    {
        var sortedIcons = activeIcons.Values.OrderBy(i => i.TargetX).ToList();
        if (sortedIcons.Count == 0) return;

        // Group icons into proximity clusters
        List<List<TimelineIconUI>> clusters = new();
        List<TimelineIconUI> currentCluster = new() { sortedIcons[0] };

        for (int i = 1; i < sortedIcons.Count; i++)
        {
            if (Mathf.Abs(sortedIcons[i].TargetX - sortedIcons[i - 1].TargetX) < overlapThresholdPixels)
            {
                currentCluster.Add(sortedIcons[i]);
            }
            else
            {
                clusters.Add(currentCluster);
                currentCluster = new List<TimelineIconUI> { sortedIcons[i] };
            }
        }
        clusters.Add(currentCluster);

        // Apply offsets per cluster
        foreach (var cluster in clusters)
        {
            bool isClusterHovered = cluster.Any(icon => icon == currentlyHoveredIcon);

            for (int i = 0; i < cluster.Count; i++)
            {
                if (cluster.Count == 1)
                {
                    cluster[i].SetStackOffset(Vector2.zero);
                    continue;
                }

                if (isClusterHovered)
                {
                    // Fan out horizontally when hovered
                    float centerIndex = (cluster.Count - 1) / 2f;
                    float xSpread = (i - centerIndex) * hoverSpreadDistance;
                    cluster[i].SetStackOffset(new Vector2(xSpread, 0f));
                }
                else
                {
                    // Stagger vertically when idle
                    float yOffset = i * stackedYOffset;
                    cluster[i].SetStackOffset(new Vector2(0f, yOffset));
                }
            }
        }
    }

    public void OnIconHoverStateChanged(TimelineIconUI icon, bool isHovered)
    {
        currentlyHoveredIcon = isHovered ? icon : null;
        ResolveOverlaps();
    }
}
