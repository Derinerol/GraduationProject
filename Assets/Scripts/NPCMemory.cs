using System.Collections.Generic;
using UnityEngine;

/// Stores an NPC's knowledge, remembered events and asked questions.

public class NPCMemory : MonoBehaviour
{
    [Header("Persistent Identity")]
    [SerializeField] private string npcID = "";

    [Header("Information This NPC Knows")]
    [SerializeField] private List<string> knownInformationIDs = new();

    [Header("Events This NPC Remembers")]
    [SerializeField] private List<string> rememberedEventIDs = new();

    [Header("Questions Previously Asked")]
    [SerializeField] private List<string> askedQuestionIDs = new();

    private HashSet<string> knownInformation;
    private HashSet<string> rememberedEvents;
    private HashSet<string> askedQuestions;

    private class MemoryState
    {
        public readonly HashSet<string> KnownInformation = new();
        public readonly HashSet<string> RememberedEvents = new();
        public readonly HashSet<string> AskedQuestions = new();
    }

    private static readonly Dictionary<string, MemoryState> savedMemories = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeMemories()
    {
        savedMemories.Clear();
    }

    private void Awake()
    {
        knownInformation = new HashSet<string>(knownInformationIDs);
        rememberedEvents = new HashSet<string>(rememberedEventIDs);
        askedQuestions = new HashSet<string>(askedQuestionIDs);

        if (string.IsNullOrWhiteSpace(npcID))
        {
            Debug.LogWarning($"NPCMemory on '{name}' has no NPC ID. Its memory won't persist between scenes.", this);
            return;
        }

        if (savedMemories.TryGetValue(npcID, out MemoryState saved))
        {
            knownInformation.UnionWith(saved.KnownInformation);
            rememberedEvents.UnionWith(saved.RememberedEvents);
            askedQuestions.UnionWith(saved.AskedQuestions);
            SyncInspectorLists();
        }
        else
        {
            SaveCurrentState();
        }
    }

    public bool KnowsInformation(string informationID) => HasID(knownInformation, informationID);
    public bool RemembersEvent(string eventID) => HasID(rememberedEvents, eventID);
    public bool HasBeenAsked(string questionID) => HasID(askedQuestions, questionID);

    public bool LearnInformation(string informationID)
    {
        if (!AddID(knownInformation, informationID)) return false;
        knownInformationIDs.Add(informationID);
        SaveCurrentState();
        return true;
    }

    public bool RememberEvent(string eventID)
    {
        if (!AddID(rememberedEvents, eventID)) return false;
        rememberedEventIDs.Add(eventID);
        SaveCurrentState();
        return true;
    }

    public bool RecordQuestion(string questionID)
    {
        if (!AddID(askedQuestions, questionID)) return false;
        askedQuestionIDs.Add(questionID);
        SaveCurrentState();
        return true;
    }

    private void SaveCurrentState()
    {
        if (string.IsNullOrWhiteSpace(npcID)) return;

        if (!savedMemories.TryGetValue(npcID, out MemoryState state))
        {
            state = new MemoryState();
            savedMemories.Add(npcID, state);
        }

        state.KnownInformation.UnionWith(knownInformation);
        state.RememberedEvents.UnionWith(rememberedEvents);
        state.AskedQuestions.UnionWith(askedQuestions);
    }

    private void SyncInspectorLists()
    {
        knownInformationIDs = new List<string>(knownInformation);
        rememberedEventIDs = new List<string>(rememberedEvents);
        askedQuestionIDs = new List<string>(askedQuestions);
    }

    private static bool HasID(HashSet<string> collection, string id)
    {
        return !string.IsNullOrWhiteSpace(id) && collection != null && collection.Contains(id);
    }

    private static bool AddID(HashSet<string> collection, string id)
    {
        return !string.IsNullOrWhiteSpace(id) && collection != null && collection.Add(id);
    }

    // Save-system API. Restore before loading the destination scene.
    public static List<NPCMemorySaveData> ExportMemories()
    {
        var result = new List<NPCMemorySaveData>();
        foreach (var pair in savedMemories)
        {
            var data = new NPCMemorySaveData
            {
                npcID = pair.Key,
                knownInformationIDs = new List<string>(pair.Value.KnownInformation),
                rememberedEventIDs = new List<string>(pair.Value.RememberedEvents),
                askedQuestionIDs = new List<string>(pair.Value.AskedQuestions)
            };
            data.knownInformationIDs.Sort(System.StringComparer.Ordinal);
            data.rememberedEventIDs.Sort(System.StringComparer.Ordinal);
            data.askedQuestionIDs.Sort(System.StringComparer.Ordinal);
            result.Add(data);
        }
        result.Sort((a, b) => System.StringComparer.Ordinal.Compare(a.npcID, b.npcID));
        return result;
    }

    public static bool ValidateSavedMemories(
        IEnumerable<NPCMemorySaveData> memories, out string error)
    {
        error = null;
        if (memories == null)
        {
            error = "Missing NPC memory save data.";
            return false;
        }
        var ids = new HashSet<string>();
        foreach (NPCMemorySaveData data in memories)
        {
            if (data == null || string.IsNullOrWhiteSpace(data.npcID) ||
                !ids.Add(data.npcID) || data.knownInformationIDs == null ||
                data.rememberedEventIDs == null || data.askedQuestionIDs == null)
            {
                error = "Invalid or duplicate NPC memory record.";
                return false;
            }
        }
        return true;
    }

    public static bool RestoreMemories(
        List<NPCMemorySaveData> memories, out string error)
    {
        if (!ValidateSavedMemories(memories, out error))
            return false;

        var restored = new Dictionary<string, MemoryState>();
        foreach (NPCMemorySaveData data in memories)
        {
            var state = new MemoryState();
            foreach (string id in data.knownInformationIDs)
                AddID(state.KnownInformation, id);
            foreach (string id in data.rememberedEventIDs)
                AddID(state.RememberedEvents, id);
            foreach (string id in data.askedQuestionIDs)
                AddID(state.AskedQuestions, id);
            restored.Add(data.npcID, state);
        }
        savedMemories.Clear();
        foreach (var pair in restored)
            savedMemories.Add(pair.Key, pair.Value);
        return true;
    }

    public static void ClearMemories()
    {
        savedMemories.Clear();
    }
}
