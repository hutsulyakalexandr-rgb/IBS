using UnityEngine;
using UnityEngine.UI;

public class SkillPanelController : MonoBehaviour
{
    [SerializeField]
    Character CurrentCharacter;

    [SerializeField]
    GameObject[] skillPanels = null;

    [SerializeField]
    private GridHighlight gridHighlight;

    private Button[] buttons;
    private Outline[] selectionOutlines;
    private int lastSelectedSkillSlot = -1;

    private Image[] images = null;
    private TMPro.TMP_Text[] texts = null;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        images = new Image[skillPanels.Length];
        texts = new TMPro.TMP_Text[skillPanels.Length];

        for (var i = 0; i < skillPanels.Length; ++i)
        {
            images[i] = skillPanels[i].transform.Find("Image").GetComponent<Image>();
            texts[i] = skillPanels[i].GetComponentInChildren<TMPro.TMP_Text>();
        }

        buttons = new Button[skillPanels.Length];
        selectionOutlines = new Outline[skillPanels.Length];
        for (var i = 0; i < skillPanels.Length; ++i)
        {
            buttons[i] = skillPanels[i].GetComponent<Button>();
            if (buttons[i] == null)
            {
                Debug.LogWarning($"[SkillPanelController]: No Button component found on skill panel {i}");
                continue;
            }

            Graphic buttonGraphic = buttons[i].targetGraphic;
            if (buttonGraphic != null)
            {
                selectionOutlines[i] = buttonGraphic.GetComponent<Outline>();
                if (selectionOutlines[i] == null)
                    selectionOutlines[i] = buttonGraphic.gameObject.AddComponent<Outline>();

                selectionOutlines[i].effectColor = new Color(1f, 0.8f, 0.2f, 1f);
                selectionOutlines[i].effectDistance = new Vector2(3f, 3f);
                selectionOutlines[i].useGraphicAlpha = false;
                selectionOutlines[i].enabled = false;
            }

            int slotIndex = i;

            buttons[i].onClick.AddListener(() => gridHighlight.SelectedSkill(slotIndex));
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (gridHighlight == null || selectionOutlines == null)
            return;

        int selectedSlot = gridHighlight.SelectedSkillSlot;
        if (selectedSlot == lastSelectedSkillSlot)
            return;

        for (int i = 0; i < selectionOutlines.Length; ++i)
        {
            if (selectionOutlines[i] != null)
                selectionOutlines[i].enabled = i == selectedSlot;
        }

        lastSelectedSkillSlot = selectedSlot;
    }

    void Clear()
    {
        for (int i = 0; i < skillPanels.Length; ++i) {
            images[i].sprite = null;
            texts[i].text = "";
        }
    }

    void SetPanel(int i, SkillDefinition def, bool isPlayer = false)
    {
        // Null when a character has fewer than 3 skills
        if (def == null)
        {
            images[i].sprite = null;
            // For AI, this is an empty slot
            // For players, it is the stolen skill slot
            if (isPlayer) 
            {
                texts[i].text = "Unavailable. Kill a target to steal its skill";
            }
            else
            {
                texts[i].text = "";
            }
            return;
        }

        images[i].sprite = def.Image;
        string text = def.Description
            .Replace("{DMG_MIN}", def.DamageMin.ToString())
            .Replace("{DMG_MAX}", def.DamageMax.ToString());

        texts[i].text = text;
    }

    public void Refresh(Character character)
    {
        if (character == null)
        {
            Clear();
            return;
        }

        bool isPlayer = character.Controller is PlayerController;

        for (int i = 0; i < skillPanels.Length; ++i)
        {
            SkillDefinition skill = null;

            if (i < 2)
            {
                // First two panels display the character's base skills
                if (character.baseSkills != null && i < character.baseSkills.Length)
                    skill = character.baseSkills[i];
            }
            else if (i == 2 && isPlayer)
            {
                // Third panel displays the player's personal stolen skill
                skill = character.stolenSkill;
            }

            SetPanel(i, skill, isPlayer && i == 2);
        }
    }
}
