using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>End-of-combat dialog used for both the victory and defeat screens.</summary>
public class GameOverDialog : MonoBehaviour
{
    [SerializeField] private TMP_Text titleText = null;
    [SerializeField] private TMP_Text messageText = null;
    [SerializeField] private Button primaryButton = null;
    [SerializeField] private TMP_Text primaryLabel = null;
    [SerializeField] private Button secondaryButton = null;
    [SerializeField] private TMP_Text secondaryLabel = null;

    [Header("Colors")]
    [SerializeField] private Color victoryTitleColor = new Color(0.91f, 0.79f, 0.52f, 1f);
    [SerializeField] private Color defeatTitleColor = new Color(0.85f, 0.32f, 0.25f, 1f);

    private float defaultTitleFontSize;

    private void Awake()
    {
        if (titleText != null)
            defaultTitleFontSize = titleText.fontSize;

        Canvas dialogCanvas = GetComponent<Canvas>();
        if (dialogCanvas != null)
        {
            dialogCanvas.overrideSorting = true;
            dialogCanvas.sortingOrder = 1000;
        }
    }

    /// <summary>Fills in the dialog and makes it visible.</summary>
    public void Show(bool victory, string title, string message,
        string primaryText, Action onPrimary, string secondaryText = null, Action onSecondary = null,
        bool compactTitle = false)
    {
        EnsureUIEventSystem();
        gameObject.SetActive(true);

        if (titleText != null)
        {
            titleText.text = title;
            titleText.color = victory ? victoryTitleColor : defeatTitleColor;
            titleText.fontSize = compactTitle ? defaultTitleFontSize * 0.9f : defaultTitleFontSize;
        }
        if (messageText != null)
            messageText.text = message;

        ConfigureButton(primaryButton, primaryLabel, primaryText, onPrimary);
        ConfigureButton(secondaryButton, secondaryLabel, secondaryText, onSecondary);

        if (primaryButton != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(primaryButton.gameObject);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void ConfigureButton(Button button, TMP_Text label, string text, Action onClick)
    {
        if (button == null)
            return;

        bool used = !string.IsNullOrEmpty(text) && onClick != null;
        button.gameObject.SetActive(used);
        button.onClick.RemoveAllListeners();
        if (!used)
            return;

        button.interactable = true;
        if (label != null)
            label.text = text;
        button.onClick.AddListener(() =>
        {
            // Prevent double-clicks from triggering two scene loads.
            if (primaryButton != null) primaryButton.interactable = false;
            if (secondaryButton != null) secondaryButton.interactable = false;
            onClick();
        });
    }

    private static void EnsureUIEventSystem()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
        {
            var eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
            eventSystem = eventSystemObject.GetComponent<EventSystem>();
        }

        if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
            eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
    }
}
