using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public class SaveGameManager : MonoBehaviour
{
    public static SaveGameManager Instance { get; private set; }
    public static bool IsLoading => Instance != null && Instance.loading;

    public const int AutosaveSlot = 0;
    public const int FirstManualSlot = 1;
    public const int LastManualSlot = 3;

    [Header("New Investigation")]
    [SerializeField] private string newGameSceneName;

    [Header("Autosave")]
    [SerializeField] private bool autosaveOnSceneTransition = true;

    private bool initialized;
    private bool gameplaySceneActive;
    private Coroutine pendingAutosave;
    private bool loading;
    private float playTimeSeconds;
    public float PlayTimeSeconds => playTimeSeconds;
    public static string SaveDirectory => Path.Combine(Application.persistentDataPath, "Saves");

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void Start()
    {
        gameplaySceneActive = FindInActiveScene<ClickToMove>() != null;
        initialized = true;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;

        if (pendingAutosave != null)
        {
            StopCoroutine(pendingAutosave);
            pendingAutosave = null;
        }

        gameplaySceneActive = FindInActiveScene<ClickToMove>() != null;

        // New Game writes its own initial autosave. Loading a save must
        // never overwrite the autosave just because a scene was loaded.
        if (!initialized || loading || !autosaveOnSceneTransition)
            return;

        pendingAutosave = StartCoroutine(AutosaveAfterSceneInitialization(scene));
    }

    private IEnumerator AutosaveAfterSceneInitialization(Scene destination)
    {
        // sceneLoaded is raised before Start. Allow scene initialization,
        // spawn placement and camera trigger updates to finish first.
        yield return null;
        yield return null;

        pendingAutosave = null;
        if (loading || !destination.isLoaded ||
            SceneManager.GetActiveScene().handle != destination.handle)
            yield break;

        gameplaySceneActive = FindInActiveScene<ClickToMove>() != null;
        if (!gameplaySceneActive) yield break;

        if (!TrySave(AutosaveSlot, out string error))
            Debug.LogWarning("Scene transition autosave skipped: " + error);
    }

    private void CancelPendingAutosave()
    {
        if (pendingAutosave == null) return;
        StopCoroutine(pendingAutosave);
        pendingAutosave = null;
    }

    private void Update()
    {
        if (!loading && gameplaySceneActive && JournalManager.Instance != null && Time.timeScale > 0f)
            playTimeSeconds += Time.unscaledDeltaTime;
    }

    private static bool ValidSlot(int slotID) => slotID >= AutosaveSlot && slotID <= LastManualSlot;

    public static string GetSlotPath(int slotID)
    {
        if (!ValidSlot(slotID)) throw new ArgumentOutOfRangeException(nameof(slotID));
        return Path.Combine(SaveDirectory, slotID == AutosaveSlot ? "autosave.json" : $"slot_{slotID:00}.json");
    }

    private static T FindInActiveScene<T>() where T : Component
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (T item in UnityEngine.Object.FindObjectsByType<T>(FindObjectsSortMode.None))
            if (item.gameObject.scene == scene) return item;
        return null;
    }

    public bool TrySave(int slotID, out string error)
    {
        error = null;
        if (loading || !ValidSlot(slotID)) { error = "Loading or invalid slot."; return false; }
        JournalManager journal = JournalManager.Instance;
        ClickToMove player = FindInActiveScene<ClickToMove>();
        if (journal == null || player == null) { error = "Journal or player not found."; return false; }
        NavMeshAgent agent = player.GetComponent<NavMeshAgent>();
        if (agent == null || !agent.isOnNavMesh) { error = "Player is not on the NavMesh."; return false; }
        FixedCameraController cameraController = FindInActiveScene<FixedCameraController>();
        var data = new SaveGameData
        {
            slotID = slotID,
            savedAtUtc = DateTime.UtcNow.ToString("O"),
            playTimeSeconds = playTimeSeconds,
            sceneName = SceneManager.GetActiveScene().name,
            playerPosition = player.transform.position,
            playerRotation = player.transform.rotation,
            cameraViewIndex = cameraController == null ? -1 : cameraController.ActiveViewIndex,
            journalEntries = journal.ExportEntries(),
            formedHypothesisIDs = journal.ExportFormedHypotheses(),
            npcMemories = NPCMemory.ExportMemories(),
            worldStateFlags = InvestigationState.ExportFlags()
        };
        if (!Validate(data, slotID, out error)) return false;
        string path = GetSlotPath(slotID);
        string temp = path + ".tmp";
        try
        {
            Directory.CreateDirectory(SaveDirectory);
            File.WriteAllText(temp, JsonUtility.ToJson(data, true));
            if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
            else File.Move(temp, path);
            Debug.Log("Saved investigation: " + path);
            return true;
        }
        catch (Exception ex) { error = ex.Message; return false; }
        finally
        {
            try { if (File.Exists(temp)) File.Delete(temp); }
            catch (Exception ex) { Debug.LogWarning(ex.Message); }
        }
    }

    public bool TryReadSlot(int slotID, out SaveGameData data, out string error)
    {
        data = null;
        error = null;
        if (!ValidSlot(slotID)) { error = "Invalid slot."; return false; }
        try
        {
            string path = GetSlotPath(slotID);
            if (!File.Exists(path)) { error = "Save slot is empty."; return false; }
            // Use a sentinel version so a missing version is not accepted.
            data = new SaveGameData
            {
                saveVersion = -1,
                slotID = -1,
                journalEntries = null,
                formedHypothesisIDs = null,
                npcMemories = null,
                worldStateFlags = null,
                playerRotation = new Quaternion(0f, 0f, 0f, 0f),
                playerPosition = new Vector3(float.NaN, float.NaN, float.NaN),
                cameraViewIndex = -2,
                playTimeSeconds = -1f
            };
            JsonUtility.FromJsonOverwrite(File.ReadAllText(path), data);
            if (!Validate(data, slotID, out error)) { data = null; return false; }
            return true;
        }
        catch (Exception ex) { data = null; error = ex.Message; return false; }
    }

    // Metadata for the upcoming Save/Load panels. No runtime data is changed.
    public enum SlotStatus { Empty, Valid, Invalid }

    public sealed class SlotInfo
    {
        public int SlotID { get; internal set; }
        public SlotStatus Status { get; internal set; }
        public string SceneName { get; internal set; }
        public DateTimeOffset SavedAtUtc { get; internal set; }
        public float PlayTimeSeconds { get; internal set; }
        public int JournalEntryCount { get; internal set; }
        public int FormedHypothesisCount { get; internal set; }
        public bool ReportPublished { get; internal set; }
        public string Error { get; internal set; }
    }

    public SlotInfo GetSlotInfo(int slotID)
    {
        var info = new SlotInfo { SlotID = slotID, Status = SlotStatus.Invalid };
        if (!ValidSlot(slotID))
        {
            info.Error = "Invalid slot.";
            return info;
        }
        if (!File.Exists(GetSlotPath(slotID)))
        {
            info.Status = SlotStatus.Empty;
            return info;
        }
        if (!TryReadSlot(slotID, out SaveGameData data, out string error))
        {
            info.Error = error;
            return info;
        }

        info.Status = SlotStatus.Valid;
        info.SceneName = data.sceneName;
        info.SavedAtUtc = DateTimeOffset.Parse(data.savedAtUtc).ToUniversalTime();
        info.PlayTimeSeconds = data.playTimeSeconds;
        info.JournalEntryCount = data.journalEntries.Count;
        info.FormedHypothesisCount = data.formedHypothesisIDs.Count;
        info.ReportPublished = data.journalEntries.Exists(
            entry => entry.id == "final_report_completed");
        return info;
    }

    public bool TryGetLatestValidSlot(out int slotID)
    {
        slotID = -1;
        DateTimeOffset newest = DateTimeOffset.MinValue;
        for (int slot = AutosaveSlot; slot <= LastManualSlot; slot++)
        {
            SlotInfo info = GetSlotInfo(slot);
            if (info.Status != SlotStatus.Valid) continue;
            if (slotID == -1 || info.SavedAtUtc > newest)
            {
                slotID = slot;
                newest = info.SavedAtUtc;
            }
        }
        return slotID != -1;
    }

    public bool TryContinue(out string error)
    {
        error = null;
        if (loading) { error = "Already loading."; return false; }
        if (JournalManager.Instance == null)
        { error = "JournalManager must be initialized first."; return false; }
        if (!TryGetLatestValidSlot(out int slotID))
        { error = "No valid save is available."; return false; }
        return TryLoad(slotID, out error);
    }

    private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    private static bool Validate(SaveGameData data, int slotID, out string error)
    {
        error = null;
        if (data == null || data.saveVersion != SaveGameData.CurrentVersion || data.slotID != slotID)
        { error = "Invalid save version or slot."; return false; }
        if (string.IsNullOrWhiteSpace(data.sceneName) || !Application.CanStreamedLevelBeLoaded(data.sceneName))
        { error = "Saved scene is not available in the build scene list."; return false; }
        if (!DateTimeOffset.TryParse(data.savedAtUtc, out _) || !Finite(data.playTimeSeconds) || data.playTimeSeconds < 0f)
        { error = "Invalid save metadata."; return false; }
        Vector3 p = data.playerPosition;
        Quaternion q = data.playerRotation;
        float norm = Quaternion.Dot(q, q);
        if (!Finite(p.x) || !Finite(p.y) || !Finite(p.z) || !Finite(norm) || Mathf.Abs(norm - 1f) > 0.01f || data.cameraViewIndex < -1)
        { error = "Invalid saved player or camera state."; return false; }
        if (data.worldStateFlags == null) { error = "Missing world flags."; return false; }
        var ids = new System.Collections.Generic.HashSet<string>();
        foreach (string flag in data.worldStateFlags)
            if (string.IsNullOrWhiteSpace(flag) || !ids.Add(flag)) { error = "Invalid world flags."; return false; }
        if (JournalManager.Instance == null) { error = "JournalManager must be initialized first."; return false; }
        if (!JournalManager.Instance.ValidateSavedJournal(data.journalEntries, data.formedHypothesisIDs, out error)) return false;
        return NPCMemory.ValidateSavedMemories(data.npcMemories, out error);
    }

    // True means loading was accepted, not that scene restoration has completed.
    public bool TryLoad(int slotID, out string error)
    {
        error = null;
        if (loading) { error = "Already loading."; return false; }
        if (!TryReadSlot(slotID, out SaveGameData data, out error)) return false;
        CancelPendingAutosave();
        loading = true;
        StartCoroutine(LoadRoutine(data));
        return true;
    }

    // True means the new investigation was accepted, not that loading is complete.
    public bool TryStartNewGame(out string error)
    {
        error = null;
        if (loading) { error = "Already loading."; return false; }
        if (JournalManager.Instance == null || CaseResolutionManager.Instance == null)
        { error = "Investigation managers must be initialized first."; return false; }
        if (string.IsNullOrWhiteSpace(newGameSceneName) ||
            !Application.CanStreamedLevelBeLoaded(newGameSceneName))
        { error = "New Game scene is not assigned or is unavailable in the build scene list."; return false; }

        CancelPendingAutosave();
        loading = true;
        StartCoroutine(NewGameRoutine());
        return true;
    }

    private IEnumerator NewGameRoutine()
    {
        // Stop old notifications before clearing the flags they can write.
        foreach (CaseResolutionNotification notification in UnityEngine.Object.FindObjectsByType<CaseResolutionNotification>(FindObjectsSortMode.None))
            notification.StopAllCoroutines();

        // Seed the new investigation without emitting discovery events.
        if (!JournalManager.Instance.RestoreJournal(
            new System.Collections.Generic.List<JournalEntrySaveData>
            {
                new JournalEntrySaveData
                {
                    id = "daniel_mercer_missing_person_case",
                    title = "Daniel Mercer — Missing Person Case",
                    description = "Daniel Mercer disappeared in Grayford in October 1991. " +
                        "The original search ended without establishing what happened to him. " +
                        "In October 1998, an anonymous package brought the case back into question.",
                    type = "Event",
                    source = "Case Background"
                }
            },
            new System.Collections.Generic.List<string>(), out string error))
        {
            Debug.LogError("New Game failed: " + error);
            loading = false;
            yield break;
        }

        NPCMemory.ClearMemories();
        InvestigationState.Clear();
        CaseResolutionManager.Instance.ResetResolutionAnnouncement();
        SceneSpawnManager.ClearPendingSpawn();
        playTimeSeconds = 0f;

        if (PauseMenuController.Instance != null && PauseMenuController.Instance.IsPaused)
            PauseMenuController.Instance.ResumeGame();
        Time.timeScale = 0f;

        OpeningSequenceController.RequestOpening();

        AsyncOperation operation = null;
        try { operation = SceneManager.LoadSceneAsync(newGameSceneName, LoadSceneMode.Single); }
        catch (Exception ex) { Debug.LogError("Could not start New Game scene load: " + ex.Message); }
        if (operation == null)
        {
            OpeningSequenceController.CancelOpeningRequest();
            Time.timeScale = 1f;
            loading = false;
            Debug.LogError("New Game scene load failed. Investigation data was already cleared.");
            yield break;
        }
        yield return operation;
        // Let destination Start methods initialize the authored starting state.
        yield return null;

        if (OpeningSequenceController.IsOpeningPending)
        {
            Debug.LogWarning("Opening sequence did not initialize. Check OpeningSequenceRoot in the Motel scene.");
            OpeningSequenceController.CancelOpeningRequest();
        }

        // Keep the existing loading/input lock active throughout the opening.
        // The opening uses unscaled time, so it can run while gameplay is frozen.
        while (OpeningSequenceController.IsPlaying)
            yield return null;

        gameplaySceneActive = FindInActiveScene<ClickToMove>() != null;
        Time.timeScale = 1f;
        loading = false;
        Debug.Log("New investigation started: " + SceneManager.GetActiveScene().name);

        // Manual slots remain untouched. The old autosave is replaced only
        // when a valid new snapshot can be written successfully.
        if (!TrySave(AutosaveSlot, out string saveError))
            Debug.LogWarning("New investigation started, but initial autosave failed: " + saveError);
    }

    private IEnumerator LoadRoutine(SaveGameData data)
    {
        // Stop any old resolution animation from writing into the restored flags.
        foreach (CaseResolutionNotification notification in UnityEngine.Object.FindObjectsByType<CaseResolutionNotification>(FindObjectsSortMode.None))
            notification.StopAllCoroutines();

        if (!JournalManager.Instance.RestoreJournal(data.journalEntries, data.formedHypothesisIDs, out string error) ||
            !NPCMemory.RestoreMemories(data.npcMemories, out error))
        {
            Debug.LogError("Load failed: " + error);
            loading = false;
            yield break;
        }
        InvestigationState.RestoreFlags(data.worldStateFlags);
        if (CaseResolutionManager.Instance != null)
            CaseResolutionManager.Instance.ResetResolutionAnnouncement();
        SceneSpawnManager.ClearPendingSpawn();
        playTimeSeconds = data.playTimeSeconds;

        if (PauseMenuController.Instance != null && PauseMenuController.Instance.IsPaused)
            PauseMenuController.Instance.ResumeGame();
        Time.timeScale = 0f;
        AsyncOperation operation = null;
        try { operation = SceneManager.LoadSceneAsync(data.sceneName, LoadSceneMode.Single); }
        catch (Exception ex) { Debug.LogError("Could not start scene load: " + ex.Message); }
        if (operation == null)
        {
            Time.timeScale = 1f;
            loading = false;
            Debug.LogError("Scene load could not start. Investigation data was already restored.");
            yield break;
        }
        yield return operation;
        // Give the destination Start methods (including camera initialization) time to run.
        yield return null;

        ClickToMove player = FindInActiveScene<ClickToMove>();
        bool positionRestored = false;
        if (player != null)
        {
            NavMeshAgent agent = player.GetComponent<NavMeshAgent>();
            if (agent != null && agent.isActiveAndEnabled &&
                NavMesh.SamplePosition(data.playerPosition, out NavMeshHit hit, 0.5f,
                    new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask }) &&
                agent.Warp(hit.position))
            {
                agent.ResetPath();
                player.transform.rotation = data.playerRotation;
                positionRestored = true;
            }
        }
        FixedCameraController cameraController = FindInActiveScene<FixedCameraController>();
        bool cameraRestored = data.cameraViewIndex < 0 ||
            (cameraController != null && cameraController.TryRestoreSavedView(data.cameraViewIndex));
        if (!cameraRestored) Debug.LogWarning("Saved camera view could not be restored.");

        gameplaySceneActive = player != null;
        Time.timeScale = 1f;
        loading = false;
        if (positionRestored && cameraRestored) Debug.Log("Loaded investigation: " + data.sceneName);
        else if (positionRestored) Debug.LogWarning("Investigation loaded with the default camera view.");
        else Debug.LogError("Investigation data loaded, but saved player position could not be restored. Check the destination NavMesh and player setup.");
    }

#if UNITY_EDITOR
    [ContextMenu("Debug/Save Slot 1")]
    private void DebugSave() { if (!Application.isPlaying) return; if (!TrySave(1, out string error)) Debug.LogError(error); }

    [ContextMenu("Debug/Load Slot 1")]
    private void DebugLoad() { if (!Application.isPlaying) return; if (!TryLoad(1, out string error)) Debug.LogError(error); }

    [ContextMenu("Debug/Start New Game")]
    private void DebugNewGame()
    {
        if (!Application.isPlaying) return;
        if (!TryStartNewGame(out string error)) Debug.LogError(error);
    }

    [ContextMenu("Debug/Continue Latest Save")]
    private void DebugContinue()
    {
        if (!Application.isPlaying) return;
        if (!TryContinue(out string error)) Debug.LogError(error);
    }

    [ContextMenu("Debug/Print Save Slots")]
    private void DebugPrintSlots()
    {
        if (!Application.isPlaying) return;
        var output = new System.Text.StringBuilder("Save slots:");
        for (int slot = AutosaveSlot; slot <= LastManualSlot; slot++)
        {
            SlotInfo info = GetSlotInfo(slot);
            output.Append("\nSlot ").Append(slot).Append(": ").Append(info.Status);
            if (info.Status == SlotStatus.Valid)
            {
                output.Append(" | ").Append(info.SceneName)
                    .Append(" | ").Append(info.SavedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss zzz"))
                    .Append(" | ").Append(info.PlayTimeSeconds.ToString("F0") + " seconds")
                    .Append(" | Entries: ").Append(info.JournalEntryCount)
                    .Append(" | Hypotheses: ").Append(info.FormedHypothesisCount)
                    .Append(" | Published: ").Append(info.ReportPublished);
            }
            else if (info.Status == SlotStatus.Invalid)
                output.Append(" | ").Append(info.Error);
        }
        if (TryGetLatestValidSlot(out int latest))
            output.Append("\nContinue will load slot ").Append(latest);
        else output.Append("\nNo valid save available.");
        Debug.Log(output.ToString());
    }

    [ContextMenu("Debug/Print Save Directory")]
    private void DebugPrintDirectory() => Debug.Log(SaveDirectory);
#endif

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            CancelPendingAutosave();
            if (loading) Time.timeScale = 1f;
            Instance = null;
        }
    }
}
