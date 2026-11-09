using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class TurnManager : MonoBehaviour
{
    public Character CurrentTurnCharacter { get; private set; }

    public bool IsPlayersTurn {
        get
        {
            return CurrentTurnCharacter.Controller is PlayerController;
        }
    }

    private CharacterManager characterManager = null;

    [SerializeField]
    private GameObject turnText = null;

    [SerializeField]
    private GameObject endTurnButton = null;

    [SerializeField]
    private GameObject timeline = null;

    [SerializeField]
    HudController hudController = null;

    private AudioSource audio = null;

    private void Awake()
    {
        characterManager = GetComponent<CharacterManager>();
        audio = GetComponent<AudioSource>();
    }

    private void Start()
    {
        StartNextTurn();
    }

    public void StartNextTurn()
    {
        var characters = characterManager.ActiveCharacters.Where(c => c != null && !c.IsDefeated).ToList();

        if (characters == null || characters.Count == 0)
        {
            CurrentTurnCharacter = null;
            Debug.LogWarning("[TurnManager]: No active character!");
            return;
        }
        if (!characters.Any(c => c.Team == Team.Player))
        {
            CurrentTurnCharacter = null;

            Debug.Log("[TurnManager]: All players defeated. Combat ended.");

            if (turnText != null)
                turnText.GetComponent<TMPro.TMP_Text>().text = "Defeat";
            if (endTurnButton != null)
                endTurnButton.GetComponent<Button>().interactable = false;

            return;
        }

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
        if (character == null || character.IsDefeated)
            return;
        if (character != CurrentTurnCharacter)
            return;

        GridPlayer gridPlayer = character.GetComponent<GridPlayer>();
        if (gridPlayer != null && gridPlayer.pathVisualizer != null)
            gridPlayer.pathVisualizer.ClearPath();

        character.ResetInitiative(exhausted);

        if (audio != null)
            audio.Play();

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

        if (hudController != null)
        {
            hudController.Refresh();
        }
    }

    public void EndPlayerTurnButtonClicked()
    {
        if (CurrentTurnCharacter.Controller is PlayerController pc)
        {
            pc.EndTurn();
        }
    }

    public void SetDoubleActionPreview(Character character, bool doubleAction)
    {
        if (timeline != null)
        {
            TimelineController timelineController = timeline.GetComponent<TimelineController>();
            if (timelineController != null)
                timelineController.SetInitiativePreview(character, doubleAction);
        }
    }
}
