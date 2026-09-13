using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class TurnManager : MonoBehaviour
{
    public Character CurrentTurnCharacter { get; private set; }
    private CharacterManager characterManager = null;

    [SerializeField]
    private GameObject turnText = null;

    [SerializeField]
    private GameObject endTurnButton = null;

    [SerializeField]
    private GameObject timeline = null;

    private void Awake()
    {
        characterManager = GetComponent<CharacterManager>();
    }

    private void Start()
    {
        StartNextTurn();
    }

    public void StartNextTurn()
    {
        var characters = characterManager.ActiveCharacters;

        // There should always be someone at 0 initiative. Advance time until someone hits 0
        int minInitiative = characters.Min(c => c.Initiative);
        if (minInitiative > 0)
        {
            foreach (var c in characters)
            {
                c.AdvanceInitiative(minInitiative);
            }
        }

        // Get character with lowest initiative
        CurrentTurnCharacter = characters
            .Where(c => c.Initiative == 0)
            .First();

        Debug.Log($"[TurnManager]: ---> Turn: {CurrentTurnCharacter.Name} (Team: {CurrentTurnCharacter.Team})");

        UpdateUserInterface();

        // Delegate turn execution to whichever controller is attached
        CurrentTurnCharacter.Controller.BeginTurn(CurrentTurnCharacter);
    }

    public void EndTurn(Character character, bool exhausted)
    {
        if (character != CurrentTurnCharacter)
        {
            return;
        }

        character.ResetInitiative(exhausted);
        StartNextTurn();
    }

    private void UpdateUserInterface()
    {
        if (turnText != null)
        {
            turnText.GetComponent<TMPro.TMP_Text>().text = $"{CurrentTurnCharacter.Name}'s Turn";
        }

        if (endTurnButton != null)
        {
            endTurnButton.GetComponent<Button>().interactable = CurrentTurnCharacter.Controller is PlayerController;
        }

        if (timeline != null)
        {
            timeline.GetComponent<TimelineController>().Refresh();
        }
    }

    public void EndPlayerTurnButtonClicked()
    {
        if (CurrentTurnCharacter.Controller is PlayerController pc)
        {
            pc.EndTurn();
        }
    }
}