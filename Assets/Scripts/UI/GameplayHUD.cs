
using UnityEngine;
using UnityEngine.UI;

public class GameplayHUD : MonoBehaviour
{
    [Header("HUD References")]
    [SerializeField] private CanvasGroup hudCanvasGroup;
    [SerializeField] private Button journalButton;
    [SerializeField] private Button pauseButton;

    [Header("Additional Modal Interfaces")]
    [SerializeField] private GameObject[] modalPanels;

    private void Awake()
    {
        if (hudCanvasGroup == null)
            hudCanvasGroup = GetComponent<CanvasGroup>();

        if (journalButton != null)
            journalButton.onClick.AddListener(OpenJournal);

        if (pauseButton != null)
        {
            pauseButton.interactable = true;
            pauseButton.onClick.AddListener(OpenPauseMenu);
        }
    }

    private void LateUpdate()
    {
        SetHUDVisible(!IsGameplayUIOpen());
    }

    private bool IsGameplayUIOpen()
    {
        bool journalOpen =
            JournalManager.Instance != null &&
            JournalManager.Instance.IsJournalOpen();

        bool dialogueOpen =
            DialogueManager.Instance != null &&
            DialogueManager.Instance.IsDialogueOpen();

        bool pauseOpen =
            PauseMenuController.Instance != null &&
            PauseMenuController.Instance.IsPaused;

        bool newspaperOpen =
            NewspaperReaderUI.Instance != null &&
            NewspaperReaderUI.Instance.IsOpen;

        bool municipalReaderOpen =
            MunicipalDocumentReaderUI.Instance != null &&
            MunicipalDocumentReaderUI.Instance.IsOpen;

        bool municipalArchiveOpen =
            MunicipalArchiveUI.Instance != null &&
            MunicipalArchiveUI.Instance.IsOpen;

        return journalOpen ||
               dialogueOpen ||
               pauseOpen ||
               newspaperOpen ||
               municipalReaderOpen ||
               municipalArchiveOpen ||
               IsAdditionalModalOpen();
    }

    public void OpenJournal()
    {
        if (IsGameplayUIOpen())
            return;

        if (JournalManager.Instance != null)
            JournalManager.Instance.OpenJournal();
    }

    public void OpenPauseMenu()
    {
        if (IsGameplayUIOpen())
            return;

        if (PauseMenuController.Instance != null)
            PauseMenuController.Instance.PauseGame();
    }

    private bool IsAdditionalModalOpen()
    {
        if (modalPanels == null)
            return false;

        foreach (GameObject panel in modalPanels)
        {
            if (panel != null && panel.activeInHierarchy)
                return true;
        }

        return false;
    }

    private void SetHUDVisible(bool visible)
    {
        if (hudCanvasGroup == null)
            return;

        hudCanvasGroup.alpha = visible ? 1f : 0f;
        hudCanvasGroup.interactable = visible;
        hudCanvasGroup.blocksRaycasts = visible;
    }

    private void OnDestroy()
    {
        if (journalButton != null)
            journalButton.onClick.RemoveListener(OpenJournal);

        if (pauseButton != null)
            pauseButton.onClick.RemoveListener(OpenPauseMenu);
    }
}
