namespace MaeveBattleSymphony.Models;

public enum SymphonySpellMechanic
{
    Standard,
    ResonanceShield,
    QuickStep,
    SharpNote,
    FlashStep,
    SolidSound,
    Accelerando,
    GravityWell,
    Rewind,
    Implosion,
    Discord,
    TheFortress,
    BorrowedTime,
    Singularity,
    GrandSolo,
    WorldsEndChord
}

public sealed class SymphonySpell
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "New Symphony Spell";
    public int Tier { get; set; } = 1;
    public string TierTitle { get; set; } = "Tier 1 · The Solos";
    public int BassCost { get; set; }
    public int TempoCost { get; set; }
    public int TrebleCost { get; set; }
    public int ManaCost { get; set; } = 1;
    public string ActionType { get; set; } = "Bonus Action";
    public string Effect { get; set; } = string.Empty;

    /// <summary>
    /// Editable dice expression rolled on cast (e.g. "2d6", "4d6", "6d8", "6d10+6d10", "5d6", or empty).
    /// </summary>
    public string RollFormula { get; set; } = string.Empty;
    public string RollDamageType { get; set; } = "Thunder";
    public int BuffDurationRounds { get; set; } = 1;
    public SymphonySpellMechanic Mechanic { get; set; } = SymphonySpellMechanic.Standard;

    public int TotalNotes => BassCost + TempoCost + TrebleCost;

    public string NoteCostSummary
    {
        get
        {
            var parts = new List<string>();
            if (BassCost > 0) parts.Add($"{BassCost} Bass");
            if (TempoCost > 0) parts.Add($"{TempoCost} Tempo");
            if (TrebleCost > 0) parts.Add($"{TrebleCost} Treble");
            return parts.Count == 0 ? "0 Notes" : string.Join(" + ", parts);
        }
    }

    public bool UsesNote(NoteType note) => note switch
    {
        NoteType.Bass => BassCost > 0,
        NoteType.Tempo => TempoCost > 0,
        NoteType.Treble => TrebleCost > 0,
        _ => false
    };

    public static string GetTierTitle(int tier) => tier switch
    {
        1 => "Tier 1 · The Solos",
        2 => "Tier 2 · The Duets",
        3 => "Tier 3 · The Trios",
        4 => "Tier 4 · The Quartet",
        5 => "Tier 5 · The Grand Finale",
        _ => $"Tier {tier}"
    };

    public SymphonySpell Clone() => new()
    {
        Id = Id,
        Name = Name,
        Tier = Tier,
        TierTitle = TierTitle,
        BassCost = BassCost,
        TempoCost = TempoCost,
        TrebleCost = TrebleCost,
        ManaCost = ManaCost,
        ActionType = ActionType,
        Effect = Effect,
        RollFormula = RollFormula,
        RollDamageType = RollDamageType,
        BuffDurationRounds = BuffDurationRounds,
        Mechanic = Mechanic
    };
}
