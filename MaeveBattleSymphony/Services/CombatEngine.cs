using MaeveBattleSymphony.Data;
using MaeveBattleSymphony.Models;

namespace MaeveBattleSymphony.Services;

public sealed class CombatEngine
{
    public const int MaxBankedNotes = 5;
    public const int SpyFluteMaxAmmo = 8;
    public const int SpyFluteBaseDice = 4; // 4d6
    public const int SpyFluteReloadMana = 1;
    public const int MaxArmorReductionPercent = 75;

    private readonly DiceService _dice;
    private readonly List<BankedNote> _notes = [];
    private readonly List<ActiveBuff> _buffs = [];
    private readonly List<TemporaryArmor> _temporaryArmors = [];
    private readonly List<CombatLogEntry> _log = [];
    private readonly List<AttackRollSquare> _rollSquares = [];

    public CombatEngine(DiceService? dice = null, CharacterProfile? profile = null)
    {
        _dice = dice ?? new DiceService();
        LoadProfile(profile ?? new CharacterProfile());
        ResetCombat();
    }

    // Core Character Stats & Profile
    public int MaxHp { get; set; } = 90;
    public int CurrentHp { get; set; } = 90;
    public int MaxMana { get; set; } = 60;
    public int CurrentMana { get; set; } = 60;
    public int BaseSpeed { get; set; } = 40;
    public int BaseDodgeBonus { get; set; } = 8;
    public int AttackModifier { get; set; } = 8;
    public int SpellSaveDc { get; set; } = 20;
    public int ProficiencyBonus { get; set; } = 4;

    // Armor Damage Reduction % (PR / ER / MR)
    public int PhysicalReductionPercent { get; set; } = 15;
    public int ElementalReductionPercent { get; set; } = 10;
    public int MagicalReductionPercent { get; set; } = 10;

    // 6 Ability Scores + 18 Skills
    public List<AbilityStatEntry> AbilityStats { get; private set; } = CharacterProfile.CreateDefaultStats();
    public List<SkillEntry> Skills { get; private set; } = CharacterProfile.CreateDefaultSkills();

    // Combat Mode Toggles
    public bool UseHpForMana { get; set; }
    public bool TargetInsideQuagmire { get; set; } = true;
    public bool ForceAttackAdvantage { get; set; }
    public int ManualFullExtraAttacks { get; set; }
    public int ManualHalfExtraAttacks { get; set; }
    public QuagmireCostPreset QuagmirePreset { get; set; } = QuagmireCostPreset.OfficialDmGuide;

    // Turn & Action Economy
    public int CurrentTurn { get; private set; } = 1;
    public bool ActionUsed { get; set; }
    public bool BonusActionUsed { get; set; }
    public bool ReactionUsed { get; set; }
    public bool DodgeOnlyThisRound { get; set; }
    public bool QuagmireMaintainedThisTurn { get; private set; }
    public string LastTurnTransitionBanner { get; private set; } = "Turn 1 — Ready.";

    // Spy Flute & Harmonic Siphon
    public int SpyFluteAmmo { get; set; } = SpyFluteMaxAmmo;
    public bool HarmonicSiphonUsedThisTurn { get; private set; }
    public int TotalSiphonHealedInCombat { get; private set; }
    public int TotalDamageDealtInCombat { get; private set; }

    // Composer's Ear & Once-Per-Turn Triggers
    public int? LastComposerRoll { get; private set; }
    public NoteType? LastComposerNote { get; private set; }
    public bool BassTriggerUsed { get; private set; }
    public bool TempoTriggerUsed { get; private set; }
    public bool TrebleTriggerUsed { get; private set; }
    public bool DealtDamageThisTurn { get; private set; }

    // Resonant Quagmire
    public bool QuagmireActive { get; private set; }
    public int QuagmireRoundsActive { get; private set; }

    // Grand Solo Frozen Time (3 distinct turns, cast from Battle Symphony Tier 5)
    public bool IsGrandSoloActive { get; private set; }
    public int GrandSoloTurnNumber { get; private set; } // 1, 2, or 3
    public int LastDetonatedDamage { get; private set; }

    // Roll Board (source of truth for live totals & miss deletion!)
    public RollBatchSummary? LastRollBatch { get; private set; }
    public IReadOnlyList<AttackRollSquare> RollSquares => _rollSquares;

    public IReadOnlyList<BankedNote> Notes => _notes;
    public IReadOnlyList<ActiveBuff> ActiveBuffs => _buffs;
    public IReadOnlyList<TemporaryArmor> TemporaryArmors => _temporaryArmors;
    public IReadOnlyList<CombatLogEntry> CombatLog => _log;

    // === PROFILE LOAD / EXPORT ===

    public void LoadProfile(CharacterProfile profile)
    {
        MaxHp = Math.Max(1, profile.MaxHp);
        CurrentHp = Math.Min(CurrentHp, MaxHp);
        MaxMana = Math.Max(1, profile.MaxMana);
        CurrentMana = Math.Min(CurrentMana, MaxMana);
        BaseSpeed = Math.Clamp(profile.BaseSpeed, 5, 120);
        BaseDodgeBonus = Math.Clamp(profile.BaseDodgeBonus, -5, 30);
        AttackModifier = Math.Clamp(profile.AttackModifier, -5, 30);
        SpellSaveDc = Math.Clamp(profile.SpellSaveDc, 5, 40);
        ProficiencyBonus = Math.Clamp(profile.ProficiencyBonus, 0, 15);
        PhysicalReductionPercent = Math.Clamp(profile.PhysicalReductionPercent, 0, MaxArmorReductionPercent);
        ElementalReductionPercent = Math.Clamp(profile.ElementalReductionPercent, 0, MaxArmorReductionPercent);
        MagicalReductionPercent = Math.Clamp(profile.MagicalReductionPercent, 0, MaxArmorReductionPercent);

        AbilityStats = profile.Stats is { Count: 6 }
            ? profile.Stats.Select(s => new AbilityStatEntry
            {
                Kind = s.Kind,
                Score = Math.Clamp(s.Score, 1, 40),
                SaveProficient = s.SaveProficient
            }).ToList()
            : CharacterProfile.CreateDefaultStats();

        Skills = profile.Skills is { Count: > 0 }
            ? profile.Skills.Select(sk => new SkillEntry
            {
                Name = sk.Name,
                Ability = sk.Ability,
                Proficiency = sk.Proficiency,
                ExtraBonus = sk.ExtraBonus
            }).ToList()
            : CharacterProfile.CreateDefaultSkills();
    }

    public CharacterProfile ExportProfile() => new()
    {
        MaxHp = MaxHp,
        MaxMana = MaxMana,
        BaseSpeed = BaseSpeed,
        BaseDodgeBonus = BaseDodgeBonus,
        AttackModifier = AttackModifier,
        SpellSaveDc = SpellSaveDc,
        ProficiencyBonus = ProficiencyBonus,
        PhysicalReductionPercent = PhysicalReductionPercent,
        ElementalReductionPercent = ElementalReductionPercent,
        MagicalReductionPercent = MagicalReductionPercent,
        Stats = AbilityStats.Select(s => new AbilityStatEntry
        {
            Kind = s.Kind,
            Score = s.Score,
            SaveProficient = s.SaveProficient
        }).ToList(),
        Skills = Skills.Select(sk => new SkillEntry
        {
            Name = sk.Name,
            Ability = sk.Ability,
            Proficiency = sk.Proficiency,
            ExtraBonus = sk.ExtraBonus
        }).ToList()
    };

    // === DERIVED STATS, ARMOR, BUFFS & LIVE ROLL BOARD TOTALS ===

    public int BassCount => _notes.Count(n => n.Type == NoteType.Bass);
    public int TempoCount => _notes.Count(n => n.Type == NoteType.Tempo);
    public int TrebleCount => _notes.Count(n => n.Type == NoteType.Treble);

    public IReadOnlyList<ActiveBuff> TempoStacks => _buffs.Where(b => b.Kind == ActiveBuffKind.FlautaTempo).ToList();
    public IReadOnlyList<ActiveBuff> TrebleStacks => _buffs.Where(b => b.Kind == ActiveBuffKind.FlautaTreble).ToList();
    public IReadOnlyList<ActiveBuff> BassStacks => _buffs.Where(b => b.Kind == ActiveBuffKind.FlautaBass).ToList();

    public int ActiveTrebleStacks => _buffs.Count(b => b.Kind == ActiveBuffKind.FlautaTreble);
    public int ActiveTempoStacks => _buffs.Count(b => b.Kind == ActiveBuffKind.FlautaTempo);
    public int ActiveBassStacks => _buffs.Count(b => b.Kind == ActiveBuffKind.FlautaBass);

    public bool HasQuickStep => _buffs.Any(b => b.Kind == ActiveBuffKind.QuickStep);
    public bool HasSharpNote => _buffs.Any(b => b.Kind == ActiveBuffKind.SharpNote);
    public bool HasFlashStep => _buffs.Any(b => b.Kind == ActiveBuffKind.FlashStep);
    public bool HasAccelerando => _buffs.Any(b => b.Kind == ActiveBuffKind.Accelerando);
    public bool HasTheFortress => _buffs.Any(b => b.Kind == ActiveBuffKind.TheFortress);
    public bool HasFlautaBuffActive => ActiveTrebleStacks > 0 || ActiveTempoStacks > 0 || ActiveBassStacks > 0;

    // Temporary Armor Bonuses (PR / ER / MR / ALL)
    public int TempPRBonus => _temporaryArmors
        .Where(a => a.Kind is TemporaryArmorKind.PR or TemporaryArmorKind.All)
        .Sum(a => a.ReductionPercent);

    public int TempERBonus => _temporaryArmors
        .Where(a => a.Kind is TemporaryArmorKind.ER or TemporaryArmorKind.All)
        .Sum(a => a.ReductionPercent);

    public int TempMRBonus => _temporaryArmors
        .Where(a => a.Kind is TemporaryArmorKind.MR or TemporaryArmorKind.All)
        .Sum(a => a.ReductionPercent);

    // Effective Armor Reduction (capped at 75% per Fracture rules; The Fortress adds +30% all)
    public int EffectivePR => Math.Min(MaxArmorReductionPercent, PhysicalReductionPercent + TempPRBonus + (HasTheFortress ? 30 : 0));
    public int EffectiveER => Math.Min(MaxArmorReductionPercent, ElementalReductionPercent + TempERBonus + (HasTheFortress ? 30 : 0));
    public int EffectiveMR => Math.Min(MaxArmorReductionPercent, MagicalReductionPercent + TempMRBonus + (HasTheFortress ? 30 : 0));

    public int QuagmireCastCost => MaeveSpellCatalog.GetQuagmireCastCost(QuagmirePreset);
    public int QuagmireMaintenanceCost => MaeveSpellCatalog.GetQuagmireMaintenanceCost(QuagmirePreset);

    public int EffectiveDodgeBonus =>
        BaseDodgeBonus + (QuagmireActive ? 1 : 0) + (HasQuickStep ? 1 : 0);

    public int EffectiveSpeed
    {
        get
        {
            int speed = BaseSpeed;
            if (QuagmireActive) speed += 10;
            if (HasFlautaBuffActive) speed -= 10;
            if (HasQuickStep) speed += 10;
            if (HasAccelerando) speed += 15;
            if (CurrentMana <= -10) speed /= 2;
            return Math.Max(5, speed);
        }
    }

    // Attack Count Breakdown: 100% Full Attacks vs 50% Extra Attacks
    public int FullAttacksPerAction => 1 + Math.Max(0, ManualFullExtraAttacks);
    public int HalfExtraAttacksPerAction =>
        (ActiveTempoStacks * 2) + (HasAccelerando ? 2 : 0) + Math.Max(0, ManualHalfExtraAttacks);
    public int EffectiveDartsPerAction => FullAttacksPerAction + HalfExtraAttacksPerAction;

    public int ExtraThunderDicePerDart
    {
        get
        {
            int trebleDice = ActiveTrebleStacks * 4;
            bool hasThunderBase = trebleDice > 0 || HasSharpNote;
            int quagmireDice = (QuagmireActive && TargetInsideQuagmire && hasThunderBase) ? 2 : 0;
            return trebleDice + quagmireDice;
        }
    }

    public int PreviewPrimaryDartDice =>
        SpyFluteBaseDice + ExtraThunderDicePerDart + (HasSharpNote ? 1 : 0);

    public int PreviewExtraDartDice =>
        (SpyFluteBaseDice / 2) + ExtraThunderDicePerDart;

    public int PreviewVolleyTotalDice =>
        (FullAttacksPerAction * PreviewPrimaryDartDice) + (HalfExtraAttacksPerAction * PreviewExtraDartDice);

    public double PreviewVolleyAverageDamage => PreviewVolleyTotalDice * 3.5;
    public int PreviewVolleyMaxDamage => PreviewVolleyTotalDice * 6;

    // LIVE DYNAMIC TOTALS FROM REMAINING ROLL SQUARES (Deleting any missed square updates ALL of these instantly!)
    public int BoardTotalDamage => _rollSquares.Sum(s => s.DamageValue);
    public int BoardTotalThunder => _rollSquares.Sum(s => s.ThunderDamage);
    public int BoardTotalCrits => _rollSquares.Count(s => s.IsCriticalHit);
    public int BoardTotalDice => _rollSquares.Sum(s => s.TotalDiceRolled);
    public int BoardBestSingleThunder => _rollSquares.Count == 0 ? 0 : _rollSquares.Max(s => s.IsCriticalFail ? 0 : s.ThunderDamage);
    public int BoardHarmonicSiphonHeal => (QuagmireActive && TargetInsideQuagmire) ? BoardBestSingleThunder / 2 : 0;

    /// <summary>
    /// Dynamically aggregated separated damage totals by damage type across all remaining squares on the board!
    /// Deleting a missed square immediately subtracts only that square's exact typed amounts.
    /// </summary>
    public IReadOnlyList<DamagePart> BoardDamageByType => AggregateDamageParts(_rollSquares.SelectMany(s => s.DamageBreakdown));

    public IReadOnlyList<DamagePart> GrandSoloBankedDamageByType =>
        AggregateDamageParts(_rollSquares.Where(s => s.IsBankedGrandSolo).SelectMany(s => s.DamageBreakdown));

    // Grand Solo live banked totals (dynamically computed from remaining banked squares!)
    public int GrandSoloBankedDamage => _rollSquares.Where(s => s.IsBankedGrandSolo).Sum(s => s.DamageValue);
    public int GrandSoloBankedDarts => _rollSquares.Count(s => s.IsBankedGrandSolo);
    public int GrandSoloBankedDice => _rollSquares.Where(s => s.IsBankedGrandSolo).Sum(s => s.TotalDiceRolled);
    public int GrandSoloBankedCrits => _rollSquares.Count(s => s.IsBankedGrandSolo && s.IsCriticalHit);
    public int GrandSoloTurn1Damage => _rollSquares.Where(s => s.IsBankedGrandSolo && s.GrandSoloTurnNumber == 1).Sum(s => s.DamageValue);
    public int GrandSoloTurn2Damage => _rollSquares.Where(s => s.IsBankedGrandSolo && s.GrandSoloTurnNumber == 2).Sum(s => s.DamageValue);
    public int GrandSoloTurn3Damage => _rollSquares.Where(s => s.IsBankedGrandSolo && s.GrandSoloTurnNumber == 3).Sum(s => s.DamageValue);
    public int GrandSoloTurn1Count => _rollSquares.Count(s => s.IsBankedGrandSolo && s.GrandSoloTurnNumber == 1);
    public int GrandSoloTurn2Count => _rollSquares.Count(s => s.IsBankedGrandSolo && s.GrandSoloTurnNumber == 2);
    public int GrandSoloTurn3Count => _rollSquares.Count(s => s.IsBankedGrandSolo && s.GrandSoloTurnNumber == 3);

    public string ManaOverflowStatus => CurrentMana switch
    {
        <= -30 => "OVERFLOW CRITICAL (<= -30): Unconscious 1 day! (-2 INT/WIS/CHA 7d)",
        <= -10 => "OVERFLOW SEVERE (<= -10): -50% Speed & -3 All Stats",
        <= 0 => "OVERFLOW WARNING (<= 0): Disadvantage on all rolls",
        _ => "Stable"
    };

    public string TurnBannerLabel => IsGrandSoloActive
        ? $"GRAND SOLO {GrandSoloTurnNumber}/3"
        : $"Turn {CurrentTurn}";

    public IReadOnlyList<string> ActiveDrawbacks
    {
        get
        {
            var list = new List<string>();
            if (DodgeOnlyThisRound) list.Add("Dodge-Only (No Block/Counter this round)");
            if (HasFlautaBuffActive) list.Add("Buff Flauta: -10 ft Speed");
            if (HasFlautaBuffActive || QuagmireActive) list.Add("Disadv. STR Checks");
            if (QuagmireActive) list.Add("Sensory Bleed (Disadv. hearing >25 ft)");
            if (QuagmireActive) list.Add("Self-Centered & Grounded Zone");
            if (CurrentMana <= 0) list.Add(ManaOverflowStatus);
            return list;
        }
    }

    public void EndBattle()
    {
        CurrentTurn = 1;
        ActionUsed = false;
        BonusActionUsed = false;
        ReactionUsed = false;
        DodgeOnlyThisRound = false;
        QuagmireMaintainedThisTurn = false;
        ManualFullExtraAttacks = 0;
        ManualHalfExtraAttacks = 0;
        HarmonicSiphonUsedThisTurn = false;
        LastComposerRoll = null;
        LastComposerNote = null;
        BassTriggerUsed = false;
        TempoTriggerUsed = false;
        TrebleTriggerUsed = false;
        DealtDamageThisTurn = false;
        QuagmireActive = false;
        QuagmireRoundsActive = 0;
        IsGrandSoloActive = false;
        GrandSoloTurnNumber = 0;
        LastRollBatch = null;
        _rollSquares.Clear();
        _notes.Clear();
        _buffs.Clear();
        _temporaryArmors.Clear();

        LastTurnTransitionBanner = $"Battle ended — Turn 1, Notes, buffs & temp armor cleared (HP {CurrentHp}/{MaxHp}, Mana {CurrentMana}/{MaxMana}, Ammo {SpyFluteAmmo}/{SpyFluteMaxAmmo} kept).";
        AddLog(LogCategory.Info, $"━━━ {LastTurnTransitionBanner} ━━━");
    }

    public void ResetCombat()
    {
        CurrentHp = MaxHp;
        CurrentMana = MaxMana;
        CurrentTurn = 1;
        ActionUsed = false;
        BonusActionUsed = false;
        ReactionUsed = false;
        DodgeOnlyThisRound = false;
        QuagmireMaintainedThisTurn = false;
        ManualFullExtraAttacks = 0;
        ManualHalfExtraAttacks = 0;
        SpyFluteAmmo = SpyFluteMaxAmmo;
        HarmonicSiphonUsedThisTurn = false;
        TotalSiphonHealedInCombat = 0;
        TotalDamageDealtInCombat = 0;
        LastComposerRoll = null;
        LastComposerNote = null;
        BassTriggerUsed = false;
        TempoTriggerUsed = false;
        TrebleTriggerUsed = false;
        DealtDamageThisTurn = false;
        QuagmireActive = false;
        QuagmireRoundsActive = 0;
        IsGrandSoloActive = false;
        GrandSoloTurnNumber = 0;
        LastDetonatedDamage = 0;
        LastRollBatch = null;
        LastTurnTransitionBanner = "Turn 1 — Combat ready.";
        _rollSquares.Clear();
        _notes.Clear();
        _buffs.Clear();
        _temporaryArmors.Clear();
        _log.Clear();

        AddLog(LogCategory.Info, $"Combat ready. HP {CurrentHp}/{MaxHp}, Mana {CurrentMana}/{MaxMana}, Spy Flute {SpyFluteAmmo}/{SpyFluteMaxAmmo}.");
    }

    // === TEMPORARY ARMOR TYPES & MITIGATION ===

    public TemporaryArmor AddTemporaryArmor(string name, TemporaryArmorKind kind, int reductionPercent, int durationRounds = 0)
    {
        string cleanName = string.IsNullOrWhiteSpace(name)
            ? kind switch
            {
                TemporaryArmorKind.PR => "Temp PR",
                TemporaryArmorKind.ER => "Temp ER",
                TemporaryArmorKind.MR => "Temp MR",
                TemporaryArmorKind.All => "Temp All Armor",
                _ => "Temp Armor"
            }
            : name.Trim();

        int maxPct = kind == TemporaryArmorKind.Custom ? 100 : MaxArmorReductionPercent;
        int clampedPct = Math.Clamp(reductionPercent, 1, maxPct);
        int clampedDur = Math.Clamp(durationRounds, 0, 50);

        var armor = new TemporaryArmor
        {
            Name = cleanName,
            Kind = kind,
            ReductionPercent = clampedPct,
            RemainingRounds = clampedDur,
            JustAddedThisTurn = clampedDur > 0
        };

        _temporaryArmors.Add(armor);
        string targetNote = kind == TemporaryArmorKind.Custom
            ? $"{clampedPct}% reduction"
            : $"+{clampedPct}% {armor.KindTag} (Eff PR {EffectivePR}% / ER {EffectiveER}% / MR {EffectiveMR}%)";
        string durNote = clampedDur > 0 ? $"{clampedDur} turn(s)" : "until removed";
        AddLog(LogCategory.Spell, $"Added Temporary Armor '{cleanName}': {targetNote} · {durNote}.");
        return armor;
    }

    public bool RemoveTemporaryArmorById(Guid id)
    {
        int idx = _temporaryArmors.FindIndex(a => a.Id == id);
        if (idx < 0) return false;
        var removed = _temporaryArmors[idx];
        _temporaryArmors.RemoveAt(idx);
        AddLog(LogCategory.Info, $"Removed Temporary Armor '{removed.Name}'.");
        return true;
    }

    public void ClearTemporaryArmors()
    {
        if (_temporaryArmors.Count == 0) return;
        int count = _temporaryArmors.Count;
        _temporaryArmors.Clear();
        AddLog(LogCategory.Info, $"Cleared {count} temporary armor entr{(count == 1 ? "y" : "ies")}.");
    }

    public int ApplyIncomingDamageByTemporaryArmor(Guid armorId, int rawDamage)
    {
        if (rawDamage <= 0) return 0;
        var armor = _temporaryArmors.FirstOrDefault(a => a.Id == armorId);
        if (armor == null) return ApplyIncomingDamage(rawDamage, "RAW");

        if (armor.Kind is TemporaryArmorKind.PR or TemporaryArmorKind.ER or TemporaryArmorKind.MR)
        {
            return ApplyIncomingDamage(rawDamage, armor.KindTag);
        }

        int dr = Math.Clamp(armor.ReductionPercent, 0, 100);
        int mitigated = dr >= 100
            ? 0
            : (dr > 0 ? Math.Max(1, (int)Math.Floor(rawDamage * (100 - dr) / 100.0)) : rawDamage);

        CurrentHp = Math.Max(0, CurrentHp - mitigated);
        AddLog(LogCategory.Warning, $"Incoming {rawDamage} dmg vs '{armor.Name}' (−{dr}% Temp Armor) → took {mitigated} dmg (HP: {CurrentHp}/{MaxHp}).");
        return mitigated;
    }

    public int ApplyIncomingDamage(int rawDamage, string armorType)
    {
        if (rawDamage <= 0) return 0;

        int dr = armorType.ToUpperInvariant() switch
        {
            "PR" => EffectivePR,
            "ER" => EffectiveER,
            "MR" => EffectiveMR,
            _ => 0
        };

        int mitigated = dr > 0
            ? Math.Max(1, (int)Math.Floor(rawDamage * (100 - dr) / 100.0))
            : rawDamage;

        CurrentHp = Math.Max(0, CurrentHp - mitigated);
        AddLog(LogCategory.Warning, $"Incoming {rawDamage} {armorType} dmg (−{dr}% Armor) → took {mitigated} dmg (HP: {CurrentHp}/{MaxHp}).");
        return mitigated;
    }

    // === ABILITY SAVING THROWS & CHECKS ===

    public AttackRollSquare RollSavingThrow(AbilityStatKind statKind)
    {
        var stat = AbilityStats.First(s => s.Kind == statKind);
        int bonus = stat.GetSaveBonus(ProficiencyBonus);
        var (r1, _, chosen) = _dice.RollD20();
        int total = chosen + bonus;
        string profTag = stat.SaveProficient ? $" (Mod {FormatSigned(stat.Modifier)} + Prof +{ProficiencyBonus})" : $" (Mod {FormatSigned(stat.Modifier)})";
        string critText = chosen == 20 ? " · NAT 20 AUTO-PASS!" : chosen == 1 ? " · NAT 1 AUTO-FAIL!" : "";

        var sq = new AttackRollSquare
        {
            Index = 1,
            Title = $"{statKind} Saving Throw",
            SubtitleTag = stat.SaveProficient ? "Proficient" : "Non-Prof",
            RollCaption = "SAVE",
            RollDisplayValue = total.ToString(),
            DamageValue = 0,
            ThunderDamage = 0,
            TotalDiceRolled = 1,
            IsCriticalHit = chosen == 20,
            IsCriticalFail = chosen == 1,
            IsBankedGrandSolo = false,
            GrandSoloTurnNumber = 0,
            ShowPowerPill = false,
            DetailLine = $"d20 [{r1}] {FormatSigned(bonus)} = {total}{profTag}{critText}"
        };

        _rollSquares.Insert(0, sq);
        AddLog(chosen == 20 ? LogCategory.Crit : chosen == 1 ? LogCategory.Warning : LogCategory.Info,
            $"{statKind} Save: d20 [{r1}] {FormatSigned(bonus)} = {total}{profTag}{critText}");
        return sq;
    }

    public AttackRollSquare RollAbilityCheck(AbilityStatKind statKind)
    {
        var stat = AbilityStats.First(s => s.Kind == statKind);
        bool strDisadv = statKind == AbilityStatKind.STR && (HasFlautaBuffActive || QuagmireActive);
        var (r1, r2, chosen) = _dice.RollD20(disadvantage: strDisadv);
        int total = chosen + stat.Modifier;
        string rollText = strDisadv && r2.HasValue
            ? $"Disadv [{r1},{r2.Value}] → {chosen} {FormatSigned(stat.Modifier)} = {total}"
            : $"d20 [{r1}] {FormatSigned(stat.Modifier)} = {total}";

        var sq = new AttackRollSquare
        {
            Index = 1,
            Title = $"{statKind} Check",
            SubtitleTag = strDisadv ? "Disadvantage (Buff/Zone)" : "Ability Check",
            RollCaption = "CHECK",
            RollDisplayValue = total.ToString(),
            DamageValue = 0,
            ThunderDamage = 0,
            TotalDiceRolled = 1,
            IsCriticalHit = chosen == 20,
            IsCriticalFail = chosen == 1,
            IsBankedGrandSolo = false,
            GrandSoloTurnNumber = 0,
            ShowPowerPill = false,
            DetailLine = rollText
        };

        _rollSquares.Insert(0, sq);
        AddLog(LogCategory.Info, $"{statKind} Check: {rollText}");
        return sq;
    }

    public int GetAbilityModifier(AbilityStatKind kind) =>
        AbilityStats.FirstOrDefault(s => s.Kind == kind)?.Modifier ?? 0;

    public AttackRollSquare RollSkillCheck(SkillEntry skill, bool advantage = false, bool disadvantage = false)
    {
        int abilityMod = GetAbilityModifier(skill.Ability);
        int bonus = skill.GetTotalBonus(abilityMod, ProficiencyBonus);
        bool autoStrDisadv = skill.Ability == AbilityStatKind.STR && (HasFlautaBuffActive || QuagmireActive);
        bool effectiveDisadv = disadvantage || autoStrDisadv;

        var (r1, r2, chosen) = _dice.RollD20(advantage: advantage, disadvantage: effectiveDisadv);
        int total = chosen + bonus;

        string rollModeTag = (advantage && !effectiveDisadv && r2.HasValue)
            ? $"Adv [{r1},{r2.Value}] → {chosen}"
            : (effectiveDisadv && !advantage && r2.HasValue)
                ? $"Disadv [{r1},{r2.Value}] → {chosen}"
                : $"d20 [{r1}]";

        string critText = chosen == 20 ? " · NAT 20 CRIT SUCCESS!" : chosen == 1 ? " · NAT 1 CRIT FAIL!" : "";
        string profLabel = skill.Proficiency == SkillProficiencyLevel.No ? "No Prof" : skill.Proficiency.ToString();
        string detail = $"{rollModeTag} {FormatSigned(bonus)} = {total} ({skill.Ability} {FormatSigned(abilityMod)}, {profLabel}" +
                        (skill.ExtraBonus != 0 ? $", Misc {FormatSigned(skill.ExtraBonus)}" : "") + $"){critText}";

        var sq = new AttackRollSquare
        {
            Index = 1,
            Title = $"{skill.Name} ({skill.Ability})",
            SubtitleTag = profLabel,
            RollCaption = "SKILL",
            RollDisplayValue = total.ToString(),
            DamageValue = 0,
            ThunderDamage = 0,
            TotalDiceRolled = 1,
            IsCriticalHit = chosen == 20,
            IsCriticalFail = chosen == 1,
            IsBankedGrandSolo = false,
            GrandSoloTurnNumber = 0,
            ShowPowerPill = false,
            DetailLine = detail
        };

        _rollSquares.Insert(0, sq);
        AddLog(chosen == 20 ? LogCategory.Crit : chosen == 1 ? LogCategory.Warning : LogCategory.Info,
            $"Skill {skill.Name}: {detail}");
        return sq;
    }

    private static string FormatSigned(int val) => val >= 0 ? $"+{val}" : val.ToString();

    // === NOTE BANK OPERATIONS ===

    public (int Roll, NoteType Note, bool Added) RollComposersEar()
    {
        var (roll, note) = _dice.RollComposersEar();
        LastComposerRoll = roll;
        LastComposerNote = note;
        bool added = AddNote(note, $"Composer's Ear (d6={roll})", silentLog: true);

        if (added)
            AddLog(LogCategory.Note, $"Composer's Ear rolled {roll} → +1 {note} ({_notes.Count}/{MaxBankedNotes}).");
        else
            AddLog(LogCategory.Warning, $"Composer's Ear rolled {roll} ({note}), but 5-Note bank is FULL! Click a slot to discard.");

        return (roll, note, added);
    }

    public bool AddNote(NoteType type, string source = "Manual", bool silentLog = false)
    {
        if (_notes.Count >= MaxBankedNotes)
        {
            if (!silentLog) AddLog(LogCategory.Warning, "5/5 Notes cap reached — discard a note first.");
            return false;
        }
        _notes.Add(new BankedNote(type, source));
        if (!silentLog) AddLog(LogCategory.Note, $"+1 {type} banked ({source}) [{_notes.Count}/{MaxBankedNotes}].");
        return true;
    }

    public bool RemoveNoteById(Guid id)
    {
        int idx = _notes.FindIndex(n => n.Id == id);
        if (idx < 0) return false;
        var removed = _notes[idx];
        _notes.RemoveAt(idx);
        AddLog(LogCategory.Note, $"Removed 1 {removed.Type} note ({_notes.Count}/{MaxBankedNotes}).");
        return true;
    }

    public bool TriggerActionNote(NoteType type)
    {
        switch (type)
        {
            case NoteType.Bass:
                if (BassTriggerUsed) return false;
                if (!AddNote(NoteType.Bass, "Defended / 0 Dmg")) return false;
                BassTriggerUsed = true;
                return true;
            case NoteType.Tempo:
                if (TempoTriggerUsed) return false;
                if (!AddNote(NoteType.Tempo, "Moved 25+ ft")) return false;
                TempoTriggerUsed = true;
                return true;
            case NoteType.Treble:
                if (TrebleTriggerUsed) return false;
                if (!AddNote(NoteType.Treble, "Damaged Enemy")) return false;
                TrebleTriggerUsed = true;
                return true;
            default:
                return false;
        }
    }

    public bool HasNotesFor(int bass, int tempo, int treble) =>
        BassCount >= bass && TempoCount >= tempo && TrebleCount >= treble;

    public bool CanCastSymphonySpell(SymphonySpell spell) =>
        HasNotesFor(spell.BassCost, spell.TempoCost, spell.TrebleCost);

    private bool ConsumeNotes(int bass, int tempo, int treble)
    {
        if (!HasNotesFor(bass, tempo, treble)) return false;
        RemoveNotesOfType(NoteType.Bass, bass);
        RemoveNotesOfType(NoteType.Tempo, tempo);
        RemoveNotesOfType(NoteType.Treble, treble);
        return true;
    }

    private void RemoveNotesOfType(NoteType type, int count)
    {
        for (int i = 0; i < count; i++)
        {
            int idx = _notes.FindIndex(n => n.Type == type);
            if (idx >= 0) _notes.RemoveAt(idx);
        }
    }

    private string SpendResource(int cost, bool allowForceOfWill = true)
    {
        if (cost <= 0) return "0M";
        if (UseHpForMana && allowForceOfWill)
        {
            CurrentHp = Math.Max(0, CurrentHp - cost);
            return $"{cost} HP (Force of Will)";
        }
        CurrentMana -= cost;
        if (CurrentMana <= 0) AddLog(LogCategory.Warning, ManaOverflowStatus);
        return $"{cost} Mana";
    }

    // === BUFF FLAUTA & ZONE CONTROLS ===

    public bool CastBuffFlauta(NoteType noteType, bool requireNoteAndMana = true)
    {
        string paid = "Visual +1";
        if (requireNoteAndMana)
        {
            int b = noteType == NoteType.Bass ? 1 : 0;
            int t = noteType == NoteType.Tempo ? 1 : 0;
            int tr = noteType == NoteType.Treble ? 1 : 0;
            if (!ConsumeNotes(b, t, tr))
            {
                AddLog(LogCategory.Warning, $"Need 1 {noteType} Note banked to Cast Buff Flauta ({noteType}) — or click '+' to add visually.");
                return false;
            }
            paid = $"1 {noteType} + {SpendResource(MaeveSpellCatalog.BuffFlautaManaCost)}";
            BonusActionUsed = true;
            DodgeOnlyThisRound = true;
        }

        ActiveBuffKind kind = noteType switch
        {
            NoteType.Treble => ActiveBuffKind.FlautaTreble,
            NoteType.Tempo => ActiveBuffKind.FlautaTempo,
            _ => ActiveBuffKind.FlautaBass
        };

        int nextStackNum = _buffs.Where(b => b.Kind == kind).Select(b => b.StackNumber).DefaultIfEmpty(0).Max() + 1;
        string name = $"Buff Flauta · {noteType} #{nextStackNum}";
        string summary = noteType switch
        {
            NoteType.Treble => "+4d6 Thunder damage per dart",
            NoteType.Tempo => "+2 Extra Attacks (50% base dice)",
            _ => "Applies Stunned (Lvl 5 Status Effect)"
        };

        _buffs.Add(new ActiveBuff
        {
            Kind = kind,
            Name = name,
            Category = "Flauta",
            EffectSummary = summary,
            RemainingRounds = MaeveSpellCatalog.BuffFlautaDurationRounds,
            JustCastThisTurn = true,
            StackNumber = nextStackNum
        });

        AddLog(LogCategory.Spell, $"Added {name} ({paid}, 4 turns). Attacks/turn: {FullAttacksPerAction} Full + {HalfExtraAttacksPerAction} (50% Extra).");
        return true;
    }

    public bool RemoveFlautaStack(NoteType noteType)
    {
        ActiveBuffKind kind = noteType switch
        {
            NoteType.Treble => ActiveBuffKind.FlautaTreble,
            NoteType.Tempo => ActiveBuffKind.FlautaTempo,
            _ => ActiveBuffKind.FlautaBass
        };
        int idx = _buffs.FindLastIndex(b => b.Kind == kind);
        if (idx < 0) return false;
        var removed = _buffs[idx];
        _buffs.RemoveAt(idx);
        AddLog(LogCategory.Info, $"Removed {removed.Name}.");
        return true;
    }

    public void AdjustManualFullExtraAttacks(int delta)
    {
        ManualFullExtraAttacks = Math.Clamp(ManualFullExtraAttacks + delta, 0, 15);
    }

    public void AdjustManualHalfExtraAttacks(int delta)
    {
        ManualHalfExtraAttacks = Math.Clamp(ManualHalfExtraAttacks + delta, 0, 20);
    }

    public bool CastResonantQuagmire(bool spendCost = true)
    {
        string paid = spendCost ? SpendResource(QuagmireCastCost) : "Visual Toggle";
        QuagmireActive = true;
        QuagmireRoundsActive = 1;
        QuagmireMaintainedThisTurn = true;
        if (spendCost)
        {
            ActionUsed = true;
            DodgeOnlyThisRound = true;
        }

        _buffs.RemoveAll(b => b.Kind == ActiveBuffKind.Quagmire);
        _buffs.Add(new ActiveBuff
        {
            Kind = ActiveBuffKind.Quagmire,
            Name = "Resonant Quagmire",
            Category = "Zone",
            EffectSummary = $"25-ft zone · CON DC {SpellSaveDc} Slow · +10 ft · +1 Dodge · +2d6⚡ · 50% Siphon",
            RemainingRounds = MaeveSpellCatalog.QuagmireBaseDurationRounds,
            JustCastThisTurn = true
        });

        AddLog(LogCategory.Spell, $"Resonant Quagmire ON ({paid})! Dodge +{EffectiveDodgeBonus}, Speed {EffectiveSpeed} ft.");
        return true;
    }

    public bool MaintainResonantQuagmire()
    {
        if (!QuagmireActive)
        {
            AddLog(LogCategory.Warning, "Resonant Quagmire is OFF — activate it first.");
            return false;
        }
        string paid = SpendResource(QuagmireMaintenanceCost);
        QuagmireMaintainedThisTurn = true;
        DodgeOnlyThisRound = true;
        var q = _buffs.FirstOrDefault(b => b.Kind == ActiveBuffKind.Quagmire);
        if (q != null && q.RemainingRounds < 2) q.RemainingRounds = 2;
        AddLog(LogCategory.Spell, $"Maintained Resonant Quagmire ({paid}) — Round {QuagmireRoundsActive}.");
        return true;
    }

    public void DropResonantQuagmire()
    {
        if (!QuagmireActive) return;
        QuagmireActive = false;
        QuagmireRoundsActive = 0;
        QuagmireMaintainedThisTurn = false;
        _buffs.RemoveAll(b => b.Kind == ActiveBuffKind.Quagmire);
        AddLog(LogCategory.Info, "Resonant Quagmire OFF.");
    }

    public void ToggleQuickBuff(ActiveBuffKind kind)
    {
        var existing = _buffs.FirstOrDefault(b => b.Kind == kind);
        if (existing != null)
        {
            _buffs.Remove(existing);
            AddLog(LogCategory.Info, $"Deactivated {existing.Name}.");
            return;
        }

        ActiveBuff buff = kind switch
        {
            ActiveBuffKind.SharpNote => new ActiveBuff { Kind = kind, Name = "Sharp Note", Category = "Symphony", EffectSummary = "Next attack: +1d6⚡ & no Counterattack", RemainingRounds = 1 },
            ActiveBuffKind.FlashStep => new ActiveBuff { Kind = kind, Name = "Flash Step", Category = "Symphony", EffectSummary = "Next attack: +2 to hit", RemainingRounds = 1 },
            ActiveBuffKind.QuickStep => new ActiveBuff { Kind = kind, Name = "Quick Step", Category = "Symphony", EffectSummary = "+10 ft movement & +1 Dodge (1 rd)", RemainingRounds = 1 },
            ActiveBuffKind.Accelerando => new ActiveBuff { Kind = kind, Name = "Accelerando", Category = "Symphony", EffectSummary = "+2 Extra Attacks (40–50%) & +15 ft speed", RemainingRounds = 1 },
            ActiveBuffKind.TheFortress => new ActiveBuff { Kind = kind, Name = "The Fortress", Category = "Symphony", EffectSummary = "+30% universal DR (max 75%) · Immune Prone/push", RemainingRounds = 2 },
            _ => new ActiveBuff { Kind = kind, Name = kind.ToString(), Category = "Symphony", EffectSummary = "Active effect", RemainingRounds = 1 }
        };

        _buffs.Add(buff);
        AddLog(LogCategory.Spell, $"Activated {buff.Name}: {buff.EffectSummary}.");
    }

    public bool ReloadSpyFlute(bool spendManaAndBonus = true)
    {
        if (spendManaAndBonus && BonusActionUsed)
        {
            AddLog(LogCategory.Warning, "Cannot Reload Spy Flute — Bonus Action is already spent this turn! (Advance turn or click the Bonus pill to override.)");
            return false;
        }

        string paid = spendManaAndBonus ? SpendResource(SpyFluteReloadMana) : "Free";
        SpyFluteAmmo = SpyFluteMaxAmmo;
        if (spendManaAndBonus) BonusActionUsed = true;
        AddLog(LogCategory.Info, $"Reloaded Spy Flute (Bonus Action · {paid}) → {SpyFluteAmmo}/{SpyFluteMaxAmmo} darts.");
        return true;
    }

    // === ATTACK & SPELL ROLLING (REAL AMMO COUNTING, 50% TAGS, 3-TURN GRAND SOLO COLORS!) ===

    public List<AttackRollSquare>? RollCustomAbility(
        CustomAbility ability,
        int? overrideFullCount = null,
        int? overrideHalfCount = null,
        bool appendToBoard = false)
    {
        int fullCount;
        int halfCount;

        if (overrideFullCount.HasValue || overrideHalfCount.HasValue)
        {
            fullCount = Math.Clamp(overrideFullCount ?? 0, 0, 20);
            halfCount = Math.Clamp(overrideHalfCount ?? 0, 0, 25);
            if (fullCount + halfCount == 0) fullCount = 1;
        }
        else if (ability.ScalesWithFlautaBuffs)
        {
            fullCount = FullAttacksPerAction;
            halfCount = HalfExtraAttacksPerAction;
        }
        else
        {
            fullCount = 1;
            halfCount = 0;
        }

        int requestedTotal = fullCount + halfCount;

        // Real Spy Flute ammo counting! Never silently bypasses ammo!
        if (ability.UsesSpyFluteAmmo)
        {
            if (SpyFluteAmmo <= 0)
            {
                AddLog(LogCategory.Warning, $"Spy Flute is EMPTY (0/{SpyFluteMaxAmmo})! Spend your Bonus Action + 1 Mana to Reload first.");
                return null;
            }
            if (requestedTotal > SpyFluteAmmo)
            {
                AddLog(LogCategory.Warning, $"Only {SpyFluteAmmo} dart(s) loaded in Spy Flute (needed {requestedTotal}) — firing {SpyFluteAmmo} dart(s). Reload with Bonus Action!");
                int keepFull = Math.Min(fullCount, SpyFluteAmmo);
                int keepHalf = Math.Max(0, SpyFluteAmmo - keepFull);
                fullCount = keepFull;
                halfCount = keepHalf;
                requestedTotal = fullCount + halfCount;
            }
        }

        if (ability.ManaCost > 0)
        {
            string paid = SpendResource(ability.ManaCost);
            AddLog(LogCategory.Spell, $"Cast {ability.Name} ({paid}).");
        }

        var baseExpr = DiceExpressionParser.Parse(ability.DamageFormula);
        var halfBaseExpr = ability.ExtraAttacksHalfBaseDice
            ? DiceExpressionParser.ScaleDiceCount(baseExpr, 0.5)
            : baseExpr;

        bool hasAdv = IsGrandSoloActive || ForceAttackAdvantage;
        int critMin = IsGrandSoloActive
            ? Math.Min(18, ability.CritMinRoll)
            : Math.Clamp(ability.CritMinRoll, 2, 20);

        int trebleDice = ability.ScalesWithFlautaBuffs ? ActiveTrebleStacks * 4 : 0;
        int flashBonus = HasFlashStep ? 2 : 0;
        bool baseIsThunder = ability.DamageType.Contains("Thunder", StringComparison.OrdinalIgnoreCase);

        // During Grand Solo, always APPEND across Turns 1, 2, and 3 so Maeve sees all 3 color-coded turns together!
        bool shouldAppend = appendToBoard || IsGrandSoloActive;
        if (!shouldAppend)
        {
            _rollSquares.Clear();
        }

        int existingOnTurn = IsGrandSoloActive
            ? _rollSquares.Count(s => s.IsBankedGrandSolo && s.GrandSoloTurnNumber == GrandSoloTurnNumber)
            : _rollSquares.Count;

        var createdSquares = new List<AttackRollSquare>(requestedTotal);

        for (int i = 0; i < requestedTotal; i++)
        {
            bool isHalfExtra = i >= fullCount;
            int sharpDice = (i == 0 && ability.ScalesWithFlautaBuffs && HasSharpNote) ? 1 : 0;
            bool hasThunder = baseIsThunder || (trebleDice + sharpDice) > 0;
            int quagmireDice = (ability.ScalesWithFlautaBuffs && QuagmireActive && TargetInsideQuagmire && hasThunder) ? 2 : 0;

            var chosenExpr = isHalfExtra ? halfBaseExpr : baseExpr;

            string rollCaption;
            string rollDisplayValue;
            bool isCrit = false;
            bool isCritFail = false;
            string d20Detail;

            if (ability.RollMode == RollMode.AttackRoll)
            {
                int bonus = ability.ScalesWithFlautaBuffs ? AttackModifier : ability.AttackBonus;
                if (i == 0) bonus += flashBonus;

                var (r1, r2, chosen) = _dice.RollD20(advantage: hasAdv);
                isCrit = chosen >= critMin;
                isCritFail = chosen == 1;
                int totalHit = chosen + bonus;

                rollCaption = "ATTACK";
                rollDisplayValue = totalHit.ToString();
                d20Detail = hasAdv && r2.HasValue
                    ? $"Adv [{r1},{r2.Value}]+{bonus}"
                    : $"d20 [{r1}]+{bonus}";
            }
            else if (ability.RollMode == RollMode.SavingThrow)
            {
                rollCaption = $"SAVE {ability.SaveAbility}";
                rollDisplayValue = $"DC {ability.SaveDc}";
                d20Detail = $"Target {ability.SaveAbility} Save DC {ability.SaveDc}";
            }
            else
            {
                rollCaption = "AUTO";
                rollDisplayValue = "HIT";
                d20Detail = "Automatic Hit";
            }

            int thunderBonusDice = trebleDice + quagmireDice + sharpDice;
            int totalDmg = 0;
            int totalThunder = 0;
            int totalDice = chosenExpr.TotalDiceCount + thunderBonusDice;
            IReadOnlyList<DamagePart> parts;
            string dmgDetail;

            if (isCritFail)
            {
                parts = Array.Empty<DamagePart>();
                dmgDetail = "Critical Miss (0 dmg)";
            }
            else
            {
                var rawParts = RollTypedExpression(chosenExpr, ability.DamageType, isCrit, ability.CritRule, out string baseBreakdown);

                if (thunderBonusDice > 0)
                {
                    var thunderExpr = new ParsedDiceExpression([(thunderBonusDice, 6)], 0, $"{thunderBonusDice}d6");
                    var thunderRoll = DiceExpressionParser.Roll(_dice, thunderExpr, isCrit, ability.CritRule);
                    rawParts.Add(new DamagePart("Thunder", thunderRoll.Total, $"{thunderBonusDice}d6"));
                }

                parts = AggregateDamageParts(rawParts);
                totalDmg = parts.Sum(p => p.Amount);
                totalThunder = parts
                    .Where(p => p.NormalizedType.Equals("Thunder", StringComparison.OrdinalIgnoreCase))
                    .Sum(p => p.Amount);

                dmgDetail = thunderBonusDice > 0
                    ? $"{d20Detail} · {baseBreakdown} + {thunderBonusDice}d6⚡"
                    : $"{d20Detail} · {baseBreakdown}";
            }

            int shotNum = existingOnTurn + i + 1;
            string title = IsGrandSoloActive
                ? $"{ability.Name} #{shotNum}"
                : (requestedTotal > 1 ? $"{ability.Name} #{i + 1}" : ability.Name);

            createdSquares.Add(new AttackRollSquare
            {
                Index = shotNum,
                Title = title,
                SubtitleTag = totalDice > 0 ? $"{totalDice}d6" : ability.DamageType,
                RollCaption = rollCaption,
                RollDisplayValue = rollDisplayValue,
                DamageValue = totalDmg,
                ThunderDamage = totalThunder,
                TotalDiceRolled = totalDice,
                IsCriticalHit = isCrit,
                IsCriticalFail = isCritFail,
                IsBankedGrandSolo = IsGrandSoloActive,
                GrandSoloTurnNumber = IsGrandSoloActive ? GrandSoloTurnNumber : 0,
                IsHalfDamageExtra = isHalfExtra,
                ShowPowerPill = ability.ScalesWithFlautaBuffs || requestedTotal > 1,
                DamageBreakdown = parts,
                DetailLine = dmgDetail
            });
        }

        // Consume one-shot buffs
        if (ability.ScalesWithFlautaBuffs)
        {
            if (HasSharpNote) _buffs.RemoveAll(b => b.Kind == ActiveBuffKind.SharpNote);
            if (HasFlashStep) _buffs.RemoveAll(b => b.Kind == ActiveBuffKind.FlashStep);
        }

        if (ability.UsesSpyFluteAmmo)
        {
            SpyFluteAmmo = Math.Max(0, SpyFluteAmmo - requestedTotal);
        }

        if (ability.ActionType.Equals("Bonus Action", StringComparison.OrdinalIgnoreCase))
            BonusActionUsed = true;
        else if (ability.ActionType.Equals("Reaction", StringComparison.OrdinalIgnoreCase))
            ReactionUsed = true;
        else if (!ability.ActionType.Equals("Free", StringComparison.OrdinalIgnoreCase))
            ActionUsed = true;

        _rollSquares.AddRange(createdSquares);
        LastRollBatch = new RollBatchSummary
        {
            SourceName = IsGrandSoloActive ? $"Grand Solo (T1–T{GrandSoloTurnNumber})" : ability.Name,
            TargetInsideQuagmire = QuagmireActive && TargetInsideQuagmire
        };

        int addedDmg = createdSquares.Sum(s => s.DamageValue);
        int addedCrits = createdSquares.Count(s => s.IsCriticalHit);
        int addedDice = createdSquares.Sum(s => s.TotalDiceRolled);
        var addedByType = AggregateDamageParts(createdSquares.SelectMany(s => s.DamageBreakdown));
        string typeSummary = addedByType.Count > 0
            ? $" [{string.Join(" · ", addedByType.Select(p => p.SummaryPillLabel))}]"
            : string.Empty;

        if (addedDmg > 0) DealtDamageThisTurn = true;
        if (!IsGrandSoloActive) TotalDamageDealtInCombat += addedDmg;

        string critTag = addedCrits > 0 ? $" · {addedCrits} CRIT!" : "";
        string bankTag = IsGrandSoloActive ? $" [SOLO T{GrandSoloTurnNumber} BANKED → {GrandSoloBankedDamage} total]" : "";
        string ammoTag = ability.UsesSpyFluteAmmo ? $" · Ammo: {SpyFluteAmmo}/{SpyFluteMaxAmmo}" : "";

        AddLog(
            addedCrits > 0 ? LogCategory.Crit : LogCategory.Attack,
            $"Rolled {ability.Name}: {fullCount} Full + {halfCount} (50%) = {requestedTotal} atk ({addedDice} dice) → {addedDmg} DMG{typeSummary}{critTag}{bankTag}{ammoTag}.");

        return createdSquares;
    }

    /// <summary>
    /// Removes a missed (or unwanted) attack square and dynamically subtracts its damage
    /// from Board Totals, Harmonic Siphon, Combat Total, and Grand Solo Banked Damage!
    /// </summary>
    public bool RemoveRollSquareById(Guid id)
    {
        int idx = _rollSquares.FindIndex(s => s.Id == id);
        if (idx < 0) return false;
        var removed = _rollSquares[idx];
        _rollSquares.RemoveAt(idx);

        if (!removed.IsBankedGrandSolo && removed.DamageValue > 0)
        {
            TotalDamageDealtInCombat = Math.Max(0, TotalDamageDealtInCombat - removed.DamageValue);
        }

        AddLog(LogCategory.Info,
            $"Removed missed roll '{removed.Title}' (−{removed.DamageValue} DMG). Board Total is now {BoardTotalDamage} DMG" +
            (IsGrandSoloActive ? $" (Banked: {GrandSoloBankedDamage})." : "."));
        return true;
    }

    public void ClearRollSquares()
    {
        _rollSquares.Clear();
        LastRollBatch = null;
    }

    // === BATTLE SYMPHONY SPELLS (ALL 25, INCLUDING GRAND SOLO!) ===

    public bool CastSymphonySpell(SymphonySpell spell)
    {
        if (!ConsumeNotes(spell.BassCost, spell.TempoCost, spell.TrebleCost))
        {
            AddLog(LogCategory.Warning, $"Need {spell.NoteCostSummary} to cast {spell.Name}.");
            return false;
        }

        bool isSelfHeal = spell.Mechanic == SymphonySpellMechanic.Rewind;
        if (isSelfHeal && UseHpForMana)
        {
            AddLog(LogCategory.Warning, "Force of Will rule: HP-as-Mana cannot fuel self-healing (Rewind) — spent Mana instead.");
        }

        string paid = SpendResource(spell.ManaCost, allowForceOfWill: !isSelfHeal);

        if (spell.ActionType.Equals("Main Action", StringComparison.OrdinalIgnoreCase))
            ActionUsed = true;
        else
            BonusActionUsed = true;

        string rollText = string.Empty;
        int dur = Math.Max(1, spell.BuffDurationRounds);

        switch (spell.Mechanic)
        {
            case SymphonySpellMechanic.GrandSolo:
                StartGrandSolo($"{spell.NoteCostSummary} · {paid}");
                return true;

            case SymphonySpellMechanic.Discord:
                int d20 = _dice.RollDie(20);
                int discordDmg = d20 == 1
                    ? _dice.RollDice(2, 6).Total
                    : (d20 is >= 16 and <= 19 ? _dice.RollDice(4, 6).Total : 0);
                rollText = $" → {BattleSymphonyCatalog.DescribeDiscordRoll(d20, discordDmg)}";
                IReadOnlyList<DamagePart> discordParts = discordDmg > 0
                    ? [new DamagePart("Thunder", discordDmg, d20 == 1 ? "2d6" : "4d6")]
                    : Array.Empty<DamagePart>();
                PushSpellSquare(spell.Name, "1d20", "SURGE", d20.ToString(), discordDmg, discordDmg, d20 == 1 ? 2 : (discordDmg > 0 ? 4 : 0), d20 == 20, d20 == 1, rollText.TrimStart(' ', '→', ' '), discordParts);
                break;

            case SymphonySpellMechanic.Rewind:
            {
                var expr = DiceExpressionParser.Parse(string.IsNullOrWhiteSpace(spell.RollFormula) ? "5d6" : spell.RollFormula);
                var healRoll = DiceExpressionParser.Roll(_dice, expr, false, CriticalRule.FractureMaxDice);
                int beforeHp = CurrentHp;
                CurrentHp = Math.Min(MaxHp, CurrentHp + healRoll.Total);
                rollText = $" → Healed {healRoll.Total} ({healRoll.Breakdown}) (+{CurrentHp - beforeHp} HP → {CurrentHp}/{MaxHp})!";
                PushSpellSquare($"{spell.Name} (Heal)", expr.NormalizedFormula, "HEAL", $"+{healRoll.Total}", 0, 0, healRoll.DiceCount, false, false, healRoll.Breakdown);
                break;
            }

            case SymphonySpellMechanic.QuickStep:
                AddOrRefreshBuff(ActiveBuffKind.QuickStep, spell.Name, "Symphony", spell.Effect, dur);
                break;
            case SymphonySpellMechanic.SharpNote:
                AddOrRefreshBuff(ActiveBuffKind.SharpNote, spell.Name, "Symphony", spell.Effect, dur);
                break;
            case SymphonySpellMechanic.ResonanceShield:
                AddOrRefreshBuff(ActiveBuffKind.ResonanceShield, spell.Name, "Symphony", spell.Effect, dur);
                break;
            case SymphonySpellMechanic.FlashStep:
                AddOrRefreshBuff(ActiveBuffKind.FlashStep, spell.Name, "Symphony", spell.Effect, dur);
                break;
            case SymphonySpellMechanic.SolidSound:
                AddOrRefreshBuff(ActiveBuffKind.SolidSound, spell.Name, "Symphony", spell.Effect, dur);
                break;
            case SymphonySpellMechanic.Accelerando:
                AddOrRefreshBuff(ActiveBuffKind.Accelerando, spell.Name, "Symphony", spell.Effect, dur);
                break;
            case SymphonySpellMechanic.GravityWell:
                AddOrRefreshBuff(ActiveBuffKind.GravityWell, spell.Name, "Symphony", spell.Effect, dur);
                break;
            case SymphonySpellMechanic.Implosion:
            {
                var expr = DiceExpressionParser.Parse(string.IsNullOrWhiteSpace(spell.RollFormula) ? "3d6" : spell.RollFormula);
                var parts = AggregateDamageParts(RollTypedExpression(expr, spell.RollDamageType, false, CriticalRule.FractureMaxDice, out string bd));
                int dmg = parts.Sum(p => p.Amount);
                int th = parts.Where(p => p.NormalizedType.Equals("Thunder", StringComparison.OrdinalIgnoreCase)).Sum(p => p.Amount);
                if (!IsGrandSoloActive) TotalDamageDealtInCombat += dmg;
                DealtDamageThisTurn = true;
                rollText = $" → {dmg} [{string.Join(" · ", parts.Select(p => p.SummaryPillLabel))}] ({dur} rds).";
                AddOrRefreshBuff(ActiveBuffKind.Implosion, $"{spell.Name} Mark", "Symphony", spell.Effect, dur);
                PushSpellSquare(spell.Name, expr.NormalizedFormula, "SPELL", "HIT", dmg, th, expr.TotalDiceCount, false, false, bd, parts);
                break;
            }
            case SymphonySpellMechanic.TheFortress:
                AddOrRefreshBuff(ActiveBuffKind.TheFortress, spell.Name, "Symphony", spell.Effect, dur);
                break;
            case SymphonySpellMechanic.BorrowedTime:
                AddOrRefreshBuff(ActiveBuffKind.BorrowedTime, spell.Name, "Symphony", spell.Effect, dur);
                break;
            case SymphonySpellMechanic.Singularity:
            {
                var expr = DiceExpressionParser.Parse(string.IsNullOrWhiteSpace(spell.RollFormula) ? "10d10" : spell.RollFormula);
                var parts = AggregateDamageParts(RollTypedExpression(expr, spell.RollDamageType, false, CriticalRule.FractureMaxDice, out string bd));
                int dmg = parts.Sum(p => p.Amount);
                int th = parts.Where(p => p.NormalizedType.Equals("Thunder", StringComparison.OrdinalIgnoreCase)).Sum(p => p.Amount);
                AddOrRefreshBuff(ActiveBuffKind.Singularity, spell.Name, "Symphony", spell.Effect, dur);
                rollText = $" → {dmg} [{string.Join(" · ", parts.Select(p => p.SummaryPillLabel))}].";
                PushSpellSquare(spell.Name, expr.NormalizedFormula, "STR SAVE", "DC 18", dmg, th, expr.TotalDiceCount, false, false, bd, parts);
                break;
            }
            case SymphonySpellMechanic.WorldsEndChord:
            {
                var expr = DiceExpressionParser.Parse(string.IsNullOrWhiteSpace(spell.RollFormula) ? "6d10+6d10" : spell.RollFormula);
                string dmgSpec = string.IsNullOrWhiteSpace(spell.RollDamageType) ? "Thunder + Force" : spell.RollDamageType;
                var parts = AggregateDamageParts(RollTypedExpression(expr, dmgSpec, false, CriticalRule.FractureMaxDice, out string bd));
                int total = parts.Sum(p => p.Amount);
                int th = parts.Where(p => p.NormalizedType.Equals("Thunder", StringComparison.OrdinalIgnoreCase)).Sum(p => p.Amount);
                if (!IsGrandSoloActive) TotalDamageDealtInCombat += total;
                DealtDamageThisTurn = true;
                rollText = $" → {total} [{string.Join(" · ", parts.Select(p => p.SummaryPillLabel))}] + Dismemberment!";
                PushSpellSquare(spell.Name, expr.NormalizedFormula, "LINE", "AUTO", total, th, expr.TotalDiceCount, false, false, bd, parts);
                break;
            }

            default:
                if (!string.IsNullOrWhiteSpace(spell.RollFormula))
                {
                    var expr = DiceExpressionParser.Parse(spell.RollFormula);
                    bool isHeal = spell.RollDamageType.Contains("Heal", StringComparison.OrdinalIgnoreCase);
                    if (isHeal)
                    {
                        var r = DiceExpressionParser.Roll(_dice, expr, false, CriticalRule.FractureMaxDice);
                        CurrentHp = Math.Min(MaxHp, CurrentHp + r.Total);
                        rollText = $" → Healed {r.Total} ({r.Breakdown}).";
                        PushSpellSquare(spell.Name, expr.NormalizedFormula, "HEAL", $"+{r.Total}", 0, 0, r.DiceCount, false, false, r.Breakdown);
                    }
                    else
                    {
                        var parts = AggregateDamageParts(RollTypedExpression(expr, spell.RollDamageType, false, CriticalRule.FractureMaxDice, out string bd));
                        int dmg = parts.Sum(p => p.Amount);
                        int th = parts.Where(p => p.NormalizedType.Equals("Thunder", StringComparison.OrdinalIgnoreCase)).Sum(p => p.Amount);
                        if (!IsGrandSoloActive) TotalDamageDealtInCombat += dmg;
                        DealtDamageThisTurn = true;
                        rollText = $" → {dmg} [{string.Join(" · ", parts.Select(p => p.SummaryPillLabel))}].";
                        PushSpellSquare(spell.Name, expr.NormalizedFormula, "SPELL", "CAST", dmg, th, expr.TotalDiceCount, false, false, bd, parts);
                    }
                }
                break;
        }

        AddLog(
            spell.Mechanic == SymphonySpellMechanic.Rewind ? LogCategory.Heal : LogCategory.Spell,
            $"[{spell.TierTitle}] Cast {spell.Name} ({spell.NoteCostSummary} · {paid}){rollText}");
        return true;
    }

    private List<DamagePart> RollTypedExpression(
        ParsedDiceExpression expr,
        string damageTypeSpec,
        bool isCrit,
        CriticalRule critRule,
        out string breakdown)
    {
        var splitTypes = (damageTypeSpec ?? "Damage")
            .Split(['+', '/', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (splitTypes.Length == 0) splitTypes = ["Damage"];

        // Multi-type expression like "6d10+6d10" with "Thunder + Force": roll each term into its own DamagePart!
        if (splitTypes.Length > 1 && expr.Terms.Count >= splitTypes.Length)
        {
            var result = new List<DamagePart>();
            var detailPieces = new List<string>();

            for (int idx = 0; idx < expr.Terms.Count; idx++)
            {
                var term = expr.Terms[idx];
                string typeName = idx < splitTypes.Length ? splitTypes[idx] : splitTypes[^1];
                int flat = idx == expr.Terms.Count - 1 ? expr.FlatBonus : 0;
                var subExpr = new ParsedDiceExpression([term], flat, $"{term.Count}d{term.Sides}{(flat > 0 ? $"+{flat}" : flat < 0 ? flat.ToString() : "")}");
                var rolled = DiceExpressionParser.Roll(_dice, subExpr, isCrit, critRule);
                result.Add(new DamagePart(typeName, rolled.Total, subExpr.NormalizedFormula));
                detailPieces.Add($"{subExpr.NormalizedFormula} {typeName}:{rolled.Total}");
            }

            breakdown = string.Join(" + ", detailPieces);
            return result;
        }

        var singleRoll = DiceExpressionParser.Roll(_dice, expr, isCrit, critRule);
        breakdown = singleRoll.Breakdown;
        return [new DamagePart(splitTypes[0], singleRoll.Total, expr.NormalizedFormula)];
    }

    private static List<DamagePart> AggregateDamageParts(IEnumerable<DamagePart> parts)
    {
        var grouped = new Dictionary<string, (string DisplayName, int Total, List<string> Dice)>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in parts)
        {
            if (p.Amount <= 0) continue;
            string key = p.NormalizedType;
            if (!grouped.TryGetValue(key, out var entry))
            {
                entry = (key, 0, []);
            }
            entry.Total += p.Amount;
            if (!string.IsNullOrWhiteSpace(p.DiceLabel) && !entry.Dice.Contains(p.DiceLabel))
                entry.Dice.Add(p.DiceLabel);
            grouped[key] = entry;
        }

        return grouped.Values
            .Select(v => new DamagePart(v.DisplayName, v.Total, string.Join("+", v.Dice)))
            .ToList();
    }

    private void PushSpellSquare(string title, string sub, string caption, string rollVal, int dmg, int thunder, int diceCount, bool crit, bool fail, string detail, IReadOnlyList<DamagePart>? damageParts = null)
    {
        var sq = new AttackRollSquare
        {
            Index = _rollSquares.Count + 1,
            Title = title,
            SubtitleTag = sub,
            RollCaption = caption,
            RollDisplayValue = rollVal,
            DamageValue = dmg,
            ThunderDamage = thunder,
            TotalDiceRolled = diceCount,
            IsCriticalHit = crit,
            IsCriticalFail = fail,
            IsBankedGrandSolo = IsGrandSoloActive && dmg > 0,
            GrandSoloTurnNumber = IsGrandSoloActive ? GrandSoloTurnNumber : 0,
            ShowPowerPill = false,
            DamageBreakdown = damageParts ?? Array.Empty<DamagePart>(),
            DetailLine = detail
        };

        if (IsGrandSoloActive) _rollSquares.Add(sq);
        else _rollSquares.Insert(0, sq);

        LastRollBatch = new RollBatchSummary
        {
            SourceName = IsGrandSoloActive ? $"Grand Solo (T1–T{GrandSoloTurnNumber})" : title,
            TargetInsideQuagmire = QuagmireActive && TargetInsideQuagmire
        };
    }

    private void AddOrRefreshBuff(ActiveBuffKind kind, string name, string category, string summary, int rounds)
    {
        _buffs.RemoveAll(b => b.Kind == kind);
        _buffs.Add(new ActiveBuff
        {
            Kind = kind,
            Name = name,
            Category = category,
            EffectSummary = summary,
            RemainingRounds = rounds,
            JustCastThisTurn = true
        });
    }

    // === GRAND SOLO 3-TURN MANAGEMENT ===

    private void StartGrandSolo(string paidLabel)
    {
        IsGrandSoloActive = true;
        GrandSoloTurnNumber = 1;
        _rollSquares.Clear();
        ActionUsed = false;
        BonusActionUsed = false;
        HarmonicSiphonUsedThisTurn = false;

        AddOrRefreshBuff(ActiveBuffKind.GrandSolo, "GRAND SOLO · TIME FROZEN", "Symphony",
            "3 Separate Frozen Turns · Enemies Paralyzed · Advantage + Crit 18–20 (Max Dice)", 3);

        LastTurnTransitionBanner = "★ GRAND SOLO TURN 1 / 3 — Time Frozen! Reload (Bonus Action) & Attack freely (Cyan T1 squares).";
        AddLog(LogCategory.GrandSolo, $"★ GRAND SOLO CAST ({paidLabel})! Frozen Turn 1/3 begins — Reload uses Bonus Action & ammo is tracked normally.");
    }

    public int DetonateGrandSolo()
    {
        int detonated = GrandSoloBankedDamage;
        int darts = GrandSoloBankedDarts;
        int dice = GrandSoloBankedDice;
        int crits = GrandSoloBankedCrits;
        var bankedByType = GrandSoloBankedDamageByType;
        string bankedTypeSummary = bankedByType.Count > 0
            ? $" [{string.Join(" · ", bankedByType.Select(p => p.SummaryPillLabel))}]"
            : string.Empty;

        LastDetonatedDamage = detonated;
        TotalDamageDealtInCombat += detonated;

        IsGrandSoloActive = false;
        GrandSoloTurnNumber = 0;
        _buffs.RemoveAll(b => b.Kind == ActiveBuffKind.GrandSolo);

        // Keep squares on board for inspection, or clear banked flag so they don't re-detonate
        for (int i = 0; i < _rollSquares.Count; i++)
        {
            var s = _rollSquares[i];
            if (s.IsBankedGrandSolo)
            {
                _rollSquares[i] = new AttackRollSquare
                {
                    Index = s.Index,
                    Title = s.Title,
                    SubtitleTag = s.SubtitleTag,
                    RollCaption = s.RollCaption,
                    RollDisplayValue = s.RollDisplayValue,
                    DamageValue = s.DamageValue,
                    ThunderDamage = s.ThunderDamage,
                    TotalDiceRolled = s.TotalDiceRolled,
                    IsCriticalHit = s.IsCriticalHit,
                    IsCriticalFail = s.IsCriticalFail,
                    IsBankedGrandSolo = false,
                    GrandSoloTurnNumber = s.GrandSoloTurnNumber,
                    IsHalfDamageExtra = s.IsHalfDamageExtra,
                    ShowPowerPill = s.ShowPowerPill,
                    DamageBreakdown = s.DamageBreakdown,
                    DetailLine = s.DetailLine
                };
            }
        }

        LastTurnTransitionBanner = $"★ TIME RESUMED — Detonated {detonated} DMG{bankedTypeSummary} ({darts} hits, {dice} dice, {crits} crits)!";
        AddLog(LogCategory.GrandSolo, $"★ TIME RESUMES — GRAND SOLO DETONATION! {darts} hit(s) ({dice} dice, {crits} crits) dealt {detonated} TOTAL DAMAGE{bankedTypeSummary}!");
        return detonated;
    }

    // === HARMONIC SIPHON ===

    public int ApplyHarmonicSiphon(int? manualHealAmount = null)
    {
        if (!QuagmireActive)
        {
            AddLog(LogCategory.Warning, "Harmonic Siphon requires Resonant Quagmire to be active.");
            return 0;
        }

        if (HarmonicSiphonUsedThisTurn)
        {
            AddLog(LogCategory.Warning, "Harmonic Siphon already used this turn (1/turn).");
            return 0;
        }

        int healAmount = manualHealAmount ?? BoardHarmonicSiphonHeal;
        if (healAmount <= 0)
        {
            int thunderDice = ExtraThunderDicePerDart;
            healAmount = thunderDice > 0 ? (int)Math.Floor(thunderDice * 3.5 / 2.0) : 0;
        }

        if (healAmount <= 0)
        {
            AddLog(LogCategory.Warning, "Deal Thunder damage inside Resonant Quagmire first.");
            return 0;
        }

        int before = CurrentHp;
        CurrentHp = Math.Min(MaxHp, CurrentHp + healAmount);
        int gained = CurrentHp - before;
        HarmonicSiphonUsedThisTurn = true;
        TotalSiphonHealedInCombat += gained;

        AddLog(LogCategory.Heal, $"Harmonic Siphon healed +{healAmount} HP (net +{gained} → {CurrentHp}/{MaxHp}).");
        return gained;
    }

    // === BUFF MANAGEMENT & TURN PROGRESSION WITH CLEAR PER-STACK FLUTE REPORT ===

    public bool RemoveBuffById(Guid id)
    {
        var buff = _buffs.FirstOrDefault(b => b.Id == id);
        if (buff == null) return false;
        _buffs.Remove(buff);
        if (buff.Kind == ActiveBuffKind.Quagmire) { QuagmireActive = false; QuagmireRoundsActive = 0; }
        else if (buff.Kind == ActiveBuffKind.GrandSolo) { IsGrandSoloActive = false; GrandSoloTurnNumber = 0; }
        AddLog(LogCategory.Info, $"Removed {buff.Name}.");
        return true;
    }

    public void EndTurnAndAdvance()
    {
        if (IsGrandSoloActive)
        {
            if (GrandSoloTurnNumber < 3)
            {
                GrandSoloTurnNumber++;
                ActionUsed = false;
                BonusActionUsed = false;
                HarmonicSiphonUsedThisTurn = false;
                DealtDamageThisTurn = false;

                var gs = _buffs.FirstOrDefault(b => b.Kind == ActiveBuffKind.GrandSolo);
                if (gs != null) gs.RemainingRounds = 4 - GrandSoloTurnNumber;

                string colorHint = GrandSoloTurnNumber == 2 ? "Magenta T2" : "Amber T3";
                LastTurnTransitionBanner = $"★ GRAND SOLO TURN {GrandSoloTurnNumber} / 3 ({colorHint}) — Action, Bonus Action & Siphon refreshed! Banked: {GrandSoloBankedDamage} DMG.";
                AddLog(LogCategory.GrandSolo, LastTurnTransitionBanner);
                return;
            }

            DetonateGrandSolo();
        }

        // Standard Fracture End-of-Turn duration countdown (4-turn Flute buffs tick individually!)
        var expired = new List<ActiveBuff>();
        foreach (var buff in _buffs)
        {
            if (buff.JustCastThisTurn)
            {
                buff.JustCastThisTurn = false;
            }
            else
            {
                buff.RemainingRounds--;
                if (buff.RemainingRounds <= 0) expired.Add(buff);
            }
        }

        foreach (var ex in expired)
        {
            _buffs.Remove(ex);
            if (ex.Kind == ActiveBuffKind.Quagmire) { QuagmireActive = false; QuagmireRoundsActive = 0; }
            AddLog(LogCategory.Warning, $"Expired: {ex.Name}.");
        }

        // Tick timed Temporary Armors (0-turn armors stay until removed or End Battle!)
        var expiredArmors = new List<TemporaryArmor>();
        foreach (var armor in _temporaryArmors)
        {
            if (armor.RemainingRounds <= 0) continue;
            if (armor.JustAddedThisTurn)
            {
                armor.JustAddedThisTurn = false;
            }
            else
            {
                armor.RemainingRounds--;
                if (armor.RemainingRounds <= 0) expiredArmors.Add(armor);
            }
        }

        foreach (var exArmor in expiredArmors)
        {
            _temporaryArmors.Remove(exArmor);
            AddLog(LogCategory.Warning, $"Temporary Armor expired: {exArmor.Name}.");
        }

        CurrentTurn++;
        ActionUsed = false;
        BonusActionUsed = false;
        ReactionUsed = false;
        DodgeOnlyThisRound = false;
        QuagmireMaintainedThisTurn = false;
        HarmonicSiphonUsedThisTurn = false;
        BassTriggerUsed = false;
        TempoTriggerUsed = false;
        TrebleTriggerUsed = false;
        DealtDamageThisTurn = false;

        if (QuagmireActive) QuagmireRoundsActive++;

        // Build crisp per-stack flute duration summary for the user!
        var timerParts = new List<string>();
        if (TempoStacks.Count > 0)
            timerParts.Add($"Tempo [{string.Join(", ", TempoStacks.Select(b => $"#{b.StackNumber}: {b.RemainingRounds}t"))}]");
        if (TrebleStacks.Count > 0)
            timerParts.Add($"Treble [{string.Join(", ", TrebleStacks.Select(b => $"#{b.StackNumber}: {b.RemainingRounds}t"))}]");
        if (BassStacks.Count > 0)
            timerParts.Add($"Bass [{string.Join(", ", BassStacks.Select(b => $"#{b.StackNumber}: {b.RemainingRounds}t"))}]");

        string fluteSummary = timerParts.Count > 0
            ? $"Flute Timers: {string.Join(" · ", timerParts)}"
            : "No active Flute buffs";

        var allExpiredNames = expired.Select(e => e.Name)
            .Concat(expiredArmors.Select(a => $"{a.Name} (Armor)"))
            .ToList();

        string expSummary = allExpiredNames.Count > 0
            ? $" · Expired: {string.Join(", ", allExpiredNames)}"
            : string.Empty;

        LastTurnTransitionBanner = $"Turn {CurrentTurn} — {fluteSummary}{expSummary}";
        AddLog(LogCategory.Info, $"━━━ {LastTurnTransitionBanner} ━━━");
    }

    public void TakeShortRest()
    {
        int hpGain = (int)Math.Floor(MaxHp * 0.25);
        int manaGain = (int)Math.Floor(MaxMana * 0.25);
        CurrentHp = Math.Min(MaxHp, CurrentHp + hpGain);
        CurrentMana = Math.Min(MaxMana, CurrentMana + manaGain);
        AddLog(LogCategory.Heal, $"Short Rest: +{hpGain} HP ({CurrentHp}/{MaxHp}), +{manaGain} Mana ({CurrentMana}/{MaxMana}).");
    }

    public void TakeLongRest()
    {
        int hpGain = (int)Math.Floor(MaxHp * 0.75);
        int manaGain = (int)Math.Floor(MaxMana * 0.75);
        CurrentHp = Math.Min(MaxHp, CurrentHp + hpGain);
        CurrentMana = Math.Min(MaxMana, CurrentMana + manaGain);
        SpyFluteAmmo = SpyFluteMaxAmmo;
        AddLog(LogCategory.Heal, $"Long Rest: +{hpGain} HP, +{manaGain} Mana, Spy Flute reloaded.");
    }

    public string RollDodgeCheck()
    {
        var (r1, _, chosen) = _dice.RollD20();
        int total = chosen + EffectiveDodgeBonus;
        string tag = chosen == 20 ? " (NAT 20!)" : chosen == 1 ? " (NAT 1!)" : "";
        string msg = $"Dodge: d20 [{r1}] + {EffectiveDodgeBonus} = {total}{tag}";
        PushSpellSquare("Dodge Roll", $"1d20+{EffectiveDodgeBonus}", "DODGE", total.ToString(), 0, 0, 1, chosen == 20, chosen == 1, msg);
        AddLog(chosen == 20 ? LogCategory.Crit : chosen == 1 ? LogCategory.Warning : LogCategory.Info, msg);
        return msg;
    }

    public void AddLog(LogCategory category, string message)
    {
        _log.Insert(0, new CombatLogEntry
        {
            TurnTag = TurnBannerLabel,
            Timestamp = DateTime.Now.ToString("HH:mm:ss"),
            Category = category,
            Message = message
        });
        if (_log.Count > 200) _log.RemoveAt(_log.Count - 1);
    }

    public void ClearLog() => _log.Clear();
}
