using UnityEngine;

public class InfoPanelController : MonoBehaviour
{
    [SerializeField]
    TMPro.TMP_Text characterNameText = null;

    [SerializeField]
    SkillPanelController skillPanelController = null;

    [SerializeField]
    Healthbar healthbar = null;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Refresh(Character character)
    {
        characterNameText.text = character.Name;
        healthbar.Owner = character;
        skillPanelController.Refresh(character);
    }
}
