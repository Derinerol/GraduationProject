
using System.Collections;
using UnityEngine;

public class CaseResolutionNotification : MonoBehaviour
{
    [Header("Notification UI")]
    [SerializeField] private GameObject notificationPanel;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Timing")]
    [SerializeField] private float initialDelay = 0.3f;
    [SerializeField] private float fadeInDuration = 0.6f;
    [SerializeField] private float displayDuration = 6f;
    [SerializeField] private float fadeOutDuration = 0.8f;

    private Coroutine notificationRoutine;
    private CaseResolutionManager subscribedManager;

    private void Awake()
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        if (notificationPanel != null)
            notificationPanel.SetActive(false);
    }

    private void Start()
    {
        subscribedManager = CaseResolutionManager.Instance;

        if (subscribedManager == null)
        {
            Debug.LogWarning(
                "CaseResolutionNotification: " +
                "CaseResolutionManager not found."
            );

            return;
        }

        subscribedManager.OnCaseResolved +=
            ShowResolutionNotification;

        if (subscribedManager.IsCaseResolved)
            ShowResolutionNotification();
    }

    private void ShowResolutionNotification()
    {
        if (notificationPanel == null ||
            canvasGroup == null ||
            subscribedManager == null)
        {
            return;
        }

        if (InvestigationState.HasFlag(
            InvestigationState.ResolutionNotificationDelivered))
        {
            return;
        }

        if (notificationRoutine != null)
            return;

        notificationRoutine = StartCoroutine(
            NotificationSequence()
        );
    }

    private IEnumerator NotificationSequence()
    {
        while (IsBlockingUIOpen())
            yield return null;

        float delayElapsed = 0f;

        while (delayElapsed < initialDelay)
        {
            if (!IsBlockingUIOpen())
                delayElapsed += Time.unscaledDeltaTime;

            yield return null;
        }

        while (IsBlockingUIOpen())
            yield return null;

        notificationPanel.SetActive(true);
        canvasGroup.alpha = 0f;

        yield return FadeTo(1f, fadeInDuration);

        InvestigationState.SetFlag(
            InvestigationState.ResolutionNotificationDelivered
        );

        float elapsed = 0f;

        while (elapsed < displayDuration)
        {
            if (!IsBlockingUIOpen())
            {
                canvasGroup.alpha = 1f;
                elapsed += Time.unscaledDeltaTime;
            }
            else
            {
                canvasGroup.alpha = 0f;
            }

            yield return null;
        }

        yield return FadeTo(0f, fadeOutDuration);

        notificationPanel.SetActive(false);

        notificationRoutine = null;
    }

    private IEnumerator FadeTo(
        float targetAlpha,
        float duration)
    {
        float startAlpha = canvasGroup.alpha;

        if (duration <= 0f)
        {
            canvasGroup.alpha = targetAlpha;
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (IsBlockingUIOpen())
            {
                canvasGroup.alpha = 0f;
                yield return null;
                continue;
            }

            elapsed += Time.unscaledDeltaTime;

            canvasGroup.alpha = Mathf.Lerp(
                startAlpha,
                targetAlpha,
                Mathf.Clamp01(elapsed / duration)
            );

            yield return null;
        }

        canvasGroup.alpha = targetAlpha;
    }

    private bool IsBlockingUIOpen()
    {
        bool dialogueOpen =
            DialogueManager.Instance != null &&
            DialogueManager.Instance.IsDialogueOpen();

        bool journalOpen =
            JournalManager.Instance != null &&
            JournalManager.Instance.IsJournalOpen();

        bool pauseOpen =
            PauseMenuController.Instance != null &&
            PauseMenuController.Instance.IsPaused;

        bool newspaperOpen =
            NewspaperReaderUI.Instance != null &&
            NewspaperReaderUI.Instance.IsOpen;

        bool municipalReaderOpen =
            MunicipalDocumentReaderUI.Instance != null &&
            MunicipalDocumentReaderUI.Instance.IsOpen;

        bool archiveOpen =
            MunicipalArchiveUI.Instance != null &&
            MunicipalArchiveUI.Instance.IsOpen;

        bool finalReportOpen =
            FinalReportUI.Instance != null &&
            FinalReportUI.Instance.IsOpen;

        return dialogueOpen ||
               journalOpen ||
               pauseOpen ||
               newspaperOpen ||
               municipalReaderOpen ||
               archiveOpen ||
               finalReportOpen;
    }

    private void OnDestroy()
    {
        if (subscribedManager != null)
        {
            subscribedManager.OnCaseResolved -=
                ShowResolutionNotification;
        }
    }
}
