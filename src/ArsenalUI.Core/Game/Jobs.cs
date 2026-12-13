namespace ArsenalUI.Core.Game;

/// <summary>The role a class or job plays, as the game groups them.</summary>
public enum JobRole
{
    /// <summary>Tanks.</summary>
    Tank,

    /// <summary>Healers.</summary>
    Healer,

    /// <summary>Melee damage.</summary>
    Melee,

    /// <summary>Physical ranged damage.</summary>
    PhysicalRanged,

    /// <summary>Magical ranged damage.</summary>
    MagicalRanged,

    /// <summary>Disciples of the Hand.</summary>
    Crafter,

    /// <summary>Disciples of the Land.</summary>
    Gatherer,
}

/// <summary>A class or job of the game.</summary>
/// <param name="Id">The game's ClassJob row id.</param>
/// <param name="Abbreviation">The three-letter abbreviation, the same in every language.</param>
/// <param name="NameEn">The English name.</param>
/// <param name="NameDe">The German name.</param>
/// <param name="Role">The role.</param>
/// <param name="IsBaseClass">Whether it is a base class that a job grows out of.</param>
public sealed record JobInfo(uint Id, string Abbreviation, string NameEn, string NameDe, JobRole Role, bool IsBaseClass = false)
{
    /// <summary>Whether it is a limited job, such as Blue Mage or Beastmaster.</summary>
    public bool IsLimited { get; init; }

    /// <summary>The game's icon for the class or job (the framed set, 62100 plus the id).</summary>
    public uint IconId => 62100 + Id;

    /// <summary>The name in <paramref name="language"/> ("de" or anything else for English).</summary>
    public string Name(string language) => string.Equals(language, "de", StringComparison.OrdinalIgnoreCase) ? NameDe : NameEn;
}

/// <summary>
/// The classes and jobs of the game as of Dawntrail with Beastmaster (ClassJob rows 1 to 43, checked
/// against the game's ClassJob sheet in English and German on 2026-12-13), for pickers and filters. A fixed list rather
/// than a read of the game's sheets, so the main package needs no game data; a plugin that reads
/// the sheets itself can build its own options instead.
/// </summary>
public static class Jobs
{
    /// <summary>Every job and Disciple of the Hand and Land, in the game's role order; no base classes.</summary>
    public static IReadOnlyList<JobInfo> All { get; } =
    [
        new(19, "PLD", "Paladin", "Paladin", JobRole.Tank),
        new(21, "WAR", "Warrior", "Krieger", JobRole.Tank),
        new(32, "DRK", "Dark Knight", "Dunkelritter", JobRole.Tank),
        new(37, "GNB", "Gunbreaker", "Revolverklinge", JobRole.Tank),
        new(24, "WHM", "White Mage", "Weißmagier", JobRole.Healer),
        new(28, "SCH", "Scholar", "Gelehrter", JobRole.Healer),
        new(33, "AST", "Astrologian", "Astrologe", JobRole.Healer),
        new(40, "SGE", "Sage", "Weiser", JobRole.Healer),
        new(20, "MNK", "Monk", "Mönch", JobRole.Melee),
        new(22, "DRG", "Dragoon", "Dragoon", JobRole.Melee),
        new(30, "NIN", "Ninja", "Ninja", JobRole.Melee),
        new(34, "SAM", "Samurai", "Samurai", JobRole.Melee),
        new(39, "RPR", "Reaper", "Schnitter", JobRole.Melee),
        new(41, "VPR", "Viper", "Viper", JobRole.Melee),
        new(43, "BST", "Beastmaster", "Bestienbändiger", JobRole.Melee) { IsLimited = true },
        new(23, "BRD", "Bard", "Barde", JobRole.PhysicalRanged),
        new(31, "MCH", "Machinist", "Maschinist", JobRole.PhysicalRanged),
        new(38, "DNC", "Dancer", "Tänzer", JobRole.PhysicalRanged),
        new(25, "BLM", "Black Mage", "Schwarzmagier", JobRole.MagicalRanged),
        new(27, "SMN", "Summoner", "Beschwörer", JobRole.MagicalRanged),
        new(35, "RDM", "Red Mage", "Rotmagier", JobRole.MagicalRanged),
        new(42, "PCT", "Pictomancer", "Piktomant", JobRole.MagicalRanged),
        new(36, "BLU", "Blue Mage", "Blaumagier", JobRole.MagicalRanged) { IsLimited = true },
        new(8, "CRP", "Carpenter", "Zimmerer", JobRole.Crafter),
        new(9, "BSM", "Blacksmith", "Grobschmied", JobRole.Crafter),
        new(10, "ARM", "Armorer", "Plattner", JobRole.Crafter),
        new(11, "GSM", "Goldsmith", "Goldschmied", JobRole.Crafter),
        new(12, "LTW", "Leatherworker", "Gerber", JobRole.Crafter),
        new(13, "WVR", "Weaver", "Weber", JobRole.Crafter),
        new(14, "ALC", "Alchemist", "Alchemist", JobRole.Crafter),
        new(15, "CUL", "Culinarian", "Gourmet", JobRole.Crafter),
        new(16, "MIN", "Miner", "Minenarbeiter", JobRole.Gatherer),
        new(17, "BTN", "Botanist", "Gärtner", JobRole.Gatherer),
        new(18, "FSH", "Fisher", "Fischer", JobRole.Gatherer),
    ];

    /// <summary>The base classes of the Disciples of War and Magic.</summary>
    public static IReadOnlyList<JobInfo> BaseClasses { get; } =
    [
        new(1, "GLA", "Gladiator", "Gladiator", JobRole.Tank, true),
        new(3, "MRD", "Marauder", "Marodeur", JobRole.Tank, true),
        new(6, "CNJ", "Conjurer", "Druide", JobRole.Healer, true),
        new(2, "PGL", "Pugilist", "Faustkämpfer", JobRole.Melee, true),
        new(4, "LNC", "Lancer", "Pikenier", JobRole.Melee, true),
        new(29, "ROG", "Rogue", "Schurke", JobRole.Melee, true),
        new(5, "ARC", "Archer", "Waldläufer", JobRole.PhysicalRanged, true),
        new(7, "THM", "Thaumaturge", "Thaumaturg", JobRole.MagicalRanged, true),
        new(26, "ACN", "Arcanist", "Hermetiker", JobRole.MagicalRanged, true),
    ];

    /// <summary>The job with this id, among jobs and base classes, or null.</summary>
    public static JobInfo? Find(uint id)
    {
        foreach (var job in All)
        {
            if (job.Id == id)
            {
                return job;
            }
        }

        foreach (var job in BaseClasses)
        {
            if (job.Id == id)
            {
                return job;
            }
        }

        return null;
    }
}
