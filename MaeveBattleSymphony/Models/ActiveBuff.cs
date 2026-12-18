namespace MaeveBattleSymphony.Models;

public enum ActiveBuffKind
{
    FlautaTreble,
    FlautaTempo,
    FlautaBass,
    Quagmire,
    QuickStep,
    SharpNote,
    ResonanceShield,
    FlashStep,
    SolidSound,
    Accelerando,
    GravityWell,
    Implosion,
    TheFortress,
    BorrowedTime,
    GrandSolo,
    Singularity
}

public sealed class ActiveBuff
{
    public Guid Id { get; } = Guid.NewGuid();
    public required ActiveBuffKind Kind { get; init; }
    public required string Name { get; init; }
    public required string EffectSummary { get; init; }
    public required string Category { get; init; } // "Flauta", "Zone", "Symphony"
    public int RemainingRounds { get; set; }
    public bool JustCastThisTurn { get; set; } = true;
    public int StackNumber { get; init; }

    public string DurationBadge => RemainingRounds switch
    {
        <= 0 => "Ending",
        1 when JustCastThisTurn => "1 rd (cast turn)",
        1 => "1 rd left",
        _ when JustCastThisTurn => $"{RemainingRounds} rds (cast turn)",
        _ => $"{RemainingRounds} rds left"
    };
}
