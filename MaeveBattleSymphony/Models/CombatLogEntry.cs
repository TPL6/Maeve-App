namespace MaeveBattleSymphony.Models;

public enum LogCategory
{
    Info,
    Note,
    Spell,
    Attack,
    Crit,
    Heal,
    GrandSolo,
    Warning
}

public sealed class CombatLogEntry
{
    public required string TurnTag { get; init; }
    public required string Timestamp { get; init; }
    public required LogCategory Category { get; init; }
    public required string Message { get; init; }
}
