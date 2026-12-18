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

public sealed class AbilityStatEntry
{
    public AbilityStatKind Kind { get; set; }
    public int Score { get; set; } = 10;
    public bool SaveProficient { get; set; }

    public int Modifier => (int)Math.Floor((Score - 10) / 2.0);
    public int GetSaveBonus(int proficiencyBonus) => Modifier + (SaveProficient ? proficiencyBonus : 0);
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

    public static List<AbilityStatEntry> CreateDefaultStats() =>
    [
        new AbilityStatEntry { Kind = AbilityStatKind.STR, Score = 10, SaveProficient = false },
        new AbilityStatEntry { Kind = AbilityStatKind.DEX, Score = 18, SaveProficient = true },
        new AbilityStatEntry { Kind = AbilityStatKind.CON, Score = 14, SaveProficient = false },
        new AbilityStatEntry { Kind = AbilityStatKind.INT, Score = 12, SaveProficient = false },
        new AbilityStatEntry { Kind = AbilityStatKind.WIS, Score = 12, SaveProficient = false },
        new AbilityStatEntry { Kind = AbilityStatKind.CHA, Score = 20, SaveProficient = true }
    ];
}
