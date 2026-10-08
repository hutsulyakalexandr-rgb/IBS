using UnityEngine;

public class HudController : MonoBehaviour
{
    [SerializeField]
    TurnManager turnManager = null;

    [SerializeField]
    InfoPanelController infoPanelController = null;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (turnManager == null)
        {
            turnManager = GameObject.Find("Game Manager").GetComponent<TurnManager>();
        }

        if (turnManager == null)
        {
            Debug.LogError("HudController: Could not find a Turn Manager");
        }

        if (infoPanelController == null)
        {
            infoPanelController = GetComponentInChildren<InfoPanelController>();
        }
    }

    public void Refresh()
    {
        infoPanelController.Refresh(turnManager.CurrentTurnCharacter);
    }
}
