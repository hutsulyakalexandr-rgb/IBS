using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class TimelineIconUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Serializable]
    private struct ArchetypePortrait
    {
        public Archetype archetype;
        public Sprite sprite;
    }

    [Header("References")]
    [SerializeField] private Image fillImage;
    [SerializeField] private Image portraitImage;
    [SerializeField] private RectTransform rectTransform;

    [Header("Team Colors")]
    [SerializeField] private Color playerFillColor = new Color(0.2f, 0.6f, 0.2f, 1f);
    [SerializeField] private Color enemyFillColor = new Color(0.7f, 0.15f, 0.15f, 1f);

    [Header("Portraits")]
    [SerializeField] private ArchetypePortrait[] archetypePortraits = Array.Empty<ArchetypePortrait>();

    [Header("Tooltip")]
    [SerializeField] private float tooltipFontSize = 18f;
    [SerializeField] private Color tooltipBackgroundColor = new Color(0f, 0f, 0f, 0.8f);

    [Header("Motion")]
    [SerializeField] private float lerpSpeed = 2f;

    public Character Character { get; private set; }
    private float baseY; // Cached origin Y position to prevent drift
    private Vector2 targetPosition;
    private Vector2 baseOffset;
    private Vector2 hoverOffset;
    private bool isHovered;
    private TimelineController parentController;

    private GameObject tooltipRoot;
    private TMP_Text tooltipText;

    public float TargetX => targetPosition.x;

    private void Awake()
    {
        if (rectTransform == null)
        {
            rectTransform = GetComponent<RectTransform>();
        }

        // Lock in the initial Y position as the origin line
        baseY = rectTransform.anchoredPosition.y;

        CreateTooltip();
        tooltipRoot.SetActive(false);
    }

    public void Initialize(Character character, TimelineController controller)
    {
        Character = character;
        parentController = controller;

        if (fillImage != null)
        {
            fillImage.color = character.Team == Team.Player ? playerFillColor : enemyFillColor;
        }

        if (portraitImage != null)
        {
            Sprite portrait = GetPortrait(character);
            if (portrait != null)
            {
                portraitImage.sprite = portrait;
            }
        }
    }

    private Sprite GetPortrait(Character character)
    {
        foreach (var entry in archetypePortraits)
        {
            if (entry.archetype == character.Archetype && entry.sprite != null)
                return entry.sprite;
        }

        // Fall back to a portrait assigned directly on the character, if any
        return character.portrait;
    }

    // Initiative this icon is currently displaying (actual, or a previewed post-action value)
    public int DisplayedInitiative { get; private set; }

    public void SetTarget(int initiative, float x)
    {
        DisplayedInitiative = initiative;
        targetPosition = new Vector2(x, baseY);
        UpdateTooltipText();
    }

    public void SetStackOffset(Vector2 offset)
    {
        baseOffset = offset;
    }

    private void Update()
    {
        // Combine base position, stack offset, and hover displacement
        Vector2 finalTarget = targetPosition + baseOffset + (isHovered ? hoverOffset : Vector2.zero);
        rectTransform.anchoredPosition = Vector2.Lerp(rectTransform.anchoredPosition, finalTarget, Time.deltaTime * lerpSpeed);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        // Bring hovered icon to front of rendering layer
        transform.SetAsLastSibling();

        UpdateTooltipText();
        tooltipRoot.SetActive(true);

        HudController hud = FindAnyObjectByType<HudController>();
        if (hud != null && Character != null && Character.Team != Team.Player)
            hud.PreviewCharacter(Character);

        // Signal parent to expand cluster if overlapping
        parentController.OnIconHoverStateChanged(this, true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        tooltipRoot.SetActive(false);

        HudController hud = FindAnyObjectByType<HudController>();
        if (hud != null)
            hud.ClearCharacterPreview();

        parentController.OnIconHoverStateChanged(this, false);
    }

    private void UpdateTooltipText()
    {
        if (Character == null || tooltipText == null)
            return;

        tooltipText.text = $"{Character.Name}\nInitiative: {DisplayedInitiative}";
    }

    // Builds a small background panel with a text label anchored above the icon
    private void CreateTooltip()
    {
        tooltipRoot = new GameObject("Tooltip", typeof(RectTransform), typeof(Image),
            typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        tooltipRoot.layer = gameObject.layer;

        var rootRect = (RectTransform)tooltipRoot.transform;
        rootRect.SetParent(transform, false);
        rootRect.anchorMin = new Vector2(0.5f, 1f);
        rootRect.anchorMax = new Vector2(0.5f, 1f);
        rootRect.pivot = new Vector2(0.5f, 0f);
        rootRect.anchoredPosition = new Vector2(0f, 6f);

        var background = tooltipRoot.GetComponent<Image>();
        background.color = tooltipBackgroundColor;
        background.raycastTarget = false; // Don't steal hover from the icon

        var layout = tooltipRoot.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(8, 8, 4, 4);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        var fitter = tooltipRoot.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var textObject = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.layer = gameObject.layer;
        textObject.transform.SetParent(rootRect, false);

        tooltipText = textObject.GetComponent<TextMeshProUGUI>();
        tooltipText.fontSize = tooltipFontSize;
        tooltipText.alignment = TextAlignmentOptions.Center;
        tooltipText.textWrappingMode = TextWrappingModes.NoWrap;
        tooltipText.raycastTarget = false;
    }
}
