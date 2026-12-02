
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class MainMenuButtonUI : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler,
    ISelectHandler,
    IDeselectHandler
{
    [Header("References")]
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text labelText;
    [SerializeField] private CanvasGroup selectionIndicator;

    [Header("Colors")]
    [SerializeField]
    private Color normalColor =
        new Color32(216, 209, 191, 255);

    [SerializeField]
    private Color highlightedColor =
        new Color32(179, 154, 112, 255);

    [SerializeField]
    private Color pressedColor =
        new Color32(224, 217, 197, 255);

    [SerializeField]
    private Color disabledColor =
        new Color32(108, 107, 100, 255);

    [Header("Animation")]
    [SerializeField] private float transitionDuration = 0.12f;

    private bool pointerOver;
    private bool selected;
    private bool pressed;

    private void Awake()
    {
        if (button == null)
            button = GetComponent<Button>();

        if (labelText == null)
            labelText = GetComponentInChildren<TMP_Text>(true);

        if (button != null)
            button.transition = Selectable.Transition.None;
    }

    private void OnEnable()
    {
        ResetInteractionState();

        if (EventSystem.current != null)
        {
            selected =
                EventSystem.current.currentSelectedGameObject
                == gameObject;
        }

        RefreshVisuals(true);
    }

    private void OnDisable()
    {
        ResetInteractionState();
        RefreshVisuals(true);
    }

    private void Update()
    {
        RefreshVisuals(false);
    }

    private void ResetInteractionState()
    {
        pointerOver = false;
        selected = false;
        pressed = false;
    }

    private void RefreshVisuals(bool immediate)
    {
        if (button == null)
            return;

        bool available = button.IsInteractable();

        bool highlighted =
            available && (pointerOver || selected);

        Color targetColor;

        if (!available)
            targetColor = disabledColor;
        else if (pressed && highlighted)
            targetColor = pressedColor;
        else if (highlighted)
            targetColor = highlightedColor;
        else
            targetColor = normalColor;

        float targetAlpha = highlighted ? 1f : 0f;

        float step = immediate || transitionDuration <= 0f
            ? 1f
            : Mathf.Clamp01(
                Time.unscaledDeltaTime / transitionDuration
            );

        if (labelText != null)
        {
            labelText.color = Color.Lerp(
                labelText.color,
                targetColor,
                step
            );
        }

        if (selectionIndicator != null)
        {
            selectionIndicator.alpha = Mathf.MoveTowards(
                selectionIndicator.alpha,
                targetAlpha,
                step
            );
        }

        if (!available)
            pressed = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        pointerOver = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pointerOver = false;
        pressed = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left &&
            button != null &&
            button.IsInteractable())
        {
            pressed = true;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        pressed = false;
    }

    public void OnSelect(BaseEventData eventData)
    {
        selected = true;
    }

    public void OnDeselect(BaseEventData eventData)
    {
        selected = false;
        pressed = false;
    }
}
