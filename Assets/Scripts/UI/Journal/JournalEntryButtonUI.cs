
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class JournalEntryButtonUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text informationTypeText;
    [SerializeField] private TMP_Text entryTitleText;
    [SerializeField] private GameObject selectionAccent;

    [Header("Selection Colors")]
    [SerializeField]
    private Color normalColor =
        new Color32(231, 228, 223, 255);

    [SerializeField]
    private Color selectedColor =
        new Color32(207, 193, 165, 255);

    [SerializeField]
    private Color highlightedColor =
        new Color32(245, 241, 232, 255);

    [SerializeField]
    private Color selectedHighlightedColor =
        new Color32(222, 210, 185, 255);

    public string InformationID { get; private set; }

    private Action<string> onEntryClicked;

    private void Awake()
    {
        if (button == null)
            button = GetComponent<Button>();

        if (button != null)
        {
            button.onClick.AddListener(HandleClick);
        }
    }

    public void Bind(
        JournalManager.JournalEntry entry,
        Action<string> clickCallback,
        bool isSelected = false)
    {
        if (entry == null)
            return;

        InformationID = entry.ID;
        onEntryClicked = clickCallback;

        if (informationTypeText != null)
        {
            informationTypeText.text =
                (entry.Type ?? "").ToUpperInvariant();
        }

        if (entryTitleText != null)
        {
            entryTitleText.text = entry.Title;
        }

        SetSelected(isSelected);

        if (button != null)
            button.interactable = true;

        RectTransform rect =
            transform as RectTransform;

        if (rect != null)
        {
            LayoutRebuilder.MarkLayoutForRebuild(rect);
        }
    }

    public void SetSelected(bool selected)
    {
        if (selectionAccent != null)
        {
            selectionAccent.SetActive(selected);
        }

        if (button == null)
            return;

        ColorBlock colors = button.colors;

        colors.normalColor = selected
            ? selectedColor
            : normalColor;

        colors.selectedColor = colors.normalColor;

        colors.highlightedColor = selected
            ? selectedHighlightedColor
            : highlightedColor;

        button.colors = colors;

        // Refresh the normal visual state immediately.
        if (button.targetGraphic != null)
        {
            button.targetGraphic.CrossFadeColor(
                colors.normalColor *
                colors.colorMultiplier,
                0f,
                true,
                true
            );
        }
    }

    private void HandleClick()
    {
        if (string.IsNullOrEmpty(InformationID))
            return;

        onEntryClicked?.Invoke(InformationID);
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(HandleClick);
        }
    }
}
