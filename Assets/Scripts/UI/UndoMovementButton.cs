using UnityEngine;
using UnityEngine.UI;

public class UndoMovementButton : MonoBehaviour
{
    private Button button;
    private TurnManager turnManager;

    private void Awake()
    {
        button = GetComponent<Button>();
        turnManager = FindAnyObjectByType<TurnManager>();
    }

    private void Update()
    {
        if (button == null)
            return;

        if (turnManager == null)
            turnManager = FindAnyObjectByType<TurnManager>();

        GridPlayer player = GetCurrentPlayer();
        button.interactable = player != null && player.CanUndoMovement;
    }

    public void UndoMovement()
    {
        GetCurrentPlayer()?.UndoMovement();
    }

    private GridPlayer GetCurrentPlayer()
    {
        Character character = turnManager != null ? turnManager.CurrentTurnCharacter : null;
        return character != null ? character.GetComponent<GridPlayer>() : null;
    }
}
