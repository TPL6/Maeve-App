namespace MaeveBattleSymphony.Models;

public enum TemporaryArmorKind
{
    Custom, // Standalone temporary armor type (e.g. Fire Ward, Thunder Armor, Barrier) with its own % & Hit button
    PR,     // Temporary bonus added to Physical Reduction (PR %)
    ER,     // Temporary bonus added to Elemental Reduction (ER %)
    MR,     // Temporary bonus added to Magical Reduction (MR %)
    All     // Temporary bonus added to PR, ER, and MR (%)
}

public sealed class TemporaryArmor
{
    public Guid Id { get; } = Guid.NewGuid();
    public required string Name { get; set; }
    public required TemporaryArmorKind Kind { get; set; }
    public int ReductionPercent { get; set; }
    public int RemainingRounds { get; set; } // 0 = stays until manually removed or End Battle
    public bool JustAddedThisTurn { get; set; }

    public bool IsTimed => RemainingRounds > 0;
    public bool IsCustomType => Kind == TemporaryArmorKind.Custom;
    public bool IsExpiringSoon => RemainingRounds == 1 && !JustAddedThisTurn;

    public string KindTag => Kind switch
    {
        TemporaryArmorKind.PR => "PR",
        TemporaryArmorKind.ER => "ER",
        TemporaryArmorKind.MR => "MR",
        TemporaryArmorKind.All => "ALL",
        _ => "TYPE"
    };

    public string PercentBadge => Kind == TemporaryArmorKind.Custom
        ? $"{ReductionPercent}%"
        : $"+{ReductionPercent}%";

    public string DurationBadge => RemainingRounds switch
    {
        <= 0 => "∞",
        1 when JustAddedThisTurn => "1t*",
        1 => "1t!",
        _ when JustAddedThisTurn => $"{RemainingRounds}t*",
        _ => $"{RemainingRounds}t"
    };

    public string SummaryLabel => $"{Name} ({PercentBadge}{(Kind == TemporaryArmorKind.Custom ? "" : $" {KindTag}")}, {DurationBadge})";
}
