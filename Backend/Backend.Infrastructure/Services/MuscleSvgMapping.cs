using Backend.Application.Common;

namespace Backend.Infrastructure.Services;

/// <summary>
/// Maps API muscle names (uppercase) to SVG region IDs.
/// Now delegates to MuscleRegistry as the single source of truth.
///
/// Collision strategy:
///   Percentage  — Max(percentages) of all muscles sharing one SVG region is used.
///   Target/Syn  — Target wins over Synergist; if any mapped muscle is Target → region is Target.
/// </summary>
public static class MuscleSvgMapping
{
    /// <summary>
    /// Key   = muscle name as returned by the exercise API (case-insensitive).
    /// Value = SVG element ID from SvgMuscleIds.
    /// Built dynamically from MuscleRegistry.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> Map = BuildMap();

    private static Dictionary<string, string> BuildMap()
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var muscle in MuscleRegistry.AllMuscles)
        {
            if (string.IsNullOrEmpty(muscle.SvgRegion)) continue;
            // Add all aliases
            foreach (var alias in muscle.Aliases)
            {
                map.TryAdd(alias, muscle.SvgRegion);
            }
            // Also add the canonical ID
            map.TryAdd(muscle.Id, muscle.SvgRegion);
        }
        return map;
    }
}
