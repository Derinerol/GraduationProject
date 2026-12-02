using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SaveSlotUI : MonoBehaviour
{
    [SerializeField] private Button slotButton;
    [SerializeField] private TMP_Text slotLabelText;
    [SerializeField] private TMP_Text slotStatusText;
    [SerializeField] private TMP_Text locationText;
    [SerializeField] private TMP_Text timestampText;
    [SerializeField] private TMP_Text progressText;

    private Action clicked;

    private void Awake()
    {
        if (slotButton == null) slotButton = GetComponent<Button>();
        if (slotButton != null) slotButton.onClick.AddListener(HandleClick);
    }

    public void Bind(SaveGameManager.SlotInfo info, bool saveMode,
        bool latest, string location, Action onClick)
    {
        clicked = onClick;
        if (slotButton == null) slotButton = GetComponent<Button>();
        slotLabelText.text = info.SlotID == 0 ? "AUTOSAVE" : $"SLOT {info.SlotID:00}";
        bool valid = info.Status == SaveGameManager.SlotStatus.Valid;
        slotStatusText.text = valid ? (latest && info.ReportPublished ? "LATEST / COMPLETED" :
            latest ? "MOST RECENT" : info.ReportPublished ? "COMPLETED" : "") : "";
        timestampText.text = "";
        progressText.text = "";
        if (valid)
        {
            locationText.text = location;
            timestampText.text = info.SavedAtUtc.ToLocalTime().ToString("dd MMM yyyy · HH:mm",
                System.Globalization.CultureInfo.InvariantCulture);
            long minutes = (long)(info.PlayTimeSeconds / 60f);
            string duration = minutes >= 60 ? $"{minutes / 60}h {minutes % 60}m" : $"{minutes}m";
            progressText.text = $"{duration} · {info.JournalEntryCount} entries · {info.FormedHypothesisCount} hypotheses";
        }
        else if (info.Status == SaveGameManager.SlotStatus.Empty)
        {
            locationText.text = "Empty slot";
            progressText.text = saveMode ? "Available for saving" : "No saved investigation";
        }
        else
        {
            locationText.text = "Invalid save";
            progressText.text = saveMode ? "Can be replaced" : "Save data could not be read";
        }
        if (slotButton != null) slotButton.interactable = saveMode ? info.SlotID != 0 : valid;
    }

    public void SetUnavailable()
    {
        clicked = null;
        if (slotButton == null) slotButton = GetComponent<Button>();
        if (slotButton != null) slotButton.interactable = false;
        slotStatusText.text = "";
        locationText.text = "Unavailable";
        timestampText.text = "";
        progressText.text = "";
    }

    private void HandleClick() => clicked?.Invoke();
    private void OnDestroy()
    {
        if (slotButton != null) slotButton.onClick.RemoveListener(HandleClick);
    }
}
