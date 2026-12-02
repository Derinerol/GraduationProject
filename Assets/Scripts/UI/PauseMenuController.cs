
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenuController : MonoBehaviour
{
    public static PauseMenuController Instance { get; private set; }

    [Header("Pause UI")]
    [SerializeField] private GameObject pauseRoot;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Pause Buttons")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button returnToMainMenuButton;
    [SerializeField] private Button quitButton;

    [Header("Save and Load")]
    [SerializeField] private SaveLoadUIController saveLoadUI;
    [SerializeField] private Button saveGameButton;
    [SerializeField] private Button loadGameButton;

    [Header("Confirmation")]
    [SerializeField] private ConfirmationDialogUI confirmationDialog;

    [Header("Settings Buttons")]
    [SerializeField] private Button settingsBackButton;

    [Header("Scene Settings")]
    [SerializeField] private string mainMenuSceneName;

    private float previousTimeScale = 1f;

    public bool IsPaused { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (pauseRoot != null)
            pauseRoot.SetActive(false);

        if (pausePanel != null)
            pausePanel.SetActive(true);

        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        if (saveLoadUI != null)
            saveLoadUI.Hide();

        if (confirmationDialog != null)
            confirmationDialog.Hide();

        if (saveGameButton != null)
            saveGameButton.onClick.AddListener(OpenSaveGame);

        if (loadGameButton != null)
            loadGameButton.onClick.AddListener(OpenLoadGame);

        if (resumeButton != null)
            resumeButton.onClick.AddListener(ResumeGame);

        if (settingsButton != null)
            settingsButton.onClick.AddListener(OpenSettings);

        if (returnToMainMenuButton != null)
            returnToMainMenuButton.onClick.AddListener(ReturnToMainMenu);

        if (quitButton != null)
            quitButton.onClick.AddListener(QuitGame);

        if (settingsBackButton != null)
            settingsBackButton.onClick.AddListener(ReturnToPausePanel);
    }

    private void Update()
    {
        if (SaveGameManager.IsLoading ||
            Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (!IsPaused)
            {
                PauseGame();
                return;
            }

            // Highest priority: close confirmation first.
            if (confirmationDialog != null &&
                confirmationDialog.IsOpen)
            {
                confirmationDialog.Cancel();
                return;
            }

            // Next priority: return from secondary menus.
            if ((saveLoadUI != null && saveLoadUI.IsOpen) ||
                (settingsPanel != null && settingsPanel.activeSelf))
            {
                ReturnToPausePanel();
                return;
            }

            // Otherwise resume gameplay.
            ResumeGame();
        }
    }

    public void PauseGame()
    {
        if (IsPaused || SaveGameManager.IsLoading)
            return;

        if (confirmationDialog != null)
            confirmationDialog.Hide();

        if (saveLoadUI != null)
            saveLoadUI.Hide();

        previousTimeScale = Time.timeScale;
        IsPaused = true;

        if (pausePanel != null)
            pausePanel.SetActive(true);

        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        if (pauseRoot != null)
            pauseRoot.SetActive(true);

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResumeGame()
    {
        if (!IsPaused)
            return;

        if (confirmationDialog != null)
            confirmationDialog.Hide();

        if (saveLoadUI != null)
            saveLoadUI.Hide();

        IsPaused = false;

        if (pauseRoot != null)
            pauseRoot.SetActive(false);

        Time.timeScale = previousTimeScale > 0f
            ? previousTimeScale
            : 1f;
    }

    public void OpenSettings()
    {
        if (!IsPaused)
            return;

        if (settingsPanel == null)
        {
            Debug.LogWarning(
                "PauseMenuController: Settings panel not assigned."
            );
            return;
        }

        if (confirmationDialog != null)
            confirmationDialog.Hide();

        if (pausePanel != null)
            pausePanel.SetActive(false);

        settingsPanel.SetActive(true);
    }

    public void OpenSaveGame() => OpenSaveLoad(true);

    public void OpenLoadGame() => OpenSaveLoad(false);

    private void OpenSaveLoad(bool saveMode)
    {
        if (!IsPaused ||
            SaveGameManager.IsLoading ||
            saveLoadUI == null)
        {
            return;
        }

        if (confirmationDialog != null)
            confirmationDialog.Hide();

        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        saveLoadUI.Show(saveMode, ReturnToPausePanel);
    }

    public void ReturnToPausePanel()
    {
        if (confirmationDialog != null)
            confirmationDialog.Hide();

        if (saveLoadUI != null)
            saveLoadUI.Hide();

        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        if (pausePanel != null)
            pausePanel.SetActive(true);
    }

    // This method now requests confirmation.
    public void ReturnToMainMenu()
    {
        if (!IsPaused)
            return;

        if (string.IsNullOrWhiteSpace(mainMenuSceneName))
        {
            Debug.LogError(
                "PauseMenuController: Main menu scene name is missing."
            );
            return;
        }

        if (confirmationDialog == null)
        {
            Debug.LogError(
                "PauseMenuController: Confirmation dialog is missing."
            );
            return;
        }

        confirmationDialog.Show(
            "Return to Main Menu?",
            "Any unsaved investigation progress will be lost. " +
            "Are you sure you want to leave?",
            "Return to Menu",
            ConfirmReturnToMainMenu
        );
    }

    private void ConfirmReturnToMainMenu()
    {
        if (saveLoadUI != null)
            saveLoadUI.Hide();

        RestoreTimeScale();

        SceneManager.LoadScene(mainMenuSceneName);
    }

    // This method now requests confirmation.
    public void QuitGame()
    {
        if (!IsPaused)
            return;

        if (confirmationDialog == null)
        {
            Debug.LogError(
                "PauseMenuController: Confirmation dialog is missing."
            );
            return;
        }

        confirmationDialog.Show(
            "Quit Game?",
            "Any unsaved investigation progress will be lost. " +
            "Are you sure you want to quit?",
            "Quit Game",
            ConfirmQuitGame
        );
    }

    private void ConfirmQuitGame()
    {
        RestoreTimeScale();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void RestoreTimeScale()
    {
        Time.timeScale = previousTimeScale > 0f
            ? previousTimeScale
            : 1f;

        IsPaused = false;
    }

    private void OnDestroy()
    {
        if (saveGameButton != null)
            saveGameButton.onClick.RemoveListener(OpenSaveGame);

        if (loadGameButton != null)
            loadGameButton.onClick.RemoveListener(OpenLoadGame);

        if (resumeButton != null)
            resumeButton.onClick.RemoveListener(ResumeGame);

        if (settingsButton != null)
            settingsButton.onClick.RemoveListener(OpenSettings);

        if (returnToMainMenuButton != null)
            returnToMainMenuButton.onClick.RemoveListener(ReturnToMainMenu);

        if (quitButton != null)
            quitButton.onClick.RemoveListener(QuitGame);

        if (settingsBackButton != null)
            settingsBackButton.onClick.RemoveListener(ReturnToPausePanel);

        if (Instance == this)
        {
            if (confirmationDialog != null)
                confirmationDialog.Hide();

            if (IsPaused)
                RestoreTimeScale();

            Instance = null;
        }
    }
}
