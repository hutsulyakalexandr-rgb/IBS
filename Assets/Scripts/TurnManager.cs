using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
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
    private bool combatEnded;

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
        if (combatEnded)
            return;

        var characters = characterManager.ActiveCharacters.Where(c => c != null && !c.IsDefeated).ToList();

        if (characters == null || characters.Count == 0)
        {
            CurrentTurnCharacter = null;
            Debug.LogWarning("[TurnManager]: No active character!");
            return;
        }
        if (!characters.Any(c => c.Team == Team.Player))
        {
            FinishDefeat();
            return;
        }

        if (!characters.Any(c => c.Team != Team.Player))
        {
            FinishVictory();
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

        // Damage over time can defeat a character before they get to act
        CurrentTurnCharacter.Statuses.OnTurnStarted();

        if (CurrentTurnCharacter.IsDefeated)
        {
            StartNextTurn();
            return;
        }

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

    /// <summary>Ends combat immediately if either side has been wiped out.</summary>
    public void CheckForCombatEnd()
    {
        if (combatEnded || characterManager == null)
            return;

        var characters = characterManager.ActiveCharacters.Where(c => c != null && !c.IsDefeated).ToList();
        if (!characters.Any(c => c.Team == Team.Player))
            FinishDefeat();
        else if (!characters.Any(c => c.Team != Team.Player))
            FinishVictory();
    }

    private void EndCombat(string resultText)
    {
        combatEnded = true;
        CurrentTurnCharacter = null;
        if (turnText != null)
            turnText.GetComponent<TMPro.TMP_Text>().text = resultText;
        if (endTurnButton != null)
            endTurnButton.GetComponent<Button>().interactable = false;
    }

    private void FinishVictory()
    {
        if (combatEnded)
            return;

        EndCombat("Victory");

        int completedLevel = LevelProgression.GetCurrentLevelNumber();
        if (completedLevel > 0)
            LevelProgression.CompleteLevel(completedLevel);

        bool hasNextLevel = completedLevel > 0 && completedLevel < 5;
        string title = hasNextLevel ? $"LEVEL {completedLevel} COMPLETE" : "VICTORY";
        string message = completedLevel == 5
            ? "You have completed every level."
            : hasNextLevel
                ? $"Level {completedLevel + 1} is now unlocked."
                : "All enemies have been defeated.";

        GameOverDialog dialog = FindGameOverDialog();
        if (dialog == null)
            return;

        if (hasNextLevel)
        {
            dialog.Show(true, title, message,
                "Continue", () => LevelProgression.LoadLevel(completedLevel + 1),
                "Main Menu", LevelProgression.LoadMainMenu);
        }
        else
        {
            dialog.Show(true, title, message,
                "Return to Menu", LevelProgression.LoadMainMenu);
        }
    }

    private void FinishDefeat()
    {
        if (combatEnded)
            return;

        Debug.Log("[TurnManager]: All players defeated. Combat ended.");
        EndCombat("Defeat");

        GameOverDialog dialog = FindGameOverDialog();
        if (dialog == null)
            return;

        dialog.Show(false, "DEFEAT", "Your party has fallen.",
            "Retry", RetryLevel,
            "Main Menu", LevelProgression.LoadMainMenu);
    }

    private GameOverDialog FindGameOverDialog()
    {
        GameOverDialog dialog = hudController != null ? hudController.GameOverDialog : null;
        if (dialog == null)
            dialog = FindAnyObjectByType<GameOverDialog>(FindObjectsInactive.Include);
        if (dialog == null)
            Debug.LogError("[TurnManager]: No GameOverDialog found. Add the Game Over Dialog prefab to the UI prefab.");
        return dialog;
    }

    private static void RetryLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().path);
    }
}
