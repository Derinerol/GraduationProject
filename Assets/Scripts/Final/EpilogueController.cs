
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EpilogueController : MonoBehaviour
{
    public static bool IsPlaying { get; private set; }

    [Header("Background")]
    [SerializeField] private CanvasGroup backgroundCanvasGroup;

    [Header("Closing Text")]
    [SerializeField] private CanvasGroup closingTextCanvasGroup;
    [SerializeField] private TMP_Text closingText;

    [Header("Credits")]
    [SerializeField] private CanvasGroup creditsCanvasGroup;
    [SerializeField] private Transform creditsParent;
    [SerializeField] private GameObject creditsPanelPrefab;

    [Header("Scene Settings")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Timing")]
    [SerializeField] private float fadeToBlackDuration = 1.2f;
    [SerializeField] private float fadeTextDuration = 1f;
    [SerializeField] private float closingTextDuration = 5f;
    [SerializeField] private float creditsFadeDuration = 1f;

    private bool hasStarted;
    private bool returningToMenu;

    private float previousTimeScale = 1f;

    private ClickToMove playerMovement;
    private PauseMenuController pauseMenu;
    private JournalManager journalManager;

    private bool playerMovementWasEnabled;
    private bool pauseMenuWasEnabled;
    private bool journalManagerWasEnabled;

    private void Awake()
    {
        IsPlaying = false;

        if (backgroundCanvasGroup != null)
        {
            backgroundCanvasGroup.alpha = 0f;
            backgroundCanvasGroup.interactable = false;
            backgroundCanvasGroup.blocksRaycasts = false;
        }

        if (closingTextCanvasGroup != null)
        {
            closingTextCanvasGroup.alpha = 0f;
            closingTextCanvasGroup.interactable = false;
            closingTextCanvasGroup.blocksRaycasts = false;
        }

        if (creditsCanvasGroup != null)
        {
            creditsCanvasGroup.alpha = 0f;
            creditsCanvasGroup.interactable = false;
            creditsCanvasGroup.blocksRaycasts = false;

            creditsCanvasGroup.gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        FinalReportUI.OnReportPublished += StartEpilogue;
    }

    private void OnDisable()
    {
        FinalReportUI.OnReportPublished -= StartEpilogue;
    }

    private bool ValidateReferences()
    {
        if (backgroundCanvasGroup == null ||
            closingTextCanvasGroup == null ||
            closingText == null ||
            creditsCanvasGroup == null ||
            creditsParent == null ||
            creditsPanelPrefab == null)
        {
            Debug.LogError(
                "EpilogueController: One or more UI references are missing.",
                this
            );

            return false;
        }

        if (creditsPanelPrefab.GetComponent<EndingCreditsPanel>() == null)
        {
            Debug.LogError(
                "EpilogueController: Credits prefab requires " +
                "the EndingCreditsPanel component.",
                this
            );

            return false;
        }

        return true;
    }

    private void StartEpilogue()
    {
        if (hasStarted)
            return;

        if (!ValidateReferences())
            return;

        hasStarted = true;
        IsPlaying = true;

        previousTimeScale = Time.timeScale;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Save the published report immediately.
        SavePublishedInvestigation();

        // Prevent gameplay input throughout the ending.
        LockGameplayInput();

        Time.timeScale = 0f;

        backgroundCanvasGroup.blocksRaycasts = true;

        StartCoroutine(EpilogueSequence());
    }

    private void SavePublishedInvestigation()
    {
        if (SaveGameManager.Instance == null)
        {
            Debug.LogWarning(
                "EpilogueController: SaveGameManager not found."
            );

            return;
        }

        if (!SaveGameManager.Instance.TrySave(
            SaveGameManager.AutosaveSlot,
            out string error))
        {
            Debug.LogWarning(
                "EpilogueController: Published report could not be " +
                "autosaved: " + error
            );
        }
        else
        {
            Debug.Log("Published investigation autosaved.");
        }
    }

    private void LockGameplayInput()
    {
        playerMovement = FindFirstObjectByType<ClickToMove>();

        if (playerMovement != null)
        {
            playerMovementWasEnabled = playerMovement.enabled;
            playerMovement.enabled = false;
        }

        pauseMenu = PauseMenuController.Instance;

        if (pauseMenu != null)
        {
            pauseMenuWasEnabled = pauseMenu.enabled;
            pauseMenu.enabled = false;
        }

        journalManager = JournalManager.Instance;

        if (journalManager != null)
        {
            journalManagerWasEnabled = journalManager.enabled;
            journalManager.enabled = false;
        }
    }

    private void RestoreGameplayInput()
    {
        if (playerMovement != null)
            playerMovement.enabled = playerMovementWasEnabled;

        if (pauseMenu != null)
            pauseMenu.enabled = pauseMenuWasEnabled;

        if (journalManager != null)
            journalManager.enabled = journalManagerWasEnabled;

        playerMovement = null;
        pauseMenu = null;
        journalManager = null;
    }

    private IEnumerator EpilogueSequence()
    {
        // Fade the Motel into black.
        yield return Fade(
            backgroundCanvasGroup,
            1f,
            fadeToBlackDuration
        );

        yield return new WaitForSecondsRealtime(0.8f);

        // Display the final two sentences.
        closingText.text =
            "Daniel Mercer did not leave town.\n\n" +
            "He was hidden beneath it.";

        yield return Fade(
            closingTextCanvasGroup,
            1f,
            fadeTextDuration
        );

        yield return new WaitForSecondsRealtime(
            closingTextDuration
        );

        // Remove the closing text.
        yield return Fade(
            closingTextCanvasGroup,
            0f,
            fadeTextDuration
        );

        // Prepare the existing credits interface.
        creditsCanvasGroup.gameObject.SetActive(true);

        creditsCanvasGroup.alpha = 0f;
        creditsCanvasGroup.interactable = true;
        creditsCanvasGroup.blocksRaycasts = true;

        GameObject creditsInstance = Instantiate(
            creditsPanelPrefab,
            creditsParent,
            false
        );

        EndingCreditsPanel endingCredits =
            creditsInstance.GetComponent<EndingCreditsPanel>();

        endingCredits.Configure(ReturnToMainMenu);

        // Reveal the credits.
        yield return Fade(
            creditsCanvasGroup,
            1f,
            creditsFadeDuration
        );

        Debug.Log("Epilogue and credits displayed.");
    }

    private IEnumerator Fade(
        CanvasGroup group,
        float targetAlpha,
        float duration)
    {
        float startAlpha = group.alpha;

        if (duration <= 0f)
        {
            group.alpha = targetAlpha;
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            group.alpha = Mathf.Lerp(
                startAlpha,
                targetAlpha,
                Mathf.Clamp01(elapsed / duration)
            );

            yield return null;
        }

        group.alpha = targetAlpha;
    }

    private void ReturnToMainMenu()
    {
        if (returningToMenu)
            return;

        if (string.IsNullOrWhiteSpace(mainMenuSceneName) ||
            !Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            Debug.LogError(
                "EpilogueController: MainMenu scene is unavailable."
            );

            return;
        }

        returningToMenu = true;

        RestoreGameplayInput();

        IsPlaying = false;

        Time.timeScale = previousTimeScale > 0f
            ? previousTimeScale
            : 1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void OnDestroy()
    {
        if (!returningToMenu && IsPlaying)
        {
            RestoreGameplayInput();

            IsPlaying = false;

            Time.timeScale = previousTimeScale > 0f
                ? previousTimeScale
                : 1f;
        }
    }
}
