using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class GameController : MonoBehaviour
{
    public List<Character> characters { get; private set; }
    public bool IsPlayersTurn { get; private set; }

    private Character currentTurnCharacter = null;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        characters = FindObjectsByType<Character>().ToList();
        
        // Use 0 here because we need the current turn's character
        SetActiveCharacter(DetermineNextTurnCharacter(0));
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    // Characters take turns one at a time so at any given time, only one should be active
    void SetActiveCharacter(Character character)
    {
        // If we are setting the active character to an AI controlled character,
        // then it needs to be informed that it is it's turn
        NpcController npc = character.GetComponent<NpcController>();
        if (npc != null)
        {
            //npc.BeginTurn();
            IsPlayersTurn = false;
        }
        // Player controlled. Maybe toggle some UI stuff
        else
        {
            IsPlayersTurn = true;
        }
    }

    // Handle any kind of rewards and stuff here? If not needed, we can merge the two functions
    void BeginCombatEnded()
    {

    }

    // Cleanup before moving to the next scene
    void EndCombatEnded()
    {
        // Combat is over. The GameController persists between scenes so we must remove all the enemies that will not advance to the next
        for (int i = characters.Count - 1; i >= 0; --i)
        {
            if (characters[i].GetComponent<NpcController>())
            {
                Destroy(characters[i].gameObject);
                characters.RemoveAt(i);
            }
        }
    }

    // Informs the game controller that the character has finished their turn
    // This needs to be called by the player controller and NPC controllers
    public void FinishTurn(Character caller)
    {
        // This shouldn't happen, but prevent a character from ending
        // the turn if it is not theirs to end
        if (currentTurnCharacter != caller)
        {
            return;
        }

        currentTurnCharacter.ResetInitiative();

        // Use 0 here because the current character has already had its initiative reset
        SetActiveCharacter(DetermineNextTurnCharacter(0));
    }

    // Get the character whose turn it is currently
    // Useful for the player controller since they can control multiple characters
    public Character WhoseTurnIsIt()
    {
        return currentTurnCharacter;
    }

    // Get the character whose turn it will be in however many turns from now.
    // 0 is generally this turn.
    // 1 is next turn.
    // This value will lose accuracy the futher ahead it goes since turns will mutate the game state
    // Ties are settled by whichever character was checked first
    public Character DetermineNextTurnCharacter(int turns = 1)
    {
        // Get a new sorted list of characters, return value stored in index turns
        // If turns exceeds the amount of characters in play, then wrap around.
        Character nextCharacter = characters
            .OrderBy(c => c.Initiative)
            .ToList()[turns % characters.Count];

        Debug.Log(string.Format("{0} will go next", nextCharacter.Name));
        return nextCharacter;
    }
}
