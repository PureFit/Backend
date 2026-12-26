namespace Backend.Application.Common;

/// <summary>
/// Single source of truth for all muscle names across the entire system.
/// Every component (AI prompts, SVG mapping, recovery, Android) references this registry.
/// </summary>
public record MuscleDefinition(
    string Id,          // e.g. "pectoralis_major_sternal_head"
    string DisplayName, // e.g. "Sternal head"
    string GroupId,     // e.g. "chest"
    string GroupName,   // e.g. "Chest"
    string SvgRegion,   // e.g. "chest" - matches SvgMuscleIds constants
    string[] Aliases    // all alternate names, case-insensitive
);

public static class MuscleRegistry
{
    private static readonly MuscleDefinition[] All = new[]
    {
        // Chest
        new MuscleDefinition("pectoralis_major_sternal_head", "Sternal head", "chest", "Chest", "chest",
            new[] { "PECTORALIS MAJOR STERNAL HEAD", "pectoralMajorSternal", "pectoralis major sternal head" }),
        new MuscleDefinition("pectoralis_major_clavicular_head", "Clavicular head", "chest", "Chest", "chest",
            new[] { "PECTORALIS MAJOR CLAVICULAR HEAD", "pectoralMajorClavicular", "pectoralis major clavicular head" }),
        // Shoulders
        new MuscleDefinition("anterior_deltoid", "Front delt", "shoulders", "Shoulders", "frontDelts",
            new[] { "ANTERIOR DELTOID", "anterior deltoid" }),
        new MuscleDefinition("lateral_deltoid", "Side delt", "shoulders", "Shoulders", "sideDelts",
            new[] { "LATERAL DELTOID", "lateral deltoid" }),
        new MuscleDefinition("posterior_deltoid", "Rear delt", "shoulders", "Shoulders", "rearDelts",
            new[] { "POSTERIOR DELTOID", "posterior deltoid" }),
        // Triceps
        new MuscleDefinition("triceps_brachii", "Triceps", "triceps", "Triceps", "triceps",
            new[] { "TRICEPS BRACHII", "triceps brachii" }),
        // Biceps
        new MuscleDefinition("biceps_brachii", "Biceps", "biceps", "Biceps", "biceps",
            new[] { "BICEPS BRACHII", "biceps brachii" }),
        new MuscleDefinition("brachialis", "Brachialis", "biceps", "Biceps", "biceps",
            new[] { "BRACHIALIS", "brachialis" }),
        // Forearms
        new MuscleDefinition("brachioradialis", "Brachioradialis", "forearms", "Forearms", "forearms",
            new[] { "BRACHIORADIALIS", "brachioradialis" }),
        new MuscleDefinition("wrist_extensors", "Wrist extensors", "forearms", "Forearms", "forearms",
            new[] { "WRIST EXTENSORS", "wrist extensors" }),
        new MuscleDefinition("wrist_flexors", "Wrist flexors", "forearms", "Forearms", "forearms",
            new[] { "WRIST FLEXORS", "wrist flexors" }),
        // Traps
        new MuscleDefinition("trapezius_upper", "Upper traps", "traps", "Traps", "traps",
            new[] { "TRAPEZIUS UPPER FIBERS", "trapezius upper fibers", "trapezius upper" }),
        new MuscleDefinition("trapezius_middle", "Middle traps", "traps", "Traps", "traps",
            new[] { "TRAPEZIUS MIDDLE FIBERS", "trapezius middle fibers", "trapezius middle" }),
        new MuscleDefinition("trapezius_lower", "Lower traps", "traps", "Traps", "traps",
            new[] { "TRAPEZIUS LOWER FIBERS", "trapezius lower fibers", "trapezius lower" }),
        // Back (lats)
        new MuscleDefinition("latissimus_dorsi", "Lats", "back", "Back", "lats",
            new[] { "LATISSIMUS DORSI", "latissimus dorsi" }),
        new MuscleDefinition("teres_major", "Teres major", "back", "Back", "lats",
            new[] { "TERES MAJOR", "teres major" }),
        new MuscleDefinition("infraspinatus", "Infraspinatus", "back", "Back", "rotatorCuffs",
            new[] { "INFRASPINATUS", "infraspinatus" }),
        new MuscleDefinition("subscapularis", "Subscapularis", "back", "Back", "rotatorCuffs",
            new[] { "SUBSCAPULARIS", "subscapularis" }),
        new MuscleDefinition("teres_minor", "Teres minor", "back", "Back", "rotatorCuffs",
            new[] { "TERES MINOR", "teres minor" }),
        // Lower back
        new MuscleDefinition("erector_spinae", "Erector spinae", "lower_back", "Lower back", "lowerBack",
            new[] { "ERECTOR SPINAE", "erector spinae" }),
        // Abs
        new MuscleDefinition("rectus_abdominis", "Rectus abdominis", "abs", "Abs", "abs",
            new[] { "RECTUS ABDOMINIS", "rectus abdominis" }),
        new MuscleDefinition("transversus_abdominis", "Transverse abs", "abs", "Abs", "abs",
            new[] { "TRANSVERSUS ABDOMINIS", "transversus abdominis" }),
        // Obliques
        new MuscleDefinition("obliques", "Obliques", "obliques", "Obliques", "obliques",
            new[] { "OBLIQUES", "obliques" }),
        new MuscleDefinition("serratus_anterior", "Serratus anterior", "obliques", "Obliques", "obliques",
            new[] { "SERRATUS ANTERIOR", "serratus anterior", "serratus ante" }),
        // Hip flexors (iliopsoas) - NOT abs
        new MuscleDefinition("iliopsoas", "Iliopsoas", "hip_flexors", "Hip flexors", "",
            new[] { "ILIOPSOAS", "iliopsoas" }),  // svgRegion empty = not on map
        // Glutes
        new MuscleDefinition("gluteus_maximus", "Glute max", "glutes", "Glutes", "glutes",
            new[] { "GLUTEUS MAXIMUS", "gluteus maximus" }),
        new MuscleDefinition("gluteus_medius", "Glute med", "glutes", "Glutes", "glutes",
            new[] { "GLUTEUS MEDIUS", "gluteus medius" }),
        new MuscleDefinition("gluteus_minimus", "Glute min", "glutes", "Glutes", "glutes",
            new[] { "GLUTEUS MINIMUS", "gluteus minimus" }),
        new MuscleDefinition("deep_hip_rotators", "Deep hip rotators", "glutes", "Glutes", "glutes",
            new[] { "DEEP HIP EXTERNAL ROTATORS", "deep hip external rotators" }),
        // Quads
        new MuscleDefinition("quadriceps", "Quadriceps", "quads", "Quads", "quads",
            new[] { "QUADRICEPS", "quadriceps" }),
        new MuscleDefinition("sartorius", "Sartorius", "quads", "Quads", "quads",
            new[] { "SARTORIUS", "sartorius" }),
        // Hamstrings
        new MuscleDefinition("hamstrings", "Hamstrings", "hamstrings", "Hamstrings", "hamstrings",
            new[] { "HAMSTRINGS", "hamstrings", "biceps femoris", "BICEPS FEMORIS" }),
        new MuscleDefinition("popliteus", "Popliteus", "hamstrings", "Hamstrings", "hamstrings",
            new[] { "POPLITEUS", "popliteus" }),
        // Adductors / inner thigh
        new MuscleDefinition("adductor_longus", "Adductor longus", "inner_thigh", "Inner thigh", "adductors",
            new[] { "ADDUCTOR LONGUS", "adductor longus" }),
        new MuscleDefinition("adductor_brevis", "Adductor brevis", "inner_thigh", "Inner thigh", "adductors",
            new[] { "ADDUCTOR BREVIS", "adductor brevis" }),
        new MuscleDefinition("adductor_magnus", "Adductor magnus", "inner_thigh", "Inner thigh", "adductors",
            new[] { "ADDUCTOR MAGNUS", "adductor magnus" }),
        new MuscleDefinition("gracilis", "Gracilis", "inner_thigh", "Inner thigh", "adductors",
            new[] { "GRACILIS", "gracilis" }),
        new MuscleDefinition("pectineus", "Pectineus", "inner_thigh", "Inner thigh", "adductors",
            new[] { "PECTINEUS", "pectineus" }),
        new MuscleDefinition("tensor_fasciae_latae", "TFL", "inner_thigh", "Inner thigh", "abductors",
            new[] { "TENSOR FASCIAE LATAE", "tensor fasciae latae" }),
        // Calves
        new MuscleDefinition("gastrocnemius", "Gastrocnemius", "calves", "Calves", "calves",
            new[] { "GASTROCNEMIUS", "gastrocnemius" }),
        new MuscleDefinition("soleus", "Soleus", "calves", "Calves", "calves",
            new[] { "SOLEUS", "soleus" }),
        new MuscleDefinition("tibialis_anterior", "Tibialis anterior", "calves", "Calves", "shins",
            new[] { "TIBIALIS ANTERIOR", "tibialis anterior" }),
        // Neck
        new MuscleDefinition("sternocleidomastoid", "Sternocleidomastoid", "neck", "Neck", "neck",
            new[] { "STERNOCLEIDOMASTOID", "sternocleidomastoid" }),
        new MuscleDefinition("levator_scapulae", "Levator scapulae", "neck", "Neck", "neck",
            new[] { "LEVATOR SCAPULAE", "levator scapulae" }),
        new MuscleDefinition("splenius", "Splenius", "neck", "Neck", "neck",
            new[] { "SPLENIUS", "splenius" }),
    };

    private static readonly Dictionary<string, MuscleDefinition> _byAlias;
    private static readonly Dictionary<string, MuscleDefinition> _byId;

    static MuscleRegistry()
    {
        _byAlias = new Dictionary<string, MuscleDefinition>(StringComparer.OrdinalIgnoreCase);
        _byId = new Dictionary<string, MuscleDefinition>(StringComparer.OrdinalIgnoreCase);
        foreach (var m in All)
        {
            _byId[m.Id] = m;
            foreach (var alias in m.Aliases)
                _byAlias[alias] = m;
        }
    }

    /// <summary>
    /// Resolve any name (alias, id, uppercase, camelCase) to a MuscleDefinition.
    /// </summary>
    public static MuscleDefinition? Resolve(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        name = name.Trim();
        if (_byId.TryGetValue(name, out var byId)) return byId;
        if (_byAlias.TryGetValue(name, out var byAlias)) return byAlias;
        // Try normalizing
        var normalized = name.ToUpperInvariant().Replace("_", " ");
        if (_byAlias.TryGetValue(normalized, out var byNorm)) return byNorm;
        return null;
    }

    /// <summary>Get all canonical IDs for AI prompts.</summary>
    public static IEnumerable<string> AllIds => _byId.Keys;

    /// <summary>Get all muscle definitions.</summary>
    public static IEnumerable<MuscleDefinition> AllMuscles => All;

    /// <summary>Get group name for a muscle ID.</summary>
    public static string GetGroupName(string muscleId) =>
        _byId.TryGetValue(muscleId, out var m) ? m.GroupName : "Unknown";

    /// <summary>Get SVG region for any muscle name (alias, id, etc).</summary>
    public static string? GetSvgRegion(string muscleName)
    {
        var m = Resolve(muscleName);
        if (m == null) return null;
        return string.IsNullOrEmpty(m.SvgRegion) ? null : m.SvgRegion;
    }
}
