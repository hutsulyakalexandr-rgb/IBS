using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One slot in the skill panel: shows a skill's icon and description, and reports clicks.
// SkillPanelController decides which skill goes in which slot; the slot only knows how to draw it
public class SkillSlotUI : MonoBehaviour
{
    [SerializeField] private Image skillImage = null;
    [SerializeField] private TMP_Text descriptionText = null;
    [SerializeField] private Button button = null;
    [SerializeField] private Outline selectionOutline = null;

    public event Action Clicked;

    // Null when the slot is empty
    public SkillDefinition Skill { get; private set; }

    private void Awake()
    {
        button.onClick.AddListener(() => Clicked?.Invoke());
        SetSelected(false);
    }

    public void SetSkill(SkillDefinition skill, bool canSelect = true)
    {
        if (skill == null)
        {
            SetEmpty(string.Empty);
            return;
        }

        Skill = skill;
        skillImage.sprite = skill.Image;
        descriptionText.text = skill.GetFormattedDescription();
        button.interactable = canSelect;
    }

    // Empty slots can't be clicked. The message explains why the slot is empty, if it needs explaining
    public void SetEmpty(string message)
    {
        Skill = null;
        skillImage.sprite = null;
        descriptionText.text = message;
        button.interactable = false;
    }

    public void SetSelected(bool selected)
    {
        if (selectionOutline != null)
        {
            selectionOutline.enabled = selected;
        }
    }

    // Runs in the editor when the component is added (or Reset from its menu).
    // Fills in the references using the Info Panel Skill prefab's layout and sets up the selection outline
    private void Reset()
    {
        button = GetComponent<Button>();
        descriptionText = GetComponentInChildren<TMP_Text>();

        Transform imageTransform = transform.Find("Skill Image Container/Skill Image");
        if (imageTransform != null)
        {
            skillImage = imageTransform.GetComponent<Image>();
        }

        if (button != null && button.targetGraphic != null)
        {
            GameObject outlineTarget = button.targetGraphic.gameObject;

            if (!outlineTarget.TryGetComponent(out selectionOutline))
            {
                selectionOutline = outlineTarget.AddComponent<Outline>();
            }

            selectionOutline.effectColor = new Color(1f, 0.8f, 0.2f, 1f);
            selectionOutline.effectDistance = new Vector2(3f, 3f);
            selectionOutline.useGraphicAlpha = false;
            selectionOutline.enabled = false;
        }
    }
}
