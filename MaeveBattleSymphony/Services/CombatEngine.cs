using MaeveBattleSymphony.Data;
using MaeveBattleSymphony.Models;

namespace MaeveBattleSymphony.Services;

public sealed class CombatEngine
{
    public const int MaxBankedNotes = 5;
    public const int SpyFluteMaxAmmo = 8;
    public const int SpyFluteBaseDice = 4; // 4d6
    public const int SpyFluteReloadMana = 1;

    private readonly DiceService _dice;
    private readonly List<BankedNote> _notes = [];
    private readonly List<ActiveBuff> _buffs = [];
    private readonly List<CombatLogEntry> _log = [];
    private readonly List<AttackRollSquare> _rollSquares = [];

    public CombatEngine(DiceService? dice = null)
    {
        _dice = dice ?? new DiceService();
        ResetCombat();
    }

    // Core Character Stats (editable directly from the left panel)
    public int MaxHp { get; set; } = 90;
    public int CurrentHp { get; set; } = 90;
    public int MaxMana { get; set; } = 60;
    public int CurrentMana { get; set; } = 60;
    public int BaseSpeed { get; set; } = 40;
    public int BaseDodgeBonus { get; set; } = 8;
    public int AttackModifier { get; set; } = 8;
    public int SpellSaveDc { get; set; } = 20;

    // Mode toggles & visual extra attacks
    public bool UseHpForMana { get; set; } // Force of Will (CHA caster: 1 HP = 1 Mana)
    public bool TargetInsideQuagmire { get; set; } = true;
    public bool ForceAttackAdvantage { get; set; }
    public int ManualExtraAttacks { get; set; }
    public QuagmireCostPreset QuagmirePreset { get; set; } = QuagmireCostPreset.OfficialDmGuide;

    // Turn & Action Economy
    public int CurrentTurn { get; private set; } = 1;
    public bool ActionUsed { get; set; }
    public bool BonusActionUsed { get; set; }
    public bool ReactionUsed { get; set; }
    public bool DodgeOnlyThisRound { get; set; }
    public bool QuagmireMaintainedThisTurn { get; private set; }

    // Spy Flute & Harmonic Siphon
    public int SpyFluteAmmo { get; set; } = SpyFluteMaxAmmo;
    public bool HarmonicSiphonUsedThisTurn { get; private set; }
    public int LastEligibleSiphonHeal { get; private set; }
    public int TotalSiphonHealedInCombat { get; private set; }
    public int TotalDamageDealtInCombat { get; private set; }

    // Composer's Ear & Once-Per-Turn Action Triggers
    public int? LastComposerRoll { get; private set; }
    public NoteType? LastComposerNote { get; private set; }
    public bool BassTriggerUsed { get; private set; }
    public bool TempoTriggerUsed { get; private set; }
    public bool TrebleTriggerUsed { get; private set; }
    public bool DealtDamageThisTurn { get; private set; }

    // Resonant Quagmire State
    public bool QuagmireActive { get; private set; }
    public int QuagmireRoundsActive { get; private set; }

    // Grand Solo Frozen Time State
    public bool IsGrandSoloActive { get; private set; }
    public int GrandSoloTurnNumber { get; private set; } // 1..3
    public int GrandSoloBankedDamage { get; private set; }
    public int GrandSoloBankedDarts { get; private set; }
    public int GrandSoloBankedDice { get; private set; }
    public int GrandSoloBankedCrits { get; private set; }
    public int LastDetonatedDamage { get; private set; }

    // Last Roll Batch & Roll Squares
    public RollBatchSummary? LastRollBatch { get; private set; }
    public IReadOnlyList<AttackRollSquare> RollSquares => _rollSquares;

    // Collections
    public IReadOnlyList<BankedNote> Notes => _notes;
    public IReadOnlyList<ActiveBuff> ActiveBuffs => _buffs;
    public IReadOnlyList<CombatLogEntry> CombatLog => _log;

    // Derived Note Counts & Buff Stacks
    public int BassCount => _notes.Count(n => n.Type == NoteType.Bass);
    public int TempoCount => _notes.Count(n => n.Type == NoteType.Tempo);
    public int TrebleCount => _notes.Count(n => n.Type == NoteType.Treble);

    public int ActiveTrebleStacks => _buffs.Count(b => b.Kind == ActiveBuffKind.FlautaTreble);
    public int ActiveTempoStacks => _buffs.Count(b => b.Kind == ActiveBuffKind.FlautaTempo);
    public int ActiveBassStacks => _buffs.Count(b => b.Kind == ActiveBuffKind.FlautaBass);

    public bool HasQuickStep => _buffs.Any(b => b.Kind == ActiveBuffKind.QuickStep);
    public bool HasSharpNote => _buffs.Any(b => b.Kind == ActiveBuffKind.SharpNote);
    public bool HasFlashStep => _buffs.Any(b => b.Kind == ActiveBuffKind.FlashStep);
    public bool HasAccelerando => _buffs.Any(b => b.Kind == ActiveBuffKind.Accelerando);
    public bool HasTheFortress => _buffs.Any(b => b.Kind == ActiveBuffKind.TheFortress);
    public bool HasFlautaBuffActive => ActiveTrebleStacks > 0 || ActiveTempoStacks > 0 || ActiveBassStacks > 0;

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

    public int ExtraAttacksCount =>
        (ActiveTempoStacks * 2) + (HasAccelerando ? 2 : 0) + Math.Max(0, ManualExtraAttacks);

    public int EffectiveDartsPerAction => 1 + ExtraAttacksCount;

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

    public int PreviewVolleyTotalDice
    {
        get
        {
            int darts = EffectiveDartsPerAction;
            if (darts <= 0) return 0;
            return PreviewPrimaryDartDice + Math.Max(0, darts - 1) * PreviewExtraDartDice;
        }
    }

    public int PreviewGrandSoloThreeTurnDarts => EffectiveDartsPerAction * 3;
    public int PreviewGrandSoloThreeTurnDice => PreviewVolleyTotalDice * 3;

    public double PreviewVolleyAverageDamage => PreviewVolleyTotalDice * 3.5;
    public int PreviewVolleyMaxDamage => PreviewVolleyTotalDice * 6;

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
        ManualExtraAttacks = 0;
        SpyFluteAmmo = SpyFluteMaxAmmo;
        HarmonicSiphonUsedThisTurn = false;
        LastEligibleSiphonHeal = 0;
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
        GrandSoloBankedDamage = 0;
        GrandSoloBankedDarts = 0;
        GrandSoloBankedDice = 0;
        GrandSoloBankedCrits = 0;
        LastDetonatedDamage = 0;
        LastRollBatch = null;
        _rollSquares.Clear();
        _notes.Clear();
        _buffs.Clear();
        _log.Clear();

        AddLog(LogCategory.Info, $"Combat ready. HP {CurrentHp}/{MaxHp}, Mana {CurrentMana}/{MaxMana}, Spy Flute {SpyFluteAmmo}/{SpyFluteMaxAmmo}.");
    }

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
            AddLog(LogCategory.Warning, $"Composer's Ear rolled {roll} ({note}), but 5-Note bank is FULL! Click a note slot to discard.");

        return (roll, note, added);
    }

    public bool AddNote(NoteType type, string source = "Manual", bool silentLog = false)
    {
        if (_notes.Count >= MaxBankedNotes)
        {
            if (!silentLog)
                AddLog(LogCategory.Warning, $"5/5 Notes cap reached — discard a note first.");
            return false;
        }

        _notes.Add(new BankedNote(type, source));
        if (!silentLog)
            AddLog(LogCategory.Note, $"+1 {type} banked ({source}) [{_notes.Count}/{MaxBankedNotes}].");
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

    // === RESOURCE SPENDING (MANA OR FORCE OF WILL HP) ===

    private string SpendResource(int cost, bool allowForceOfWill = true)
    {
        if (cost <= 0) return "0M";

        if (UseHpForMana && allowForceOfWill)
        {
            CurrentHp = Math.Max(0, CurrentHp - cost);
            return $"{cost} HP (Force of Will)";
        }

        CurrentMana -= cost;
        if (CurrentMana <= 0)
            AddLog(LogCategory.Warning, ManaOverflowStatus);
        return $"{cost} Mana";
    }

    // === VISUAL BUFF FLAUTA & ZONE CONTROLS ===

    public bool CastBuffFlauta(NoteType noteType, bool requireNoteAndMana = true)
    {
        string paid = "Visual Stack";
        if (requireNoteAndMana)
        {
            int b = noteType == NoteType.Bass ? 1 : 0;
            int t = noteType == NoteType.Tempo ? 1 : 0;
            int tr = noteType == NoteType.Treble ? 1 : 0;
            if (!ConsumeNotes(b, t, tr))
            {
                AddLog(LogCategory.Warning, $"Need 1 {noteType} Note banked to cast Buff Flauta ({noteType}) — or use the visual '+' stack button.");
                return false;
            }

            paid = $"1 {noteType} + {SpendResource(MaeveSpellCatalog.BuffFlautaManaCost)}";
            BonusActionUsed = true;
            DodgeOnlyThisRound = true;
        }

        ActiveBuffKind kind;
        string name;
        string summary;
        int stackNum;

        switch (noteType)
        {
            case NoteType.Treble:
                kind = ActiveBuffKind.FlautaTreble;
                stackNum = ActiveTrebleStacks + 1;
                name = $"Buff Flauta · Treble #{stackNum}";
                summary = "+4d6 Thunder damage per dart";
                break;
            case NoteType.Tempo:
                kind = ActiveBuffKind.FlautaTempo;
                stackNum = ActiveTempoStacks + 1;
                name = $"Buff Flauta · Tempo #{stackNum}";
                summary = "+2 Extra Attacks (50% base dice)";
                break;
            default:
                kind = ActiveBuffKind.FlautaBass;
                stackNum = ActiveBassStacks + 1;
                name = $"Buff Flauta · Bass #{stackNum}";
                summary = "Applies Stunned (Lvl 5 Status Effect)";
                break;
        }

        _buffs.Add(new ActiveBuff
        {
            Kind = kind,
            Name = name,
            Category = "Flauta",
            EffectSummary = summary,
            RemainingRounds = MaeveSpellCatalog.BuffFlautaDurationRounds,
            JustCastThisTurn = true,
            StackNumber = stackNum
        });

        AddLog(LogCategory.Spell, $"Added {name} ({paid}, 4 rds). Volley: {EffectiveDartsPerAction} attack(s), {PreviewVolleyTotalDice}d6.");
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
        AddLog(LogCategory.Info, $"Removed {removed.Name}. Volley now: {EffectiveDartsPerAction} attack(s), {PreviewVolleyTotalDice}d6.");
        return true;
    }

    public void AdjustManualExtraAttacks(int delta)
    {
        ManualExtraAttacks = Math.Clamp(ManualExtraAttacks + delta, 0, 20);
        AddLog(LogCategory.Info, $"Bonus Extra Attacks: +{ManualExtraAttacks} (Total attacks/action: {EffectiveDartsPerAction}).");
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

        AddLog(LogCategory.Spell, $"Resonant Quagmire ON ({paid})! Dodge +{EffectiveDodgeBonus}, Speed {EffectiveSpeed} ft, +2d6⚡ & 50% Siphon.");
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
            ActiveBuffKind.Accelerando => new ActiveBuff { Kind = kind, Name = "Accelerando", Category = "Symphony", EffectSummary = "+2 Extra Attacks (40%) & +15 ft speed", RemainingRounds = 1 },
            ActiveBuffKind.TheFortress => new ActiveBuff { Kind = kind, Name = "The Fortress", Category = "Symphony", EffectSummary = "+30% DR · Immune Prone/push", RemainingRounds = 2 },
            _ => new ActiveBuff { Kind = kind, Name = kind.ToString(), Category = "Symphony", EffectSummary = "Active effect", RemainingRounds = 1 }
        };

        _buffs.Add(buff);
        AddLog(LogCategory.Spell, $"Activated {buff.Name}: {buff.EffectSummary}.");
    }

    public bool ReloadSpyFlute(bool spendMana = true)
    {
        string paid = spendMana ? SpendResource(SpyFluteReloadMana) : "Free";
        SpyFluteAmmo = SpyFluteMaxAmmo;
        if (spendMana) BonusActionUsed = true;
        AddLog(LogCategory.Info, $"Reloaded Spy Flute ({paid}) → {SpyFluteAmmo}/{SpyFluteMaxAmmo} darts.");
        return true;
    }

    // === FLEXIBLE ABILITY & MULTI-ATTACK ROLLER (PRODUCES ATTACK ROLL SQUARES) ===

    public RollBatchSummary? RollCustomAbility(
        CustomAbility ability,
        int? overrideAttackCount = null,
        bool ignoreAmmo = false,
        bool isGrandSoloMultiTurnBarrage = false)
    {
        int attackCount;
        if (overrideAttackCount.HasValue)
        {
            attackCount = Math.Clamp(overrideAttackCount.Value, 1, 30);
        }
        else if (ability.ScalesWithFlautaBuffs)
        {
            attackCount = EffectiveDartsPerAction;
        }
        else
        {
            attackCount = 1;
        }

        if (ability.UsesSpyFluteAmmo && !ignoreAmmo && !isGrandSoloMultiTurnBarrage)
        {
            if (SpyFluteAmmo <= 0)
            {
                AddLog(LogCategory.Warning, $"Spy Flute is empty (0/{SpyFluteMaxAmmo})! Reload first or use multi-turn barrage.");
                return null;
            }
            if (attackCount > SpyFluteAmmo)
            {
                AddLog(LogCategory.Warning, $"Only {SpyFluteAmmo} dart(s) in Spy Flute — firing {SpyFluteAmmo} instead of {attackCount}.");
                attackCount = SpyFluteAmmo;
            }
        }

        // Spend mana if the ability has a mana cost
        if (ability.ManaCost > 0)
        {
            string paid = SpendResource(ability.ManaCost);
            AddLog(LogCategory.Spell, $"Cast {ability.Name} ({paid}).");
        }

        var baseExpr = DiceExpressionParser.Parse(ability.DamageFormula);
        var halfBaseExpr = ability.ExtraAttacksHalfBaseDice
            ? DiceExpressionParser.ScaleDiceCount(baseExpr, 0.5)
            : baseExpr;

        bool treatAsGrandSolo = IsGrandSoloActive || isGrandSoloMultiTurnBarrage;
        bool hasAdv = treatAsGrandSolo || ForceAttackAdvantage;
        int critMin = treatAsGrandSolo
            ? Math.Min(18, ability.CritMinRoll)
            : Math.Clamp(ability.CritMinRoll, 2, 20);

        int trebleDice = ability.ScalesWithFlautaBuffs ? ActiveTrebleStacks * 4 : 0;
        int flashBonus = HasFlashStep ? 2 : 0;
        int dartsPerTurn = Math.Max(1, EffectiveDartsPerAction);
        bool baseIsThunder = ability.DamageType.Contains("Thunder", StringComparison.OrdinalIgnoreCase);

        var squares = new List<AttackRollSquare>(attackCount);

        for (int i = 0; i < attackCount; i++)
        {
            bool isPrimary = !isGrandSoloMultiTurnBarrage
                ? (i == 0)
                : (i % dartsPerTurn == 0);
            bool isExtra = !isPrimary;

            int sharpDice = (i == 0 && ability.ScalesWithFlautaBuffs && HasSharpNote) ? 1 : 0;
            bool hasThunder = baseIsThunder || (trebleDice + sharpDice) > 0;
            int quagmireDice = (ability.ScalesWithFlautaBuffs && QuagmireActive && TargetInsideQuagmire && hasThunder) ? 2 : 0;

            var chosenExpr = isExtra ? halfBaseExpr : baseExpr;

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
                d20Detail = $"CON/DEX Save DC {ability.SaveDc}";
            }
            else
            {
                rollCaption = "AUTO";
                rollDisplayValue = "HIT";
                d20Detail = "Automatic Hit";
            }

            int baseDmg = 0;
            int baseDiceRolled = chosenExpr.TotalDiceCount;
            int thunderBonusDmg = 0;
            int thunderBonusDice = trebleDice + quagmireDice + sharpDice;
            string dmgDetail;

            if (isCritFail)
            {
                dmgDetail = "Critical Miss (0 dmg)";
            }
            else
            {
                var baseRoll = DiceExpressionParser.Roll(_dice, chosenExpr, isCrit, ability.CritRule);
                baseDmg = baseRoll.Total;

                if (thunderBonusDice > 0)
                {
                    var thunderExpr = new ParsedDiceExpression([(thunderBonusDice, 6)], 0, $"{thunderBonusDice}d6");
                    var thunderRoll = DiceExpressionParser.Roll(_dice, thunderExpr, isCrit, ability.CritRule);
                    thunderBonusDmg = thunderRoll.Total;
                }

                dmgDetail = thunderBonusDice > 0
                    ? $"{d20Detail} · {chosenExpr.NormalizedFormula}:{baseDmg} + {thunderBonusDice}d6⚡:{thunderBonusDmg}"
                    : $"{d20Detail} · {baseRoll.Breakdown}";
            }

            int totalDmg = isCritFail ? 0 : baseDmg + thunderBonusDmg;
            int totalThunder = isCritFail ? 0 : (baseIsThunder ? baseDmg : 0) + thunderBonusDmg;
            int totalDice = baseDiceRolled + thunderBonusDice;

            string title;
            string subtitleTag;
            if (isGrandSoloMultiTurnBarrage)
            {
                int soloTurn = (i / dartsPerTurn) + 1;
                int turnShot = (i % dartsPerTurn) + 1;
                title = $"Solo T{soloTurn} · #{turnShot}";
                subtitleTag = $"{totalDice}d6 · {(isPrimary ? "Primary" : "Extra 50%")}";
            }
            else if (attackCount > 1)
            {
                title = $"{ability.Name} #{i + 1}";
                subtitleTag = $"{totalDice}d6 · {(isPrimary ? "Primary" : "Extra 50%")}";
            }
            else
            {
                title = ability.Name;
                subtitleTag = totalDice > 0 ? $"{totalDice} dice · {ability.DamageType}" : ability.DamageType;
            }

            squares.Add(new AttackRollSquare
            {
                Index = i + 1,
                Title = title,
                SubtitleTag = subtitleTag,
                RollCaption = rollCaption,
                RollDisplayValue = rollDisplayValue,
                DamageValue = totalDmg,
                ThunderDamage = totalThunder,
                TotalDiceRolled = totalDice,
                IsCriticalHit = isCrit,
                IsCriticalFail = isCritFail,
                IsBankedGrandSolo = IsGrandSoloActive,
                DetailLine = dmgDetail
            });
        }

        // Consume one-shot buffs if applicable
        if (ability.ScalesWithFlautaBuffs)
        {
            if (HasSharpNote) _buffs.RemoveAll(b => b.Kind == ActiveBuffKind.SharpNote);
            if (HasFlashStep) _buffs.RemoveAll(b => b.Kind == ActiveBuffKind.FlashStep);
        }

        if (ability.UsesSpyFluteAmmo && !ignoreAmmo)
        {
            if (isGrandSoloMultiTurnBarrage)
            {
                // 3-turn Grand Solo reloads to 8 before each 5-dart turn -> leaves max(0, 8 - dartsPerTurn)
                SpyFluteAmmo = Math.Max(0, SpyFluteMaxAmmo - dartsPerTurn);
            }
            else
            {
                SpyFluteAmmo = Math.Max(0, SpyFluteAmmo - attackCount);
            }
        }

        if (ability.ActionType.Equals("Bonus Action", StringComparison.OrdinalIgnoreCase))
            BonusActionUsed = true;
        else if (ability.ActionType.Equals("Reaction", StringComparison.OrdinalIgnoreCase))
            ReactionUsed = true;
        else if (!ability.ActionType.Equals("Free", StringComparison.OrdinalIgnoreCase))
            ActionUsed = true;

        var batch = new RollBatchSummary
        {
            SourceName = isGrandSoloMultiTurnBarrage ? $"Grand Solo ({attackCount}× {ability.Name})" : ability.Name,
            Squares = squares,
            TargetInsideQuagmire = QuagmireActive && TargetInsideQuagmire,
            IsGrandSoloBanked = IsGrandSoloActive
        };

        LastRollBatch = batch;
        _rollSquares.Clear();
        _rollSquares.AddRange(squares);

        if (batch.TotalDamage > 0) DealtDamageThisTurn = true;

        if (IsGrandSoloActive)
        {
            GrandSoloBankedDamage += batch.TotalDamage;
            GrandSoloBankedDarts += batch.AttackCount;
            GrandSoloBankedDice += batch.TotalDice;
            GrandSoloBankedCrits += batch.CritsCount;
        }
        else
        {
            TotalDamageDealtInCombat += batch.TotalDamage;
        }

        if (batch.HarmonicSiphonHeal > LastEligibleSiphonHeal && !HarmonicSiphonUsedThisTurn)
        {
            LastEligibleSiphonHeal = batch.HarmonicSiphonHeal;
        }

        string critTag = batch.CritsCount > 0 ? $" · {batch.CritsCount} CRIT!" : "";
        string bankTag = IsGrandSoloActive ? $" [BANKED → {GrandSoloBankedDamage}]" : "";
        AddLog(
            batch.CritsCount > 0 ? LogCategory.Crit : LogCategory.Attack,
            $"Rolled {batch.SourceName}: {batch.AttackCount} atk ({batch.TotalDice} dice) → {batch.TotalDamage} DMG ({batch.TotalThunder}⚡){critTag}{bankTag}.");

        if (batch.HarmonicSiphonHeal > 0 && !HarmonicSiphonUsedThisTurn)
        {
            AddLog(LogCategory.Heal, $"Harmonic Siphon ready: best hit dealt {batch.BestSingleThunder}⚡ → heal +{batch.HarmonicSiphonHeal} HP!");
        }

        return batch;
    }

    public bool RemoveRollSquareById(Guid id)
    {
        int idx = _rollSquares.FindIndex(s => s.Id == id);
        if (idx < 0) return false;
        _rollSquares.RemoveAt(idx);
        return true;
    }

    public void ClearRollSquares()
    {
        _rollSquares.Clear();
        LastRollBatch = null;
    }

    // === BATTLE SYMPHONY CASTING (ALL 25 SPELLS) ===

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

        switch (spell.Mechanic)
        {
            case SymphonySpellMechanic.GrandSolo:
                StartGrandSolo($"5 Tempo · {paid}");
                return true;

            case SymphonySpellMechanic.Discord:
                int d20 = _dice.RollDie(20);
                int discordDmg = d20 == 1
                    ? _dice.RollDice(2, 6).Total
                    : (d20 is >= 16 and <= 19 ? _dice.RollDice(4, 6).Total : 0);
                rollText = $" → {BattleSymphonyCatalog.DescribeDiscordRoll(d20, discordDmg)}";
                PushSingleSpellSquare("Discord Surge", "1d20 Table", "SURGE", d20.ToString(), discordDmg, discordDmg, d20 == 1 ? 2 : (discordDmg > 0 ? 4 : 0), d20 == 20, d20 == 1, rollText.TrimStart(' ', '→', ' '));
                break;

            case SymphonySpellMechanic.Rewind:
                var healRoll = _dice.RollDice(5, 6);
                int beforeHp = CurrentHp;
                CurrentHp = Math.Min(MaxHp, CurrentHp + healRoll.Total);
                rollText = $" → Healed {healRoll.Detail} (+{CurrentHp - beforeHp} HP → {CurrentHp}/{MaxHp})!";
                PushSingleSpellSquare("Rewind (Heal)", "5d6 HP", "HEAL", $"+{healRoll.Total}", healRoll.Total, 0, 5, false, false, healRoll.Detail);
                break;

            case SymphonySpellMechanic.QuickStep:
                AddOrRefreshBuff(ActiveBuffKind.QuickStep, "Quick Step", "Symphony", "+10 ft movement, +1 Dodge (1 rd)", 1);
                break;
            case SymphonySpellMechanic.SharpNote:
                AddOrRefreshBuff(ActiveBuffKind.SharpNote, "Sharp Note", "Symphony", "Next attack: +1d6⚡ & no Counterattack", 1);
                break;
            case SymphonySpellMechanic.ResonanceShield:
                AddOrRefreshBuff(ActiveBuffKind.ResonanceShield, "Resonance Shield", "Symphony", "Next Block +3 & 1d4⚡ backlash", 1);
                break;
            case SymphonySpellMechanic.FlashStep:
                AddOrRefreshBuff(ActiveBuffKind.FlashStep, "Flash Step", "Symphony", "Teleport 15 ft · Next attack +2 hit", 1);
                break;
            case SymphonySpellMechanic.SolidSound:
                AddOrRefreshBuff(ActiveBuffKind.SolidSound, "Solid Sound Barrier", "Symphony", "15×10 ft sonic wall (3 rds)", 3);
                break;
            case SymphonySpellMechanic.Accelerando:
                AddOrRefreshBuff(ActiveBuffKind.Accelerando, "Accelerando", "Symphony", "+2 Extra Attacks (40%) & +15 ft speed", 1);
                break;
            case SymphonySpellMechanic.GravityWell:
                AddOrRefreshBuff(ActiveBuffKind.GravityWell, "Gravity Well", "Symphony", "15-ft zone · Half speed, no Reactions, proj -2d6", 2);
                break;
            case SymphonySpellMechanic.Implosion:
                var impRoll = _dice.RollDice(3, 6);
                rollText = $" → {impRoll.Detail} Thunder (+1d6 splash 2 rds).";
                AddOrRefreshBuff(ActiveBuffKind.Implosion, "Implosion Mark", "Symphony", "5-ft creatures take 1d6⚡ on hit (2 rds)", 2);
                PushSingleSpellSquare("Implosion", "3d6 Thunder", "SPELL", "HIT", impRoll.Total, impRoll.Total, 3, false, false, impRoll.Detail);
                break;
            case SymphonySpellMechanic.TheFortress:
                AddOrRefreshBuff(ActiveBuffKind.TheFortress, "The Fortress", "Symphony", "+30% universal DR · Immune Prone/push", 2);
                break;
            case SymphonySpellMechanic.BorrowedTime:
                AddOrRefreshBuff(ActiveBuffKind.BorrowedTime, "Borrowed Time", "Symphony", "+1 extra turn, then phased out", 1);
                break;
            case SymphonySpellMechanic.Singularity:
                var singRoll = _dice.RollDice(10, 10);
                AddOrRefreshBuff(ActiveBuffKind.Singularity, "Singularity Vortex", "Symphony", "40 ft STR DC 18 pull · <10 ft 10d10 Force", 2);
                rollText = $" → Center crush 10d10 Force: {singRoll.Total}.";
                PushSingleSpellSquare("Singularity", "10d10 Force", "STR SAVE", "DC 18", singRoll.Total, 0, 10, false, false, singRoll.Detail);
                break;
            case SymphonySpellMechanic.WorldsEndChord:
                var thunderR = _dice.RollDice(6, 10);
                var forceR = _dice.RollDice(6, 10);
                int total = thunderR.Total + forceR.Total;
                TotalDamageDealtInCombat += total;
                DealtDamageThisTurn = true;
                rollText = $" → {thunderR.Total}⚡ + {forceR.Total} Force = {total} TOTAL + Dismemberment!";
                PushSingleSpellSquare("World's End Chord", "6d10⚡ + 6d10 Force", "LINE 120ft", "AUTO", total, thunderR.Total, 12, false, false, $"6d10⚡:{thunderR.Total} + 6d10 Force:{forceR.Total}");
                break;

            default:
                if (spell.RollDiceCount.HasValue && spell.RollDieSides.HasValue)
                {
                    var r = _dice.RollDice(spell.RollDiceCount.Value, spell.RollDieSides.Value);
                    rollText = $" → {r.Detail} {spell.RollDamageType}.";
                    bool isTh = string.Equals(spell.RollDamageType, "Thunder", StringComparison.OrdinalIgnoreCase);
                    TotalDamageDealtInCombat += r.Total;
                    DealtDamageThisTurn = true;
                    PushSingleSpellSquare(spell.Name, $"{spell.RollDiceCount}d{spell.RollDieSides} {spell.RollDamageType}", "SPELL", "CAST", r.Total, isTh ? r.Total : 0, spell.RollDiceCount.Value, false, false, r.Detail);
                }
                break;
        }

        AddLog(
            spell.Mechanic == SymphonySpellMechanic.Rewind ? LogCategory.Heal : LogCategory.Spell,
            $"[{spell.TierTitle}] Cast {spell.Name} ({spell.NoteCostSummary} · {paid}){rollText}");
        return true;
    }

    private void PushSingleSpellSquare(string title, string sub, string caption, string rollVal, int dmg, int thunder, int diceCount, bool crit, bool fail, string detail)
    {
        var sq = new AttackRollSquare
        {
            Index = 1,
            Title = title,
            SubtitleTag = sub,
            RollCaption = caption,
            RollDisplayValue = rollVal,
            DamageValue = dmg,
            ThunderDamage = thunder,
            TotalDiceRolled = diceCount,
            IsCriticalHit = crit,
            IsCriticalFail = fail,
            IsBankedGrandSolo = false,
            DetailLine = detail
        };
        _rollSquares.Insert(0, sq);
        LastRollBatch = new RollBatchSummary
        {
            SourceName = title,
            Squares = [sq],
            TargetInsideQuagmire = QuagmireActive && TargetInsideQuagmire,
            IsGrandSoloBanked = false
        };
        if (LastRollBatch.HarmonicSiphonHeal > LastEligibleSiphonHeal && !HarmonicSiphonUsedThisTurn)
        {
            LastEligibleSiphonHeal = LastRollBatch.HarmonicSiphonHeal;
        }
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

    // === GRAND SOLO CONTROLS ===

    public bool TriggerGrandSolo(bool requireCost = true)
    {
        if (requireCost)
        {
            var gs = BattleSymphonyCatalog.AllSpells.First(s => s.Mechanic == SymphonySpellMechanic.GrandSolo);
            return CastSymphonySpell(gs);
        }

        if (IsGrandSoloActive)
        {
            DetonateGrandSolo();
            return true;
        }

        StartGrandSolo("Visual Toggle");
        return true;
    }

    private void StartGrandSolo(string paidLabel)
    {
        IsGrandSoloActive = true;
        GrandSoloTurnNumber = 1;
        GrandSoloBankedDamage = 0;
        GrandSoloBankedDarts = 0;
        GrandSoloBankedDice = 0;
        GrandSoloBankedCrits = 0;
        ActionUsed = false;
        BonusActionUsed = false;
        HarmonicSiphonUsedThisTurn = false;

        AddOrRefreshBuff(ActiveBuffKind.GrandSolo, "GRAND SOLO · TIME FROZEN", "Symphony",
            "3 Frozen Turns · Paralyzed · Advantage + Crit 18–20 (Max Dice)", 3);

        AddLog(LogCategory.GrandSolo, $"★ GRAND SOLO ON ({paidLabel})! Advantage + Crit 18–20 (Max Dice). All damage banks until detonation!");
    }

    public int DetonateGrandSolo()
    {
        int detonated = GrandSoloBankedDamage;
        int darts = GrandSoloBankedDarts;
        int dice = GrandSoloBankedDice;
        int crits = GrandSoloBankedCrits;

        LastDetonatedDamage = detonated;
        TotalDamageDealtInCombat += detonated;

        IsGrandSoloActive = false;
        GrandSoloTurnNumber = 0;
        GrandSoloBankedDamage = 0;
        GrandSoloBankedDarts = 0;
        GrandSoloBankedDice = 0;
        GrandSoloBankedCrits = 0;
        _buffs.RemoveAll(b => b.Kind == ActiveBuffKind.GrandSolo);

        if (detonated > 0)
        {
            AddLog(LogCategory.GrandSolo, $"★ TIME RESUMES — DETONATED {detonated} DMG ({darts} attacks, {dice} dice, {crits} crits)!");
        }
        else
        {
            AddLog(LogCategory.Info, "Grand Solo ended.");
        }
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

        int healAmount = manualHealAmount ?? LastEligibleSiphonHeal;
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
        LastEligibleSiphonHeal = 0;

        AddLog(LogCategory.Heal, $"Harmonic Siphon healed +{healAmount} HP (net +{gained} → {CurrentHp}/{MaxHp}).");
        return gained;
    }

    // === BUFF MANAGEMENT & TURN PROGRESSION ===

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
                LastEligibleSiphonHeal = 0;
                DealtDamageThisTurn = false;
                var gs = _buffs.FirstOrDefault(b => b.Kind == ActiveBuffKind.GrandSolo);
                if (gs != null) gs.RemainingRounds = 4 - GrandSoloTurnNumber;
                AddLog(LogCategory.GrandSolo, $"★ Grand Solo — Frozen Turn {GrandSoloTurnNumber}/3! Banked: {GrandSoloBankedDamage} DMG.");
                return;
            }
            DetonateGrandSolo();
        }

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
            AddLog(LogCategory.Info, $"Effect expired: {ex.Name}.");
        }

        CurrentTurn++;
        ActionUsed = false;
        BonusActionUsed = false;
        ReactionUsed = false;
        DodgeOnlyThisRound = false;
        QuagmireMaintainedThisTurn = false;
        HarmonicSiphonUsedThisTurn = false;
        LastEligibleSiphonHeal = 0;
        BassTriggerUsed = false;
        TempoTriggerUsed = false;
        TrebleTriggerUsed = false;
        DealtDamageThisTurn = false;

        if (QuagmireActive) QuagmireRoundsActive++;

        AddLog(LogCategory.Info, $"━━━ Turn {CurrentTurn} ━━━ Roll 1d6 Composer's Ear" +
            (QuagmireActive ? $" · Maintain Quagmire ({QuagmireMaintenanceCost}M)." : "."));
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
        PushSingleSpellSquare("Dodge Roll", $"1d20 + {EffectiveDodgeBonus}", "DODGE", total.ToString(), 0, 0, 1, chosen == 20, chosen == 1, msg);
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
