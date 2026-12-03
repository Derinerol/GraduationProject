using System.Collections;
using TMPro;
using UnityEngine;

public class OpeningSequenceController : MonoBehaviour
{
    public static bool IsPlaying { get; private set; }
    public static bool IsOpeningPending => openingRequested;

    private static bool openingRequested;
    private static OpeningSequenceController activeInstance;

    [Header("Canvas Groups")]
    [SerializeField] private CanvasGroup backgroundCanvasGroup;
    [SerializeField] private CanvasGroup cardContentCanvasGroup;

    [Header("Cards")]
    [SerializeField] private GameObject locationCard;
    [SerializeField] private GameObject caseCard;

    [Header("Location Card Text")]
    [SerializeField] private TMP_Text locationTitleText;
    [SerializeField] private TMP_Text dateText;

    [Header("Case Card Text")]
    [SerializeField] private TMP_Text caseHeadlineText;
    [SerializeField] private TMP_Text caseBodyText;
    [SerializeField] private TMP_Text packageLineText;

    [Header("Timing")]
    [SerializeField, Min(0f)] private float fadeDuration = 0.7f;
    [SerializeField, Min(0f)] private float locationCardDuration = 2.8f;
    [SerializeField, Min(0f)] private float caseCardDuration = 5.5f;

    public static void RequestOpening() => openingRequested = true;
    public static void CancelOpeningRequest() => openingRequested = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        openingRequested = false;
        IsPlaying = false;
        activeInstance = null;
    }

    private void Awake()
    {
        if (!openingRequested)
        {
            gameObject.SetActive(false);
            return;
        }

        openingRequested = false;

        if (backgroundCanvasGroup == null || cardContentCanvasGroup == null ||
            locationCard == null || caseCard == null ||
            locationTitleText == null || dateText == null ||
            caseHeadlineText == null || caseBodyText == null || packageLineText == null)
        {
            Debug.LogError("OpeningSequenceController: Required UI references are missing.", this);
            gameObject.SetActive(false);
            return;
        }

        activeInstance = this;
        IsPlaying = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;

        backgroundCanvasGroup.alpha = 1f;
        backgroundCanvasGroup.interactable = false;
        backgroundCanvasGroup.blocksRaycasts = true;
        cardContentCanvasGroup.alpha = 0f;
        cardContentCanvasGroup.interactable = false;
        cardContentCanvasGroup.blocksRaycasts = false;

        locationCard.SetActive(true);
        caseCard.SetActive(false);

        locationTitleText.text = "GRAYFORD";
        dateText.text = "OCTOBER 1998";
        caseHeadlineText.text = "Seven years ago, Daniel Mercer disappeared.";
        caseBodyText.text = "The search ended without answers.";
        packageLineText.text = "An anonymous package has brought the case back into question.";
    }

    private void Start()
    {
        if (activeInstance == this && IsPlaying)
            StartCoroutine(PlayOpeningSequence());
    }

    private IEnumerator PlayOpeningSequence()
    {
        yield return Fade(cardContentCanvasGroup, 1f, fadeDuration);
        yield return new WaitForSecondsRealtime(locationCardDuration);
        yield return Fade(cardContentCanvasGroup, 0f, fadeDuration);

        locationCard.SetActive(false);
        caseCard.SetActive(true);

        yield return Fade(cardContentCanvasGroup, 1f, fadeDuration);
        yield return new WaitForSecondsRealtime(caseCardDuration);
        yield return Fade(cardContentCanvasGroup, 0f, fadeDuration);
        yield return Fade(backgroundCanvasGroup, 0f, fadeDuration + 0.3f);

        ReleaseOpening();
        gameObject.SetActive(false);
        Debug.Log("Opening sequence completed.");
    }

    private IEnumerator Fade(CanvasGroup group, float targetAlpha, float duration)
    {
        if (duration <= 0f)
        {
            group.alpha = targetAlpha;
            yield break;
        }

        float initialAlpha = group.alpha;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(initialAlpha, targetAlpha, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
        group.alpha = targetAlpha;
    }

    private void ReleaseOpening()
    {
        if (activeInstance != this)
            return;

        activeInstance = null;
        IsPlaying = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        // If the overlay is interrupted, release the save manager's wait.
        if (activeInstance == this)
        {
            if (backgroundCanvasGroup != null)
            {
                backgroundCanvasGroup.alpha = 0f;
                backgroundCanvasGroup.blocksRaycasts = false;
            }
            if (cardContentCanvasGroup != null)
                cardContentCanvasGroup.alpha = 0f;
        }
        ReleaseOpening();
    }

    private void OnDestroy() => ReleaseOpening();
}
