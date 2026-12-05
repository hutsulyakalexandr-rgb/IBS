using UnityEngine;
using UnityEngine.InputSystem;

public class HudController : MonoBehaviour
{
    [SerializeField]
    TurnManager turnManager = null;

    [SerializeField]
    InfoPanelController infoPanelController = null;

    [SerializeField, Tooltip("Optional. Found among this HUD's children (including inactive) when unset.")]
    GameOverDialog gameOverDialog = null;

    private bool returnToMenuPromptOpen;

    public GameOverDialog GameOverDialog => gameOverDialog;

    void Awake()
    {
        CacheReferences();

        if (gameOverDialog == null)
            gameOverDialog = GetComponentInChildren<GameOverDialog>(true);

        // The dialog stays hidden until combat ends.
        if (gameOverDialog != null)
            gameOverDialog.Hide();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        CacheReferences();

        if (turnManager == null)
        {
            Debug.LogError("HudController: Could not find a Turn Manager");
        }

        if (infoPanelController == null)
            Debug.LogError("HudController: Could not find an InfoPanelController in the HUD.");
    }

    private void CacheReferences()
    {
        if (turnManager == null)
        {
            GameObject gameManager = GameObject.Find("Game Manager");
            if (gameManager != null)
                turnManager = gameManager.GetComponent<TurnManager>();
        }

        if (infoPanelController == null)
            infoPanelController = GetComponentInChildren<InfoPanelController>(true);
    }

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        if (returnToMenuPromptOpen)
        {
            CancelReturnToMenu();
            return;
        }

        if (gameOverDialog == null)
            gameOverDialog = FindAnyObjectByType<GameOverDialog>(FindObjectsInactive.Include);

        // The same dialog is already being used for victory or defeat.
        if (gameOverDialog == null || gameOverDialog.gameObject.activeSelf)
            return;

        returnToMenuPromptOpen = true;
        gameOverDialog.Show(false, "RETURN TO MAIN MENU?", "Are you sure you want to leave this level?",
            "Return", () => LevelProgression.LoadMainMenu(),
            "Cancel", CancelReturnToMenu, compactTitle: true);
    }

    public void Refresh()
    {
        CacheReferences();
        if (turnManager == null || infoPanelController == null)
        {
            Debug.LogError("HudController: Cannot refresh the turn UI because its references are missing.");
            return;
        }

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

    private void CancelReturnToMenu()
    {
        returnToMenuPromptOpen = false;
        if (gameOverDialog != null)
            gameOverDialog.Hide();
    }
}
