namespace MaeveBattleSymphony.Models;

/// <summary>
/// Represents a single Attack/Spell Roll Square (inspired by dark tabletop VTT roll cards):
/// displays the Attack Name, prominent ATTACK roll number | prominent DAMAGE number,
/// Crit highlight, and concise dice/Thunder breakdown.
/// </summary>
public sealed class AttackRollSquare
{
    public Guid Id { get; } = Guid.NewGuid();
    public required int Index { get; init; }
    public required string Title { get; init; }        // e.g. "Spy Flute Dart #1" or "Death Whistle"
    public required string SubtitleTag { get; init; }  // e.g. "14d6 · Primary" or "12d6 · Extra 50%"
    public required string RollCaption { get; init; }  // "ATTACK" or "SAVE DC" or "AUTO"
    public required string RollDisplayValue { get; init; } // e.g. "26" or "DC 20" or "HIT"
    public required int DamageValue { get; init; }
    public required int ThunderDamage { get; init; }
    public required int TotalDiceRolled { get; init; }
    public required bool IsCriticalHit { get; init; }
    public required bool IsCriticalFail { get; init; }
    public required bool IsBankedGrandSolo { get; init; }
    public required string DetailLine { get; init; }   // e.g. "d20 Adv [18,12]+8 · 24 base + 60⚡"

    public string BadgeText => IsCriticalHit
        ? "CRIT!"
        : IsCriticalFail
            ? "NAT 1"
            : IsBankedGrandSolo
                ? "BANKED"
                : string.Empty;

    public bool HasBadge => !string.IsNullOrEmpty(BadgeText);
}

public sealed class RollBatchSummary
{
    public required string SourceName { get; init; }
    public required List<AttackRollSquare> Squares { get; init; }
    public required bool TargetInsideQuagmire { get; init; }
    public required bool IsGrandSoloBanked { get; init; }

    public int AttackCount => Squares.Count;
    public int TotalDice => Squares.Sum(s => s.TotalDiceRolled);
    public int TotalDamage => Squares.Sum(s => s.DamageValue);
    public int TotalThunder => Squares.Sum(s => s.ThunderDamage);
    public int CritsCount => Squares.Count(s => s.IsCriticalHit);
    public int BestSingleThunder => Squares.Count == 0 ? 0 : Squares.Max(s => s.IsCriticalFail ? 0 : s.ThunderDamage);
    public int HarmonicSiphonHeal => TargetInsideQuagmire ? BestSingleThunder / 2 : 0;
}
