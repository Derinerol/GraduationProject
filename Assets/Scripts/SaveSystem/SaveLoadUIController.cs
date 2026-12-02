
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SaveLoadUIController : MonoBehaviour
{
    [Serializable]
    public class LocationName
    {
        public string sceneName;
        public string displayName;
    }

    [Header("Panel")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text subtitleText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button backButton;

    [Header("Confirmation")]
    [SerializeField] private ConfirmationDialogUI confirmationDialog;

    [Header("Slots in order: autosave, manual 1, 2, 3")]
    [SerializeField] private SaveSlotUI[] slots = new SaveSlotUI[4];

    [Header("Location display names")]
    [SerializeField] private LocationName[] locationNames;

    private bool saveMode;
    private bool confirmLoad = true;
    private Action backAction;

    public bool IsOpen => gameObject.activeInHierarchy;

    private void Awake()
    {
        if (backButton != null)
            backButton.onClick.AddListener(Back);
    }

    public void Show(
        bool forSaving,
        Action onBack,
        bool confirmLoad = true)
    {
        saveMode = forSaving;
        this.confirmLoad = confirmLoad;
        backAction = onBack;

        if (confirmationDialog != null)
            confirmationDialog.Hide();

        gameObject.SetActive(true);

        if (titleText != null)
            titleText.text = saveMode ? "Save Game" : "Load Game";

        if (subtitleText != null)
        {
            subtitleText.text = saveMode
                ? "SELECT A SAVE SLOT"
                : "SELECT AN INVESTIGATION";
        }

        RefreshSlots();

        if (SaveGameManager.Instance != null)
            ResetStatus();
    }

    public void Hide()
    {
        if (confirmationDialog != null)
            confirmationDialog.Hide();

        backAction = null;

        gameObject.SetActive(false);
    }

    private void Back()
    {
        if (SaveGameManager.IsLoading)
            return;

        backAction?.Invoke();
    }

    private void ResetStatus()
    {
        if (statusText == null)
            return;

        statusText.text = saveMode
            ? "Select a slot to save your investigation."
            : "Select an investigation to load.";
    }

    private void RefreshSlots()
    {
        SaveGameManager manager = SaveGameManager.Instance;

        int latest = -1;

        if (manager != null)
            manager.TryGetLatestValidSlot(out latest);

        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null)
                continue;

            // Autosave cannot be manually overwritten.
            slots[i].gameObject.SetActive(
                i != 0 || !saveMode
            );

            if (manager == null)
            {
                slots[i].SetUnavailable();
                continue;
            }

            int id = i;

            SaveGameManager.SlotInfo info =
                manager.GetSlotInfo(id);

            slots[i].Bind(
                info,
                saveMode,
                id == latest,
                DisplayName(info.SceneName),
                () => SelectSlot(id)
            );
        }

        if (manager == null && statusText != null)
        {
            statusText.text = "Save manager unavailable.";
        }
    }

    private string DisplayName(string sceneName)
    {
        if (locationNames != null)
        {
            foreach (LocationName item in locationNames)
            {
                if (item != null &&
                    item.sceneName == sceneName &&
                    !string.IsNullOrWhiteSpace(item.displayName))
                {
                    return item.displayName;
                }
            }
        }

        return string.IsNullOrEmpty(sceneName)
            ? ""
            : sceneName.Replace("_Investigation", "")
                       .Replace('_', ' ');
    }

    private void SelectSlot(int id)
    {
        SaveGameManager manager = SaveGameManager.Instance;

        if (manager == null ||
            SaveGameManager.IsLoading ||
            (saveMode && id == 0))
        {
            return;
        }

        SaveGameManager.SlotInfo info =
            manager.GetSlotInfo(id);

        // Loading is only permitted for valid saves.
        if (!saveMode &&
            info.Status != SaveGameManager.SlotStatus.Valid)
        {
            RefreshSlots();

            if (statusText != null)
                statusText.text = "This save cannot be loaded.";

            return;
        }

        string slotLabel = id == 0
            ? "Autosave"
            : $"Slot {id:00}";

        // Saving into an empty slot requires no confirmation.
        if (saveMode &&
            info.Status == SaveGameManager.SlotStatus.Empty)
        {
            ExecuteSlotAction(id);
            return;
        }

        // Overwriting an existing save always requires confirmation.
        if (saveMode)
        {
            bool invalidSave =
                info.Status != SaveGameManager.SlotStatus.Valid;

            string title = invalidSave
                ? "Replace Invalid Save?"
                : "Overwrite Save?";

            string message = invalidSave
                ? $"{slotLabel} contains unreadable save data. " +
                  "Replacing it will overwrite that data."
                : $"{slotLabel} already contains a saved investigation. " +
                  "Overwriting it will replace the previous progress.";

            RequestConfirmation(
                title,
                message,
                invalidSave ? "Replace" : "Overwrite",
                () => ExecuteSlotAction(id)
            );

            return;
        }

        // Loading from the Main Menu does not require confirmation.
        if (!confirmLoad)
        {
            ExecuteSlotAction(id);
            return;
        }

        // Loading during gameplay requires confirmation.
        RequestConfirmation(
            "Load Investigation?",
            $"Are you sure you want to load {slotLabel}? " +
            "Any progress made since your last save will be lost.",
            "Load Game",
            () => ExecuteSlotAction(id)
        );
    }

    private void RequestConfirmation(
        string title,
        string message,
        string confirmLabel,
        Action onConfirmed)
    {
        if (confirmationDialog == null)
        {
            Debug.LogError(
                "SaveLoadUIController: Confirmation dialog is missing.",
                this
            );

            if (statusText != null)
            {
                statusText.text =
                    "Confirmation unavailable. Operation cancelled.";
            }

            return;
        }

        confirmationDialog.Show(
            title,
            message,
            confirmLabel,
            onConfirmed
        );
    }

    private void ExecuteSlotAction(int id)
    {
        SaveGameManager manager = SaveGameManager.Instance;

        if (manager == null || SaveGameManager.IsLoading)
            return;

        if (saveMode)
        {
            bool success = manager.TrySave(
                id,
                out string error
            );

            RefreshSlots();

            if (statusText != null)
            {
                statusText.text = success
                    ? $"Investigation saved to Slot {id:00}."
                    : "Save failed: " + error;
            }
        }
        else
        {
            // Successful loading handles the scene transition.
            if (!manager.TryLoad(id, out string error))
            {
                RefreshSlots();

                if (statusText != null)
                    statusText.text = "Load failed: " + error;
            }
        }
    }

    private void OnDestroy()
    {
        if (backButton != null)
            backButton.onClick.RemoveListener(Back);
    }
}
