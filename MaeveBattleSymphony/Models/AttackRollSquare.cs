namespace MaeveBattleSymphony.Models;

public sealed record DamagePart(string DamageType, int Amount, string DiceLabel = "")
{
    public string NormalizedType => string.IsNullOrWhiteSpace(DamageType) ? "Damage" : DamageType.Trim();

    public string ArmorCategoryTag => GetArmorCategory(NormalizedType);

    public string IconPrefix => NormalizedType.ToLowerInvariant() switch
    {
        "thunder" => "⚡ ",
        "fire" => "🔥 ",
        "cold" => "❄ ",
        "lightning" => "⚡ ",
        "radiant" => "✦ ",
        "force" => "◆ ",
        "psychic" => "◈ ",
        _ => string.Empty
    };

    public string SquarePillLabel => $"{IconPrefix}{NormalizedType}: {Amount}";

    public string SummaryPillLabel => string.IsNullOrEmpty(ArmorCategoryTag)
        ? $"{IconPrefix}{NormalizedType}: {Amount}"
        : $"{IconPrefix}{NormalizedType}: {Amount} ({ArmorCategoryTag})";

    public string TooltipText => string.IsNullOrEmpty(DiceLabel)
        ? SummaryPillLabel
        : $"{SummaryPillLabel} · {DiceLabel}";

    public static string GetArmorCategory(string damageType) => damageType.Trim().ToLowerInvariant() switch
    {
        "piercing" or "slashing" or "bludgeoning" or "physical" => "PR",
        "thunder" or "fire" or "cold" or "lightning" or "acid" or "elemental" => "ER",
        "force" or "psychic" or "necrotic" or "poison" or "radiant" or "magical" or "magic" => "MR",
        _ => string.Empty
    };
}

/// <summary>
/// Represents one individual Attack, Spell, or Saving Throw Roll Square.
/// Supports distinct color-coding per Grand Solo Turn (1/2/3), explicit 50% Extra Attack badges,
/// separated per-type damage pills, and live removal (deleting a missed square subtracts from all totals).
/// </summary>
public sealed class AttackRollSquare
{
    public Guid Id { get; } = Guid.NewGuid();
    public required int Index { get; init; }
    public required string Title { get; init; }           // e.g. "Spy Flute Dart #1" or "CHA Save"
    public required string SubtitleTag { get; init; }     // e.g. "14d6" or "12d6"
    public required string RollCaption { get; init; }     // "ATTACK", "SAVE", "DODGE", "AUTO"
    public required string RollDisplayValue { get; init; } // e.g. "26"
    public required int DamageValue { get; init; }
    public required int ThunderDamage { get; init; }
    public required int TotalDiceRolled { get; init; }
    public required bool IsCriticalHit { get; init; }
    public required bool IsCriticalFail { get; init; }
    public required bool IsBankedGrandSolo { get; init; }

    /// <summary>
    /// Separated damage breakdown by type (e.g., Piercing: 24, Thunder: 60).
    /// </summary>
    public IReadOnlyList<DamagePart> DamageBreakdown { get; init; } = Array.Empty<DamagePart>();

    public bool HasDamageBreakdown => DamageBreakdown.Count > 0;

    /// <summary>
    /// 0 = normal turn; 1, 2, or 3 = Grand Solo Frozen Turn 1 / 2 / 3 (drives distinct border &amp; emblem colors!).
    /// </summary>
    public int GrandSoloTurnNumber { get; init; }

    /// <summary>
    /// Marks whether this roll was a 50% base-damage extra attack (from Buff Flauta Tempo) vs 100% full attack.
    /// </summary>
    public bool IsHalfDamageExtra { get; init; }

    /// <summary>
    /// Shows the 100% FULL / 50% BASE pill on attack rolls (false for saves/utility rolls).
    /// </summary>
    public bool ShowPowerPill { get; init; }

    public required string DetailLine { get; init; }

    public string PowerPillText => IsHalfDamageExtra ? "50% BASE" : "100% FULL";

    public string TurnColorTag => GrandSoloTurnNumber switch
    {
        1 => "SOLO T1",
        2 => "SOLO T2",
        3 => "SOLO T3",
        _ => string.Empty
    };

    public bool HasTurnColorTag => GrandSoloTurnNumber is >= 1 and <= 3;

    public string CritBadgeText => IsCriticalHit
        ? "CRIT!"
        : IsCriticalFail
            ? "NAT 1"
            : string.Empty;

    public bool HasCritBadge => !string.IsNullOrEmpty(CritBadgeText);
}

public sealed class RollBatchSummary
{
    public required string SourceName { get; init; }
    public required bool TargetInsideQuagmire { get; init; }
}
