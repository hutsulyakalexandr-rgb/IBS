using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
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
            combatEnded = true;
            CurrentTurnCharacter = null;

            Debug.Log("[TurnManager]: All players defeated. Combat ended.");

            if (turnText != null)
                turnText.GetComponent<TMPro.TMP_Text>().text = "Defeat";
            if (endTurnButton != null)
                endTurnButton.GetComponent<Button>().interactable = false;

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

    public void CheckForVictory()
    {
        if (combatEnded || characterManager == null)
            return;

        var characters = characterManager.ActiveCharacters.Where(c => c != null && !c.IsDefeated).ToList();
        if (characters.Any(c => c.Team == Team.Player) && !characters.Any(c => c.Team != Team.Player))
            FinishVictory();
    }

    private void FinishVictory()
    {
        if (combatEnded)
            return;

        combatEnded = true;
        CurrentTurnCharacter = null;
        if (turnText != null)
            turnText.GetComponent<TMPro.TMP_Text>().text = "Victory";
        if (endTurnButton != null)
            endTurnButton.GetComponent<Button>().interactable = false;

        int completedLevel = LevelProgression.GetCurrentLevelNumber();
        if (completedLevel > 0)
            LevelProgression.CompleteLevel(completedLevel);
        ShowVictoryDialog(completedLevel);
    }

    private void ShowVictoryDialog(int completedLevel)
    {
        EnsureUIEventSystem();

        var canvasObject = new GameObject("Victory Dialog", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        var backdrop = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
        backdrop.transform.SetParent(canvasObject.transform, false);
        StretchToParent(backdrop.GetComponent<RectTransform>());
        var backdropImage = backdrop.GetComponent<Image>();
        backdropImage.color = new Color(0f, 0f, 0f, 0.72f);
        backdropImage.raycastTarget = true;

        var panelObject = new GameObject("Victory Panel", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(VerticalLayoutGroup));
        panelObject.transform.SetParent(backdrop.transform, false);
        var panelRect = panelObject.GetComponent<RectTransform>();
        SetCentered(panelRect);
        panelRect.sizeDelta = new Vector2(700f, 380f);
        panelObject.GetComponent<Image>().color = new Color(0.105f, 0.072f, 0.045f, 0.98f);
        var outline = panelObject.GetComponent<Outline>();
        outline.effectColor = new Color(0.69f, 0.49f, 0.22f, 1f);
        outline.effectDistance = new Vector2(3f, -3f);
        var layout = panelObject.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(36, 36, 36, 36);
        layout.spacing = 24f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        string title = completedLevel > 0 && completedLevel < 5
            ? $"LEVEL {completedLevel} COMPLETE"
            : "VICTORY";
        string message = completedLevel == 5
            ? "You have completed every level."
            : completedLevel > 0
                ? $"Level {completedLevel + 1} is now unlocked."
                : "All enemies have been defeated.";
        CreateDialogText(panelObject.transform, title, 42, 72f, new Color(0.91f, 0.79f, 0.52f, 1f));
        CreateDialogText(panelObject.transform, message, 28, 64f, Color.white);

        var buttonObject = new GameObject("Continue", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        buttonObject.transform.SetParent(panelObject.transform, false);
        buttonObject.GetComponent<LayoutElement>().preferredHeight = 72f;
        buttonObject.GetComponent<LayoutElement>().preferredWidth = 360f;
        buttonObject.GetComponent<Image>().color = new Color(0.38f, 0.25f, 0.1f, 1f);
        var button = buttonObject.GetComponent<Button>();
        button.targetGraphic = buttonObject.GetComponent<Image>();
        button.onClick.AddListener(() => ContinueAfterVictory(completedLevel));
        CreateDialogText(buttonObject.transform, completedLevel == 5 ? "Return to Menu" : "Continue", 30, 72f, new Color(1f, 0.9f, 0.65f, 1f));
    }

    private static void EnsureUIEventSystem()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
        {
            var eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
            eventSystem = eventSystemObject.GetComponent<EventSystem>();
        }

        var inputModule = eventSystem.GetComponent<InputSystemUIInputModule>();
        if (inputModule == null)
            eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
    }

    private static void CreateDialogText(Transform parent, string value, int fontSize, float height, Color color)
    {
        var textObject = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
        textObject.transform.SetParent(parent, false);
        var text = textObject.GetComponent<Text>();
        text.text = value;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.raycastTarget = false;
        textObject.GetComponent<LayoutElement>().preferredHeight = height;
        if (parent.GetComponent<LayoutGroup>() == null)
            StretchToParent(textObject.GetComponent<RectTransform>());
    }

    private static void ContinueAfterVictory(int completedLevel)
    {
        if (completedLevel > 0 && completedLevel < 5)
            LevelProgression.LoadLevel(completedLevel + 1);
        else
            LevelProgression.LoadMainMenu();
    }

    private static void StretchToParent(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }

    private static void SetCentered(RectTransform rectTransform)
    {
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.anchoredPosition = Vector2.zero;
    }
}
