
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections;

public class FinalReportUI : MonoBehaviour
{
    public static FinalReportUI Instance { get; private set; }

    public static event Action OnReportPublished;

    [Header("UI References")]
    [SerializeField] private GameObject reportPanel;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button publishButton;
    [SerializeField] private TMP_Text articleBody;

    [Header("Article Scrolling")]
    [SerializeField] private ScrollRect articleScrollRect;

    private const string FinalReportID =
        "final_report_completed";

    private Coroutine scrollResetRoutine;

    public bool IsOpen =>
        reportPanel != null &&
        reportPanel.activeInHierarchy;

    private void Awake()
    {
        Instance = this;

        if (reportPanel != null)
            reportPanel.SetActive(false);

        if (closeButton != null)
            closeButton.onClick.AddListener(Close);

        if (publishButton != null)
            publishButton.onClick.AddListener(Publish);
    }

    public void Open()
    {
        if (reportPanel == null)
            return;

        if (JournalManager.Instance == null)
            return;

        if (CaseResolutionManager.Instance == null ||
            !CaseResolutionManager.Instance.IsCaseResolved)
            return;

        if (PauseMenuController.Instance != null &&
            PauseMenuController.Instance.IsPaused)
            return;

        reportPanel.SetActive(true);

        if (publishButton != null)
        {
            bool alreadyPublished =
                JournalManager.Instance.HasInformation(
                    FinalReportID);

            publishButton.interactable = !alreadyPublished;
        }

        ResetArticleScroll();
    }

    public void Close()
    {
        if (scrollResetRoutine != null)
        {
            StopCoroutine(scrollResetRoutine);
            scrollResetRoutine = null;
        }

        if (reportPanel != null)
            reportPanel.SetActive(false);
    }

    private void ResetArticleScroll()
    {
        if (articleScrollRect == null)
            return;

        if (scrollResetRoutine != null)
            StopCoroutine(scrollResetRoutine);

        scrollResetRoutine =
            StartCoroutine(ResetScrollRoutine());
    }

    private IEnumerator ResetScrollRoutine()
    {
        yield return null;

        Canvas.ForceUpdateCanvases();

        if (articleScrollRect.content != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(
                articleScrollRect.content
            );
        }

        Canvas.ForceUpdateCanvases();

        articleScrollRect.StopMovement();
        articleScrollRect.verticalNormalizedPosition = 1f;

        scrollResetRoutine = null;
    }

    private void Publish()
    {
        if (!IsOpen)
            return;

        if (PauseMenuController.Instance != null &&
            PauseMenuController.Instance.IsPaused)
            return;

        JournalManager journal = JournalManager.Instance;

        if (journal == null)
            return;

        if (journal.HasInformation(FinalReportID))
            return;

        if (CaseResolutionManager.Instance == null ||
            !CaseResolutionManager.Instance.IsCaseResolved)
            return;

        journal.AddEntry(
            FinalReportID,
            "Final Investigation Report",
            "The journalist published an investigative " +
            "report documenting Daniel Mercer's death, " +
            "the concealment of his remains, and the " +
            "suppression of the original investigation " +
            "by Frank Bell and Michael Dwyer. " +
            "The report distinguishes established " +
            "evidence from Bell's account of an " +
            "accidental fall.",
            "Interpretation",
            "Published Investigation"
        );

        if (publishButton != null)
            publishButton.interactable = false;

        Close();

        Debug.Log(
            "Final investigation report published."
        );

        OnReportPublished?.Invoke();
    }

    private void OnDestroy()
    {
        if (closeButton != null)
            closeButton.onClick.RemoveListener(Close);

        if (publishButton != null)
            publishButton.onClick.RemoveListener(Publish);

        if (Instance == this)
            Instance = null;
    }
}
