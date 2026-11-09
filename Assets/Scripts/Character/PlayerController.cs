using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PlayerController: MonoBehaviour, ITurnActor
{
    private Character currentCharacter = null;
    private bool isMyTurn = false;
    private TurnManager turnManager = null;
    private GridPlayer gridPlayer = null;

    // Awake runs before any other function
    private void Awake()
    {
        gridPlayer = GetComponent<GridPlayer>();
    }

    // A player can control multiple characters. The current one is passed in here
    public void BeginTurn(Character character)
    {
        currentCharacter = character;
        isMyTurn = true;
        turnManager = FindAnyObjectByType<TurnManager>();

        gridPlayer.ResetMovementPoints();
    }
    
    public void EndTurn(bool exhaustedSelf = false)
    {
        // Can only end turn when it is your turn
        if (!isMyTurn)
        {
            return;
        }

        // Can only end turn when not moving
        if (gridPlayer != null && gridPlayer.IsMoving())
        {
            Debug.Log("Cannot end turn while moving!");
            return;
        }

        isMyTurn = false;
        turnManager.EndTurn(currentCharacter, exhaustedSelf || (gridPlayer != null && gridPlayer.IsDoubleActionActive));
    }

    public bool IsMyTurn()
    {
        return isMyTurn;
    }

}
