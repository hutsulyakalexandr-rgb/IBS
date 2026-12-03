using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>Builds and controls the main and level selection menus.</summary>
public class MainMenuController : MonoBehaviour
{
    [Header("Background videos")]
    [SerializeField] private VideoClip mainMenuLoop;
    [SerializeField] private VideoClip alternateMainMenuLoop;
    [SerializeField] private VideoClip levelTransition;
    [SerializeField] private VideoClip levelMenuLoop;
    [SerializeField] private VideoClip startTransition;

    [Header("Menu behavior")]
    [SerializeField, Range(0f, 1f)] private float mainLoopChance = 0.75f;
    [SerializeField] private float idleHideDelay = 10f;
    [SerializeField] private float pointerRevealDistance = 300f;
    [SerializeField] private float fadeSpeed = 5f;

    private enum MenuPage { Main, Levels, Instructions, Credits }
    private enum VideoAction { None, EnterLevels, ReturnToMain, StartGame }

    private VideoPlayer videoPlayer;
    private AudioSource videoAudioSource;
    private RenderTexture videoTexture;
    private Canvas backgroundCanvas;
    private Canvas menuCanvas;
    private CanvasGroup menuGroup;
    private RectTransform menuPanel;
    private RectTransform mainMenuPanel;
    private RectTransform levelMenuPanel;
    private RectTransform instructionsMenuPanel;
    private RectTransform creditsMenuPanel;
    private ScrollRect instructionsScrollRect;
    private ScrollRect creditsScrollRect;
    private Button[] instructionButtons = Array.Empty<Button>();
    private Button[] creditsButtons = Array.Empty<Button>();
    private Button[] currentButtons = Array.Empty<Button>();
    private MenuPage currentPage;
    private VideoAction videoAction;
    private float lastPointerMotionTime;
    private Vector2 lastPointerPosition;
    private bool pointerPositionInitialized;
    private GameObject resetConfirmation;
    private bool menuVisible = true;
    private int keyboardSelection;
    private int hoveredButton = -1;
    private bool keyboardNavigationActive;
    private bool transitioning;
    private bool reverseTransition;
    private bool reverseSeekPending;
    private double reverseTime;
    private double reverseFrameDuration;
    private float nextReverseFrameTime;
    private float reverseSeekStartedAt;

    private void Awake()
    {
        LevelProgression.Load();
        CreateVideoBackground();
        CreateMenuCanvas();
        ShowMainMenu();
        lastPointerMotionTime = Time.unscaledTime;
    }

    private void Update()
    {
        HandlePointerVisibility();
        HandleKeyboardNavigation();

        if (transitioning && reverseTransition && reverseSeekPending &&
            Time.unscaledTime - reverseSeekStartedAt > 1.5f)
        {
            Debug.LogWarning("The video player could not seek through the transition backwards. Playing it forwards instead.");
            PlayTransitionForwards(videoPlayer);
        }

        if (transitioning && reverseTransition && !reverseSeekPending &&
            Time.unscaledTime >= nextReverseFrameTime)
        {
            if (reverseTime <= 0)
            {
                videoPlayer.seekCompleted -= OnReverseSeekCompleted;
                reverseTransition = false;
                FinishVideoAction();
            }
            else
            {
                reverseTime = Math.Max(0, reverseTime - reverseFrameDuration);
                reverseSeekPending = true;
                reverseSeekStartedAt = Time.unscaledTime;
                videoPlayer.time = reverseTime;
            }
        }

        if (menuGroup != null)
        {
            float target = menuVisible && !transitioning ? 1f : 0f;
            menuGroup.alpha = Mathf.MoveTowards(menuGroup.alpha, target, fadeSpeed * Time.unscaledDeltaTime);
            menuGroup.interactable = menuGroup.alpha > 0.95f && !transitioning;
            menuGroup.blocksRaycasts = menuGroup.interactable;
        }

        if (transitioning && !reverseTransition && !videoPlayer.isPlaying && videoPlayer.isPrepared)
            FinishVideoAction();
    }

    private void CreateVideoBackground()
    {
        videoTexture = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
        videoTexture.name = "Main Menu Video Texture";

        var backgroundObject = new GameObject("Menu Video Background", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(RawImage));
        backgroundCanvas = backgroundObject.GetComponent<Canvas>();
        backgroundCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        backgroundCanvas.sortingOrder = -10;
        var scaler = backgroundObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        var image = backgroundObject.GetComponent<RawImage>();
        image.texture = videoTexture;
        image.raycastTarget = false;
        StretchToParent(image.rectTransform);

        videoPlayer = gameObject.AddComponent<VideoPlayer>();
        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = false;
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.targetTexture = videoTexture;
        videoAudioSource = gameObject.AddComponent<AudioSource>();
        videoAudioSource.playOnAwake = false;
        videoAudioSource.spatialBlend = 0f;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
        videoPlayer.controlledAudioTrackCount = 1;
        videoPlayer.EnableAudioTrack(0, true);
        videoPlayer.SetTargetAudioSource(0, videoAudioSource);
        videoPlayer.waitForFirstFrame = true;
        videoPlayer.loopPointReached += OnVideoFinished;
        PlayMainMenuLoop();
    }

    private void CreateMenuCanvas()
    {
        // Keep the scene's existing canvas/event system intact; its old menu panel is hidden.
        foreach (Canvas canvas in FindObjectsByType<Canvas>())
        {
            if (canvas != backgroundCanvas)
                canvas.gameObject.SetActive(false);
        }

        var menuObject = new GameObject("Main Menu UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        menuCanvas = menuObject.GetComponent<Canvas>();
        menuCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        menuCanvas.sortingOrder = 10;
        var scaler = menuObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        menuGroup = menuObject.GetComponent<CanvasGroup>();
        menuGroup.alpha = 1f;

        var mainPanelObject = new GameObject("Main Menu Panel", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Shadow), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        mainPanelObject.transform.SetParent(menuObject.transform, false);
        mainMenuPanel = mainPanelObject.GetComponent<RectTransform>();
        SetCentered(mainMenuPanel);
        menuPanel = mainMenuPanel;
        ConfigureMainMenuPanel(mainPanelObject);

        var levelsPanelObject = new GameObject("Level Selection", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        levelsPanelObject.transform.SetParent(menuObject.transform, false);
        levelMenuPanel = levelsPanelObject.GetComponent<RectTransform>();
        SetCentered(levelMenuPanel);
        ConfigureLevelMenuPanel(levelsPanelObject);
        levelMenuPanel.gameObject.SetActive(false);

        var instructionsPanelObject = new GameObject("Instructions", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Shadow), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        instructionsPanelObject.transform.SetParent(menuObject.transform, false);
        instructionsMenuPanel = instructionsPanelObject.GetComponent<RectTransform>();
        SetCentered(instructionsMenuPanel);
        ConfigureMainMenuPanel(instructionsPanelObject);
        instructionsPanelObject.GetComponent<VerticalLayoutGroup>().enabled = false;
        instructionsPanelObject.GetComponent<ContentSizeFitter>().enabled = false;
        instructionsMenuPanel.sizeDelta = new Vector2(1420f, 960f);
        BuildInstructionsPage();
        instructionsMenuPanel.gameObject.SetActive(false);

        var creditsPanelObject = new GameObject("Credits", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Shadow), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        creditsPanelObject.transform.SetParent(menuObject.transform, false);
        creditsMenuPanel = creditsPanelObject.GetComponent<RectTransform>();
        SetCentered(creditsMenuPanel);
        ConfigureMainMenuPanel(creditsPanelObject);
        creditsPanelObject.GetComponent<VerticalLayoutGroup>().enabled = false;
        creditsPanelObject.GetComponent<ContentSizeFitter>().enabled = false;
        creditsMenuPanel.sizeDelta = new Vector2(1420f, 960f);
        BuildCreditsPage();
        creditsMenuPanel.gameObject.SetActive(false);
    }

    private void ShowMainMenu()
    {
        currentPage = MenuPage.Main;
        levelMenuPanel.gameObject.SetActive(false);
        instructionsMenuPanel.gameObject.SetActive(false);
        creditsMenuPanel.gameObject.SetActive(false);
        mainMenuPanel.gameObject.SetActive(true);
        menuPanel = mainMenuPanel;
        ReplaceButtons(new[] { "Start", "Levels", "Instructions", "Credits", "Reset Progress", "Exit" }, new[] { true, true, true, true, true, true });
        SetMenuVisible(true);
    }

    private void ShowLevelMenu()
    {
        currentPage = MenuPage.Levels;
        mainMenuPanel.gameObject.SetActive(false);
        levelMenuPanel.gameObject.SetActive(true);
        instructionsMenuPanel.gameObject.SetActive(false);
        creditsMenuPanel.gameObject.SetActive(false);
        menuPanel = levelMenuPanel;
        ReplaceButtons(
            new[] { "Level 1", "Level 2", "Level 3", "Level 4", "Level 5", "Return" },
            new[]
            {
                LevelProgression.IsUnlocked(1), LevelProgression.IsUnlocked(2),
                LevelProgression.IsUnlocked(3), LevelProgression.IsUnlocked(4),
                LevelProgression.IsUnlocked(5), true
            });
        SetMenuVisible(true);
    }

    private void ShowCredits()
    {
        currentPage = MenuPage.Credits;
        mainMenuPanel.gameObject.SetActive(false);
        levelMenuPanel.gameObject.SetActive(false);
        instructionsMenuPanel.gameObject.SetActive(false);
        creditsMenuPanel.gameObject.SetActive(true);
        menuPanel = creditsMenuPanel;
        currentButtons = creditsButtons;
        keyboardSelection = 0;
        keyboardNavigationActive = false;
        hoveredButton = -1;
        creditsScrollRect.verticalNormalizedPosition = 1f;
        ConfigureNavigation();
        SelectKeyboardButton();
        SetMenuVisible(true);
    }

    private void ShowInstructions()
    {
        currentPage = MenuPage.Instructions;
        mainMenuPanel.gameObject.SetActive(false);
        levelMenuPanel.gameObject.SetActive(false);
        creditsMenuPanel.gameObject.SetActive(false);
        instructionsMenuPanel.gameObject.SetActive(true);
        menuPanel = instructionsMenuPanel;
        currentButtons = instructionButtons;
        keyboardSelection = 0;
        keyboardNavigationActive = false;
        hoveredButton = -1;
        instructionsScrollRect.verticalNormalizedPosition = 1f;
        ConfigureNavigation();
        SelectKeyboardButton();
        SetMenuVisible(true);
    }

    private void ReplaceButtons(string[] labels, bool[] enabled)
    {
        foreach (Transform child in menuPanel)
            Destroy(child.gameObject);

        currentButtons = new Button[labels.Length];

        Transform[] parents = new Transform[labels.Length];
        if (currentPage == MenuPage.Main)
        {
            AddMenuHeading("MAIN MENU");
            for (int index = 0; index < labels.Length; index++)
                parents[index] = menuPanel;
        }
        else if (currentPage == MenuPage.Levels)
        {
            Transform firstColumn = CreateMenuColumn("Levels 1-3", 380f);
            Transform secondColumn = CreateMenuColumn("Levels 4-5 and Return", 380f);
            for (int index = 0; index < labels.Length; index++)
                parents[index] = index < 3 ? firstColumn : secondColumn;
        }

        for (int index = 0; index < labels.Length; index++)
        {
            int capturedIndex = index;
            var buttonObject = new GameObject(labels[index], typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            buttonObject.transform.SetParent(parents[index], false);
            var buttonImage = buttonObject.GetComponent<Image>();
            buttonImage.color = Color.clear;
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonImage;
            button.transition = Selectable.Transition.None;
            button.interactable = enabled[index];
            buttonImage.raycastTarget = true;
            var element = buttonObject.GetComponent<LayoutElement>();
            element.preferredHeight = currentPage == MenuPage.Main ? 72f : 66f;
            if (currentPage == MenuPage.Main)
                element.preferredWidth = 460f;
            var textObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(buttonObject.transform, false);
            var text = textObject.GetComponent<Text>();
            text.text = labels[index];
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = currentPage == MenuPage.Main ? 38 : 34;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = enabled[index] ? new Color(0.91f, 0.79f, 0.52f, 1f) : new Color(0.48f, 0.45f, 0.39f, 1f);
            text.raycastTarget = false;
            var textOutline = textObject.AddComponent<Outline>();
            textOutline.effectColor = new Color(0.12f, 0.075f, 0.035f, 0.95f);
            textOutline.effectDistance = new Vector2(1.5f, -1.5f);
            var engravedEdge = textObject.AddComponent<Shadow>();
            engravedEdge.effectColor = new Color(0.76f, 0.57f, 0.26f, 0.6f);
            engravedEdge.effectDistance = new Vector2(-1f, 1f);
            StretchToParent(text.rectTransform);
            button.onClick.AddListener(() => SelectOption(capturedIndex));
            currentButtons[index] = button;
        }

        ConfigureNavigation();
        keyboardSelection = FindFirstEnabledButton();
        keyboardNavigationActive = false;
        hoveredButton = -1;
        SelectKeyboardButton();
    }

    private void BuildInstructionsPage()
    {
        var headingObject = new GameObject("Instructions Heading", typeof(RectTransform), typeof(Text));
        headingObject.transform.SetParent(instructionsMenuPanel, false);
        var headingRect = headingObject.GetComponent<RectTransform>();
        headingRect.anchorMin = new Vector2(0.05f, 0.88f);
        headingRect.anchorMax = new Vector2(0.95f, 0.98f);
        headingRect.offsetMin = Vector2.zero;
        headingRect.offsetMax = Vector2.zero;
        var heading = headingObject.GetComponent<Text>();
        heading.text = "HOW TO PLAY";
        heading.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        heading.fontSize = 42;
        heading.fontStyle = FontStyle.Bold;
        heading.alignment = TextAnchor.MiddleCenter;
        heading.color = new Color(0.86f, 0.68f, 0.37f, 1f);
        heading.raycastTarget = false;
        var headingOutline = headingObject.AddComponent<Outline>();
        headingOutline.effectColor = new Color(0.09f, 0.055f, 0.03f, 1f);
        headingOutline.effectDistance = new Vector2(1f, -1f);

        var viewportObject = new GameObject("Instructions Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
        viewportObject.transform.SetParent(instructionsMenuPanel, false);
        var viewport = viewportObject.GetComponent<RectTransform>();
        viewport.anchorMin = new Vector2(0.06f, 0.14f);
        viewport.anchorMax = new Vector2(0.94f, 0.86f);
        viewport.offsetMin = Vector2.zero;
        viewport.offsetMax = Vector2.zero;
        var viewportImage = viewportObject.GetComponent<Image>();
        viewportImage.color = new Color(0.035f, 0.024f, 0.016f, 0.72f);
        instructionsScrollRect = viewportObject.GetComponent<ScrollRect>();
        instructionsScrollRect.viewport = viewport;
        instructionsScrollRect.horizontal = false;
        instructionsScrollRect.vertical = true;
        instructionsScrollRect.movementType = ScrollRect.MovementType.Clamped;
        instructionsScrollRect.scrollSensitivity = 48f;

        var contentObject = new GameObject("Instructions Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        contentObject.transform.SetParent(viewport, false);
        var contentRect = contentObject.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = Vector2.zero;
        var contentLayout = contentObject.GetComponent<VerticalLayoutGroup>();
        contentLayout.padding = new RectOffset(34, 34, 28, 34);
        contentLayout.spacing = 22f;
        contentLayout.childAlignment = TextAnchor.UpperLeft;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;
        var contentFitter = contentObject.GetComponent<ContentSizeFitter>();
        contentFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var textObject = new GameObject("Instructions Text", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
        textObject.transform.SetParent(contentObject.transform, false);
        var text = textObject.GetComponent<Text>();
        text.text = "GET STARTED\nTake turns controlling your squad. The timeline shows who acts next. Defeat every enemy to win.\n\n" +
            "MOVE\nClick a reachable tile to follow the highlighted path. Characters usually have 5 movement points per turn. You can undo movement before taking an action.\n\n" +
            "USE SKILLS\nSelect one of the active character's skill icons, then click a valid target or tile in range. Skills can damage enemies, support allies, or affect an area. Characters normally have 1 action point per turn. Click End Turn when you are done.\n\n" +
            "MANAGE YOUR TURN\nSpending beyond your normal movement or action points triggers a double action and delays that character's next turn. Watch the initiative timeline.\n\n" +
            "MATCHUPS\nDagger beats Archer, Archer beats Polearm, and Polearm beats Dagger. Strong matchups deal more damage; weak matchups deal less.\n\n" +
            "STEAL SKILLS\nSome enemies leave a skill when defeated. The player who defeats them gains it in the third skill slot. Check skill descriptions and range in the HUD.";
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 30;
        text.lineSpacing = 1.12f;
        text.alignment = TextAnchor.UpperLeft;
        text.color = new Color(0.93f, 0.87f, 0.72f, 1f);
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        textObject.GetComponent<LayoutElement>().flexibleHeight = 0f;
        instructionsScrollRect.content = contentRect;

        var backObject = new GameObject("Back", typeof(RectTransform), typeof(Image), typeof(Button));
        backObject.transform.SetParent(instructionsMenuPanel, false);
        var backRect = backObject.GetComponent<RectTransform>();
        backRect.anchorMin = new Vector2(0.39f, 0.025f);
        backRect.anchorMax = new Vector2(0.61f, 0.115f);
        backRect.offsetMin = Vector2.zero;
        backRect.offsetMax = Vector2.zero;
        var backImage = backObject.GetComponent<Image>();
        backImage.color = Color.clear;
        var backButton = backObject.GetComponent<Button>();
        backButton.targetGraphic = backImage;
        backButton.transition = Selectable.Transition.None;
        backButton.onClick.AddListener(() => SelectOption(0));
        var backTextObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
        backTextObject.transform.SetParent(backObject.transform, false);
        var backText = backTextObject.GetComponent<Text>();
        backText.text = "Back";
        backText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        backText.fontSize = 34;
        backText.fontStyle = FontStyle.Bold;
        backText.alignment = TextAnchor.MiddleCenter;
        backText.color = new Color(0.91f, 0.79f, 0.52f, 1f);
        backText.raycastTarget = false;
        StretchToParent(backText.rectTransform);
        var backOutline = backTextObject.AddComponent<Outline>();
        backOutline.effectColor = new Color(0.12f, 0.075f, 0.035f, 0.95f);
        backOutline.effectDistance = new Vector2(1.5f, -1.5f);
        backObject.AddComponent<Shadow>().effectDistance = new Vector2(8f, -8f);
        instructionButtons = new[] { backButton };
    }

    private void BuildCreditsPage()
    {
        AddCreditsHeading("CREDITS");

        var viewportObject = new GameObject("Credits Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
        viewportObject.transform.SetParent(creditsMenuPanel, false);
        var viewport = viewportObject.GetComponent<RectTransform>();
        viewport.anchorMin = new Vector2(0.06f, 0.14f);
        viewport.anchorMax = new Vector2(0.94f, 0.86f);
        viewport.offsetMin = Vector2.zero;
        viewport.offsetMax = Vector2.zero;
        viewportObject.GetComponent<Image>().color = new Color(0.035f, 0.024f, 0.016f, 0.72f);
        creditsScrollRect = viewportObject.GetComponent<ScrollRect>();
        creditsScrollRect.viewport = viewport;
        creditsScrollRect.horizontal = false;
        creditsScrollRect.vertical = true;
        creditsScrollRect.movementType = ScrollRect.MovementType.Clamped;
        creditsScrollRect.scrollSensitivity = 48f;

        var contentObject = new GameObject("Credits Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        contentObject.transform.SetParent(viewport, false);
        var contentRect = contentObject.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = Vector2.zero;
        var contentLayout = contentObject.GetComponent<VerticalLayoutGroup>();
        contentLayout.padding = new RectOffset(34, 34, 28, 34);
        contentLayout.childAlignment = TextAnchor.UpperLeft;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;
        var contentFitter = contentObject.GetComponent<ContentSizeFitter>();
        contentFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var bodyObject = new GameObject("Credits Text", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
        bodyObject.transform.SetParent(contentObject.transform, false);
        var body = bodyObject.GetComponent<Text>();
        body.text = FormatCreditsDocument(LoadCreditsDocument());
        body.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        body.fontSize = 30;
        body.lineSpacing = 1.12f;
        body.alignment = TextAnchor.UpperLeft;
        body.color = new Color(0.93f, 0.87f, 0.72f, 1f);
        body.horizontalOverflow = HorizontalWrapMode.Wrap;
        body.verticalOverflow = VerticalWrapMode.Truncate;
        body.raycastTarget = false;
        creditsScrollRect.content = contentRect;

        var backButton = CreateCreditsBackButton();
        creditsButtons = new[] { backButton };
    }

    private void AddCreditsHeading(string title)
    {
        var headingObject = new GameObject("Credits Heading", typeof(RectTransform), typeof(Text));
        headingObject.transform.SetParent(creditsMenuPanel, false);
        var headingRect = headingObject.GetComponent<RectTransform>();
        headingRect.anchorMin = new Vector2(0.05f, 0.88f);
        headingRect.anchorMax = new Vector2(0.95f, 0.98f);
        headingRect.offsetMin = Vector2.zero;
        headingRect.offsetMax = Vector2.zero;
        var heading = headingObject.GetComponent<Text>();
        heading.text = title;
        heading.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        heading.fontSize = 42;
        heading.fontStyle = FontStyle.Bold;
        heading.alignment = TextAnchor.MiddleCenter;
        heading.color = new Color(0.86f, 0.68f, 0.37f, 1f);
        heading.raycastTarget = false;
        var outline = headingObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.09f, 0.055f, 0.03f, 1f);
        outline.effectDistance = new Vector2(1f, -1f);
    }

    private string LoadCreditsDocument()
    {
        TextAsset credits = Resources.Load<TextAsset>("Credits");
        if (credits == null)
        {
            Debug.LogWarning("Credits.txt was not found at Assets/Resources/Credits.txt.");
            return "# Contributors\n# Assets";
        }

        return credits.text;
    }

    private static string FormatCreditsDocument(string document)
    {
        var formatted = new StringBuilder();
        foreach (string rawLine in document.Replace("\r", string.Empty).Split('\n'))
        {
            string line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith("//", StringComparison.Ordinal))
                continue;

            if (line.StartsWith("#", StringComparison.Ordinal))
            {
                string section = line.TrimStart('#', ' ').ToUpperInvariant();
                formatted.Append("<b><size=38>").Append(section).Append("</size></b>\n\n");
                continue;
            }

            int separator = line.IndexOf('|');
            if (separator >= 0)
            {
                string name = line.Substring(0, separator).Trim();
                string contribution = line.Substring(separator + 1).Trim();
                formatted.Append("<b><size=34>").Append(name).Append("</size></b>\n")
                    .Append(contribution).Append("\n\n");
            }
            else
            {
                formatted.Append(line).Append("\n\n");
            }
        }

        return formatted.ToString();
    }

    private Button CreateCreditsBackButton()
    {
        var buttonObject = new GameObject("Back", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(creditsMenuPanel, false);
        var rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.39f, 0.025f);
        rect.anchorMax = new Vector2(0.61f, 0.115f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        var image = buttonObject.GetComponent<Image>();
        image.color = Color.clear;
        var button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => SelectOption(0));
        var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
        labelObject.transform.SetParent(buttonObject.transform, false);
        var label = labelObject.GetComponent<Text>();
        label.text = "Back";
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 34;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color(0.91f, 0.79f, 0.52f, 1f);
        label.raycastTarget = false;
        StretchToParent(label.rectTransform);
        var outline = labelObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.12f, 0.075f, 0.035f, 0.95f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
        buttonObject.AddComponent<Shadow>().effectDistance = new Vector2(8f, -8f);
        return button;
    }

    private void ConfigureMainMenuPanel(GameObject panelObject)
    {
        var image = panelObject.GetComponent<Image>();
        image.color = new Color(0.105f, 0.072f, 0.045f, 0.94f);
        image.raycastTarget = false;
        var outline = panelObject.GetComponent<Outline>();
        outline.effectColor = new Color(0.69f, 0.49f, 0.22f, 0.95f);
        outline.effectDistance = new Vector2(3f, -3f);
        var shadow = panelObject.GetComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.7f);
        shadow.effectDistance = new Vector2(8f, -8f);
        var vertical = panelObject.GetComponent<VerticalLayoutGroup>();
        vertical.padding = new RectOffset(42, 42, 28, 30);
        vertical.spacing = 8f;
        vertical.childAlignment = TextAnchor.MiddleCenter;
        vertical.childControlWidth = true;
        vertical.childControlHeight = false;
        vertical.childForceExpandWidth = true;
        vertical.childForceExpandHeight = false;
        var fitter = panelObject.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private void ConfigureLevelMenuPanel(GameObject panelObject)
    {
        var horizontal = panelObject.GetComponent<HorizontalLayoutGroup>();
        horizontal.padding = new RectOffset(0, 0, 0, 0);
        horizontal.spacing = 50f;
        horizontal.childAlignment = TextAnchor.MiddleCenter;
        horizontal.childControlWidth = true;
        horizontal.childControlHeight = false;
        horizontal.childForceExpandWidth = false;
        horizontal.childForceExpandHeight = false;
        var fitter = panelObject.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private static void SetCentered(RectTransform rectTransform)
    {
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.anchoredPosition = Vector2.zero;
    }

    private void AddMenuHeading(string label)
    {
        var headingObject = new GameObject("Menu Heading", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
        headingObject.transform.SetParent(menuPanel, false);
        var heading = headingObject.GetComponent<Text>();
        heading.text = label;
        heading.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        heading.fontSize = 28;
        heading.fontStyle = FontStyle.Bold;
        heading.alignment = TextAnchor.MiddleCenter;
        heading.color = new Color(0.78f, 0.59f, 0.29f, 1f);
        heading.raycastTarget = false;
        var headingOutline = headingObject.AddComponent<Outline>();
        headingOutline.effectColor = new Color(0.09f, 0.055f, 0.03f, 1f);
        headingOutline.effectDistance = new Vector2(1f, -1f);
        var headingLayout = headingObject.GetComponent<LayoutElement>();
        headingLayout.preferredHeight = 54f;
        headingLayout.preferredWidth = 460f;
    }

    private Transform CreateMenuColumn(string name, float preferredWidth)
    {
        var columnObject = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        columnObject.transform.SetParent(menuPanel, false);
        var layout = columnObject.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        var fitter = columnObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        columnObject.GetComponent<LayoutElement>().preferredWidth = preferredWidth;
        return columnObject.transform;
    }

    private void ConfigureNavigation()
    {
        for (int index = 0; index < currentButtons.Length; index++)
        {
            // Arrow keys are handled below so the UI module cannot move twice per key press.
            currentButtons[index].navigation = new Navigation { mode = Navigation.Mode.None };
        }
    }

    private int FindEnabledButton(int from, int direction)
    {
        for (int step = 1; step <= currentButtons.Length; step++)
        {
            int candidate = (from + direction * step + currentButtons.Length) % currentButtons.Length;
            if (currentButtons[candidate].interactable)
                return candidate;
        }
        return -1;
    }

    private int FindFirstEnabledButton()
    {
        for (int index = 0; index < currentButtons.Length; index++)
            if (currentButtons[index].interactable)
                return index;
        return -1;
    }

    private void HandleKeyboardNavigation()
    {
        if (transitioning || Keyboard.current == null)
            return;

        if (currentPage == MenuPage.Instructions || currentPage == MenuPage.Credits)
        {
            ScrollRect activeScrollRect = currentPage == MenuPage.Instructions ? instructionsScrollRect : creditsScrollRect;
            float scrollPosition = activeScrollRect.verticalNormalizedPosition;
            if (Keyboard.current.upArrowKey.wasPressedThisFrame)
                scrollPosition += 0.08f;
            else if (Keyboard.current.downArrowKey.wasPressedThisFrame)
                scrollPosition -= 0.08f;
            else if (Keyboard.current.pageUpKey.wasPressedThisFrame)
                scrollPosition += 0.65f;
            else if (Keyboard.current.pageDownKey.wasPressedThisFrame)
                scrollPosition -= 0.65f;
            else if (Keyboard.current.homeKey.wasPressedThisFrame)
                scrollPosition = 1f;
            else if (Keyboard.current.endKey.wasPressedThisFrame)
                scrollPosition = 0f;

            activeScrollRect.verticalNormalizedPosition = Mathf.Clamp01(scrollPosition);
        }

        bool moved = false;
        if (Keyboard.current.upArrowKey.wasPressedThisFrame)
        {
            keyboardSelection = FindEnabledButton(keyboardSelection, -1);
            moved = true;
        }
        else if (Keyboard.current.downArrowKey.wasPressedThisFrame)
        {
            keyboardSelection = FindEnabledButton(keyboardSelection, 1);
            moved = true;
        }

        if (moved)
        {
            keyboardNavigationActive = true;
            hoveredButton = -1;
            SetMenuVisible(true);
            SelectKeyboardButton();
        }

        if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame)
        {
            keyboardNavigationActive = true;
            hoveredButton = -1;
            SetMenuVisible(true);
            SelectKeyboardButton();
            if (keyboardSelection >= 0)
                currentButtons[keyboardSelection].onClick.Invoke();
        }
    }

    private void SelectKeyboardButton()
    {
        if (keyboardSelection >= 0 && currentButtons[keyboardSelection].interactable && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(currentButtons[keyboardSelection].gameObject);
        RefreshButtonVisuals();
    }

    private void RefreshButtonVisuals()
    {
        for (int index = 0; index < currentButtons.Length; index++)
        {
            bool hasHover = !keyboardNavigationActive && hoveredButton >= 0;
            bool active = currentButtons[index].interactable &&
                          (hasHover ? index == hoveredButton : index == keyboardSelection);
            var image = currentButtons[index].GetComponent<Image>();
            var text = currentButtons[index].GetComponentInChildren<Text>();
            image.color = active
                ? new Color(0.76f, 0.54f, 0.2f, currentPage == MenuPage.Main ? 0.32f : 0.2f)
                : Color.clear;
            if (text != null)
            {
                if (!currentButtons[index].interactable)
                    text.color = new Color(0.48f, 0.45f, 0.39f, 1f);
                else
                    text.color = active
                        ? new Color(1f, 0.9f, 0.65f, 1f)
                        : new Color(0.91f, 0.79f, 0.52f, 1f);
            }
        }
    }

    private void HandlePointerVisibility()
    {
        if (Mouse.current == null || transitioning)
            return;

        Vector2 position = Mouse.current.position.ReadValue();
        bool pointerMoved = !pointerPositionInitialized || Vector2.Distance(position, lastPointerPosition) > 0.5f;
        if (pointerMoved)
        {
            keyboardNavigationActive = false;
            pointerPositionInitialized = true;
            lastPointerPosition = position;
            lastPointerMotionTime = Time.unscaledTime;
            bool nearPanel = RectTransformUtility.RectangleContainsScreenPoint(menuPanel, position, null) ||
                             Vector2.Distance(position, RectTransformUtility.WorldToScreenPoint(null, menuPanel.position)) <= pointerRevealDistance;
            SetMenuVisible(nearPanel);
        }

        int nextHoveredButton = -1;
        for (int index = 0; !keyboardNavigationActive && index < currentButtons.Length; index++)
        {
            if (currentButtons[index].interactable &&
                RectTransformUtility.RectangleContainsScreenPoint(currentButtons[index].transform as RectTransform, position, null))
            {
                nextHoveredButton = index;
                break;
            }
        }
        if (hoveredButton != nextHoveredButton)
        {
            hoveredButton = nextHoveredButton;
            RefreshButtonVisuals();
        }

        if (!pointerMoved && Time.unscaledTime - lastPointerMotionTime >= idleHideDelay)
        {
            SetMenuVisible(false);
        }
    }

    private void SelectOption(int index)
    {
        if (transitioning || index < 0 || index >= currentButtons.Length || !currentButtons[index].interactable)
            return;

        if (resetConfirmation != null)
            return;

        if (currentPage == MenuPage.Main && index == 4)
        {
            ShowResetConfirmation();
            return;
        }

        if (currentPage == MenuPage.Main && index == 3)
        {
            ShowCredits();
            return;
        }

        if (currentPage == MenuPage.Main && index == 2)
        {
            ShowInstructions();
            return;
        }

        if (currentPage == MenuPage.Instructions || currentPage == MenuPage.Credits)
        {
            ShowMainMenu();
            return;
        }

        SetMenuVisible(false);
        if (currentPage == MenuPage.Main)
        {
            switch (index)
            {
                case 0: BeginTransition(startTransition, VideoAction.StartGame, false); break;
                case 1: BeginTransition(levelTransition, VideoAction.EnterLevels, false); break;
                case 5: ExitGameButtonClicked(); break;
            }
            return;
        }

        if (index == 5)
        {
            BeginTransition(levelTransition, VideoAction.ReturnToMain, true);
            return;
        }

        LevelProgression.LoadLevel(index + 1);
    }

    private void ShowResetConfirmation()
    {
        resetConfirmation = new GameObject("Reset Progress Confirmation", typeof(RectTransform), typeof(Image));
        resetConfirmation.transform.SetParent(menuCanvas.transform, false);
        RectTransform overlayRect = resetConfirmation.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        Image overlayImage = resetConfirmation.GetComponent<Image>();
        overlayImage.color = new Color(0f, 0f, 0f, 0.72f);
        overlayImage.raycastTarget = true;

        var panelObject = new GameObject("Confirmation Panel", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        panelObject.transform.SetParent(resetConfirmation.transform, false);
        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        SetCentered(panelRect);
        panelRect.sizeDelta = new Vector2(720f, 340f);
        Image panelImage = panelObject.GetComponent<Image>();
        panelImage.color = new Color(0.105f, 0.072f, 0.045f, 1f);
        var panelOutline = panelObject.AddComponent<Outline>();
        panelOutline.effectColor = new Color(0.69f, 0.49f, 0.22f, 0.95f);
        panelOutline.effectDistance = new Vector2(3f, -3f);
        VerticalLayoutGroup layout = panelObject.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(42, 42, 38, 32);
        layout.spacing = 24f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var messageObject = new GameObject("Confirmation Message", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
        messageObject.transform.SetParent(panelObject.transform, false);
        Text message = messageObject.GetComponent<Text>();
        message.text = "Reset all progress?\nOnly Level 1 will remain unlocked, and stolen skill checkpoints will be cleared.";
        message.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        message.fontSize = 30;
        message.alignment = TextAnchor.MiddleCenter;
        message.color = new Color(0.95f, 0.9f, 0.79f, 1f);
        message.raycastTarget = false;
        messageObject.GetComponent<LayoutElement>().preferredHeight = 130f;

        var buttonsObject = new GameObject("Confirmation Buttons", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        buttonsObject.transform.SetParent(panelObject.transform, false);
        var buttonsLayout = buttonsObject.GetComponent<HorizontalLayoutGroup>();
        buttonsLayout.spacing = 24f;
        buttonsLayout.childAlignment = TextAnchor.MiddleCenter;
        buttonsLayout.childControlWidth = true;
        buttonsLayout.childControlHeight = true;
        buttonsLayout.childForceExpandWidth = true;
        buttonsLayout.childForceExpandHeight = true;
        buttonsObject.GetComponent<LayoutElement>().preferredHeight = 76f;

        Button confirm = CreateConfirmationButton("Reset", buttonsObject.transform, new Color(0.48f, 0.12f, 0.08f, 1f));
        Button cancel = CreateConfirmationButton("Cancel", buttonsObject.transform, new Color(0.28f, 0.2f, 0.12f, 1f));
        confirm.onClick.AddListener(ConfirmResetProgress);
        cancel.onClick.AddListener(CloseResetConfirmation);

        currentButtons = new[] { confirm, cancel };
        keyboardSelection = 1;
        keyboardNavigationActive = true;
        SelectKeyboardButton();
    }

    private Button CreateConfirmationButton(string label, Transform parent, Color color)
    {
        var buttonObject = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        buttonObject.transform.SetParent(parent, false);
        Image image = buttonObject.GetComponent<Image>();
        image.color = color;
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        buttonObject.GetComponent<LayoutElement>().preferredHeight = 72f;

        var textObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(buttonObject.transform, false);
        Text text = textObject.GetComponent<Text>();
        text.text = label;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 30;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(0.95f, 0.86f, 0.67f, 1f);
        text.raycastTarget = false;
        StretchToParent(text.rectTransform);
        return button;
    }

    private void CloseResetConfirmation()
    {
        if (resetConfirmation != null)
            Destroy(resetConfirmation);
        resetConfirmation = null;
        ShowMainMenu();
    }

    private void ConfirmResetProgress()
    {
        if (resetConfirmation != null)
            Destroy(resetConfirmation);
        resetConfirmation = null;
        LevelProgression.ResetProgress();
        ShowMainMenu();
    }

    private void BeginTransition(VideoClip clip, VideoAction action, bool reverse)
    {
        if (clip == null)
        {
            Debug.LogError($"Cannot play menu transition for {action}: its VideoClip is not assigned.");
            SetMenuVisible(true);
            return;
        }

        transitioning = true;
        reverseTransition = reverse;
        reverseSeekPending = false;
        videoAction = action;
        videoPlayer.Stop();
        videoPlayer.clip = clip;
        videoPlayer.isLooping = false;
        videoPlayer.playbackSpeed = 1f;
        videoPlayer.prepareCompleted -= OnTransitionPrepared;
        videoPlayer.prepareCompleted += OnTransitionPrepared;
        videoPlayer.Prepare();
    }

    private void OnTransitionPrepared(VideoPlayer source)
    {
        source.prepareCompleted -= OnTransitionPrepared;
        if (reverseTransition)
        {
            // Negative playback speed is unsupported here, so seek through the clip from end to start.
            if (source.canSetTime)
            {
                source.Pause();
                reverseFrameDuration = source.frameRate > 0 ? Math.Max(1.0 / source.frameRate, 1.0 / 30.0) : 1.0 / 30.0;
                reverseTime = Math.Max(0, source.length - reverseFrameDuration);
                reverseSeekPending = true;
                reverseSeekStartedAt = Time.unscaledTime;
                nextReverseFrameTime = Time.unscaledTime;
                source.seekCompleted -= OnReverseSeekCompleted;
                source.seekCompleted += OnReverseSeekCompleted;
                source.time = reverseTime;
            }
            else
            {
                Debug.LogWarning("This platform cannot seek through the transition backwards. Playing it forwards instead.");
                PlayTransitionForwards(source);
                return;
            }
        }
        else
        {
            source.time = 0;
            source.playbackSpeed = 1f;
        }
        if (!reverseTransition)
            source.Play();
    }

    private void OnReverseSeekCompleted(VideoPlayer source)
    {
        if (!transitioning || !reverseTransition)
            return;

        reverseSeekPending = false;
        nextReverseFrameTime = Time.unscaledTime + (float)reverseFrameDuration;
    }

    private void PlayTransitionForwards(VideoPlayer source)
    {
        source.seekCompleted -= OnReverseSeekCompleted;
        reverseTransition = false;
        reverseSeekPending = false;
        source.Stop();
        source.playbackSpeed = 1f;
        source.time = 0;
        source.Play();
    }

    private void OnVideoFinished(VideoPlayer source)
    {
        if (transitioning)
        {
            FinishVideoAction();
            return;
        }

        if (currentPage == MenuPage.Levels)
            PlayLoop(levelMenuLoop);
        else
            PlayMainMenuLoop();
    }

    private void FinishVideoAction()
    {
        if (!transitioning)
            return;

        videoPlayer.seekCompleted -= OnReverseSeekCompleted;
        reverseSeekPending = false;
        transitioning = false;
        switch (videoAction)
        {
            case VideoAction.EnterLevels:
                PlayLoop(levelMenuLoop);
                ShowLevelMenu();
                break;
            case VideoAction.ReturnToMain:
                PlayMainMenuLoop();
                ShowMainMenu();
                break;
            case VideoAction.StartGame:
                LevelProgression.LoadLevel(1);
                break;
        }
        videoAction = VideoAction.None;
    }

    private void PlayMainMenuLoop()
    {
        VideoClip clip = UnityEngine.Random.value < mainLoopChance ? mainMenuLoop : alternateMainMenuLoop;
        PlayLoop(clip);
    }

    private void PlayLoop(VideoClip clip)
    {
        if (clip == null)
        {
            Debug.LogError("A required main-menu VideoClip is not assigned.");
            return;
        }
        videoPlayer.Stop();
        videoPlayer.clip = clip;
        videoPlayer.playbackSpeed = 1f;
        videoPlayer.isLooping = true;
        videoPlayer.Play();
    }

    private void SetMenuVisible(bool visible)
    {
        menuVisible = visible;
        if (visible)
            lastPointerMotionTime = Time.unscaledTime;
    }

    public void ExitGameButtonClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>Unlock a level for future progression triggers and persist the change.</summary>
    public void UnlockLevel(int levelNumber)
    {
        LevelProgression.UnlockLevel(levelNumber);
        if (currentPage == MenuPage.Levels)
            ShowLevelMenu();
    }

    private static void StretchToParent(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }

    private void OnDestroy()
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= OnVideoFinished;
            videoPlayer.seekCompleted -= OnReverseSeekCompleted;
        }
        if (videoTexture != null)
        {
            videoTexture.Release();
            Destroy(videoTexture);
        }
    }
}

/// <summary>Stores unlocked level flags so gameplay code can persist progression.</summary>
public static class LevelProgression
{
    private const string ProgressFileName = "progress.json";
    private static ProgressData progress;
    // SkillDefinition assets are shared ScriptableObjects. Keep checkpoint snapshots by
    // level and stable player ID so loading an earlier level never sees a later skill.
    private static readonly System.Collections.Generic.Dictionary<int, System.Collections.Generic.Dictionary<string, SkillDefinition>> skillCheckpoints
        = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.Dictionary<string, SkillDefinition>>();
    private static SkillCatalog skillCatalog;

    public static void Load()
    {
        if (progress != null)
            return;

        string path = Path.Combine(Application.persistentDataPath, ProgressFileName);
        if (File.Exists(path))
        {
            try
            {
                progress = JsonUtility.FromJson<ProgressData>(File.ReadAllText(path));
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Could not read menu progression; using defaults. {exception.Message}");
            }
        }

        if (progress == null)
        {
            progress = new ProgressData { level1 = true };
            Save();
        }
    }

    public static bool IsUnlocked(int levelNumber)
    {
        Load();
        switch (levelNumber)
        {
            case 1: return progress.level1;
            case 2: return progress.level2;
            case 3: return progress.level3;
            case 4: return progress.level4;
            case 5: return progress.level5;
            default: return false;
        }
    }

    public static string GetScenePath(int levelNumber)
    {
        if (levelNumber < 1 || levelNumber > 5)
            return null;
        return $"Assets/Scenes/Levels/Level {levelNumber}.unity";
    }

    public static void LoadLevel(int levelNumber)
    {
        Load();
        string scenePath = GetScenePath(levelNumber);
        if (scenePath == null)
        {
            Debug.LogError($"Level number {levelNumber} is outside the supported range 1-5.");
            return;
        }
        if (!IsUnlocked(levelNumber))
        {
            Debug.LogWarning($"Level {levelNumber} is still locked.");
            return;
        }
        SceneManager.LoadScene(scenePath);
    }

    public static void CompleteLevel(int levelNumber)
    {
        Load();
        var snapshot = new System.Collections.Generic.Dictionary<string, SkillDefinition>();
        foreach (Character character in UnityEngine.Object.FindObjectsByType<Character>(FindObjectsSortMode.None))
        {
            if (character != null && character.Team == Team.Player)
                snapshot[character.ProgressionId] = character.stolenSkill;
        }
        skillCheckpoints[levelNumber] = snapshot;
        progress.SetCheckpoint(levelNumber, snapshot);
        UnlockLevel(levelNumber);
        if (levelNumber < 5)
            UnlockLevel(levelNumber + 1);
    }

    public static void ResetProgress()
    {
        string path = Path.Combine(Application.persistentDataPath, ProgressFileName);
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception exception)
        {
            Debug.LogError($"Could not delete saved progression before reset. {exception.Message}");
        }

        skillCheckpoints.Clear();
        progress = new ProgressData { level1 = true };
        Save();
    }

    public static void RestoreStolenSkill(Character character)
    {
        if (character == null)
            return;

        int currentLevel = GetCurrentLevelNumber();
        int checkpointLevel = currentLevel - 1;
        character.stolenSkill = null;
        if (checkpointLevel <= 0)
            return;

        SkillDefinition skill = null;
        if (skillCheckpoints.TryGetValue(checkpointLevel, out var snapshot))
            snapshot.TryGetValue(character.ProgressionId, out skill);
        if (skill == null)
        {
            Load();
            string skillName = progress.GetCheckpointSkill(checkpointLevel, character.ProgressionId);
            if (!string.IsNullOrEmpty(skillName))
            {
                SkillCatalog catalog = GetSkillCatalog();
                if (catalog != null)
                    skill = catalog.Find(skillName);
                else
                    Debug.LogError("SkillCatalog was not found at Resources/SkillCatalog.");
            }
        }
        character.stolenSkill = skill;
    }

    private static SkillCatalog GetSkillCatalog()
    {
        if (skillCatalog == null)
            skillCatalog = Resources.Load<SkillCatalog>("SkillCatalog");
        return skillCatalog;
    }

    public static int GetCurrentLevelNumber()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        for (int level = 1; level <= 5; level++)
            if (sceneName == $"Level {level}")
                return level;
        return 0;
    }

    public static void LoadMainMenu()
    {
        SceneManager.LoadScene("Assets/Scenes/Main Menu.unity");
    }

    public static void UnlockLevel(int levelNumber)
    {
        Load();
        switch (levelNumber)
        {
            case 1: progress.level1 = true; break;
            case 2: progress.level2 = true; break;
            case 3: progress.level3 = true; break;
            case 4: progress.level4 = true; break;
            case 5: progress.level5 = true; break;
            default: Debug.LogWarning($"Level number {levelNumber} is outside the supported range 1-5."); return;
        }
        Save();
    }

    private static void Save()
    {
        string path = Path.Combine(Application.persistentDataPath, ProgressFileName);
        try
        {
            File.WriteAllText(path, JsonUtility.ToJson(progress, true));
        }
        catch (Exception exception)
        {
            Debug.LogError($"Could not save menu progression. {exception.Message}");
        }
    }

    [Serializable]
    private class CharacterSkillData
    {
        public string characterId;
        public string skillName;
    }

    [Serializable]
    private class LevelSkillData
    {
        public int level;
        public CharacterSkillData[] characters = Array.Empty<CharacterSkillData>();
    }

    [Serializable]
    private class ProgressData
    {
        public bool level1 = true;
        public bool level2;
        public bool level3;
        public bool level4;
        public bool level5;
        public LevelSkillData[] skillCheckpoints = Array.Empty<LevelSkillData>();

        public void SetCheckpoint(int level, System.Collections.Generic.Dictionary<string, SkillDefinition> skills)
        {
            var entries = new System.Collections.Generic.List<CharacterSkillData>();
            foreach (var pair in skills)
                entries.Add(new CharacterSkillData { characterId = pair.Key, skillName = pair.Value != null ? pair.Value.Name : "" });

            var checkpoints = new System.Collections.Generic.List<LevelSkillData>(skillCheckpoints ?? Array.Empty<LevelSkillData>());
            checkpoints.RemoveAll(item => item.level == level);
            checkpoints.Add(new LevelSkillData { level = level, characters = entries.ToArray() });
            skillCheckpoints = checkpoints.ToArray();
            Save();
        }

        public string GetCheckpointSkill(int level, string characterId)
        {
            foreach (LevelSkillData checkpoint in skillCheckpoints ?? Array.Empty<LevelSkillData>())
            {
                if (checkpoint.level != level || checkpoint.characters == null)
                    continue;
                foreach (CharacterSkillData character in checkpoint.characters)
                    if (character.characterId == characterId)
                        return character.skillName;
            }
            return null;
        }
    }
}
