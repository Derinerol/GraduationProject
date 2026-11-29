using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Attach to the always-active JournalUIRoot, not JournalPanel_New.
public class JournalUIController : MonoBehaviour
{
    [Serializable]
    private class NoteView
    {
        public GameObject details;
        public TMP_Text typeText, titleText, sourceText, descriptionText;
        public ScrollRect scroll;
        public void Show(JournalManager.JournalEntry entry, string typeOverride = null)
        {
            details.SetActive(entry != null);
            if (entry == null) return;
            if (typeText != null) typeText.text = typeOverride ?? (entry.Type ?? "").ToUpperInvariant();
            titleText.text = entry.Title;
            if (sourceText != null) sourceText.text = "Source: " + entry.Source;
            descriptionText.text = entry.Description;
        }
        public void ResetScroll()
        {
            if (scroll == null || !scroll.isActiveAndEnabled) return;
            Canvas.ForceUpdateCanvases();
            if (scroll.content != null) LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f;
        }
    }

    [Serializable]
    private class SlotView
    {
        public NoteView note;
        public GameObject emptyState;
        public Button chooseButton, replaceButton, removeButton;
    }

    [Header("Shared Shell")]
    [SerializeField] private GameObject journalPanel;
    [SerializeField] private GameObject informationSpread, connectionsSpread, hypothesesSpread;
    [SerializeField] private Button informationTab, connectionsTab, hypothesesTab, closeButton;
    [SerializeField] private TMP_Text connectionsTabLabel;
    [SerializeField] private GameObject discoveryNotificationPanel;
    [SerializeField] private TMP_Text discoveryNotificationText;
    [SerializeField] private JournalEntryButtonUI entryPrefab;
    [Header("Information Spread")]
    [SerializeField] private TMP_InputField informationSearch;
    [SerializeField] private TMP_Dropdown typeDropdown, sortDropdown;
    [SerializeField] private ScrollRect informationListScroll;
    [SerializeField] private TMP_Text entryCountText;
    [SerializeField] private GameObject informationEmptyMessage;
    [SerializeField] private NoteView informationNote;
    [SerializeField] private Button informationAddButton;
    [SerializeField] private TMP_Text informationAddLabel, informationConnectionCount;
    [Header("Connections Spread")]
    [SerializeField] private SlotView firstSlot, secondSlot;
    [SerializeField] private Button connectButton;
    [SerializeField] private TMP_Text connectionStatusText;
    [Header("Hypotheses Spread")]
    [SerializeField] private TMP_InputField hypothesisSearch;
    [SerializeField] private ScrollRect hypothesisListScroll;
    [SerializeField] private TMP_Text hypothesisCountText;
    [SerializeField] private GameObject emptyHypothesesText, hypothesisEmptyMessage;
    [SerializeField] private NoteView hypothesisNote;
    [SerializeField] private JournalEntryButtonUI supportingEntry1, supportingEntry2;
    [SerializeField] private Button hypothesisAddButton;
    [SerializeField] private TMP_Text hypothesisAddLabel, hypothesisConnectionCount;
    [Header("Tab Styling")]
    [SerializeField] private float activeTabX = -12f, inactiveTabX = -28f;
    [SerializeField] private Color activeTabColor = new Color32(255, 242, 211, 255);
    [SerializeField] private Color inactiveTabColor = new Color32(229, 224, 212, 255);

    private JournalManager journal;
    private JournalManager.NotebookState state;
    private readonly List<JournalEntryButtonUI> informationButtons = new();
    private readonly List<JournalEntryButtonUI> hypothesisButtons = new();
    private bool initialized, wasOpen, dirty = true;
    private int targetSlot = -1;
    private string statusOverride;
    private string lastInformationNote, lastHypothesisNote, lastFirst, lastSecond;
    private static readonly string[] Types = { "", "Evidence", "Observation", "Claim", "Hypothesis", "Event", "Interpretation" };
    private int Count => state.slots.Count(id => !string.IsNullOrEmpty(id));

    private void Start()
    {
        journal = JournalManager.Instance;
        if (journal == null) { Debug.LogError("JournalUIController: JournalManager not found.", this); return; }
        state = journal.Notebook;
        // Reuse the existing scene binding API; legacy UI references are deliberately null.
        journal.BindSceneUI(journalPanel, null, null, null, null,
            discoveryNotificationPanel, discoveryNotificationText, null, null, null);
        informationSearch.SetTextWithoutNotify(state.informationSearch);
        hypothesisSearch.SetTextWithoutNotify(state.hypothesisSearch);
        typeDropdown.SetValueWithoutNotify(Mathf.Clamp(state.typeIndex, 0, Types.Length - 1));
        sortDropdown.SetValueWithoutNotify(Mathf.Clamp(state.sortIndex, 0, 3));
        typeDropdown.RefreshShownValue(); sortDropdown.RefreshShownValue();
        informationTab.onClick.AddListener(() => SwitchSpread(0));
        connectionsTab.onClick.AddListener(() => SwitchSpread(1));
        hypothesesTab.onClick.AddListener(() => SwitchSpread(2));
        closeButton.onClick.AddListener(journal.CloseJournal);
        informationSearch.onValueChanged.AddListener(value => { state.informationSearch = value; RebuildInformation(true); });
        hypothesisSearch.onValueChanged.AddListener(value => { state.hypothesisSearch = value; RebuildHypotheses(true); });
        typeDropdown.onValueChanged.AddListener(value => { state.typeIndex = value; RebuildInformation(true); });
        sortDropdown.onValueChanged.AddListener(value => { state.sortIndex = value; RebuildInformation(true); });
        informationAddButton.onClick.AddListener(() => AddOrRemove(state.informationID));
        hypothesisAddButton.onClick.AddListener(() => AddOrRemove(state.hypothesisID));
        BindSlot(firstSlot, 0); BindSlot(secondSlot, 1);
        connectButton.onClick.AddListener(Connect);
        journal.OnEntryAdded += EntryAdded;
        initialized = true;
        ApplySpread();
    }

    private void EntryAdded(JournalManager.JournalEntry entry) { dirty = true; }
    private void LateUpdate()
    {
        if (!initialized) return;
        bool open = journalPanel.activeInHierarchy;
        if (open && (!wasOpen || dirty)) RefreshAll();
        if (open) SaveListPosition();
        wasOpen = open;
    }
    private void OnDestroy()
    {
        if (journal != null) journal.OnEntryAdded -= EntryAdded;
    }
    private void BindSlot(SlotView view, int index)
    {
        view.chooseButton.onClick.AddListener(() => Choose(index));
        view.replaceButton.onClick.AddListener(() => Choose(index));
        view.removeButton.onClick.AddListener(() => { state.slots[index] = null; statusOverride = null; RefreshDetails(); });
    }
    private void Choose(int index)
    {
        SaveListPosition();
        targetSlot = index;
        state.spread = 0;
        ApplySpread();
        RefreshAll();
    }
    private void SwitchSpread(int index)
    {
        SaveListPosition();
        targetSlot = -1; // Tab navigation cancels explicit slot-picking mode.
        state.spread = index;
        ApplySpread();
        RefreshAll();
    }
    private void ApplySpread()
    {
        informationSpread.SetActive(state.spread == 0);
        connectionsSpread.SetActive(state.spread == 1);
        hypothesesSpread.SetActive(state.spread == 2);
        StyleTab(informationTab, state.spread == 0);
        StyleTab(connectionsTab, state.spread == 1);
        StyleTab(hypothesesTab, state.spread == 2);
    }
    private void StyleTab(Button button, bool active)
    {
        RectTransform rect = (RectTransform)button.transform;
        Vector2 p = rect.anchoredPosition; p.x = active ? activeTabX : inactiveTabX; rect.anchoredPosition = p;
        ColorBlock colors = button.colors;
        colors.normalColor = active ? activeTabColor : inactiveTabColor;
        colors.selectedColor = colors.normalColor;
        button.colors = colors;
    }
    private void RefreshAll()
    {
        dirty = false;
        if (state.spread == 0) RebuildInformation(false);
        if (state.spread == 2) RebuildHypotheses(false);
        RefreshDetails();
    }
    private void SaveListPosition()
    {
        if (state == null || !journalPanel.activeInHierarchy) return;
        if (state.spread == 0 && informationListScroll.isActiveAndEnabled)
            state.informationScroll = Mathf.Clamp01(informationListScroll.verticalNormalizedPosition);
        if (state.spread == 2 && hypothesisListScroll.isActiveAndEnabled)
            state.hypothesisScroll = Mathf.Clamp01(hypothesisListScroll.verticalNormalizedPosition);
    }
    private static bool Matches(JournalManager.JournalEntry entry, string query)
    {
        query = (query ?? "").Trim();
        return query.Length == 0 || Contains(entry.Title, query) || Contains(entry.Description, query) || Contains(entry.Source, query);
    }
    private static bool Contains(string value, string query) => (value ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
    private void RebuildInformation(bool resetScroll)
    {
        var all = journal.GetEntries();
        string type = Types[Mathf.Clamp(state.typeIndex, 0, Types.Length - 1)];
        IEnumerable<JournalManager.JournalEntry> items = all.Where(e => (type == "" || string.Equals(e.Type, type, StringComparison.OrdinalIgnoreCase)) && Matches(e, state.informationSearch));
        switch (state.sortIndex)
        {
            case 1: break;
            case 2: items = items.OrderBy(e => e.Title, StringComparer.OrdinalIgnoreCase); break;
            case 3: items = items.OrderBy(e => e.Source, StringComparer.OrdinalIgnoreCase).ThenBy(e => e.Title, StringComparer.OrdinalIgnoreCase); break;
            default: items = items.Reverse(); break;
        }
        var list = items.ToList();
        BuildList(informationListScroll, informationButtons, list, state.informationID, OpenInformation, resetScroll, state.informationScroll);
        if (resetScroll) state.informationScroll = 1f;
        entryCountText.text = list.Count == all.Count ? $"{all.Count} recorded entries" : $"{list.Count} of {all.Count} recorded entries";
    }
    private void RebuildHypotheses(bool resetScroll)
    {
        var all = journal.GetEntries().Where(e => journal.TryGetHypothesisSupportingEntries(e.ID, out _, out _)).ToList();
        var list = all.Where(e => Matches(e, state.hypothesisSearch)).Reverse().ToList();
        BuildList(hypothesisListScroll, hypothesisButtons, list, state.hypothesisID, OpenHypothesis, resetScroll, state.hypothesisScroll);
        if (resetScroll) state.hypothesisScroll = 1f;
        hypothesisCountText.text = list.Count == all.Count ? $"{all.Count} hypotheses established" : $"{list.Count} of {all.Count} hypotheses established";
        emptyHypothesesText.SetActive(all.Count == 0);
    }
    private void BuildList(ScrollRect scroll, List<JournalEntryButtonUI> buttons, List<JournalManager.JournalEntry> entries, string selected, Action<string> callback, bool reset, float position)
    {
        foreach (var button in buttons) if (button != null) { button.gameObject.SetActive(false); Destroy(button.gameObject); }
        buttons.Clear();
        foreach (var entry in entries)
        {
            var button = Instantiate(entryPrefab, scroll.content);
            button.gameObject.SetActive(true);
            button.Bind(entry, callback, entry.ID == selected);
            buttons.Add(button);
        }
        if (scroll.isActiveAndEnabled)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = reset ? 1f : Mathf.Clamp01(position);
        }
    }
    private void OpenInformation(string id)
    {
        state.informationID = id;
        foreach (var button in informationButtons) button.SetSelected(button.InformationID == id);
        RefreshDetails();
    }
    private void OpenHypothesis(string id)
    {
        state.hypothesisID = id;
        foreach (var button in hypothesisButtons) button.SetSelected(button.InformationID == id);
        RefreshDetails();
    }
    private void NavigateToInformation(string id)
    {
        if (journal.GetEntry(id) == null) return;
        targetSlot = -1;
        state.informationSearch = ""; state.typeIndex = 0;
        informationSearch.SetTextWithoutNotify(""); typeDropdown.SetValueWithoutNotify(0); typeDropdown.RefreshShownValue();
        state.informationID = id;
        SwitchSpread(0);
        // Reveal the selected entry in the list, without changing sorting.
        Canvas.ForceUpdateCanvases();
        var row = informationButtons.Find(b => b.InformationID == id);
        if (row != null)
        {
            float range = informationListScroll.content.rect.height - informationListScroll.viewport.rect.height;
            if (range > 0f)
                informationListScroll.verticalNormalizedPosition = 1f - Mathf.Clamp01((-((RectTransform)row.transform).anchoredPosition.y - ((RectTransform)row.transform).rect.height * 0.5f) / range);
        }
    }
    private void AddOrRemove(string id)
    {
        if (journal.GetEntry(id) == null) return;
        int existing = Array.IndexOf(state.slots, id);
        if (targetSlot >= 0)
        {
            // Never allow one entry in both slots. Preserve the other slot on replacement.
            if (existing >= 0 && existing != targetSlot) return;
            state.slots[targetSlot] = id;
            targetSlot = -1; statusOverride = null; SwitchSpread(1); return;
        }
        if (existing >= 0) state.slots[existing] = null;
        else
        {
            int empty = Array.FindIndex(state.slots, string.IsNullOrEmpty);
            if (empty < 0) return;
            state.slots[empty] = id;
        }
        statusOverride = null;
        RefreshDetails();
    }
    private void RefreshDetails()
    {
        var info = journal.GetEntry(state.informationID);
        informationNote.Show(info);
        informationEmptyMessage.SetActive(info == null);
        UpdateAdd(informationAddButton, informationAddLabel, info, targetSlot);
        informationConnectionCount.text = targetSlot >= 0 ? $"Choosing entry {targetSlot + 1} — return to Connections to cancel." : $"{Count} of 2 entries selected";
        if (lastInformationNote != state.informationID && informationSpread.activeInHierarchy) { informationNote.ResetScroll(); lastInformationNote = state.informationID; }

        var hyp = journal.GetEntry(state.hypothesisID);
        bool formed = journal.TryGetHypothesisSupportingEntries(state.hypothesisID, out string a, out string b);
        if (!formed) hyp = null;
        hypothesisNote.Show(hyp, "PLAYER INTERPRETATION");
        hypothesisEmptyMessage.SetActive(hyp == null);
        UpdateAdd(hypothesisAddButton, hypothesisAddLabel, hyp, -1);
        hypothesisConnectionCount.text = $"{Count} of 2 entries selected";
        BindSupport(supportingEntry1, formed ? a : null);
        BindSupport(supportingEntry2, formed ? b : null);
        if (lastHypothesisNote != state.hypothesisID && hypothesesSpread.activeInHierarchy) { hypothesisNote.ResetScroll(); lastHypothesisNote = state.hypothesisID; }

        ShowSlot(firstSlot, 0, ref lastFirst);
        ShowSlot(secondSlot, 1, ref lastSecond);
        connectButton.interactable = Count == 2;
        connectionStatusText.text = statusOverride ?? (Count == 2 ? "Two entries selected." : Count == 1 ? "Select one more entry." : "Select two pieces of information.");
        connectionsTabLabel.text = Count == 0 ? "Connections" : $"Connections ({Count}/2)";
    }
    private void BindSupport(JournalEntryButtonUI button, string id)
    {
        var entry = journal.GetEntry(id);
        button.gameObject.SetActive(entry != null);
        if (entry != null) button.Bind(entry, NavigateToInformation);
    }
    private void ShowSlot(SlotView view, int index, ref string previous)
    {
        string id = state.slots[index];
        var entry = journal.GetEntry(id);
        view.note.Show(entry);
        view.emptyState.SetActive(entry == null);
        view.replaceButton.interactable = entry != null;
        view.removeButton.interactable = entry != null;
        if (previous != id && connectionsSpread.activeInHierarchy) { view.note.ResetScroll(); previous = id; }
    }
    private void UpdateAdd(Button button, TMP_Text label, JournalManager.JournalEntry entry, int slot)
    {
        button.gameObject.SetActive(entry != null);
        if (entry == null) return;
        int existing = Array.IndexOf(state.slots, entry.ID);
        if (slot >= 0)
        {
            button.interactable = existing < 0 || existing == slot;
            label.text = button.interactable ? $"Use as entry {slot + 1}" : "Already in other slot";
        }
        else
        {
            button.interactable = existing >= 0 || Count < 2;
            label.text = existing >= 0 ? "Remove from connection" : Count == 2 ? "Connection slots full" : "+ Add to connection";
        }
    }
    private void Connect()
    {
        var result = journal.TryFormHypothesis(state.slots[0], state.slots[1], out var hypothesis);
        if ((result == JournalManager.ConnectionResult.Success || result == JournalManager.ConnectionResult.AlreadyFormed) && hypothesis != null)
        {
            if (result == JournalManager.ConnectionResult.Success) { state.slots[0] = null; state.slots[1] = null; }
            statusOverride = result == JournalManager.ConnectionResult.AlreadyFormed ? "You have already established this hypothesis." : null;
            state.hypothesisID = hypothesis.ID;
            state.hypothesisSearch = "";
            hypothesisSearch.SetTextWithoutNotify("");
            SwitchSpread(2);
        }
        else
        {
            statusOverride = result == JournalManager.ConnectionResult.NoMatch ? "These entries do not establish a hypothesis." : "The connection could not be established.";
            RefreshDetails();
        }
    }
}
