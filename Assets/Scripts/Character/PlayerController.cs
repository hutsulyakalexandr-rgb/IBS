using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PlayerController: MonoBehaviour, ITurnActor
{
    private Character currentCharacter = null;
    private bool isMyTurn = false;
    private TurnManager turnManager = null;

    // A player can control multiple characters. The current one is passed in here
    public void BeginTurn(Character character)
    {
        currentCharacter = character;
        isMyTurn = true;
        turnManager = FindAnyObjectByType<TurnManager>();
    }
    
    public void EndTurn(bool exhaustedSelf = false)
    {
        // Can only end turn when it is your turn
        if (!isMyTurn)
        {
            return;
        }

        isMyTurn = false;
        turnManager.EndTurn(currentCharacter, false);
    }

}