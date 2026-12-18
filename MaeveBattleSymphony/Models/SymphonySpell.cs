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
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required int Tier { get; init; }
    public required string TierTitle { get; init; }
    public int BassCost { get; init; }
    public int TempoCost { get; init; }
    public int TrebleCost { get; init; }
    public required int ManaCost { get; init; }
    public required string ActionType { get; init; } // "Bonus Action" or "Main Action"
    public required string Effect { get; init; }
    public string? RollFormula { get; init; } // e.g., "2d6 Thunder", "5d6 Heal", "1d20 Discord"
    public int? RollDiceCount { get; init; }
    public int? RollDieSides { get; init; }
    public string? RollDamageType { get; init; }
    public int? SecondaryDiceCount { get; init; }
    public int? SecondaryDieSides { get; init; }
    public string? SecondaryDamageType { get; init; }
    public SymphonySpellMechanic Mechanic { get; init; } = SymphonySpellMechanic.Standard;

    public int TotalNotes => BassCost + TempoCost + TrebleCost;

    public string NoteCostSummary
    {
        get
        {
            var parts = new List<string>();
            if (BassCost > 0) parts.Add($"{BassCost} Bass");
            if (TempoCost > 0) parts.Add($"{TempoCost} Tempo");
            if (TrebleCost > 0) parts.Add($"{TrebleCost} Treble");
            return string.Join(" + ", parts);
        }
    }

    public bool UsesNote(NoteType note) => note switch
    {
        NoteType.Bass => BassCost > 0,
        NoteType.Tempo => TempoCost > 0,
        NoteType.Treble => TrebleCost > 0,
        _ => false
    };
}
