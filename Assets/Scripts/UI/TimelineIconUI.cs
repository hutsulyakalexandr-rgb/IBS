using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class TimelineIconUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image portraitImage;
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private float lerpSpeed = 2f;

    public Character Character { get; private set; }
    private float baseY; // Cached origin Y position to prevent drift
    private Vector2 targetPosition;
    private Vector2 baseOffset;
    private Vector2 hoverOffset;
    private bool isHovered;
    private TimelineController parentController;

    public float TargetX => targetPosition.x;

    private void Awake()
    {
        if (rectTransform == null)
        {
            rectTransform = GetComponent<RectTransform>();
        }

        // Lock in the initial Y position as the origin line
        baseY = rectTransform.anchoredPosition.y;
    }

    public void Initialize(Character character, Sprite portrait, TimelineController controller)
    {
        Character = character;
        parentController = controller;
        if (portraitImage != null && portrait != null)
        {
            portraitImage.sprite = portrait;
        }
    }

    public void SetTargetX(float x)
    {
        targetPosition = new Vector2(x, baseY);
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

        // Signal parent to expand cluster if overlapping
        parentController.OnIconHoverStateChanged(this, true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        parentController.OnIconHoverStateChanged(this, false);
    }
}