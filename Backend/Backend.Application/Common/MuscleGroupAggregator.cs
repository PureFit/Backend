namespace Backend.Application.Common;

/// <summary>
/// Single aggregation function used by all four surfaces:
/// workout load, recovery, exercise muscles, fatigue after workout.
///
/// Input:  per-muscle values { canonicalMuscleId → value 0–100 }
/// Output: grouped structure sorted descending by group value
///
/// Group value = MAX of its muscles (never sum/average).
/// Each SVG region is coloured by its own worst muscle (e.g. lowerBack ≠ lats).
/// </summary>
public static class MuscleGroupAggregator
{
    /// <summary>Aggregate per-muscle values into display groups.</summary>
    public static List<MuscleGroupDto> Aggregate(IEnumerable<KeyValuePair<string, float>> muscleValues)
    {
        // Map: groupName → list of (muscle, svgRegion, value)
        var groupMap = new Dictionary<string, List<(MuscleDefinition Def, float Value)>>(StringComparer.OrdinalIgnoreCase);

        foreach (var (rawId, value) in muscleValues)
        {
            var def = MuscleRegistry.Resolve(rawId);
            if (def == null) continue;

            if (!groupMap.TryGetValue(def.GroupName, out var list))
            {
                list = new List<(MuscleDefinition, float)>();
                groupMap[def.GroupName] = list;
            }
            list.Add((def, value));
        }

        var groups = new List<MuscleGroupDto>();
        foreach (var (groupName, members) in groupMap)
        {
            if (members.Count == 0) continue;

            var groupValue = members.Max(m => m.Value);

            // Per-SVG-region: each region coloured by its own worst muscle
            var regionMap = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            foreach (var (def, val) in members)
            {
                if (string.IsNullOrEmpty(def.SvgRegion)) continue;
                if (!regionMap.TryGetValue(def.SvgRegion, out var existing) || val > existing)
                    regionMap[def.SvgRegion] = val;
            }

            var firstDef = members[0].Def;
            groups.Add(new MuscleGroupDto
            {
                Id      = firstDef.GroupId,
                Name    = groupName,
                Value   = groupValue,
                Hours   = firstDef.RecoveryHours,
                Regions = regionMap
                    .Select(r => new MuscleRegionDto { Id = r.Key, Value = r.Value })
                    .OrderByDescending(r => r.Value)
                    .ToList(),
                Muscles = members
                    .Select(m => new MuscleMemberDto { Id = m.Def.Id, Name = m.Def.DisplayName, Value = m.Value })
                    .OrderByDescending(m => m.Value)
                    .ToList()
            });
        }

        return groups.OrderByDescending(g => g.Value).ToList();
    }

    /// <summary>Convenience overload for int values (e.g. load 0–100).</summary>
    public static List<MuscleGroupDto> Aggregate(IEnumerable<KeyValuePair<string, int>> muscleValues) =>
        Aggregate(muscleValues.Select(kv => new KeyValuePair<string, float>(kv.Key, kv.Value)));
}

public class MuscleGroupDto
{
    public string Id { get; set; } = null!;
    public string Name { get; set; } = null!;
    /// <summary>Group value 0–100 (MAX of members).</summary>
    public float Value { get; set; }
    /// <summary>Full recovery hours for this group (48 or 72).</summary>
    public float Hours { get; set; }
    public List<MuscleRegionDto> Regions { get; set; } = [];
    public List<MuscleMemberDto> Muscles { get; set; } = [];
}

public class MuscleRegionDto
{
    public string Id { get; set; } = null!;
    public float Value { get; set; }
}

public class MuscleMemberDto
{
    public string Id { get; set; } = null!;
    public string Name { get; set; } = null!;
    public float Value { get; set; }
}
