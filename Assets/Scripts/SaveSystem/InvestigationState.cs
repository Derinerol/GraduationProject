
using System;
using System.Collections.Generic;
using UnityEngine;

public static class InvestigationState
{
    public const string PumpCoverInspected =
        "waterworks.pump.cover_inspected";

    public const string PumpFastenerReleased =
        "waterworks.pump.fastener_released";

    public const string FloorEdgesInspected =
        "waterworks.floor.edges_inspected";

    public const string FloorRetainingPointsInspected =
        "waterworks.floor.retaining_points_inspected";

    public const string RecessBoundaryInspected =
        "waterworks.recess.boundary_inspected";

    public const string RecessCavityInspected =
        "waterworks.recess.cavity_inspected";

    public const string ResolutionNotificationDelivered =
        "investigation.resolution_notification_delivered";

    private static readonly HashSet<string> flags =
        new HashSet<string>(StringComparer.Ordinal);

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeState()
    {
        Clear();
    }

    public static bool HasFlag(string id)
    {
        return !string.IsNullOrWhiteSpace(id) &&
               flags.Contains(id);
    }

    public static void SetFlag(string id)
    {
        if (!string.IsNullOrWhiteSpace(id))
            flags.Add(id);
    }

    public static List<string> ExportFlags()
    {
        var result = new List<string>(flags);

        result.Sort(StringComparer.Ordinal);

        return result;
    }

    public static void RestoreFlags(
        IEnumerable<string> savedFlags)
    {
        var restored =
            new HashSet<string>(StringComparer.Ordinal);

        if (savedFlags != null)
        {
            foreach (string id in savedFlags)
            {
                if (!string.IsNullOrWhiteSpace(id))
                    restored.Add(id);
            }
        }

        flags.Clear();
        flags.UnionWith(restored);
    }

    public static void Clear()
    {
        flags.Clear();
    }
}
