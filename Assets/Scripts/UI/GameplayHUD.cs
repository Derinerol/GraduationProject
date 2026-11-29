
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
            pauseButton.interactable = false;
    }

    private void LateUpdate()
    {
        bool journalOpen =
            JournalManager.Instance != null &&
            JournalManager.Instance.IsJournalOpen();

        bool dialogueOpen =
            DialogueManager.Instance != null &&
            DialogueManager.Instance.IsDialogueOpen();

        bool modalOpen = IsAdditionalModalOpen();

        SetHUDVisible(
            !journalOpen &&
            !dialogueOpen &&
            !modalOpen
        );
    }

    public void OpenJournal()
    {
        if (JournalManager.Instance == null)
            return;

        if (DialogueManager.Instance != null &&
            DialogueManager.Instance.IsDialogueOpen())
        {
            return;
        }

        if (IsAdditionalModalOpen())
            return;

        JournalManager.Instance.OpenJournal();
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
    }
}
