
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class MainMenuController : MonoBehaviour
{
    [Header("Main Menu")]
    [SerializeField] private GameObject mainMenuPanel;

    [SerializeField] private Button continueButton;
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button loadGameButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button creditsButton;
    [SerializeField] private Button quitButton;

    [Header("Secondary Menu")]
    [SerializeField] private GameObject secondaryMenuRoot;
    [SerializeField] private GameObject backgroundOverlay;

    [SerializeField] private SaveLoadUIController saveLoadUI;

    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Button settingsBackButton;

    [SerializeField] private GameObject creditsPanel;
    [SerializeField] private Button creditsBackButton;

    [Header("Confirmation")]
    [SerializeField] private GameObject confirmationRoot;
    [SerializeField] private TMP_Text confirmationTitleText;
    [SerializeField] private TMP_Text confirmationMessageText;

    [SerializeField] private Button confirmationConfirmButton;
    [SerializeField] private Button confirmationCancelButton;

    [Header("Optional Feedback")]
    [SerializeField] private TMP_Text statusText;

    private Action pendingConfirmation;

    private bool navigationLocked;

    private void Start()
    {
        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        InitializePanels();
        RegisterButtonListeners();

        RefreshContinueButton();
    }

    private void InitializePanels()
    {
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(true);

        if (saveLoadUI != null)
            saveLoadUI.Hide();

        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        if (creditsPanel != null)
            creditsPanel.SetActive(false);

        if (backgroundOverlay != null)
            backgroundOverlay.SetActive(true);

        if (secondaryMenuRoot != null)
            secondaryMenuRoot.SetActive(false);

        if (confirmationRoot != null)
            confirmationRoot.SetActive(false);
    }

    private void RegisterButtonListeners()
    {
        if (continueButton != null)
            continueButton.onClick.AddListener(ContinueGame);

        if (newGameButton != null)
            newGameButton.onClick.AddListener(OpenNewGameConfirmation);

        if (loadGameButton != null)
            loadGameButton.onClick.AddListener(OpenLoadGame);

        if (settingsButton != null)
            settingsButton.onClick.AddListener(OpenSettings);

        if (creditsButton != null)
            creditsButton.onClick.AddListener(OpenCredits);

        if (quitButton != null)
            quitButton.onClick.AddListener(OpenQuitConfirmation);

        if (settingsBackButton != null)
            settingsBackButton.onClick.AddListener(ReturnToMainMenu);

        if (creditsBackButton != null)
            creditsBackButton.onClick.AddListener(ReturnToMainMenu);

        if (confirmationConfirmButton != null)
            confirmationConfirmButton.onClick.AddListener(ConfirmPendingAction);

        if (confirmationCancelButton != null)
            confirmationCancelButton.onClick.AddListener(CancelConfirmation);
    }

    private void Update()
    {
        if (SaveGameManager.IsLoading)
        {
            if (!navigationLocked)
                LockNavigation();

            return;
        }

        if (navigationLocked)
        {
            navigationLocked = false;

            SetMainMenuButtonsInteractable(true);
            RefreshContinueButton();
        }

        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (confirmationRoot != null &&
                confirmationRoot.activeSelf)
            {
                CancelConfirmation();
            }
            else if (secondaryMenuRoot != null &&
                     secondaryMenuRoot.activeSelf)
            {
                ReturnToMainMenu();
            }
        }
    }

    // --------------------------------------------------
    // CONTINUE
    // --------------------------------------------------

    private void ContinueGame()
    {
        SaveGameManager manager = SaveGameManager.Instance;

        if (manager == null)
        {
            ShowStatus("Save manager unavailable.");
            return;
        }

        if (!manager.TryContinue(out string error))
        {
            ShowStatus("Unable to continue: " + error);
            RefreshContinueButton();
            return;
        }

        LockNavigation();
    }

    private void RefreshContinueButton()
    {
        if (continueButton == null)
            return;

        bool hasSave =
            SaveGameManager.Instance != null &&
            SaveGameManager.Instance.TryGetLatestValidSlot(out _);

        continueButton.interactable =
            hasSave && !SaveGameManager.IsLoading;

        if (!hasSave)
            ShowStatus("No saved investigation is available.");
        else
            ClearStatus();
    }

    // --------------------------------------------------
    // NEW GAME
    // --------------------------------------------------

    private void OpenNewGameConfirmation()
    {
        OpenConfirmation(
            "Begin a New Investigation",
            "Starting a new investigation will replace the current autosave. " +
            "Manual save slots will remain unchanged.",
            StartNewGame
        );
    }

    private void StartNewGame()
    {
        SaveGameManager manager = SaveGameManager.Instance;

        if (manager == null)
        {
            ShowStatus("Save manager unavailable.");
            return;
        }

        if (!manager.TryStartNewGame(out string error))
        {
            ShowStatus("Unable to start a new investigation: " + error);
            RefreshContinueButton();
            return;
        }

        LockNavigation();
    }

    // --------------------------------------------------
    // LOAD GAME
    // --------------------------------------------------

    private void OpenLoadGame()
    {
        if (saveLoadUI == null)
        {
            Debug.LogError(
                "MainMenuController: SaveLoadUIController not assigned."
            );
            return;
        }

        OpenSecondaryMenu();

        // Loading from the Main Menu does not require
        // an unsaved-progress confirmation.

        saveLoadUI.Show(
            false,
            ReturnToMainMenu,
            false
        );
    }

    // --------------------------------------------------
    // SETTINGS
    // --------------------------------------------------

    private void OpenSettings()
    {
        if (settingsPanel == null)
        {
            Debug.LogWarning(
                "MainMenuController: Settings panel not assigned."
            );
            return;
        }

        OpenSecondaryMenu();

        settingsPanel.SetActive(true);
    }

    // --------------------------------------------------
    // CREDITS
    // --------------------------------------------------

    private void OpenCredits()
    {
        if (creditsPanel == null)
        {
            Debug.LogWarning(
                "MainMenuController: Credits panel not assigned."
            );
            return;
        }

        OpenSecondaryMenu();

        creditsPanel.SetActive(true);
    }

    // --------------------------------------------------
    // SECONDARY MENU NAVIGATION
    // --------------------------------------------------

    private void OpenSecondaryMenu()
    {
        if (saveLoadUI != null)
            saveLoadUI.Hide();

        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        if (creditsPanel != null)
            creditsPanel.SetActive(false);

        if (backgroundOverlay != null)
            backgroundOverlay.SetActive(true);

        if (secondaryMenuRoot != null)
            secondaryMenuRoot.SetActive(true);

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);
    }

    private void ReturnToMainMenu()
    {
        if (saveLoadUI != null)
            saveLoadUI.Hide();

        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        if (creditsPanel != null)
            creditsPanel.SetActive(false);

        if (confirmationRoot != null)
            confirmationRoot.SetActive(false);

        pendingConfirmation = null;

        if (secondaryMenuRoot != null)
            secondaryMenuRoot.SetActive(false);

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(true);

        navigationLocked = false;

        SetMainMenuButtonsInteractable(true);

        RefreshContinueButton();
    }

    // --------------------------------------------------
    // CONFIRMATION
    // --------------------------------------------------

    private void OpenConfirmation(
        string title,
        string message,
        Action confirmedAction)
    {
        if (confirmationRoot == null ||
            confirmationTitleText == null ||
            confirmationMessageText == null ||
            confirmationConfirmButton == null ||
            confirmationCancelButton == null)
        {
            Debug.LogError(
                "MainMenuController: Confirmation references are incomplete."
            );
            return;
        }

        pendingConfirmation = confirmedAction;

        confirmationTitleText.text = title;
        confirmationMessageText.text = message;

        confirmationRoot.SetActive(true);
        confirmationRoot.transform.SetAsLastSibling();
    }

    private void ConfirmPendingAction()
    {
        Action action = pendingConfirmation;

        CloseConfirmation();

        action?.Invoke();
    }

    private void CancelConfirmation()
    {
        CloseConfirmation();
    }

    private void CloseConfirmation()
    {
        pendingConfirmation = null;

        if (confirmationRoot != null)
            confirmationRoot.SetActive(false);
    }

    private void OpenQuitConfirmation()
    {
        OpenConfirmation(
            "Quit Game",
            "Are you sure you want to quit Seven Years Quiet?",
            QuitApplication
        );
    }

    private void QuitApplication()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // --------------------------------------------------
    // NAVIGATION LOCK
    // --------------------------------------------------

    private void LockNavigation()
    {
        navigationLocked = true;

        SetMainMenuButtonsInteractable(false);
    }

    private void SetMainMenuButtonsInteractable(bool value)
    {
        if (continueButton != null)
            continueButton.interactable = value;

        if (newGameButton != null)
            newGameButton.interactable = value;

        if (loadGameButton != null)
            loadGameButton.interactable = value;

        if (settingsButton != null)
            settingsButton.interactable = value;

        if (creditsButton != null)
            creditsButton.interactable = value;

        if (quitButton != null)
            quitButton.interactable = value;
    }

    // --------------------------------------------------
    // FEEDBACK
    // --------------------------------------------------

    private void ShowStatus(string message)
    {
        if (statusText != null)
            statusText.text = message;
        else
            Debug.LogWarning(message);
    }

    private void ClearStatus()
    {
        if (statusText != null)
            statusText.text = "";
    }

    // --------------------------------------------------
    // CLEANUP
    // --------------------------------------------------

    private void OnDestroy()
    {
        if (continueButton != null)
            continueButton.onClick.RemoveListener(ContinueGame);

        if (newGameButton != null)
            newGameButton.onClick.RemoveListener(OpenNewGameConfirmation);

        if (loadGameButton != null)
            loadGameButton.onClick.RemoveListener(OpenLoadGame);

        if (settingsButton != null)
            settingsButton.onClick.RemoveListener(OpenSettings);

        if (creditsButton != null)
            creditsButton.onClick.RemoveListener(OpenCredits);

        if (quitButton != null)
            quitButton.onClick.RemoveListener(OpenQuitConfirmation);

        if (settingsBackButton != null)
            settingsBackButton.onClick.RemoveListener(ReturnToMainMenu);

        if (creditsBackButton != null)
            creditsBackButton.onClick.RemoveListener(ReturnToMainMenu);

        if (confirmationConfirmButton != null)
            confirmationConfirmButton.onClick.RemoveListener(ConfirmPendingAction);

        if (confirmationCancelButton != null)
            confirmationCancelButton.onClick.RemoveListener(CancelConfirmation);
    }
}
