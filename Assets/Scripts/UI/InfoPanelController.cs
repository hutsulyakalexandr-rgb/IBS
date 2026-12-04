using UnityEngine;

public class InfoPanelController : MonoBehaviour
{
    [SerializeField]
    TMPro.TMP_Text characterNameText = null;

    [SerializeField]
    SkillPanelController skillPanelController = null;

    [SerializeField]
    Healthbar healthbar = null;

    [SerializeField]
    Healthbar movementBar = null;

    private Character currentCharacter;
    private Character previewCharacter;

    public void Refresh(Character character)
    {
        currentCharacter = character;
        RefreshDisplayedCharacter();
    }

    public void PreviewCharacter(Character character)
    {
        previewCharacter = character;
        RefreshDisplayedCharacter();
    }

    public void ClearCharacterPreview()
    {
        previewCharacter = null;
        RefreshDisplayedCharacter();
    }

    private void RefreshDisplayedCharacter()
    {
        Character character = previewCharacter != null ? previewCharacter : currentCharacter;
        if (character == null)
            return;

        characterNameText.text = character.Name;
        if (healthbar != null)
            healthbar.Owner = character;
        if (movementBar != null)
            movementBar.Owner = character;
        bool canSelectSkills = previewCharacter == null && character.Controller is PlayerController;
        skillPanelController.Refresh(character, canSelectSkills);
    }
}
