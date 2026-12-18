namespace MaeveBattleSymphony.Models;

public enum AbilityCategory
{
    Attack,
    Spell,
    Buff
}

public enum RollMode
{
    AttackRoll,   // 1d20 + AttackBonus
    SavingThrow,  // Target makes Save vs SaveDc
    AutoHit       // Direct damage / no roll
}

public enum CriticalRule
{
    FractureMaxDice, // Fracture default: all dice deal maximum value
    MultiplierX1,    // x1 (no crit bonus)
    MultiplierX2,    // x2 damage
    MultiplierX3     // x3 damage
}

public sealed class CustomAbility
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "New Attack";
    public AbilityCategory Category { get; set; } = AbilityCategory.Attack;
    public RollMode RollMode { get; set; } = RollMode.AttackRoll;

    public int AttackBonus { get; set; } = 8;
    public int SaveDc { get; set; } = 20;
    public string SaveAbility { get; set; } = "CON";

    /// <summary>
    /// Flexible dice expression, e.g. "4d6", "2d8+4", "6d10+6d10", "1d4".
    /// </summary>
    public string DamageFormula { get; set; } = "4d6";
    public string DamageType { get; set; } = "Piercing";

    /// <summary>
    /// Minimum natural d20 roll to score a Critical Hit (e.g. 20, 19, or 18).
    /// </summary>
    public int CritMinRoll { get; set; } = 20;
    public CriticalRule CritRule { get; set; } = CriticalRule.FractureMaxDice;

    public string Range { get; set; } = "60 ft";
    public int ManaCost { get; set; }
    public string ActionType { get; set; } = "Action";

    /// <summary>
    /// When true, rolling this attack automatically integrates active Buff Flauta
    /// (Treble +4d6 Thunder, Tempo +2 Extra Attacks at 50% base dice, Bass Stun),
    /// Resonant Quagmire (+2d6 Thunder + Harmonic Siphon), Sharp Note, and Grand Solo (Adv + Crit 18-20).
    /// </summary>
    public bool ScalesWithFlautaBuffs { get; set; }
    public bool UsesSpyFluteAmmo { get; set; }
    public bool ExtraAttacksHalfBaseDice { get; set; } = true;

    public string Description { get; set; } = string.Empty;

    public string CritLabel => CritRule switch
    {
        CriticalRule.FractureMaxDice => CritMinRoll < 20 ? $"{CritMinRoll}–20 (Max)" : "20 (Max)",
        CriticalRule.MultiplierX1 => "x1",
        CriticalRule.MultiplierX2 => CritMinRoll < 20 ? $"{CritMinRoll}–20 (x2)" : "x2",
        CriticalRule.MultiplierX3 => CritMinRoll < 20 ? $"{CritMinRoll}–20 (x3)" : "x3",
        _ => "Max"
    };

    public string RollSummary => RollMode switch
    {
        RollMode.AttackRoll => $"1d20 + {AttackBonus}",
        RollMode.SavingThrow => $"DC {SaveDc} {SaveAbility}",
        RollMode.AutoHit => "Auto-Hit",
        _ => "1d20"
    };

    public CustomAbility Clone() => new()
    {
        Id = Id,
        Name = Name,
        Category = Category,
        RollMode = RollMode,
        AttackBonus = AttackBonus,
        SaveDc = SaveDc,
        SaveAbility = SaveAbility,
        DamageFormula = DamageFormula,
        DamageType = DamageType,
        CritMinRoll = CritMinRoll,
        CritRule = CritRule,
        Range = Range,
        ManaCost = ManaCost,
        ActionType = ActionType,
        ScalesWithFlautaBuffs = ScalesWithFlautaBuffs,
        UsesSpyFluteAmmo = UsesSpyFluteAmmo,
        ExtraAttacksHalfBaseDice = ExtraAttacksHalfBaseDice,
        Description = Description
    };
}
