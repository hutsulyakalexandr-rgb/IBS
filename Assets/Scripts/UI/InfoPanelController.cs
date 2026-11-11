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

    public void Refresh(Character character)
    {
        if (character == null)
            return;

        characterNameText.text = character.Name;
        if (healthbar != null)
            healthbar.Owner = character;
        if (movementBar != null)
            movementBar.Owner = character;
        skillPanelController.Refresh(character);
    }
}
