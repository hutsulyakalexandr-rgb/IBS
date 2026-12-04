using UnityEngine;

public class HudController : MonoBehaviour
{
    [SerializeField]
    TurnManager turnManager = null;

    [SerializeField]
    InfoPanelController infoPanelController = null;

    [SerializeField, Tooltip("Optional. Found among this HUD's children (including inactive) when unset.")]
    GameOverDialog gameOverDialog = null;

    public GameOverDialog GameOverDialog => gameOverDialog;

    void Awake()
    {
        if (gameOverDialog == null)
            gameOverDialog = GetComponentInChildren<GameOverDialog>(true);

        // The dialog stays hidden until combat ends.
        if (gameOverDialog != null)
            gameOverDialog.Hide();
    }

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

    public void PreviewCharacter(Character character)
    {
        if (character != null)
            infoPanelController.PreviewCharacter(character);
    }

    public void ClearCharacterPreview()
    {
        infoPanelController.ClearCharacterPreview();
    }
}
