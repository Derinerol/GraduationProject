
using System.Collections;
using TMPro;
using UnityEngine;

public class LocationIndicatorUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text locationText;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Location")]
    [SerializeField] private string initialLocation = "Motel";

    [Header("Timing")]
    [SerializeField] private float initialDelay = 0.3f;
    [SerializeField] private float fadeInDuration = 0.8f;
    [SerializeField] private float displayDuration = 2.5f;
    [SerializeField] private float fadeOutDuration = 0.8f;

    private Coroutine transitionRoutine;

    private void Awake()
    {
        if (locationText == null)
            locationText =
                GetComponentInChildren<TMP_Text>(true);

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
    }

    private void Start()
    {
        ShowLocation(initialLocation);
    }

    public void ShowLocation(string newLocation)
    {
        if (string.IsNullOrWhiteSpace(newLocation))
            return;

        if (locationText == null || canvasGroup == null)
            return;

        if (transitionRoutine != null)
            StopCoroutine(transitionRoutine);

        transitionRoutine = StartCoroutine(
            ShowLocationRoutine(newLocation)
        );
    }

    private IEnumerator ShowLocationRoutine(string newLocation)
    {
        canvasGroup.alpha = 0f;

        locationText.text = newLocation;

        if (initialDelay > 0f)
        {
            yield return new WaitForSecondsRealtime(
                initialDelay
            );
        }

        yield return FadeTo(1f, fadeInDuration);

        if (displayDuration > 0f)
        {
            yield return new WaitForSecondsRealtime(
                displayDuration
            );
        }

        yield return FadeTo(0f, fadeOutDuration);

        transitionRoutine = null;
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

    private void OnDisable()
    {
        if (transitionRoutine != null)
        {
            StopCoroutine(transitionRoutine);
            transitionRoutine = null;
        }

        if (canvasGroup != null)
            canvasGroup.alpha = 0f;
    }
}
