namespace MaeveBattleSymphony.Models;

public enum AbilityStatKind
{
    STR,
    DEX,
    CON,
    INT,
    WIS,
    CHA
}

public enum SkillProficiencyLevel
{
    No,
    Yes,
    Expertise
}

public sealed class AbilityStatEntry
{
    public AbilityStatKind Kind { get; set; }
    public int Score { get; set; } = 10;
    public bool SaveProficient { get; set; }

    public int Modifier => (int)Math.Floor((Score - 10) / 2.0);
    public int GetSaveBonus(int proficiencyBonus) => Modifier + (SaveProficient ? proficiencyBonus : 0);
}

public sealed class SkillEntry
{
    public string Name { get; set; } = string.Empty;
    public AbilityStatKind Ability { get; set; } = AbilityStatKind.DEX;
    public SkillProficiencyLevel Proficiency { get; set; } = SkillProficiencyLevel.No;

    /// <summary>
    /// Additional flat bonus (or adjustment applied when editing the total Bonus directly).
    /// </summary>
    public int ExtraBonus { get; set; }

    public int GetBaseBonus(int abilityMod, int proficiencyBonus)
    {
        int profAdd = Proficiency switch
        {
            SkillProficiencyLevel.Yes => proficiencyBonus,
            SkillProficiencyLevel.Expertise => proficiencyBonus * 2,
            _ => 0
        };
        return abilityMod + profAdd;
    }

    public int GetTotalBonus(int abilityMod, int proficiencyBonus) =>
        GetBaseBonus(abilityMod, proficiencyBonus) + ExtraBonus;
}

public sealed class CharacterProfile
{
    public int MaxHp { get; set; } = 90;
    public int MaxMana { get; set; } = 60;
    public int BaseSpeed { get; set; } = 40;
    public int BaseDodgeBonus { get; set; } = 8;
    public int AttackModifier { get; set; } = 8;
    public int SpellSaveDc { get; set; } = 20;
    public int ProficiencyBonus { get; set; } = 4;

    // Armor Damage Reduction percentages (Fracture max 75%)
    public int PhysicalReductionPercent { get; set; } = 15;
    public int ElementalReductionPercent { get; set; } = 10;
    public int MagicalReductionPercent { get; set; } = 10;

    public List<AbilityStatEntry> Stats { get; set; } = CreateDefaultStats();
    public List<SkillEntry> Skills { get; set; } = CreateDefaultSkills();

    public static List<AbilityStatEntry> CreateDefaultStats() =>
    [
        new AbilityStatEntry { Kind = AbilityStatKind.STR, Score = 8, SaveProficient = false },
        new AbilityStatEntry { Kind = AbilityStatKind.DEX, Score = 18, SaveProficient = true },
        new AbilityStatEntry { Kind = AbilityStatKind.CON, Score = 14, SaveProficient = false },
        new AbilityStatEntry { Kind = AbilityStatKind.INT, Score = 18, SaveProficient = false },
        new AbilityStatEntry { Kind = AbilityStatKind.WIS, Score = 10, SaveProficient = false },
        new AbilityStatEntry { Kind = AbilityStatKind.CHA, Score = 20, SaveProficient = true }
    ];

    public static List<SkillEntry> CreateDefaultSkills() =>
    [
        new SkillEntry { Name = "Acrobatics",      Ability = AbilityStatKind.DEX, Proficiency = SkillProficiencyLevel.No },
        new SkillEntry { Name = "Animal Handling", Ability = AbilityStatKind.WIS, Proficiency = SkillProficiencyLevel.No },
        new SkillEntry { Name = "Arcana",          Ability = AbilityStatKind.INT, Proficiency = SkillProficiencyLevel.No },
        new SkillEntry { Name = "Athletics",       Ability = AbilityStatKind.STR, Proficiency = SkillProficiencyLevel.No },
        new SkillEntry { Name = "Deception",       Ability = AbilityStatKind.CHA, Proficiency = SkillProficiencyLevel.No },
        new SkillEntry { Name = "History",         Ability = AbilityStatKind.INT, Proficiency = SkillProficiencyLevel.No },
        new SkillEntry { Name = "Insight",         Ability = AbilityStatKind.WIS, Proficiency = SkillProficiencyLevel.No },
        new SkillEntry { Name = "Intimidation",    Ability = AbilityStatKind.CHA, Proficiency = SkillProficiencyLevel.Yes },
        new SkillEntry { Name = "Investigation",   Ability = AbilityStatKind.INT, Proficiency = SkillProficiencyLevel.Yes },
        new SkillEntry { Name = "Medicine",        Ability = AbilityStatKind.WIS, Proficiency = SkillProficiencyLevel.No },
        new SkillEntry { Name = "Nature",          Ability = AbilityStatKind.INT, Proficiency = SkillProficiencyLevel.No },
        new SkillEntry { Name = "Perception",      Ability = AbilityStatKind.WIS, Proficiency = SkillProficiencyLevel.Yes },
        new SkillEntry { Name = "Performance",     Ability = AbilityStatKind.CHA, Proficiency = SkillProficiencyLevel.No },
        new SkillEntry { Name = "Persuasion",      Ability = AbilityStatKind.CHA, Proficiency = SkillProficiencyLevel.No },
        new SkillEntry { Name = "Religion",        Ability = AbilityStatKind.INT, Proficiency = SkillProficiencyLevel.No },
        new SkillEntry { Name = "Sleight of Hand", Ability = AbilityStatKind.DEX, Proficiency = SkillProficiencyLevel.No },
        new SkillEntry { Name = "Stealth",         Ability = AbilityStatKind.DEX, Proficiency = SkillProficiencyLevel.Expertise },
        new SkillEntry { Name = "Survival",        Ability = AbilityStatKind.WIS, Proficiency = SkillProficiencyLevel.No }
    ];
}
