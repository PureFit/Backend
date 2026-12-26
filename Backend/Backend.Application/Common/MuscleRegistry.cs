namespace Backend.Application.Common;

/// <summary>
/// Single source of truth for all muscle names across the entire system.
/// Every component (AI prompts, SVG mapping, recovery, Android) references this registry.
/// </summary>
public record MuscleDefinition(
    string Id,            // e.g. "pectoralis_major_sternal_head"
    string DisplayName,   // e.g. "Sternal head"
    string GroupId,       // e.g. "chest"
    string GroupName,     // e.g. "Chest"
    string SvgRegion,     // e.g. "chest" - matches SvgMuscleIds constants
    string[] Aliases,     // all alternate names, case-insensitive
    float RecoveryHours   // full-recovery hours for this group (all muscles in a group share the same value)
);

public static class MuscleRegistry
{
    private static readonly MuscleDefinition[] All = new[]
    {
        // Chest (48 h)
        new MuscleDefinition("pectoralis_major_sternal_head", "Sternal head", "chest", "Chest", "chest",
            new[] { "PECTORALIS MAJOR STERNAL HEAD", "pectoralMajorSternal", "pectoralis major sternal head" }, 48f),
        new MuscleDefinition("pectoralis_major_clavicular_head", "Clavicular head", "chest", "Chest", "chest",
            new[] { "PECTORALIS MAJOR CLAVICULAR HEAD", "pectoralMajorClavicular", "pectoralis major clavicular head" }, 48f),
        // Shoulders (48 h)
        new MuscleDefinition("anterior_deltoid", "Front delt", "shoulders", "Shoulders", "frontDelts",
            new[] { "ANTERIOR DELTOID", "anterior deltoid" }, 48f),
        new MuscleDefinition("lateral_deltoid", "Side delt", "shoulders", "Shoulders", "sideDelts",
            new[] { "LATERAL DELTOID", "lateral deltoid" }, 48f),
        new MuscleDefinition("posterior_deltoid", "Rear delt", "shoulders", "Shoulders", "rearDelts",
            new[] { "POSTERIOR DELTOID", "posterior deltoid" }, 48f),
        // Triceps (48 h)
        new MuscleDefinition("triceps_brachii", "Triceps", "triceps", "Triceps", "triceps",
            new[] { "TRICEPS BRACHII", "triceps brachii" }, 48f),
        // Biceps (48 h)
        new MuscleDefinition("biceps_brachii", "Biceps", "biceps", "Biceps", "biceps",
            new[] { "BICEPS BRACHII", "biceps brachii" }, 48f),
        new MuscleDefinition("brachialis", "Brachialis", "biceps", "Biceps", "biceps",
            new[] { "BRACHIALIS", "brachialis" }, 48f),
        // Forearms (48 h)
        new MuscleDefinition("brachioradialis", "Brachioradialis", "forearms", "Forearms", "forearms",
            new[] { "BRACHIORADIALIS", "brachioradialis" }, 48f),
        new MuscleDefinition("wrist_extensors", "Wrist extensors", "forearms", "Forearms", "forearms",
            new[] { "WRIST EXTENSORS", "wrist extensors" }, 48f),
        new MuscleDefinition("wrist_flexors", "Wrist flexors", "forearms", "Forearms", "forearms",
            new[] { "WRIST FLEXORS", "wrist flexors" }, 48f),
        // Traps (48 h)
        new MuscleDefinition("trapezius_upper", "Upper traps", "traps", "Traps", "traps",
            new[] { "TRAPEZIUS UPPER FIBERS", "trapezius upper fibers", "trapezius upper" }, 48f),
        new MuscleDefinition("trapezius_middle", "Middle traps", "traps", "Traps", "traps",
            new[] { "TRAPEZIUS MIDDLE FIBERS", "trapezius middle fibers", "trapezius middle" }, 48f),
        new MuscleDefinition("trapezius_lower", "Lower traps", "traps", "Traps", "traps",
            new[] { "TRAPEZIUS LOWER FIBERS", "trapezius lower fibers", "trapezius lower" }, 48f),
        // Back including lower back (48 h). lowerBack is a separate SVG region coloured by erector_spinae.
        new MuscleDefinition("latissimus_dorsi", "Lats", "back", "Back", "lats",
            new[] { "LATISSIMUS DORSI", "latissimus dorsi" }, 48f),
        new MuscleDefinition("teres_major", "Teres major", "back", "Back", "lats",
            new[] { "TERES MAJOR", "teres major" }, 48f),
        new MuscleDefinition("infraspinatus", "Infraspinatus", "back", "Back", "rotatorCuffs",
            new[] { "INFRASPINATUS", "infraspinatus" }, 48f),
        new MuscleDefinition("subscapularis", "Subscapularis", "back", "Back", "rotatorCuffs",
            new[] { "SUBSCAPULARIS", "subscapularis" }, 48f),
        new MuscleDefinition("teres_minor", "Teres minor", "back", "Back", "rotatorCuffs",
            new[] { "TERES MINOR", "teres minor" }, 48f),
        // Lower back merged into Back group; lowerBack SVG region coloured independently
        new MuscleDefinition("erector_spinae", "Erector spinae", "back", "Back", "lowerBack",
            new[] { "ERECTOR SPINAE", "erector spinae" }, 48f),
        // Abs (48 h)
        new MuscleDefinition("rectus_abdominis", "Rectus abdominis", "abs", "Abs", "abs",
            new[] { "RECTUS ABDOMINIS", "rectus abdominis" }, 48f),
        new MuscleDefinition("transversus_abdominis", "Transverse abs", "abs", "Abs", "abs",
            new[] { "TRANSVERSUS ABDOMINIS", "transversus abdominis" }, 48f),
        // Obliques (48 h)
        new MuscleDefinition("obliques", "Obliques", "obliques", "Obliques", "obliques",
            new[] { "OBLIQUES", "obliques" }, 48f),
        new MuscleDefinition("serratus_anterior", "Serratus anterior", "obliques", "Obliques", "obliques",
            new[] { "SERRATUS ANTERIOR", "serratus anterior", "serratus ante" }, 48f),
        // Hip flexors (48 h) — iliopsoas is a deep muscle, not drawn on SVG map
        new MuscleDefinition("iliopsoas", "Iliopsoas", "hip_flexors", "Hip flexors", "",
            new[] { "ILIOPSOAS", "iliopsoas" }, 48f),
        // Glutes (72 h)
        new MuscleDefinition("gluteus_maximus", "Glute max", "glutes", "Glutes", "glutes",
            new[] { "GLUTEUS MAXIMUS", "gluteus maximus" }, 72f),
        new MuscleDefinition("gluteus_medius", "Glute med", "glutes", "Glutes", "glutes",
            new[] { "GLUTEUS MEDIUS", "gluteus medius" }, 72f),
        new MuscleDefinition("gluteus_minimus", "Glute min", "glutes", "Glutes", "glutes",
            new[] { "GLUTEUS MINIMUS", "gluteus minimus" }, 72f),
        new MuscleDefinition("deep_hip_rotators", "Deep hip rotators", "glutes", "Glutes", "glutes",
            new[] { "DEEP HIP EXTERNAL ROTATORS", "deep hip external rotators" }, 72f),
        // Quads (72 h)
        new MuscleDefinition("quadriceps", "Quadriceps", "quads", "Quads", "quads",
            new[] { "QUADRICEPS", "quadriceps" }, 72f),
        new MuscleDefinition("sartorius", "Sartorius", "quads", "Quads", "quads",
            new[] { "SARTORIUS", "sartorius" }, 72f),
        // Hamstrings (72 h)
        new MuscleDefinition("hamstrings", "Hamstrings", "hamstrings", "Hamstrings", "hamstrings",
            new[] { "HAMSTRINGS", "hamstrings", "biceps femoris", "BICEPS FEMORIS" }, 72f),
        new MuscleDefinition("popliteus", "Popliteus", "hamstrings", "Hamstrings", "hamstrings",
            new[] { "POPLITEUS", "popliteus" }, 72f),
        // Inner thighs / adductors (72 h)
        new MuscleDefinition("adductor_longus", "Adductor longus", "inner_thighs", "Inner thighs", "adductors",
            new[] { "ADDUCTOR LONGUS", "adductor longus" }, 72f),
        new MuscleDefinition("adductor_brevis", "Adductor brevis", "inner_thighs", "Inner thighs", "adductors",
            new[] { "ADDUCTOR BREVIS", "adductor brevis" }, 72f),
        new MuscleDefinition("adductor_magnus", "Adductor magnus", "inner_thighs", "Inner thighs", "adductors",
            new[] { "ADDUCTOR MAGNUS", "adductor magnus" }, 72f),
        new MuscleDefinition("gracilis", "Gracilis", "inner_thighs", "Inner thighs", "adductors",
            new[] { "GRACILIS", "gracilis" }, 72f),
        new MuscleDefinition("pectineus", "Pectineus", "inner_thighs", "Inner thighs", "adductors",
            new[] { "PECTINEUS", "pectineus" }, 72f),
        // Outer hips (48 h)
        new MuscleDefinition("tensor_fasciae_latae", "TFL", "outer_hips", "Outer hips", "abductors",
            new[] { "TENSOR FASCIAE LATAE", "tensor fasciae latae" }, 48f),
        // Calves (48 h)
        new MuscleDefinition("gastrocnemius", "Gastrocnemius", "calves", "Calves", "calves",
            new[] { "GASTROCNEMIUS", "gastrocnemius" }, 48f),
        new MuscleDefinition("soleus", "Soleus", "calves", "Calves", "calves",
            new[] { "SOLEUS", "soleus" }, 48f),
        // Shins (48 h)
        new MuscleDefinition("tibialis_anterior", "Tibialis anterior", "shins", "Shins", "shins",
            new[] { "TIBIALIS ANTERIOR", "tibialis anterior" }, 48f),
        // Neck (48 h)
        new MuscleDefinition("sternocleidomastoid", "Sternocleidomastoid", "neck", "Neck", "neck",
            new[] { "STERNOCLEIDOMASTOID", "sternocleidomastoid" }, 48f),
        new MuscleDefinition("levator_scapulae", "Levator scapulae", "neck", "Neck", "neck",
            new[] { "LEVATOR SCAPULAE", "levator scapulae" }, 48f),
        new MuscleDefinition("splenius", "Splenius", "neck", "Neck", "neck",
            new[] { "SPLENIUS", "splenius" }, 48f),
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

    /// <summary>
    /// Full-recovery hours for a muscle (all muscles in a group share the same value).
    /// Glutes/Quads/Hamstrings/Inner thighs = 72 h, everything else = 48 h.
    /// Replaces RecoveryConfig.GetFullRecoveryHours — do NOT use RecoveryConfig.
    /// Note: RecoveryHoursMin/Max columns in the DB are kept for reference but not used.
    /// </summary>
    public static float GetRecoveryHours(string muscleId)
    {
        if (_byId.TryGetValue(muscleId, out var m)) return m.RecoveryHours;
        // Fallback: try alias resolution (old DB names like "PECTORALIS MAJOR STERNAL HEAD")
        var resolved = Resolve(muscleId);
        return resolved?.RecoveryHours ?? 48f;
    }
}
