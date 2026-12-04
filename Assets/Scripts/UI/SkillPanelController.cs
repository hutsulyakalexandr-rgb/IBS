using UnityEngine;

// Shows the current character's skills: their base skills, then the player's stolen skill.
// Decides which skill goes in which SkillSlotUI; each slot handles its own visuals
public class SkillPanelController : MonoBehaviour
{
    private const int StolenSkillSlot = 2;
    private const string StolenSkillLockedMessage = "Unavailable. Kill a target to steal its skill";

    [SerializeField] private GridHighlight gridHighlight = null;

    private SkillSlotUI[] slots = null;
    private int lastSelectedSlot = -1;
    private bool skillsAreSelectable = true;

    private void Awake()
    {
        // Slots are ordered by their position in the hierarchy
        slots = GetComponentsInChildren<SkillSlotUI>(true);

        if (slots.Length == 0)
        {
            Debug.LogWarning("[SkillPanelController]: No SkillSlotUI found in children");
        }

        for (int i = 0; i < slots.Length; ++i)
        {
            int slotIndex = i;
            slots[i].Clicked += () => gridHighlight.SelectedSkill(slotIndex);
        }
    }

    private void Update()
    {
        if (gridHighlight == null)
        {
            return;
        }

        int selectedSlot = gridHighlight.SelectedSkillSlot;
        if (!skillsAreSelectable)
        {
            foreach (SkillSlotUI slot in slots)
                slot.SetSelected(false);
            lastSelectedSlot = -1;
            return;
        }

        if (selectedSlot == lastSelectedSlot)
        {
            return;
        }

        for (int i = 0; i < slots.Length; ++i)
        {
            slots[i].SetSelected(i == selectedSlot);
        }

        lastSelectedSlot = selectedSlot;
    }

    public void Refresh(Character character, bool canSelectSkills = true)
    {
        skillsAreSelectable = canSelectSkills;
        if (character == null)
        {
            Clear();
            return;
        }

        bool isPlayer = character.Controller is PlayerController;

        for (int i = 0; i < slots.Length; ++i)
        {
            bool isStolenSkillSlot = isPlayer && i == StolenSkillSlot;
            SkillDefinition skill = isStolenSkillSlot ? character.stolenSkill : GetBaseSkill(character, i);

            if (skill != null)
            {
                slots[i].SetSkill(skill, canSelectSkills);
            }
            else
            {
                slots[i].SetEmpty(isStolenSkillSlot ? StolenSkillLockedMessage : string.Empty);
            }
        }
    }

    private void Clear()
    {
        foreach (SkillSlotUI slot in slots)
        {
            slot.SetEmpty(string.Empty);
        }
    }

    // Null when the character has no base skill for this slot
    private static SkillDefinition GetBaseSkill(Character character, int slot)
    {
        if (slot >= StolenSkillSlot || character.baseSkills == null || slot >= character.baseSkills.Length)
        {
            return null;
        }

        return character.baseSkills[slot];
    }
}
