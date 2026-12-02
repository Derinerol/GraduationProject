using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class SaveGameData
{
    public const int CurrentVersion = 1;

    public int saveVersion = CurrentVersion;
    public int slotID;
    public string savedAtUtc;
    public float playTimeSeconds;

    public string sceneName;
    public Vector3 playerPosition;
    public Quaternion playerRotation = Quaternion.identity;
    public int cameraViewIndex;

    public List<JournalEntrySaveData> journalEntries = new();
    public List<string> formedHypothesisIDs = new();
    public List<NPCMemorySaveData> npcMemories = new();
    public List<string> worldStateFlags = new();
}

[Serializable]
public sealed class JournalEntrySaveData
{
    public string id;
    public string title;
    public string description;
    public string type;
    public string source;
}

[Serializable]
public sealed class NPCMemorySaveData
{
    public string npcID;
    public List<string> knownInformationIDs = new();
    public List<string> rememberedEventIDs = new();
    public List<string> askedQuestionIDs = new();
}