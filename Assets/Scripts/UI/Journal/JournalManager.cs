
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class JournalManager : MonoBehaviour
{
    public static JournalManager Instance { get; private set; }

    [System.Serializable]
    private class HypothesisDefinition
    {
        [Header("Identity")]
        public string hypothesisID;
        public string informationEntryID;
        public string title;

        [TextArea(3, 8)]
        public string description;

        [Header("Required Information")]
        public string requiredInformationID1;
        public string requiredInformationID2;
    }

    [Header("Journal UI")]
    [SerializeField] private GameObject journalPanel;
    [SerializeField] private TMP_Text journalEntriesText;
    [SerializeField] private Button closeButton;

    [Header("Selectable Entries")]
    [SerializeField] private Transform entryList;
    [SerializeField] private Button entryButtonPrefab;
    [SerializeField] private ScrollRect noteScrollRect;

    [Header("Discovery Notification")]
    [SerializeField] private GameObject discoveryNotificationPanel;
    [SerializeField] private TMP_Text discoveryNotificationText;
    [SerializeField] private float notificationDuration = 3f;

    [Header("Hypothesis Connections")]
    [SerializeField] private Button connectButton;
    [SerializeField] private TMP_Text connectionStatusText;

    [Header("Selection Display (Optional)")]
    [SerializeField] private TMP_Text selectionSlot1Text;
    [SerializeField] private TMP_Text selectionSlot2Text;
    [SerializeField] private Button clearSelectionButton;
    [SerializeField] private Color selectedEntryColor = new Color(0.39f, 0.47f, 0.52f);
    private readonly Dictionary<string, Button> buttonsByID = new Dictionary<string, Button>();

    [SerializeField]
    private List<HypothesisDefinition> hypothesisDefinitions =
        new List<HypothesisDefinition>();

    private readonly List<string> selectedInformationIDs =
        new List<string>();

    private Coroutine notificationCoroutine;
    private Coroutine noteScrollResetCoroutine;

    private readonly List<JournalEntry> entries =
        new List<JournalEntry>();

    private readonly HashSet<string> discoveredIDs =
        new HashSet<string>();

    private readonly List<Button> entryButtons =
        new List<Button>();

    private readonly HashSet<string> formedHypothesisIDs =
        new HashSet<string>();

    public string SelectedInformationID { get; private set; }

    public sealed class JournalEntry
    {
        public string ID { get; }
        public string Title { get; }
        public string Description { get; }
        public string Type { get; }
        public string Source { get; }

        public JournalEntry(
            string id,
            string title,
            string description,
            string type,
            string source)
        {
            ID = id;
            Title = title;
            Description = description;
            Type = type;
            Source = source;
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);

        if (journalPanel != null)
            journalPanel.SetActive(false);

        if (discoveryNotificationPanel != null)
            discoveryNotificationPanel.SetActive(false);
        else if (discoveryNotificationText != null)
            discoveryNotificationText.gameObject.SetActive(false);

        if (closeButton != null)
            closeButton.onClick.AddListener(CloseJournal);

        if (connectButton != null)
            connectButton.onClick.AddListener(ConnectSelectedEntries);

        if (connectionStatusText != null)
            connectionStatusText.text = "";

        if (journalEntriesText != null)
            journalEntriesText.gameObject.SetActive(false);

        UpdateJournalUI();
    }

    public void BindSceneUI(
        GameObject newJournalPanel,
        TMP_Text newJournalEntriesText,
        Button newCloseButton,
        Transform newEntryList,
        Button newEntryButtonPrefab,
        GameObject newDiscoveryNotificationPanel,
        TMP_Text newDiscoveryNotificationText,
        Button newConnectButton,
        TMP_Text newConnectionStatusText,
        ScrollRect newNoteScrollRect = null)
    {
        // Connect the persistent manager to this scene's UI.
        journalPanel = newJournalPanel;
        journalEntriesText = newJournalEntriesText;
        closeButton = newCloseButton;
        entryList = newEntryList;
        entryButtonPrefab = newEntryButtonPrefab;
        discoveryNotificationPanel = newDiscoveryNotificationPanel;
        discoveryNotificationText = newDiscoveryNotificationText;
        connectButton = newConnectButton;
        connectionStatusText = newConnectionStatusText;
        noteScrollRect = newNoteScrollRect;

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseJournal);
            closeButton.onClick.AddListener(CloseJournal);
        }

        if (connectButton != null)
        {
            connectButton.onClick.RemoveListener(ConnectSelectedEntries);
            connectButton.onClick.AddListener(ConnectSelectedEntries);
        }

        if (journalPanel != null)
            journalPanel.SetActive(false);

        if (discoveryNotificationPanel != null)
            discoveryNotificationPanel.SetActive(false);
        else if (discoveryNotificationText != null)
            discoveryNotificationText.gameObject.SetActive(false);

        if (journalEntriesText != null)
            journalEntriesText.gameObject.SetActive(false);

        if (connectionStatusText != null)
            connectionStatusText.text = "";

        UpdateJournalUI();

        Debug.Log("JournalManager connected to the current scene's UI.");
    }

    public bool HasHypothesis(string hypothesisID)
    {
        return formedHypothesisIDs.Contains(hypothesisID);
    }

    public bool HasInformation(string informationID)
    {
        return discoveredIDs.Contains(informationID);
    }

    public enum ConnectionResult
    {
        Success,
        NoMatch,
        AlreadyFormed,
        InvalidSelection,
        InvalidDefinition
    }


    public ConnectionResult TryFormHypothesis(
        string firstID,
        string secondID,
        out JournalEntry resultingHypothesis)
    {
        resultingHypothesis = null;

        if (string.IsNullOrEmpty(firstID) ||
            string.IsNullOrEmpty(secondID) ||
            firstID == secondID)
        {
            return ConnectionResult.InvalidSelection;
        }

        if (!HasInformation(firstID) ||
            !HasInformation(secondID))
        {
            return ConnectionResult.InvalidSelection;
        }

        HypothesisDefinition matchedHypothesis = null;

        foreach (HypothesisDefinition definition
                 in hypothesisDefinitions)
        {
            if (definition == null)
                continue;

            bool matches =
                (firstID == definition.requiredInformationID1 &&
                 secondID == definition.requiredInformationID2) ||

                (firstID == definition.requiredInformationID2 &&
                 secondID == definition.requiredInformationID1);

            if (matches)
            {
                matchedHypothesis = definition;
                break;
            }
        }

        if (matchedHypothesis == null)
        {
            return ConnectionResult.NoMatch;
        }

        if (string.IsNullOrWhiteSpace(
                matchedHypothesis.hypothesisID) ||
            string.IsNullOrWhiteSpace(
                matchedHypothesis.informationEntryID))
        {
            Debug.LogError(
                "JournalManager: Invalid hypothesis definition."
            );

            return ConnectionResult.InvalidDefinition;
        }

        if (formedHypothesisIDs.Contains(
                matchedHypothesis.hypothesisID))
        {
            resultingHypothesis = GetEntry(
                matchedHypothesis.informationEntryID
            );

            return ConnectionResult.AlreadyFormed;
        }

        formedHypothesisIDs.Add(
            matchedHypothesis.hypothesisID
        );

        AddEntry(
            matchedHypothesis.informationEntryID,
            matchedHypothesis.title,
            matchedHypothesis.description,
            "Hypothesis",
            "Player interpretation"
        );

        resultingHypothesis = GetEntry(
            matchedHypothesis.informationEntryID
        );

        return ConnectionResult.Success;
    }

    public event System.Action<JournalEntry> OnEntryAdded;

    public IReadOnlyList<JournalEntry> GetEntries()
    {
        return entries.AsReadOnly();
    }

    public JournalEntry GetEntry(string informationID)
    {
        if (string.IsNullOrEmpty(informationID))
            return null;

        return entries.Find(
            entry => entry.ID == informationID
        );
    }


    public sealed class NotebookState
    {
        public int spread = 0;

        public string informationID;
        public string hypothesisID;

        public string informationSearch = "";
        public string hypothesisSearch = "";

        public int typeIndex = 0;
        public int sortIndex = 0;

        public float informationScroll = 1f;
        public float hypothesisScroll = 1f;

        public readonly string[] slots = new string[2];
    }

    public NotebookState Notebook { get; } =
        new NotebookState();

    public bool TryGetHypothesisSupportingEntries(
        string informationEntryID,
        out string firstInformationID,
        out string secondInformationID)
    {
        firstInformationID = null;
        secondInformationID = null;

        HypothesisDefinition definition =
            hypothesisDefinitions.Find(h =>
                h != null &&
                h.informationEntryID == informationEntryID &&
                formedHypothesisIDs.Contains(h.hypothesisID)
            );

        if (definition == null)
            return false;

        firstInformationID =
            definition.requiredInformationID1;

        secondInformationID =
            definition.requiredInformationID2;

        return true;
    }

    public void AddEntry(
    string informationID,
    string title,
    string description,
    string informationType,
    string informationSource)
    {
        if (string.IsNullOrWhiteSpace(informationID))
        {
            Debug.LogError(
                "JournalManager: Cannot add an entry without an ID."
            );

            return;
        }

        if (discoveredIDs.Contains(informationID))
        {
            Debug.Log("Already recorded: " + title);
            return;
        }

        discoveredIDs.Add(informationID);

        JournalEntry newEntry = new JournalEntry(
            informationID,
            title,
            description,
            informationType,
            informationSource
        );

        entries.Add(newEntry);

        UpdateJournalUI();
        ShowDiscoveryNotification(title);

        Debug.Log("New information recorded: " + title);

        OnEntryAdded?.Invoke(newEntry);
    }

    public void RecordClaim(
        string informationID,
        string title,
        string description,
        string informationSource)
    {
        AddEntry(
            informationID,
            title,
            description,
            "Claim",
            informationSource
        );
    }

    private void UpdateJournalUI()
    {
        foreach (Button button in entryButtons)
        {
            if (button != null)
                Destroy(button.gameObject);
        }

        entryButtons.Clear();
        buttonsByID.Clear();

        if (entryList == null || entryButtonPrefab == null)
            return;

        foreach (JournalEntry entry in entries)
        {
            Button button = Instantiate(
                entryButtonPrefab,
                entryList
            );

            TMP_Text buttonText =
                button.GetComponentInChildren<TMP_Text>();

            if (buttonText != null)
                buttonText.text = entry.Title;

            button.onClick.AddListener(
                () => SelectEntry(entry.ID)
            );

            entryButtons.Add(button);
            buttonsByID[entry.ID] = button;
        }

        RefreshSelectionUI();
    }

    private void SelectEntry(string informationID)
    {
        SelectedInformationID = informationID;

        if (selectedInformationIDs.Contains(informationID))
        {
            selectedInformationIDs.Remove(informationID);
        }
        else if (selectedInformationIDs.Count < 2)
        {
            selectedInformationIDs.Add(informationID);
        }
        else
        {
            SetConnectionStatus(
                "You can select only two entries at a time."
            );
        }

        JournalEntry entry = entries.Find(
            item => item.ID == informationID
        );

        if (entry == null)
            return;

        Debug.Log("Selected journal entry: " + entry.Title);

        if (journalEntriesText != null)
        {
            journalEntriesText.gameObject.SetActive(true);

            journalEntriesText.text =
                "[" + entry.Type + "]\n" +
                "Source: " + entry.Source + "\n" +
                entry.Title + "\n" +
                entry.Description;

            ResetNoteScrollToTop();
        }

        RefreshSelectionUI();

        if (selectedInformationIDs.Count == 0)
            SetConnectionStatus("No entries selected.");
        else if (selectedInformationIDs.Count == 1)
            SetConnectionStatus("Select one more entry.");
        else
            SetConnectionStatus("Two entries selected.");
    }

    // Refresh the layout after changing note text, then return to the top.
    private void ResetNoteScrollToTop()
    {
        if (noteScrollRect == null)
            return;

        if (noteScrollResetCoroutine != null)
            StopCoroutine(noteScrollResetCoroutine);

        noteScrollResetCoroutine = StartCoroutine(ResetNoteScrollNextFrame());
    }

    private IEnumerator ResetNoteScrollNextFrame()
    {
        yield return null;

        if (noteScrollRect != null && noteScrollRect.isActiveAndEnabled)
        {
            Canvas.ForceUpdateCanvases();
            if (noteScrollRect.content != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(noteScrollRect.content);

            noteScrollRect.StopMovement();
            noteScrollRect.verticalNormalizedPosition = 1f;
        }

        noteScrollResetCoroutine = null;
    }

    private void ShowDiscoveryNotification(string title)
    {
        if (discoveryNotificationText == null)
            return;

        discoveryNotificationText.text =
            "Information recorded: " + title;

        if (discoveryNotificationPanel != null)
            discoveryNotificationPanel.SetActive(true);
        else
            discoveryNotificationText.gameObject.SetActive(true);

        if (notificationCoroutine != null)
            StopCoroutine(notificationCoroutine);

        notificationCoroutine =
            StartCoroutine(HideDiscoveryNotification());
    }

    private IEnumerator HideDiscoveryNotification()
    {
        yield return new WaitForSeconds(notificationDuration);

        if (discoveryNotificationPanel != null)
            discoveryNotificationPanel.SetActive(false);
        else if (discoveryNotificationText != null)
            discoveryNotificationText.gameObject.SetActive(false);

        notificationCoroutine = null;
    }

    public void OpenJournal()
    {
        if (journalPanel != null)
            journalPanel.SetActive(true);
    }

    public void CloseJournal()
    {
        if (journalPanel != null)
            journalPanel.SetActive(false);
    }

    public bool IsJournalOpen()
    {
        return journalPanel != null && journalPanel.activeSelf;
    }


    private void Update()
    {
        if (SaveGameManager.IsLoading || Keyboard.current == null)
            return;

        if (PauseMenuController.Instance != null &&
    PauseMenuController.Instance.IsPaused)
        {
            return;
        }

        if (FinalReportUI.Instance != null && FinalReportUI.Instance.IsOpen)
            return;

        if (EventSystem.current != null)
        {
            GameObject selectedObject =
                EventSystem.current.currentSelectedGameObject;

            if (selectedObject != null)
            {
                TMP_InputField inputField =
                    selectedObject.GetComponentInParent<TMP_InputField>();

                if (inputField != null && inputField.isFocused)
                    return;
            }
        }

        if (Keyboard.current.jKey.wasPressedThisFrame)
        {
            if (IsJournalOpen())
                CloseJournal();
            else
                OpenJournal();
        }
    }



    private void ConnectSelectedEntries()
    {
        if (selectedInformationIDs.Count != 2)
        {
            SetConnectionStatus(
                "Select two entries first."
            );

            return;
        }

        ConnectionResult result = TryFormHypothesis(
            selectedInformationIDs[0],
            selectedInformationIDs[1],
            out JournalEntry hypothesis
        );

        selectedInformationIDs.Clear();

        RefreshSelectionUI();

        switch (result)
        {
            case ConnectionResult.Success:

                SetConnectionStatus(
                    hypothesis != null
                        ? "Hypothesis formed: " + hypothesis.Title
                        : "Hypothesis formed."
                );

                break;

            case ConnectionResult.NoMatch:

                SetConnectionStatus(
                    "These pieces of information do not " +
                    "form a known hypothesis."
                );

                break;

            case ConnectionResult.AlreadyFormed:

                SetConnectionStatus(
                    "You have already formed this hypothesis."
                );

                break;

            case ConnectionResult.InvalidSelection:

                SetConnectionStatus(
                    "Select two valid information entries."
                );

                break;

            case ConnectionResult.InvalidDefinition:

                SetConnectionStatus(
                    "The hypothesis could not be established."
                );

                break;
        }
    }


    // Debug helpers used by InvestigationDebug.
    public bool DebugGrantInformation(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return false;
        if (HasInformation(id)) return true;
        AddEntry(id.Trim(), "[DEBUG] " + id.Trim(),
            "Granted for testing. Discover this normally to see its real description.",
            "Debug", "Developer tools");
        return HasInformation(id.Trim());
    }

    public bool DebugGrantHypothesis(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return false;
        id = id.Trim();
        if (HasHypothesis(id)) return true;

        HypothesisDefinition definition = hypothesisDefinitions.Find(
            h => h != null && h.hypothesisID == id);
        if (definition == null)
        {
            Debug.LogWarning("Debug: Hypothesis not configured in JournalManager: " + id);
            return false;
        }

        DebugGrantInformation(definition.requiredInformationID1);
        DebugGrantInformation(definition.requiredInformationID2);
        formedHypothesisIDs.Add(id);
        AddEntry(definition.informationEntryID, definition.title,
            definition.description, "Hypothesis", "Player interpretation");
        return true;
    }

    public void BindConnectionUI(TMP_Text firstSlot, TMP_Text secondSlot, Button clearButton)
    {
        if (clearSelectionButton != null)
            clearSelectionButton.onClick.RemoveListener(ClearSelection);

        selectionSlot1Text = firstSlot;
        selectionSlot2Text = secondSlot;
        clearSelectionButton = clearButton;

        if (clearSelectionButton != null)
            clearSelectionButton.onClick.AddListener(ClearSelection);

        RefreshSelectionUI();
    }

    public void ClearSelection()
    {
        selectedInformationIDs.Clear();
        RefreshSelectionUI();
        SetConnectionStatus("No entries selected.");
    }

    private void RefreshSelectionUI()
    {
        if (selectionSlot1Text != null)
            selectionSlot1Text.text = GetSelectedTitle(0);
        if (selectionSlot2Text != null)
            selectionSlot2Text.text = GetSelectedTitle(1);
        if (clearSelectionButton != null)
            clearSelectionButton.interactable = selectedInformationIDs.Count > 0;

        foreach (var pair in buttonsByID)
        {
            if (pair.Value == null) continue;
            bool selected = selectedInformationIDs.Contains(pair.Key);
            ColorBlock colors = pair.Value.colors;
            colors.normalColor = selected ? selectedEntryColor : Color.white;
            colors.selectedColor = colors.normalColor;
            pair.Value.colors = colors;
        }
    }

    private string GetSelectedTitle(int index)
    {
        if (index >= selectedInformationIDs.Count)
            return index == 0 ? "Select first entry" : "Select second entry";

        JournalEntry entry = entries.Find(e => e.ID == selectedInformationIDs[index]);
        return entry != null ? entry.Title : "Unknown entry";
    }

    private void SetConnectionStatus(string message)
    {
        if (connectionStatusText != null)
            connectionStatusText.text = message;
    }

    // Save-system API. Restore before loading a fresh gameplay scene.
    public List<JournalEntrySaveData> ExportEntries()
    {
        var result = new List<JournalEntrySaveData>(entries.Count);
        foreach (JournalEntry entry in entries)
        {
            result.Add(new JournalEntrySaveData
            {
                id = entry.ID,
                title = entry.Title,
                description = entry.Description,
                type = entry.Type,
                source = entry.Source
            });
        }
        return result;
    }

    public List<string> ExportFormedHypotheses()
    {
        var result = new List<string>(formedHypothesisIDs);
        result.Sort(System.StringComparer.Ordinal);
        return result;
    }

    public bool ValidateSavedJournal(
        IEnumerable<JournalEntrySaveData> savedEntries,
        IEnumerable<string> savedHypotheses,
        out string error)
    {
        error = null;
        if (savedEntries == null || savedHypotheses == null)
        {
            error = "Missing journal save data.";
            return false;
        }

        var ids = new HashSet<string>();
        foreach (JournalEntrySaveData entry in savedEntries)
        {
            if (entry == null || string.IsNullOrWhiteSpace(entry.id) ||
                !ids.Add(entry.id))
            {
                error = "Invalid or duplicate journal entry ID.";
                return false;
            }
        }

        var hypotheses = new HashSet<string>();
        foreach (string id in savedHypotheses)
        {
            if (string.IsNullOrWhiteSpace(id) || !hypotheses.Add(id))
            {
                error = "Invalid or duplicate hypothesis ID.";
                return false;
            }

            HypothesisDefinition definition = hypothesisDefinitions.Find(
                h => h != null && h.hypothesisID == id);

            if (definition == null ||
                !ids.Contains(definition.informationEntryID) ||
                !ids.Contains(definition.requiredInformationID1) ||
                !ids.Contains(definition.requiredInformationID2))
            {
                error = "Missing hypothesis definition or supporting entries: " + id;
                return false;
            }
        }
        return true;
    }

    public bool RestoreJournal(
        List<JournalEntrySaveData> savedEntries,
        List<string> savedHypotheses,
        out string error)
    {
        if (!ValidateSavedJournal(savedEntries, savedHypotheses, out error))
            return false;

        // Build replacement data before touching the current investigation.
        var restored = new List<JournalEntry>(savedEntries.Count);
        foreach (JournalEntrySaveData entry in savedEntries)
        {
            restored.Add(new JournalEntry(entry.id, entry.title,
                entry.description, entry.type, entry.source));
        }

        CloseJournal();
        if (notificationCoroutine != null)
            StopCoroutine(notificationCoroutine);
        notificationCoroutine = null;
        if (noteScrollResetCoroutine != null)
            StopCoroutine(noteScrollResetCoroutine);
        noteScrollResetCoroutine = null;

        if (discoveryNotificationPanel != null)
            discoveryNotificationPanel.SetActive(false);
        else if (discoveryNotificationText != null)
            discoveryNotificationText.gameObject.SetActive(false);

        entries.Clear();
        discoveredIDs.Clear();
        formedHypothesisIDs.Clear();
        foreach (JournalEntry entry in restored)
        {
            entries.Add(entry);
            discoveredIDs.Add(entry.ID);
        }
        formedHypothesisIDs.UnionWith(savedHypotheses);

        selectedInformationIDs.Clear();
        SelectedInformationID = null;
        Notebook.spread = 0;
        Notebook.informationID = null;
        Notebook.hypothesisID = null;
        Notebook.informationSearch = "";
        Notebook.hypothesisSearch = "";
        Notebook.typeIndex = 0;
        Notebook.sortIndex = 0;
        Notebook.informationScroll = 1f;
        Notebook.hypothesisScroll = 1f;
        System.Array.Clear(Notebook.slots, 0, Notebook.slots.Length);

        if (journalEntriesText != null)
        {
            journalEntriesText.text = "";
            journalEntriesText.gameObject.SetActive(false);
        }
        SetConnectionStatus("");
        UpdateJournalUI();
        RefreshSelectionUI();

        // Do not call AddEntry: restoration is not a new discovery.
        // The destination scene's JournalUIController rebuilds its UI.
        return true;
    }

    public void ClearInvestigationJournal()
    {
        RestoreJournal(new List<JournalEntrySaveData>(),
            new List<string>(), out _);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
