using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using MaeveBattleSymphony.Data;
using MaeveBattleSymphony.Models;
using MaeveBattleSymphony.Services;

namespace MaeveBattleSymphony.ViewModels;

public sealed class NoteSlotItem
{
    public int SlotIndex { get; init; }
    public bool IsFilled { get; init; }
    public Guid? NoteId { get; init; }
    public NoteType? NoteType { get; init; }
    public string Label => IsFilled ? NoteType!.Value.ToString() : $"{SlotIndex}";
    public string Glyph => IsFilled
        ? NoteType!.Value switch
        {
            Models.NoteType.Bass => "◆",
            Models.NoteType.Tempo => "»",
            Models.NoteType.Treble => "⚡",
            _ => "•"
        }
        : "○";
    public string SourceTooltip { get; init; } = "Empty slot — roll 1d6 or add a note";
}

public sealed class AmmoChamberItem
{
    public int Index { get; init; }
    public bool IsLoaded { get; init; }
}

public sealed class StackPipItem
{
    public int Index { get; init; }
    public bool IsActive { get; init; }
}

public sealed class BuffTimerChipViewModel
{
    public required Guid BuffId { get; init; }
    public required int StackNumber { get; init; }
    public required int RemainingRounds { get; init; }
    public required bool JustCastThisTurn { get; init; }
    public required ICommand RemoveCommand { get; init; }

    public bool IsExpiringSoon => RemainingRounds == 1 && !JustCastThisTurn;
    public string Label => JustCastThisTurn
        ? $"#{StackNumber}: {RemainingRounds}t (new)"
        : (RemainingRounds == 1 ? $"#{StackNumber}: 1t!" : $"#{StackNumber}: {RemainingRounds}t");
}

public sealed class TemporaryArmorItemViewModel
{
    public required Guid ArmorId { get; init; }
    public required string Name { get; init; }
    public required TemporaryArmorKind Kind { get; init; }
    public required string KindTag { get; init; }
    public required string PercentBadge { get; init; }
    public required string DurationBadge { get; init; }
    public required bool IsCustomType { get; init; }
    public required bool IsExpiringSoon { get; init; }
    public required string TooltipText { get; init; }
    public required ICommand ApplyHitCommand { get; init; }
    public required ICommand RemoveCommand { get; init; }
}

public sealed class AbilityStatViewModel : ObservableObject
{
    private readonly MainViewModel _owner;
    private readonly AbilityStatEntry _entry;

    public AbilityStatViewModel(MainViewModel owner, AbilityStatEntry entry)
    {
        _owner = owner;
        _entry = entry;
        RollSaveCommand = new RelayCommand(() => _owner.ExecuteRollSave(_entry.Kind));
        RollCheckCommand = new RelayCommand(() => _owner.ExecuteRollCheck(_entry.Kind));
    }

    public AbilityStatKind Kind => _entry.Kind;
    public string Name => _entry.Kind.ToString();

    public int Score
    {
        get => _entry.Score;
        set
        {
            int clamped = Math.Clamp(value, 1, 40);
            if (_entry.Score != clamped)
            {
                _entry.Score = clamped;
                _owner.OnStatsOrProfileChanged();
            }
        }
    }

    public bool SaveProficient
    {
        get => _entry.SaveProficient;
        set
        {
            if (_entry.SaveProficient != value)
            {
                _entry.SaveProficient = value;
                _owner.OnStatsOrProfileChanged();
            }
        }
    }

    public int Modifier => _entry.Modifier;
    public string ModifierText => Modifier >= 0 ? $"+{Modifier}" : Modifier.ToString();
    public int SaveBonus => _entry.GetSaveBonus(_owner.ProficiencyBonus);
    public string SaveBonusText => SaveBonus >= 0 ? $"+{SaveBonus}" : SaveBonus.ToString();

    public ICommand RollSaveCommand { get; }
    public ICommand RollCheckCommand { get; }
}

public sealed class SkillRowViewModel : ObservableObject
{
    private readonly MainViewModel _owner;
    private readonly SkillEntry _entry;
    private readonly int _abilityMod;

    public SkillRowViewModel(MainViewModel owner, SkillEntry entry, int abilityMod)
    {
        _owner = owner;
        _entry = entry;
        _abilityMod = abilityMod;
        RollSkillCommand = new RelayCommand(() => _owner.ExecuteRollSkill(_entry));
        CycleProficiencyCommand = new RelayCommand(() =>
        {
            Proficiency = Proficiency switch
            {
                SkillProficiencyLevel.No => SkillProficiencyLevel.Yes,
                SkillProficiencyLevel.Yes => SkillProficiencyLevel.Expertise,
                _ => SkillProficiencyLevel.No
            };
        });
        ClearMiscBonusCommand = new RelayCommand(() =>
        {
            if (_entry.ExtraBonus != 0)
            {
                _entry.ExtraBonus = 0;
                _owner.OnStatsOrProfileChanged();
            }
        });
    }

    public string Name => _entry.Name;
    public AbilityStatKind Ability => _entry.Ability;
    public string AbilityShort => _entry.Ability switch
    {
        AbilityStatKind.STR => "Str",
        AbilityStatKind.DEX => "Dex",
        AbilityStatKind.CON => "Con",
        AbilityStatKind.INT => "Int",
        AbilityStatKind.WIS => "Wis",
        AbilityStatKind.CHA => "Cha",
        _ => _entry.Ability.ToString()
    };

    public SkillProficiencyLevel Proficiency
    {
        get => _entry.Proficiency;
        set
        {
            if (_entry.Proficiency != value)
            {
                _entry.Proficiency = value;
                _owner.OnStatsOrProfileChanged();
            }
        }
    }

    public bool IsProficient => _entry.Proficiency == SkillProficiencyLevel.Yes;
    public bool IsExpertise => _entry.Proficiency == SkillProficiencyLevel.Expertise;
    public bool HasExtraBonus => _entry.ExtraBonus != 0;

    public int TotalBonus => _entry.GetTotalBonus(_abilityMod, _owner.ProficiencyBonus);

    /// <summary>
    /// Editable total bonus (displays e.g. "+12", "0", "-1"). Editing it directly adjusts ExtraBonus
    /// while still auto-scaling when Ability Score or Proficiency changes!
    /// </summary>
    public string BonusText
    {
        get => TotalBonus > 0 ? $"+{TotalBonus}" : TotalBonus.ToString();
        set
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            string clean = value.Trim().Replace(" ", string.Empty);
            if (clean.StartsWith('+')) clean = clean[1..];
            if (int.TryParse(clean, out int desired))
            {
                int baseVal = _entry.GetBaseBonus(_abilityMod, _owner.ProficiencyBonus);
                int newExtra = Math.Clamp(desired - baseVal, -30, 50);
                if (_entry.ExtraBonus != newExtra)
                {
                    _entry.ExtraBonus = newExtra;
                    _owner.OnStatsOrProfileChanged();
                }
            }
        }
    }

    public string BreakdownTooltip
    {
        get
        {
            string modStr = _abilityMod >= 0 ? $"+{_abilityMod}" : _abilityMod.ToString();
            string profStr = Proficiency switch
            {
                SkillProficiencyLevel.Yes => $" + Prof (+{_owner.ProficiencyBonus})",
                SkillProficiencyLevel.Expertise => $" + Expertise (+{_owner.ProficiencyBonus * 2})",
                _ => string.Empty
            };
            string extraStr = _entry.ExtraBonus != 0
                ? $" + Custom ({(_entry.ExtraBonus > 0 ? "+" : "")}{_entry.ExtraBonus})"
                : string.Empty;
            return $"{AbilityShort} ({modStr}){profStr}{extraStr} = {BonusText}";
        }
    }

    public ICommand RollSkillCommand { get; }
    public ICommand CycleProficiencyCommand { get; }
    public ICommand ClearMiscBonusCommand { get; }
}

public sealed class LeftWidgetHostViewModel
{
    public required string WidgetKey { get; init; }
    public required string DisplayName { get; init; }
    public required MainViewModel Owner { get; init; }
    public required bool CanMoveUp { get; init; }
    public required bool CanMoveDown { get; init; }
    public required ICommand MoveUpCommand { get; init; }
    public required ICommand MoveDownCommand { get; init; }
    public required ICommand HideCommand { get; init; }
}

public sealed class HiddenWidgetItem
{
    public required string WidgetKey { get; init; }
    public required string DisplayName { get; init; }
    public required ICommand RestoreCommand { get; init; }
}

public sealed class AbilityRowViewModel : ObservableObject
{
    private bool _isExpanded;
    private bool _isSelectedForVolley;

    public required CustomAbility Ability { get; init; }
    public required string EffectiveDamageText { get; init; }
    public required string EffectiveCritText { get; init; }
    public required string VolleyButtonText { get; init; }
    public required bool ShowVolleyButton { get; init; }

    public required ICommand RollOneCommand { get; init; }
    public required ICommand RollVolleyCommand { get; init; }
    public required ICommand ToggleExpandCommand { get; init; }
    public required ICommand EditCommand { get; init; }
    public required ICommand DuplicateCommand { get; init; }
    public required ICommand DeleteCommand { get; init; }
    public required ICommand SelectForVolleyCommand { get; init; }

    public bool IsExpanded
    {
        get => _isExpanded;
        set => SetProperty(ref _isExpanded, value);
    }

    public bool IsSelectedForVolley
    {
        get => _isSelectedForVolley;
        set => SetProperty(ref _isSelectedForVolley, value);
    }

    public string ManaTag => Ability.ManaCost > 0 ? $"{Ability.ManaCost}M" : "0M";
    public bool HasManaCost => Ability.ManaCost > 0;
}

public sealed class SymphonySpellItemViewModel : ObservableObject
{
    public required SymphonySpell Spell { get; init; }
    public bool CanCastNow { get; set; }
    public required ICommand CastCommand { get; init; }
    public required ICommand EditCommand { get; init; }
    public required ICommand DuplicateCommand { get; init; }
    public required ICommand DeleteCommand { get; init; }

    public string ActionBadge => Spell.ActionType == "Main Action" ? "MAIN ACTION" : Spell.ActionType.ToUpperInvariant();
    public string ManaBadge => $"{Spell.ManaCost}M";
    public bool HasRollFormula => !string.IsNullOrWhiteSpace(Spell.RollFormula);
    public string RollDisplayTag => HasRollFormula ? $"{Spell.RollFormula} {Spell.RollDamageType}" : string.Empty;
}

public sealed class MainViewModel : ObservableObject
{
    private readonly CombatEngine _engine;
    private readonly AbilityLibraryService _libraryService;
    private readonly LayoutPersistenceService _layoutService;
    private readonly SymphonyLibraryService _symphonyService;
    private readonly Func<string, string, bool> _confirmAction;
    private readonly LayoutConfig _layoutConfig;
    private readonly List<CustomAbility> _abilities = [];
    private readonly List<SymphonySpell> _symphonySpells = [];
    private readonly HashSet<Guid> _expandedAbilityIds = [];

    private Guid _selectedVolleyAbilityId;
    private int _selectedTabIndex;
    private bool _isEditLayoutMode;
    private int _incomingHitDamage = 20;

    // Temporary Armor inline add form state
    private bool _isTempArmorFormOpen;
    private string _newTempArmorName = string.Empty;
    private TemporaryArmorKind _newTempArmorKind = TemporaryArmorKind.Custom;
    private int _newTempArmorPercent = 20;
    private int _newTempArmorTurns;

    // Skills tab state
    private string _skillSearchText = string.Empty;
    private bool _skillRollAdvantage;
    private bool _skillRollDisadvantage;
    private AttackRollSquare? _lastSkillRoll;

    // Battle Symphony filters & inline editor
    private int _selectedTierFilter;
    private string _selectedNoteFilter = "All";
    private string _spellSearchText = string.Empty;
    private bool _isSymphonyEditorOpen;
    private string? _editingSymphonySpellId;
    private string _symName = string.Empty;
    private int _symTier = 1;
    private int _symBassCost;
    private int _symTempoCost;
    private int _symTrebleCost;
    private int _symManaCost = 1;
    private string _symActionType = "Bonus Action";
    private string _symRollFormula = string.Empty;
    private string _symRollDamageType = "Thunder";
    private int _symDurationRounds = 1;
    private SymphonySpellMechanic _symMechanic = SymphonySpellMechanic.Standard;
    private string _symEffect = string.Empty;

    // Attack/Spell Creator fields
    private Guid? _editingAbilityId;
    private string _editorName = string.Empty;
    private AbilityCategory _editorCategory = AbilityCategory.Attack;
    private RollMode _editorRollMode = RollMode.AttackRoll;
    private int _editorAttackBonus = 8;
    private int _editorSaveDc = 20;
    private string _editorSaveAbility = "CON";
    private string _editorDamageFormula = "4d6";
    private string _editorDamageType = "Piercing";
    private int _editorCritMinRoll = 20;
    private CriticalRule _editorCritRule = CriticalRule.FractureMaxDice;
    private string _editorRange = "60 ft";
    private int _editorManaCost;
    private string _editorActionType = "Action";
    private bool _editorScalesWithFlautaBuffs = true;
    private bool _editorUsesSpyFluteAmmo;
    private bool _editorExtraAttacksHalfBaseDice = true;
    private string _editorDescription = string.Empty;

    public MainViewModel() : this(new CombatEngine(), new AbilityLibraryService(), new LayoutPersistenceService(), new SymphonyLibraryService(), null)
    {
    }

    public MainViewModel(
        CombatEngine engine,
        AbilityLibraryService libraryService,
        LayoutPersistenceService? layoutService = null,
        SymphonyLibraryService? symphonyService = null,
        Func<string, string, bool>? confirmAction = null)
    {
        _engine = engine;
        _libraryService = libraryService;
        _layoutService = layoutService ?? new LayoutPersistenceService();
        _symphonyService = symphonyService ?? new SymphonyLibraryService();
        _confirmAction = confirmAction ?? DefaultConfirmDialog;
        _layoutConfig = _layoutService.LoadOrCreateDefault();

        _engine.LoadProfile(_layoutConfig.Profile);
        _engine.CurrentHp = _engine.MaxHp;
        _engine.CurrentMana = _engine.MaxMana;

        _abilities.AddRange(_libraryService.LoadOrCreateDefaults());
        _symphonySpells.AddRange(_symphonyService.LoadOrCreateDefaults());
        _selectedVolleyAbilityId = _abilities.FirstOrDefault()?.Id ?? Guid.Empty;

        // Turn, Rest & Edit Layout
        NextTurnCommand = new RelayCommand(() => { _engine.EndTurnAndAdvance(); RefreshAll(); });
        EndBattleCommand = new RelayCommand(() => { _engine.EndBattle(); RefreshAll(); });
        ResetCombatCommand = new RelayCommand(() => { _engine.ResetCombat(); RefreshAll(); });
        ShortRestCommand = new RelayCommand(() => { _engine.TakeShortRest(); RefreshAll(); });
        LongRestCommand = new RelayCommand(() => { _engine.TakeLongRest(); RefreshAll(); });
        RollDodgeCommand = new RelayCommand(() => { _engine.RollDodgeCheck(); RefreshAll(); });
        ToggleEditLayoutCommand = new RelayCommand(() => { IsEditLayoutMode = !IsEditLayoutMode; });
        ResetLayoutCommand = new RelayCommand(ExecuteResetLayout);

        // Vitals & Armor Hit
        AdjustHpCommand = new RelayCommand(p =>
        {
            if (int.TryParse(p?.ToString(), out int d))
            {
                _engine.CurrentHp = Math.Clamp(_engine.CurrentHp + d, 0, _engine.MaxHp);
                RefreshAll();
            }
        });

        AdjustManaCommand = new RelayCommand(p =>
        {
            if (int.TryParse(p?.ToString(), out int d))
            {
                _engine.CurrentMana = Math.Clamp(_engine.CurrentMana + d, -40, _engine.MaxMana);
                RefreshAll();
            }
        });

        TakeIncomingHitCommand = new RelayCommand(p =>
        {
            string kind = p?.ToString() ?? "PR";
            _engine.ApplyIncomingDamage(_incomingHitDamage, kind);
            RefreshAll();
        });

        ToggleTempArmorFormCommand = new RelayCommand(() => { IsTempArmorFormOpen = !IsTempArmorFormOpen; });
        AddTempArmorCommand = new RelayCommand(() =>
        {
            _engine.AddTemporaryArmor(_newTempArmorName, _newTempArmorKind, _newTempArmorPercent, _newTempArmorTurns);
            NewTempArmorName = string.Empty;
            RefreshAll();
        });
        ClearTempArmorsCommand = new RelayCommand(() =>
        {
            _engine.ClearTemporaryArmors();
            RefreshAll();
        });

        ToggleActionUsedCommand = new RelayCommand(() => { _engine.ActionUsed = !_engine.ActionUsed; RefreshAll(); });
        ToggleBonusUsedCommand = new RelayCommand(() => { _engine.BonusActionUsed = !_engine.BonusActionUsed; RefreshAll(); });
        ToggleReactionUsedCommand = new RelayCommand(() => { _engine.ReactionUsed = !_engine.ReactionUsed; RefreshAll(); });

        // Composer's Ear
        RollComposersEarCommand = new RelayCommand(() => { _engine.RollComposersEar(); RefreshAll(); });
        AddBassNoteCommand = new RelayCommand(() => { _engine.AddNote(NoteType.Bass, "Manual"); RefreshAll(); });
        AddTempoNoteCommand = new RelayCommand(() => { _engine.AddNote(NoteType.Tempo, "Manual"); RefreshAll(); });
        AddTrebleNoteCommand = new RelayCommand(() => { _engine.AddNote(NoteType.Treble, "Manual"); RefreshAll(); });
        RemoveNoteSlotCommand = new RelayCommand(p =>
        {
            if (p is NoteSlotItem slot && slot.IsFilled && slot.NoteId.HasValue)
            {
                _engine.RemoveNoteById(slot.NoteId.Value);
                RefreshAll();
            }
        });

        TriggerBassActionCommand = new RelayCommand(() => { _engine.TriggerActionNote(NoteType.Bass); RefreshAll(); });
        TriggerTempoActionCommand = new RelayCommand(() => { _engine.TriggerActionNote(NoteType.Tempo); RefreshAll(); });
        TriggerTrebleActionCommand = new RelayCommand(() => { _engine.TriggerActionNote(NoteType.Treble); RefreshAll(); });

        // Visual Buff Flauta Stackers (4 bars each + per-stack timers!)
        AddTempoStackVisualCommand = new RelayCommand(() => { _engine.CastBuffFlauta(NoteType.Tempo, requireNoteAndMana: false); RefreshAll(); });
        RemoveTempoStackVisualCommand = new RelayCommand(() => { _engine.RemoveFlautaStack(NoteType.Tempo); RefreshAll(); });
        CastTempoStackCommand = new RelayCommand(() => { _engine.CastBuffFlauta(NoteType.Tempo, requireNoteAndMana: true); RefreshAll(); });

        AddTrebleStackVisualCommand = new RelayCommand(() => { _engine.CastBuffFlauta(NoteType.Treble, requireNoteAndMana: false); RefreshAll(); });
        RemoveTrebleStackVisualCommand = new RelayCommand(() => { _engine.RemoveFlautaStack(NoteType.Treble); RefreshAll(); });
        CastTrebleStackCommand = new RelayCommand(() => { _engine.CastBuffFlauta(NoteType.Treble, requireNoteAndMana: true); RefreshAll(); });

        AddBassStackVisualCommand = new RelayCommand(() => { _engine.CastBuffFlauta(NoteType.Bass, requireNoteAndMana: false); RefreshAll(); });
        RemoveBassStackVisualCommand = new RelayCommand(() => { _engine.RemoveFlautaStack(NoteType.Bass); RefreshAll(); });
        CastBassStackCommand = new RelayCommand(() => { _engine.CastBuffFlauta(NoteType.Bass, requireNoteAndMana: true); RefreshAll(); });

        AdjustManualFullAttacksCommand = new RelayCommand(p =>
        {
            if (int.TryParse(p?.ToString(), out int d)) { _engine.AdjustManualFullExtraAttacks(d); RefreshAll(); }
        });

        AdjustManualHalfAttacksCommand = new RelayCommand(p =>
        {
            if (int.TryParse(p?.ToString(), out int d)) { _engine.AdjustManualHalfExtraAttacks(d); RefreshAll(); }
        });

        // Unified Resonant Quagmire Card Commands
        ToggleQuagmireVisualCommand = new RelayCommand(() =>
        {
            if (_engine.QuagmireActive) _engine.DropResonantQuagmire();
            else _engine.CastResonantQuagmire(spendCost: false);
            RefreshAll();
        });
        CastQuagmireCommand = new RelayCommand(() => { _engine.CastResonantQuagmire(spendCost: true); RefreshAll(); });
        MaintainQuagmireCommand = new RelayCommand(() => { _engine.MaintainResonantQuagmire(); RefreshAll(); });

        DetonateGrandSoloCommand = new RelayCommand(() => { _engine.DetonateGrandSolo(); RefreshAll(); });

        ToggleQuickBuffCommand = new RelayCommand(p =>
        {
            if (p is string name && Enum.TryParse<ActiveBuffKind>(name, out var kind))
            {
                _engine.ToggleQuickBuff(kind);
                RefreshAll();
            }
        });

        RemoveBuffCommand = new RelayCommand(p =>
        {
            if (p is ActiveBuff b) { _engine.RemoveBuffById(b.Id); RefreshAll(); }
            else if (p is Guid id) { _engine.RemoveBuffById(id); RefreshAll(); }
        });

        // Spy Flute & Volley Rolling
        ReloadFluteCommand = new RelayCommand(() => { _engine.ReloadSpyFlute(spendManaAndBonus: true); RefreshAll(); });
        ApplyHarmonicSiphonCommand = new RelayCommand(() => { _engine.ApplyHarmonicSiphon(); RefreshAll(); });

        RollCurrentVolleyCommand = new RelayCommand(() =>
        {
            var ab = GetSelectedVolleyAbility();
            if (ab != null) _engine.RollCustomAbility(ab);
            RefreshAll();
        });

        RollSingleFullAttackCommand = new RelayCommand(() =>
        {
            var ab = GetSelectedVolleyAbility();
            if (ab != null) _engine.RollCustomAbility(ab, overrideFullCount: 1, overrideHalfCount: 0);
            RefreshAll();
        });

        RollSingleHalfAttackCommand = new RelayCommand(() =>
        {
            var ab = GetSelectedVolleyAbility();
            if (ab != null) _engine.RollCustomAbility(ab, overrideFullCount: 0, overrideHalfCount: 1, appendToBoard: true);
            RefreshAll();
        });

        DismissRollSquareCommand = new RelayCommand(p =>
        {
            if (p is AttackRollSquare sq)
            {
                _engine.RemoveRollSquareById(sq.Id);
                RefreshAll();
            }
        });

        ClearRollSquaresCommand = new RelayCommand(() => { _engine.ClearRollSquares(); RefreshAll(); });

        // Creator / Editor
        OpenNewAbilityCreatorCommand = new RelayCommand(() =>
        {
            LoadNewAbilityIntoEditor();
            SelectedTabIndex = 3;
        });

        ResetSkillsCommand = new RelayCommand(() =>
        {
            if (!_confirmAction("Reset Skills", "Are you sure you want to reset all 18 skills to default proficiencies and zero custom bonuses?"))
                return;

            _engine.Skills.Clear();
            _engine.Skills.AddRange(CharacterProfile.CreateDefaultSkills());
            SaveLayoutAndProfile();
            _engine.AddLog(LogCategory.Info, "Reset Skills table to defaults.");
            RefreshAll();
        });

        SaveEditorAbilityCommand = new RelayCommand(SaveEditorAbility);
        CancelEditorCommand = new RelayCommand(() =>
        {
            LoadNewAbilityIntoEditor();
            SelectedTabIndex = 0;
        });
        ResetLibraryDefaultsCommand = new RelayCommand(() =>
        {
            if (!_confirmAction("Restore Default Attacks & Spells", "Are you sure you want to restore the default attacks and spells?\n\nAny custom attacks or edits will be overwritten."))
                return;

            _abilities.Clear();
            _abilities.AddRange(AbilityLibraryService.CreateDefaultMaeveAbilities());
            _libraryService.Save(_abilities);
            _selectedVolleyAbilityId = _abilities.FirstOrDefault()?.Id ?? Guid.Empty;
            _engine.AddLog(LogCategory.Info, "Restored default Maeve attacks & spells library.");
            RefreshAll();
        });

        // Battle Symphony Filters, Editor & Cost Rule
        SetTierFilterCommand = new RelayCommand(p => { if (int.TryParse(p?.ToString(), out int t)) SelectedTierFilter = t; });
        SetNoteFilterCommand = new RelayCommand(p => { if (p is string n) SelectedNoteFilter = n; });
        OpenNewSymphonySpellCommand = new RelayCommand(OpenNewSymphonyEditor);
        SaveSymphonySpellCommand = new RelayCommand(SaveSymphonyEditor);
        CancelSymphonyEditorCommand = new RelayCommand(() => { IsSymphonyEditorOpen = false; });
        RestoreSymphonyDefaultsCommand = new RelayCommand(() =>
        {
            if (!_confirmAction("Restore Default Battle Symphony", "Are you sure you want to restore the default 25 Battle Symphony spells?\n\nAny custom edits or added spells will be overwritten."))
                return;

            _symphonySpells.Clear();
            _symphonySpells.AddRange(BattleSymphonyCatalog.CreateDefaults());
            _symphonyService.Save(_symphonySpells);
            IsSymphonyEditorOpen = false;
            _engine.AddLog(LogCategory.Info, "Restored default 25 Battle Symphony spells.");
            RefreshAll();
        });
        ToggleQuagmirePresetCommand = new RelayCommand(() =>
        {
            _engine.QuagmirePreset = _engine.QuagmirePreset == QuagmireCostPreset.OfficialDmGuide
                ? QuagmireCostPreset.ComboSheetLegacy
                : QuagmireCostPreset.OfficialDmGuide;
            _engine.AddLog(LogCategory.Info, $"Quagmire cost rule: {QuagmirePresetLabel}.");
            RefreshAll();
        });

        ClearLogCommand = new RelayCommand(() => { _engine.ClearLog(); RefreshAll(); });
        CopyLogCommand = new RelayCommand(() =>
        {
            var text = string.Join(Environment.NewLine, _engine.CombatLog.Select(e => $"[{e.Timestamp}] [{e.TurnTag}] {e.Message}"));
            if (!string.IsNullOrEmpty(text))
            {
                Clipboard.SetText(text);
                _engine.AddLog(LogCategory.Info, "Combat log copied to clipboard.");
                RefreshAll();
            }
        });

        LoadNewAbilityIntoEditor();
        RefreshAll();
    }

    // === OBSERVABLE COLLECTIONS ===
    public ObservableCollection<LeftWidgetHostViewModel> VisibleLeftWidgets { get; } = [];
    public ObservableCollection<HiddenWidgetItem> HiddenLeftWidgets { get; } = [];
    public ObservableCollection<AbilityStatViewModel> StatRows { get; } = [];
    public ObservableCollection<SkillRowViewModel> SkillRows { get; } = [];
    public ObservableCollection<NoteSlotItem> NoteSlots { get; } = [];
    public ObservableCollection<AmmoChamberItem> AmmoChambers { get; } = [];
    public ObservableCollection<StackPipItem> TempoPips { get; } = [];
    public ObservableCollection<StackPipItem> TreblePips { get; } = [];
    public ObservableCollection<StackPipItem> BassPips { get; } = [];
    public ObservableCollection<BuffTimerChipViewModel> TempoTimerChips { get; } = [];
    public ObservableCollection<BuffTimerChipViewModel> TrebleTimerChips { get; } = [];
    public ObservableCollection<BuffTimerChipViewModel> BassTimerChips { get; } = [];
    public ObservableCollection<AbilityRowViewModel> AbilityRows { get; } = [];
    public ObservableCollection<AttackRollSquare> RollSquares { get; } = [];
    public ObservableCollection<DamagePart> BoardDamageByType { get; } = [];
    public ObservableCollection<TemporaryArmorItemViewModel> TemporaryArmors { get; } = [];
    public ObservableCollection<ActiveBuff> ActiveBuffs { get; } = [];
    public ObservableCollection<string> ActiveDrawbacks { get; } = [];
    public ObservableCollection<SymphonySpellItemViewModel> FilteredSymphonySpells { get; } = [];
    public ObservableCollection<CombatLogEntry> CombatLog { get; } = [];

    public AbilityCategory[] CategoryOptions { get; } = Enum.GetValues<AbilityCategory>();
    public TemporaryArmorKind[] TempArmorKindOptions { get; } = Enum.GetValues<TemporaryArmorKind>();
    public SkillProficiencyLevel[] SkillProficiencyOptions { get; } = Enum.GetValues<SkillProficiencyLevel>();
    public RollMode[] RollModeOptions { get; } = Enum.GetValues<RollMode>();
    public CriticalRule[] CritRuleOptions { get; } = Enum.GetValues<CriticalRule>();
    public string[] ActionTypeOptions { get; } = ["Action", "Bonus Action", "Reaction", "Free"];
    public string[] SymphonyActionTypeOptions { get; } = ["Bonus Action", "Main Action", "Reaction", "Free"];
    public int[] TierOptions { get; } = [1, 2, 3, 4, 5];
    public SymphonySpellMechanic[] SymphonyMechanicOptions { get; } = Enum.GetValues<SymphonySpellMechanic>();
    public string[] SaveAbilityOptions { get; } = ["CON", "DEX", "STR", "WIS", "INT", "CHA"];

    // === COMMANDS ===
    public ICommand NextTurnCommand { get; }
    public ICommand EndBattleCommand { get; }
    public ICommand ResetCombatCommand { get; }
    public ICommand ShortRestCommand { get; }
    public ICommand LongRestCommand { get; }
    public ICommand RollDodgeCommand { get; }
    public ICommand ToggleEditLayoutCommand { get; }
    public ICommand ResetLayoutCommand { get; }
    public ICommand AdjustHpCommand { get; }
    public ICommand AdjustManaCommand { get; }
    public ICommand TakeIncomingHitCommand { get; }
    public ICommand ToggleTempArmorFormCommand { get; }
    public ICommand AddTempArmorCommand { get; }
    public ICommand ClearTempArmorsCommand { get; }
    public ICommand ToggleActionUsedCommand { get; }
    public ICommand ToggleBonusUsedCommand { get; }
    public ICommand ToggleReactionUsedCommand { get; }
    public ICommand RollComposersEarCommand { get; }
    public ICommand AddBassNoteCommand { get; }
    public ICommand AddTempoNoteCommand { get; }
    public ICommand AddTrebleNoteCommand { get; }
    public ICommand RemoveNoteSlotCommand { get; }
    public ICommand TriggerBassActionCommand { get; }
    public ICommand TriggerTempoActionCommand { get; }
    public ICommand TriggerTrebleActionCommand { get; }
    public ICommand AddTempoStackVisualCommand { get; }
    public ICommand RemoveTempoStackVisualCommand { get; }
    public ICommand CastTempoStackCommand { get; }
    public ICommand AddTrebleStackVisualCommand { get; }
    public ICommand RemoveTrebleStackVisualCommand { get; }
    public ICommand CastTrebleStackCommand { get; }
    public ICommand AddBassStackVisualCommand { get; }
    public ICommand RemoveBassStackVisualCommand { get; }
    public ICommand CastBassStackCommand { get; }
    public ICommand AdjustManualFullAttacksCommand { get; }
    public ICommand AdjustManualHalfAttacksCommand { get; }
    public ICommand ToggleQuagmireVisualCommand { get; }
    public ICommand CastQuagmireCommand { get; }
    public ICommand MaintainQuagmireCommand { get; }
    public ICommand DetonateGrandSoloCommand { get; }
    public ICommand ToggleQuickBuffCommand { get; }
    public ICommand RemoveBuffCommand { get; }
    public ICommand ReloadFluteCommand { get; }
    public ICommand ApplyHarmonicSiphonCommand { get; }
    public ICommand RollCurrentVolleyCommand { get; }
    public ICommand RollSingleFullAttackCommand { get; }
    public ICommand RollSingleHalfAttackCommand { get; }
    public ICommand DismissRollSquareCommand { get; }
    public ICommand ClearRollSquaresCommand { get; }
    public ICommand OpenNewAbilityCreatorCommand { get; }
    public ICommand ResetSkillsCommand { get; }
    public ICommand SaveEditorAbilityCommand { get; }
    public ICommand CancelEditorCommand { get; }
    public ICommand ResetLibraryDefaultsCommand { get; }
    public ICommand SetTierFilterCommand { get; }
    public ICommand SetNoteFilterCommand { get; }
    public ICommand OpenNewSymphonySpellCommand { get; }
    public ICommand SaveSymphonySpellCommand { get; }
    public ICommand CancelSymphonyEditorCommand { get; }
    public ICommand RestoreSymphonyDefaultsCommand { get; }
    public ICommand ToggleQuagmirePresetCommand { get; }
    public ICommand ClearLogCommand { get; }
    public ICommand CopyLogCommand { get; }

    // === EDITABLE LAYOUT PROPERTIES (AUTO-SAVED TO maeve_layout.json!) ===

    public bool IsEditLayoutMode
    {
        get => _isEditLayoutMode;
        set
        {
            if (SetProperty(ref _isEditLayoutMode, value))
            {
                OnPropertyChanged(nameof(EditLayoutButtonText));
            }
        }
    }

    public string EditLayoutButtonText => IsEditLayoutMode ? "✓ Done Layout" : "✎ Edit Layout";

    public double LeftColumnWidth
    {
        get => _layoutConfig.LeftColumnWidth;
        set
        {
            double clamped = Math.Clamp(value, 280, 560);
            if (Math.Abs(_layoutConfig.LeftColumnWidth - clamped) > 0.5)
            {
                _layoutConfig.LeftColumnWidth = clamped;
                OnPropertyChanged();
                OnPropertyChanged(nameof(LeftColumnGridLength));
                SaveLayoutAndProfile();
            }
        }
    }

    public GridLength LeftColumnGridLength
    {
        get => new(_layoutConfig.LeftColumnWidth, GridUnitType.Pixel);
        set => LeftColumnWidth = value.Value;
    }

    public double AttacksColumnWidth
    {
        get => _layoutConfig.AttacksColumnWidth;
        set
        {
            double clamped = Math.Clamp(value, 300, 580);
            if (Math.Abs(_layoutConfig.AttacksColumnWidth - clamped) > 0.5)
            {
                _layoutConfig.AttacksColumnWidth = clamped;
                OnPropertyChanged();
                OnPropertyChanged(nameof(AttacksColumnGridLength));
                SaveLayoutAndProfile();
            }
        }
    }

    public GridLength AttacksColumnGridLength
    {
        get => new(_layoutConfig.AttacksColumnWidth, GridUnitType.Pixel);
        set => AttacksColumnWidth = value.Value;
    }

    public double RollSquareWidth
    {
        get => _layoutConfig.RollSquareWidth;
        set
        {
            double clamped = Math.Clamp(value, 175, 270);
            if (Math.Abs(_layoutConfig.RollSquareWidth - clamped) > 0.5)
            {
                _layoutConfig.RollSquareWidth = clamped;
                OnPropertyChanged();
                SaveLayoutAndProfile();
            }
        }
    }

    public bool HasHiddenWidgets => HiddenLeftWidgets.Count > 0;

    // === BOUND CHARACTER, ARMOR & VITALS PROPERTIES ===

    public int SelectedTabIndex
    {
        get => _selectedTabIndex;
        set => SetProperty(ref _selectedTabIndex, value);
    }

    public int IncomingHitDamage
    {
        get => _incomingHitDamage;
        set => SetProperty(ref _incomingHitDamage, Math.Clamp(value, 0, 9999));
    }

    // === SKILLS TAB PROPERTIES ===
    public string SkillSearchText
    {
        get => _skillSearchText;
        set { if (SetProperty(ref _skillSearchText, value)) RefreshSkills(); }
    }

    public bool SkillRollAdvantage
    {
        get => _skillRollAdvantage;
        set
        {
            if (SetProperty(ref _skillRollAdvantage, value) && value)
                SkillRollDisadvantage = false;
        }
    }

    public bool SkillRollDisadvantage
    {
        get => _skillRollDisadvantage;
        set
        {
            if (SetProperty(ref _skillRollDisadvantage, value) && value)
                SkillRollAdvantage = false;
        }
    }

    public AttackRollSquare? LastSkillRoll
    {
        get => _lastSkillRoll;
        private set
        {
            if (SetProperty(ref _lastSkillRoll, value))
                OnPropertyChanged(nameof(HasLastSkillRoll));
        }
    }

    public bool HasLastSkillRoll => _lastSkillRoll != null;
    public int SkillsProficientCount => _engine.Skills.Count(s => s.Proficiency == SkillProficiencyLevel.Yes);
    public int SkillsExpertiseCount => _engine.Skills.Count(s => s.Proficiency == SkillProficiencyLevel.Expertise);
    public string SkillsSummaryLabel => $"{_engine.Skills.Count} Skills · {SkillsProficientCount} Proficient · {SkillsExpertiseCount} Expertise (Prof +{_engine.ProficiencyBonus})";

    public int MaxHp
    {
        get => _engine.MaxHp;
        set { _engine.MaxHp = Math.Max(1, value); if (_engine.CurrentHp > _engine.MaxHp) _engine.CurrentHp = _engine.MaxHp; SaveLayoutAndProfile(); RefreshAll(); }
    }

    public int CurrentHp
    {
        get => _engine.CurrentHp;
        set { _engine.CurrentHp = Math.Clamp(value, 0, _engine.MaxHp); RefreshAll(); }
    }

    public int MaxMana
    {
        get => _engine.MaxMana;
        set { _engine.MaxMana = Math.Max(1, value); if (_engine.CurrentMana > _engine.MaxMana) _engine.CurrentMana = _engine.MaxMana; SaveLayoutAndProfile(); RefreshAll(); }
    }

    public int CurrentMana
    {
        get => _engine.CurrentMana;
        set { _engine.CurrentMana = Math.Clamp(value, -50, _engine.MaxMana); RefreshAll(); }
    }

    public int PhysicalReductionPercent
    {
        get => _engine.PhysicalReductionPercent;
        set { _engine.PhysicalReductionPercent = Math.Clamp(value, 0, 75); SaveLayoutAndProfile(); RefreshAll(); }
    }

    public int ElementalReductionPercent
    {
        get => _engine.ElementalReductionPercent;
        set { _engine.ElementalReductionPercent = Math.Clamp(value, 0, 75); SaveLayoutAndProfile(); RefreshAll(); }
    }

    public int MagicalReductionPercent
    {
        get => _engine.MagicalReductionPercent;
        set { _engine.MagicalReductionPercent = Math.Clamp(value, 0, 75); SaveLayoutAndProfile(); RefreshAll(); }
    }

    public int EffectivePR => _engine.EffectivePR;
    public int EffectiveER => _engine.EffectiveER;
    public int EffectiveMR => _engine.EffectiveMR;
    public bool HasTemporaryArmors => _engine.TemporaryArmors.Count > 0;

    public bool IsTempArmorFormOpen
    {
        get => _isTempArmorFormOpen;
        set
        {
            if (SetProperty(ref _isTempArmorFormOpen, value))
                OnPropertyChanged(nameof(TempArmorToggleText));
        }
    }

    public string TempArmorToggleText => _isTempArmorFormOpen ? "✕ Close" : "+ Temp";

    public string NewTempArmorName
    {
        get => _newTempArmorName;
        set => SetProperty(ref _newTempArmorName, value);
    }

    public TemporaryArmorKind NewTempArmorKind
    {
        get => _newTempArmorKind;
        set => SetProperty(ref _newTempArmorKind, value);
    }

    public int NewTempArmorPercent
    {
        get => _newTempArmorPercent;
        set => SetProperty(ref _newTempArmorPercent, Math.Clamp(value, 1, 100));
    }

    public int NewTempArmorTurns
    {
        get => _newTempArmorTurns;
        set => SetProperty(ref _newTempArmorTurns, Math.Clamp(value, 0, 50));
    }

    public string EffectivePRTooltip =>
        $"Base {PhysicalReductionPercent}%" +
        (_engine.TempPRBonus > 0 ? $" + Temp {_engine.TempPRBonus}%" : "") +
        (_engine.HasTheFortress ? " + Fortress 30%" : "") +
        $" → Effective {EffectivePR}% (cap 75%)";

    public string EffectiveERTooltip =>
        $"Base {ElementalReductionPercent}%" +
        (_engine.TempERBonus > 0 ? $" + Temp {_engine.TempERBonus}%" : "") +
        (_engine.HasTheFortress ? " + Fortress 30%" : "") +
        $" → Effective {EffectiveER}% (cap 75%)";

    public string EffectiveMRTooltip =>
        $"Base {MagicalReductionPercent}%" +
        (_engine.TempMRBonus > 0 ? $" + Temp {_engine.TempMRBonus}%" : "") +
        (_engine.HasTheFortress ? " + Fortress 30%" : "") +
        $" → Effective {EffectiveMR}% (cap 75%)";

    public string FortressArmorBadge
    {
        get
        {
            var parts = new List<string>();
            if (_engine.HasTheFortress) parts.Add("+30% Fortress");
            if (_engine.TemporaryArmors.Count > 0) parts.Add($"{_engine.TemporaryArmors.Count} Temp");
            return parts.Count > 0 ? $"{string.Join(" · ", parts)} (75% cap)" : "Max 75% (PR/ER/MR)";
        }
    }

    public int ProficiencyBonus
    {
        get => _engine.ProficiencyBonus;
        set { _engine.ProficiencyBonus = Math.Clamp(value, 0, 15); SaveLayoutAndProfile(); RefreshAll(); }
    }

    public int BaseSpeed
    {
        get => _engine.BaseSpeed;
        set { _engine.BaseSpeed = Math.Clamp(value, 5, 120); SaveLayoutAndProfile(); RefreshAll(); }
    }

    public int BaseDodgeBonus
    {
        get => _engine.BaseDodgeBonus;
        set { _engine.BaseDodgeBonus = Math.Clamp(value, -5, 30); SaveLayoutAndProfile(); RefreshAll(); }
    }

    public int AttackModifier
    {
        get => _engine.AttackModifier;
        set { _engine.AttackModifier = Math.Clamp(value, -5, 30); SaveLayoutAndProfile(); RefreshAll(); }
    }

    public int SpellSaveDc
    {
        get => _engine.SpellSaveDc;
        set { _engine.SpellSaveDc = Math.Clamp(value, 5, 40); SaveLayoutAndProfile(); RefreshAll(); }
    }

    public bool UseHpForMana
    {
        get => _engine.UseHpForMana;
        set { _engine.UseHpForMana = value; RefreshAll(); }
    }

    public bool TargetInsideQuagmire
    {
        get => _engine.TargetInsideQuagmire;
        set { _engine.TargetInsideQuagmire = value; RefreshAll(); }
    }

    public bool ForceAttackAdvantage
    {
        get => _engine.ForceAttackAdvantage;
        set { _engine.ForceAttackAdvantage = value; RefreshAll(); }
    }

    // Battle Symphony filters
    public int SelectedTierFilter
    {
        get => _selectedTierFilter;
        set { if (SetProperty(ref _selectedTierFilter, value)) RefreshSpellbook(); }
    }

    public string SelectedNoteFilter
    {
        get => _selectedNoteFilter;
        set { if (SetProperty(ref _selectedNoteFilter, value)) RefreshSpellbook(); }
    }

    public string SpellSearchText
    {
        get => _spellSearchText;
        set { if (SetProperty(ref _spellSearchText, value)) RefreshSpellbook(); }
    }

    // === BATTLE SYMPHONY INLINE EDITOR PROPERTIES ===
    public bool IsSymphonyEditorOpen { get => _isSymphonyEditorOpen; set => SetProperty(ref _isSymphonyEditorOpen, value); }
    public string SymphonyEditorTitle => _editingSymphonySpellId != null ? $"EDIT SYMPHONY SPELL: {SymName}" : "CREATE NEW BATTLE SYMPHONY SPELL";
    public string SymphonySaveButtonText => _editingSymphonySpellId != null ? "Save Rule Changes" : "+ Add Symphony Spell";
    public string SymphonyStoragePath => _symphonyService.StoragePath;
    public int TotalSymphonySpellsCount => _symphonySpells.Count;

    public string SymName { get => _symName; set { if (SetProperty(ref _symName, value)) OnPropertyChanged(nameof(SymphonyEditorTitle)); } }
    public int SymTier { get => _symTier; set => SetProperty(ref _symTier, Math.Clamp(value, 1, 5)); }
    public int SymBassCost { get => _symBassCost; set => SetProperty(ref _symBassCost, Math.Clamp(value, 0, 5)); }
    public int SymTempoCost { get => _symTempoCost; set => SetProperty(ref _symTempoCost, Math.Clamp(value, 0, 5)); }
    public int SymTrebleCost { get => _symTrebleCost; set => SetProperty(ref _symTrebleCost, Math.Clamp(value, 0, 5)); }
    public int SymManaCost { get => _symManaCost; set => SetProperty(ref _symManaCost, Math.Clamp(value, 0, 250)); }
    public string SymActionType { get => _symActionType; set => SetProperty(ref _symActionType, value); }
    public string SymRollFormula { get => _symRollFormula; set { if (SetProperty(ref _symRollFormula, value)) OnPropertyChanged(nameof(SymFormulaPreview)); } }
    public string SymRollDamageType { get => _symRollDamageType; set => SetProperty(ref _symRollDamageType, value); }
    public int SymDurationRounds { get => _symDurationRounds; set => SetProperty(ref _symDurationRounds, Math.Clamp(value, 0, 20)); }
    public SymphonySpellMechanic SymMechanic { get => _symMechanic; set => SetProperty(ref _symMechanic, value); }
    public string SymEffect { get => _symEffect; set => SetProperty(ref _symEffect, value); }

    public string SymFormulaPreview
    {
        get
        {
            if (string.IsNullOrWhiteSpace(_symRollFormula)) return "No automatic dice roll on cast.";
            var parsed = DiceExpressionParser.Parse(_symRollFormula);
            return $"Roll: {parsed.NormalizedFormula} ({parsed.TotalDiceCount} dice) · Avg {parsed.ExpectedAverage:F1} · Max {parsed.MaxPossible}";
        }
    }

    // === CREATOR / EDITOR PROPERTIES ===
    public string EditorHeaderTitle => _editingAbilityId.HasValue ? $"EDITING: {EditorName}" : "CREATE NEW ATTACK OR SPELL";
    public string EditorSaveButtonText => _editingAbilityId.HasValue ? "Save Changes" : "+ Add to Maeve's Sheet";

    public string EditorName { get => _editorName; set { if (SetProperty(ref _editorName, value)) OnPropertyChanged(nameof(EditorHeaderTitle)); } }
    public AbilityCategory EditorCategory { get => _editorCategory; set => SetProperty(ref _editorCategory, value); }
    public RollMode EditorRollMode { get => _editorRollMode; set => SetProperty(ref _editorRollMode, value); }
    public int EditorAttackBonus { get => _editorAttackBonus; set => SetProperty(ref _editorAttackBonus, Math.Clamp(value, -10, 40)); }
    public int EditorSaveDc { get => _editorSaveDc; set => SetProperty(ref _editorSaveDc, Math.Clamp(value, 5, 40)); }
    public string EditorSaveAbility { get => _editorSaveAbility; set => SetProperty(ref _editorSaveAbility, value); }
    public string EditorDamageFormula { get => _editorDamageFormula; set { if (SetProperty(ref _editorDamageFormula, value)) OnPropertyChanged(nameof(EditorFormulaPreview)); } }
    public string EditorDamageType { get => _editorDamageType; set => SetProperty(ref _editorDamageType, value); }
    public int EditorCritMinRoll { get => _editorCritMinRoll; set => SetProperty(ref _editorCritMinRoll, Math.Clamp(value, 2, 20)); }
    public CriticalRule EditorCritRule { get => _editorCritRule; set => SetProperty(ref _editorCritRule, value); }
    public string EditorRange { get => _editorRange; set => SetProperty(ref _editorRange, value); }
    public int EditorManaCost { get => _editorManaCost; set => SetProperty(ref _editorManaCost, Math.Clamp(value, 0, 250)); }
    public string EditorActionType { get => _editorActionType; set => SetProperty(ref _editorActionType, value); }
    public bool EditorScalesWithFlautaBuffs { get => _editorScalesWithFlautaBuffs; set => SetProperty(ref _editorScalesWithFlautaBuffs, value); }
    public bool EditorUsesSpyFluteAmmo { get => _editorUsesSpyFluteAmmo; set => SetProperty(ref _editorUsesSpyFluteAmmo, value); }
    public bool EditorExtraAttacksHalfBaseDice { get => _editorExtraAttacksHalfBaseDice; set => SetProperty(ref _editorExtraAttacksHalfBaseDice, value); }
    public string EditorDescription { get => _editorDescription; set => SetProperty(ref _editorDescription, value); }

    public string EditorFormulaPreview
    {
        get
        {
            var parsed = DiceExpressionParser.Parse(_editorDamageFormula);
            return $"Parsed: {parsed.NormalizedFormula} ({parsed.TotalDiceCount} dice) · Avg {parsed.ExpectedAverage:F1} · Fracture Max Crit {parsed.MaxPossible}";
        }
    }

    public string LibraryStoragePath => _libraryService.StoragePath;

    // === LIVE HUD, TURN TIMERS & GRAND SOLO PROPERTIES ===
    public string TurnBannerLabel => _engine.TurnBannerLabel;
    public string NextTurnButtonLabel => _engine.IsGrandSoloActive
        ? (_engine.GrandSoloTurnNumber < 3 ? $"Next Solo Turn ({_engine.GrandSoloTurnNumber + 1}/3) »" : "Finish & Detonate »")
        : "Next Turn »";
    public string LastTurnTransitionBanner => _engine.LastTurnTransitionBanner;

    public bool IsGrandSoloActive => _engine.IsGrandSoloActive;
    public bool ShowGrandSoloBanner => _engine.IsGrandSoloActive || _engine.GrandSoloBankedDamage > 0;
    public int GrandSoloTurnNumber => _engine.GrandSoloTurnNumber;
    public int GrandSoloBankedDamage => _engine.GrandSoloBankedDamage;
    public int GrandSoloBankedDarts => _engine.GrandSoloBankedDarts;
    public int GrandSoloBankedDice => _engine.GrandSoloBankedDice;
    public int GrandSoloBankedCrits => _engine.GrandSoloBankedCrits;

    public string GrandSoloTurn1Summary => $"T1 (Cyan): {_engine.GrandSoloTurn1Count} hit · {_engine.GrandSoloTurn1Damage} dmg";
    public string GrandSoloTurn2Summary => $"T2 (Pink): {_engine.GrandSoloTurn2Count} hit · {_engine.GrandSoloTurn2Damage} dmg";
    public string GrandSoloTurn3Summary => $"T3 (Gold): {_engine.GrandSoloTurn3Count} hit · {_engine.GrandSoloTurn3Damage} dmg";

    public double HpPercent => _engine.MaxHp > 0 ? Math.Clamp((double)_engine.CurrentHp / _engine.MaxHp * 100.0, 0, 100) : 0;
    public double ManaPercent => _engine.MaxMana > 0 ? Math.Clamp((double)Math.Max(0, _engine.CurrentMana) / _engine.MaxMana * 100.0, 0, 100) : 0;
    public bool HasManaOverflow => _engine.CurrentMana <= 0;
    public string ManaOverflowStatus => _engine.ManaOverflowStatus;

    public bool ActionUsed => _engine.ActionUsed;
    public bool BonusActionUsed => _engine.BonusActionUsed;
    public bool ReactionUsed => _engine.ReactionUsed;

    public int EffectiveDodgeBonus => _engine.EffectiveDodgeBonus;
    public int EffectiveSpeed => _engine.EffectiveSpeed;
    public string SpyFluteAmmoText => $"{_engine.SpyFluteAmmo} / {CombatEngine.SpyFluteMaxAmmo}";

    public int ActiveTempoStacks => _engine.ActiveTempoStacks;
    public int ActiveTrebleStacks => _engine.ActiveTrebleStacks;
    public int ActiveBassStacks => _engine.ActiveBassStacks;
    public int FullAttacksPerAction => _engine.FullAttacksPerAction;
    public int HalfExtraAttacksPerAction => _engine.HalfExtraAttacksPerAction;
    public int EffectiveDartsPerAction => _engine.EffectiveDartsPerAction;

    public string TempoBuffSummary => $"+{ActiveTempoStacks * 2} Extra Attacks (50% base)";
    public string TrebleBuffSummary => $"+{ActiveTrebleStacks * 4}d6 Thunder / hit";
    public string BassBuffSummary => ActiveBassStacks > 0 ? $"STUNNED ON ({ActiveBassStacks} stack)" : "Inactive (Lvl 5 Stun)";

    public bool QuagmireActive => _engine.QuagmireActive;
    public int QuagmireCastCost => _engine.QuagmireCastCost;
    public int QuagmireMaintenanceCost => _engine.QuagmireMaintenanceCost;
    public string QuagmireToggleLabel => _engine.QuagmireActive ? $"ACTIVE · Rd {_engine.QuagmireRoundsActive}" : "OFF";
    public string QuagmirePresetLabel => _engine.QuagmirePreset == QuagmireCostPreset.OfficialDmGuide
        ? "21M / 2M (DM Guide)"
        : "30M / 5M (Combo)";

    public bool HasSharpNote => _engine.HasSharpNote;
    public bool HasFlashStep => _engine.HasFlashStep;
    public bool HasQuickStep => _engine.HasQuickStep;
    public bool HasAccelerando => _engine.HasAccelerando;
    public bool HasTheFortress => _engine.HasTheFortress;

    public int TotalNotesBanked => _engine.Notes.Count;
    public bool BassTriggerUsed => _engine.BassTriggerUsed;
    public bool TempoTriggerUsed => _engine.TempoTriggerUsed;
    public bool TrebleTriggerUsed => _engine.TrebleTriggerUsed;

    public string LastComposerRollBanner => _engine.LastComposerRoll.HasValue && _engine.LastComposerNote.HasValue
        ? $"Last 1d6: {_engine.LastComposerRoll.Value} → {_engine.LastComposerNote.Value}"
        : "Roll 1d6 (1-2 Bass · 3-4 Tempo · 5-6 Treble)";

    // Volley Launcher Live Readouts
    public string SelectedVolleyAbilityName => GetSelectedVolleyAbility()?.Name ?? "Spy Flute Dart";
    public string VolleyButtonLabel =>
        $"⚡ Roll Volley: {EffectiveDartsPerAction} Atk ({FullAttacksPerAction} Full + {HalfExtraAttacksPerAction} × 50% · {_engine.PreviewVolleyTotalDice}d6)";
    public string VolleyMathPreview =>
        $"100% Full ({FullAttacksPerAction}): {_engine.PreviewPrimaryDartDice}d6  |  50% Extra ({HalfExtraAttacksPerAction}): {_engine.PreviewExtraDartDice}d6  ·  Avg {_engine.PreviewVolleyAverageDamage:F0} · Max {_engine.PreviewVolleyMaxDamage}";

    // Dynamic Roll Board Totals (recalculated live whenever ANY missed square is deleted!)
    public bool HasRollSquares => RollSquares.Count > 0;
    public bool HasBoardDamageByType => BoardDamageByType.Count > 0;
    public string RollBatchTitle => RollSquares.Count == 0
        ? "Roll attacks, spells, or saves — click × on any missed roll to subtract it from all totals."
        : $"{_engine.LastRollBatch?.SourceName ?? "Roll Board"}  ·  {RollSquares.Count} Roll(s)  ·  {_engine.BoardTotalDice} Dice  (Click × on misses to subtract)";

    public int RollBatchTotalDamage => _engine.BoardTotalDamage;
    public int RollBatchTotalThunder => _engine.BoardTotalThunder;
    public int RollBatchCrits => _engine.BoardTotalCrits;
    public int RollBatchSiphonHeal => _engine.BoardHarmonicSiphonHeal;

    public string HarmonicSiphonButtonText
    {
        get
        {
            if (!_engine.QuagmireActive) return "♥ Siphon (Zone Off)";
            if (_engine.HarmonicSiphonUsedThisTurn) return "♥ Siphon Used (1/Turn)";
            if (_engine.BoardHarmonicSiphonHeal > 0) return $"♥ Siphon +{_engine.BoardHarmonicSiphonHeal} HP";
            int avg = (int)Math.Floor(_engine.ExtraThunderDicePerDart * 3.5 / 2.0);
            return avg > 0 ? $"♥ Siphon ~+{avg} HP" : "♥ Siphon";
        }
    }

    public bool CanApplyHarmonicSiphon => _engine.QuagmireActive && !_engine.HarmonicSiphonUsedThisTurn;
    public string CastableSpellsCountLabel =>
        $"{_symphonySpells.Count(s => _engine.CanCastSymphonySpell(s))} of {_symphonySpells.Count} castable now";

    public string BuffFlautaBreakdown => MaeveSpellCatalog.BuffFlautaCostBreakdown;
    public string[] BuffFlautaDrawbacks => MaeveSpellCatalog.BuffFlautaDrawbacks;
    public string QuagmireBreakdown => MaeveSpellCatalog.QuagmireCostBreakdown;
    public string[] QuagmireEffects => MaeveSpellCatalog.QuagmireEffects;
    public string[] QuagmireDrawbacks => MaeveSpellCatalog.QuagmireDrawbacks;

    // === HELPER METHODS ===

    private static bool DefaultConfirmDialog(string title, string message) =>
        MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;

    internal void ExecuteRollSave(AbilityStatKind stat)
    {
        _engine.RollSavingThrow(stat);
        RefreshAll();
    }

    internal void ExecuteRollCheck(AbilityStatKind stat)
    {
        _engine.RollAbilityCheck(stat);
        RefreshAll();
    }

    internal void ExecuteRollSkill(SkillEntry skill)
    {
        LastSkillRoll = _engine.RollSkillCheck(skill, advantage: SkillRollAdvantage, disadvantage: SkillRollDisadvantage);
        RefreshAll();
    }

    internal void OnStatsOrProfileChanged()
    {
        SaveLayoutAndProfile();
        RefreshAll();
    }

    private void SaveLayoutAndProfile()
    {
        _layoutConfig.Profile = _engine.ExportProfile();
        _layoutService.Save(_layoutConfig);
    }

    private void MoveLeftWidget(string key, int direction)
    {
        var visibleKeys = _layoutConfig.LeftWidgetOrder.Where(k => !_layoutConfig.HiddenLeftWidgets.Contains(k)).ToList();
        int visIdx = visibleKeys.IndexOf(key);
        int targetVisIdx = visIdx + direction;
        if (visIdx < 0 || targetVisIdx < 0 || targetVisIdx >= visibleKeys.Count) return;

        string swapKey = visibleKeys[targetVisIdx];
        int i1 = _layoutConfig.LeftWidgetOrder.IndexOf(key);
        int i2 = _layoutConfig.LeftWidgetOrder.IndexOf(swapKey);
        if (i1 >= 0 && i2 >= 0)
        {
            (_layoutConfig.LeftWidgetOrder[i1], _layoutConfig.LeftWidgetOrder[i2]) =
                (_layoutConfig.LeftWidgetOrder[i2], _layoutConfig.LeftWidgetOrder[i1]);
            SaveLayoutAndProfile();
            RebuildLeftWidgets();
        }
    }

    private void HideLeftWidget(string key)
    {
        if (!_layoutConfig.HiddenLeftWidgets.Contains(key))
        {
            _layoutConfig.HiddenLeftWidgets.Add(key);
            SaveLayoutAndProfile();
            RebuildLeftWidgets();
        }
    }

    private void RestoreLeftWidget(string key)
    {
        if (_layoutConfig.HiddenLeftWidgets.Remove(key))
        {
            SaveLayoutAndProfile();
            RebuildLeftWidgets();
        }
    }

    private void ExecuteResetLayout()
    {
        _layoutConfig.LeftColumnWidth = 355;
        _layoutConfig.AttacksColumnWidth = 385;
        _layoutConfig.RollSquareWidth = 200;
        _layoutConfig.LeftWidgetOrder = [.. LeftWidgetKeys.DefaultOrder];
        _layoutConfig.HiddenLeftWidgets.Clear();
        SaveLayoutAndProfile();
        RebuildLeftWidgets();
        OnPropertyChanged(nameof(LeftColumnWidth));
        OnPropertyChanged(nameof(LeftColumnGridLength));
        OnPropertyChanged(nameof(AttacksColumnWidth));
        OnPropertyChanged(nameof(AttacksColumnGridLength));
        OnPropertyChanged(nameof(RollSquareWidth));
    }

    private void RebuildLeftWidgets()
    {
        var visible = _layoutConfig.LeftWidgetOrder.Where(k => !_layoutConfig.HiddenLeftWidgets.Contains(k)).ToList();
        VisibleLeftWidgets.Clear();
        for (int i = 0; i < visible.Count; i++)
        {
            string key = visible[i];
            VisibleLeftWidgets.Add(new LeftWidgetHostViewModel
            {
                WidgetKey = key,
                DisplayName = LeftWidgetKeys.GetDisplayName(key),
                Owner = this,
                CanMoveUp = i > 0,
                CanMoveDown = i < visible.Count - 1,
                MoveUpCommand = new RelayCommand(() => MoveLeftWidget(key, -1)),
                MoveDownCommand = new RelayCommand(() => MoveLeftWidget(key, +1)),
                HideCommand = new RelayCommand(() => HideLeftWidget(key))
            });
        }

        HiddenLeftWidgets.Clear();
        foreach (string key in _layoutConfig.HiddenLeftWidgets)
        {
            string captured = key;
            HiddenLeftWidgets.Add(new HiddenWidgetItem
            {
                WidgetKey = captured,
                DisplayName = LeftWidgetKeys.GetDisplayName(captured),
                RestoreCommand = new RelayCommand(() => RestoreLeftWidget(captured))
            });
        }

        OnPropertyChanged(nameof(HasHiddenWidgets));
    }

    private CustomAbility? GetSelectedVolleyAbility() =>
        _abilities.FirstOrDefault(a => a.Id == _selectedVolleyAbilityId) ?? _abilities.FirstOrDefault();

    private void LoadNewAbilityIntoEditor()
    {
        _editingAbilityId = null;
        EditorName = "";
        EditorCategory = AbilityCategory.Attack;
        EditorRollMode = RollMode.AttackRoll;
        EditorAttackBonus = _engine.AttackModifier;
        EditorSaveDc = _engine.SpellSaveDc;
        EditorSaveAbility = "CON";
        EditorDamageFormula = "4d6";
        EditorDamageType = "Piercing";
        EditorCritMinRoll = 20;
        EditorCritRule = CriticalRule.FractureMaxDice;
        EditorRange = "60 ft";
        EditorManaCost = 0;
        EditorActionType = "Action";
        EditorScalesWithFlautaBuffs = true;
        EditorUsesSpyFluteAmmo = false;
        EditorExtraAttacksHalfBaseDice = true;
        EditorDescription = "";
        OnPropertyChanged(nameof(EditorHeaderTitle));
        OnPropertyChanged(nameof(EditorSaveButtonText));
    }

    private void LoadAbilityIntoEditor(CustomAbility ability)
    {
        _editingAbilityId = ability.Id;
        EditorName = ability.Name;
        EditorCategory = ability.Category;
        EditorRollMode = ability.RollMode;
        EditorAttackBonus = ability.AttackBonus;
        EditorSaveDc = ability.SaveDc;
        EditorSaveAbility = ability.SaveAbility;
        EditorDamageFormula = ability.DamageFormula;
        EditorDamageType = ability.DamageType;
        EditorCritMinRoll = ability.CritMinRoll;
        EditorCritRule = ability.CritRule;
        EditorRange = ability.Range;
        EditorManaCost = ability.ManaCost;
        EditorActionType = ability.ActionType;
        EditorScalesWithFlautaBuffs = ability.ScalesWithFlautaBuffs;
        EditorUsesSpyFluteAmmo = ability.UsesSpyFluteAmmo;
        EditorExtraAttacksHalfBaseDice = ability.ExtraAttacksHalfBaseDice;
        EditorDescription = ability.Description;
        OnPropertyChanged(nameof(EditorHeaderTitle));
        OnPropertyChanged(nameof(EditorSaveButtonText));
        SelectedTabIndex = 3;
    }

    private void SaveEditorAbility()
    {
        string cleanName = string.IsNullOrWhiteSpace(EditorName) ? "Custom Attack" : EditorName.Trim();
        var parsed = DiceExpressionParser.Parse(EditorDamageFormula);

        if (_editingAbilityId.HasValue)
        {
            var existing = _abilities.FirstOrDefault(a => a.Id == _editingAbilityId.Value);
            if (existing != null)
            {
                existing.Name = cleanName;
                existing.Category = EditorCategory;
                existing.RollMode = EditorRollMode;
                existing.AttackBonus = EditorAttackBonus;
                existing.SaveDc = EditorSaveDc;
                existing.SaveAbility = EditorSaveAbility;
                existing.DamageFormula = parsed.NormalizedFormula;
                existing.DamageType = string.IsNullOrWhiteSpace(EditorDamageType) ? "Damage" : EditorDamageType.Trim();
                existing.CritMinRoll = EditorCritMinRoll;
                existing.CritRule = EditorCritRule;
                existing.Range = string.IsNullOrWhiteSpace(EditorRange) ? "Melee" : EditorRange.Trim();
                existing.ManaCost = EditorManaCost;
                existing.ActionType = EditorActionType;
                existing.ScalesWithFlautaBuffs = EditorScalesWithFlautaBuffs;
                existing.UsesSpyFluteAmmo = EditorUsesSpyFluteAmmo;
                existing.ExtraAttacksHalfBaseDice = EditorExtraAttacksHalfBaseDice;
                existing.Description = EditorDescription.Trim();
                _engine.AddLog(LogCategory.Info, $"Updated: {existing.Name} ({existing.DamageFormula}).");
            }
        }
        else
        {
            var created = new CustomAbility
            {
                Name = cleanName,
                Category = EditorCategory,
                RollMode = EditorRollMode,
                AttackBonus = EditorAttackBonus,
                SaveDc = EditorSaveDc,
                SaveAbility = EditorSaveAbility,
                DamageFormula = parsed.NormalizedFormula,
                DamageType = string.IsNullOrWhiteSpace(EditorDamageType) ? "Damage" : EditorDamageType.Trim(),
                CritMinRoll = EditorCritMinRoll,
                CritRule = EditorCritRule,
                Range = string.IsNullOrWhiteSpace(EditorRange) ? "Melee" : EditorRange.Trim(),
                ManaCost = EditorManaCost,
                ActionType = EditorActionType,
                ScalesWithFlautaBuffs = EditorScalesWithFlautaBuffs,
                UsesSpyFluteAmmo = EditorUsesSpyFluteAmmo,
                ExtraAttacksHalfBaseDice = EditorExtraAttacksHalfBaseDice,
                Description = EditorDescription.Trim()
            };
            _abilities.Add(created);
            _selectedVolleyAbilityId = created.Id;
            _engine.AddLog(LogCategory.Info, $"Added {created.Category}: {created.Name} ({created.DamageFormula}).");
        }

        _libraryService.Save(_abilities);
        LoadNewAbilityIntoEditor();
        SelectedTabIndex = 0;
        RefreshAll();
    }

    public void RefreshAll()
    {
        if (VisibleLeftWidgets.Count == 0 && HiddenLeftWidgets.Count == 0)
        {
            RebuildLeftWidgets();
        }

        // 6 Ability Stats & Saving Throws
        StatRows.Clear();
        foreach (var st in _engine.AbilityStats) StatRows.Add(new AbilityStatViewModel(this, st));

        // 18 Editable Skills
        RefreshSkills();

        // 5 Note Slots
        NoteSlots.Clear();
        for (int i = 0; i < CombatEngine.MaxBankedNotes; i++)
        {
            if (i < _engine.Notes.Count)
            {
                var n = _engine.Notes[i];
                NoteSlots.Add(new NoteSlotItem
                {
                    SlotIndex = i + 1,
                    IsFilled = true,
                    NoteId = n.Id,
                    NoteType = n.Type,
                    SourceTooltip = $"{n.Type} ({n.Source}) — Click to discard"
                });
            }
            else
            {
                NoteSlots.Add(new NoteSlotItem { SlotIndex = i + 1, IsFilled = false });
            }
        }

        // 8 Spy Flute Chambers
        AmmoChambers.Clear();
        for (int i = 1; i <= CombatEngine.SpyFluteMaxAmmo; i++)
            AmmoChambers.Add(new AmmoChamberItem { Index = i, IsLoaded = i <= _engine.SpyFluteAmmo });

        // FIXED: ALL 3 Buff Flauta Cards have 4 visual bars!
        FillPips(TempoPips, _engine.ActiveTempoStacks, 4);
        FillPips(TreblePips, _engine.ActiveTrebleStacks, 4);
        FillPips(BassPips, _engine.ActiveBassStacks, 4);

        // Individual Per-Stack 4-Turn Duration Chips
        FillTimerChips(TempoTimerChips, _engine.TempoStacks);
        FillTimerChips(TrebleTimerChips, _engine.TrebleStacks);
        FillTimerChips(BassTimerChips, _engine.BassStacks);

        // Expandable Attacks & Spells Rows
        AbilityRows.Clear();
        foreach (var ab in _abilities)
        {
            var captured = ab;
            string effDmg = ab.DamageFormula;
            if (ab.ScalesWithFlautaBuffs && _engine.ExtraThunderDicePerDart > 0)
                effDmg = $"{ab.DamageFormula} + {_engine.ExtraThunderDicePerDart}d6⚡";

            string effCrit = ab.ScalesWithFlautaBuffs && _engine.IsGrandSoloActive
                ? "18–20 (Max · Adv)"
                : ab.CritLabel;

            bool showVolley = ab.ScalesWithFlautaBuffs && _engine.EffectiveDartsPerAction > 1;
            AbilityRows.Add(new AbilityRowViewModel
            {
                Ability = captured,
                EffectiveDamageText = effDmg,
                EffectiveCritText = effCrit,
                ShowVolleyButton = showVolley,
                VolleyButtonText = $"×{_engine.EffectiveDartsPerAction}",
                IsExpanded = _expandedAbilityIds.Contains(captured.Id),
                IsSelectedForVolley = captured.Id == _selectedVolleyAbilityId,
                RollOneCommand = new RelayCommand(() =>
                {
                    _selectedVolleyAbilityId = captured.Id;
                    _engine.RollCustomAbility(captured, overrideFullCount: 1, overrideHalfCount: 0);
                    RefreshAll();
                }),
                RollVolleyCommand = new RelayCommand(() =>
                {
                    _selectedVolleyAbilityId = captured.Id;
                    _engine.RollCustomAbility(captured);
                    RefreshAll();
                }),
                ToggleExpandCommand = new RelayCommand(() =>
                {
                    if (!_expandedAbilityIds.Add(captured.Id)) _expandedAbilityIds.Remove(captured.Id);
                    RefreshAll();
                }),
                SelectForVolleyCommand = new RelayCommand(() =>
                {
                    _selectedVolleyAbilityId = captured.Id;
                    RefreshAll();
                }),
                EditCommand = new RelayCommand(() => LoadAbilityIntoEditor(captured)),
                DuplicateCommand = new RelayCommand(() =>
                {
                    var copy = captured.Clone();
                    copy.Id = Guid.NewGuid();
                    copy.Name = $"{captured.Name} (Copy)";
                    _abilities.Add(copy);
                    _libraryService.Save(_abilities);
                    RefreshAll();
                }),
                DeleteCommand = new RelayCommand(() =>
                {
                    if (!_confirmAction("Delete Attack / Spell", $"Are you sure you want to delete '{captured.Name}'?"))
                        return;

                    _abilities.RemoveAll(a => a.Id == captured.Id);
                    if (_selectedVolleyAbilityId == captured.Id)
                        _selectedVolleyAbilityId = _abilities.FirstOrDefault()?.Id ?? Guid.Empty;
                    _libraryService.Save(_abilities);
                    _engine.AddLog(LogCategory.Info, $"Deleted '{captured.Name}'.");
                    RefreshAll();
                })
            });
        }

        // Roll Squares & Separated Damage Totals by Type
        RollSquares.Clear();
        foreach (var sq in _engine.RollSquares) RollSquares.Add(sq);

        BoardDamageByType.Clear();
        foreach (var part in _engine.BoardDamageByType) BoardDamageByType.Add(part);

        TemporaryArmors.Clear();
        foreach (var armor in _engine.TemporaryArmors)
        {
            var id = armor.Id;
            string tip = armor.IsCustomType
                ? $"{armor.Name}: {armor.ReductionPercent}% custom temporary armor ({armor.DurationBadge}). Click 'Hit' to reduce incoming damage by {armor.ReductionPercent}%."
                : $"{armor.Name}: +{armor.ReductionPercent}% to {armor.KindTag} ({armor.DurationBadge}). Automatically added to Effective {armor.KindTag} (max 75%).";

            TemporaryArmors.Add(new TemporaryArmorItemViewModel
            {
                ArmorId = id,
                Name = armor.Name,
                Kind = armor.Kind,
                KindTag = armor.KindTag,
                PercentBadge = armor.PercentBadge,
                DurationBadge = armor.DurationBadge,
                IsCustomType = armor.IsCustomType,
                IsExpiringSoon = armor.IsExpiringSoon,
                TooltipText = tip,
                ApplyHitCommand = new RelayCommand(() => { _engine.ApplyIncomingDamageByTemporaryArmor(id, _incomingHitDamage); RefreshAll(); }),
                RemoveCommand = new RelayCommand(() => { _engine.RemoveTemporaryArmorById(id); RefreshAll(); })
            });
        }

        ActiveBuffs.Clear();
        foreach (var b in _engine.ActiveBuffs) ActiveBuffs.Add(b);

        ActiveDrawbacks.Clear();
        foreach (var d in _engine.ActiveDrawbacks) ActiveDrawbacks.Add(d);

        CombatLog.Clear();
        foreach (var entry in _engine.CombatLog) CombatLog.Add(entry);

        RefreshSpellbook();
        OnPropertyChanged(string.Empty);
    }

    private void FillTimerChips(ObservableCollection<BuffTimerChipViewModel> target, IReadOnlyList<ActiveBuff> stacks)
    {
        target.Clear();
        foreach (var b in stacks)
        {
            var id = b.Id;
            target.Add(new BuffTimerChipViewModel
            {
                BuffId = id,
                StackNumber = b.StackNumber,
                RemainingRounds = b.RemainingRounds,
                JustCastThisTurn = b.JustCastThisTurn,
                RemoveCommand = new RelayCommand(() => { _engine.RemoveBuffById(id); RefreshAll(); })
            });
        }
    }

    private static void FillPips(ObservableCollection<StackPipItem> target, int count, int totalSlots)
    {
        target.Clear();
        int slots = Math.Max(totalSlots, count);
        for (int i = 1; i <= slots; i++)
            target.Add(new StackPipItem { Index = i, IsActive = i <= count });
    }

    private void OpenNewSymphonyEditor()
    {
        _editingSymphonySpellId = null;
        SymName = "";
        SymTier = 1;
        SymBassCost = 0;
        SymTempoCost = 1;
        SymTrebleCost = 0;
        SymManaCost = 1;
        SymActionType = "Bonus Action";
        SymRollFormula = "";
        SymRollDamageType = "Thunder";
        SymDurationRounds = 1;
        SymMechanic = SymphonySpellMechanic.Standard;
        SymEffect = "";
        IsSymphonyEditorOpen = true;
        OnPropertyChanged(nameof(SymphonyEditorTitle));
        OnPropertyChanged(nameof(SymphonySaveButtonText));
    }

    private void LoadSymphonySpellIntoEditor(SymphonySpell spell)
    {
        _editingSymphonySpellId = spell.Id;
        SymName = spell.Name;
        SymTier = spell.Tier;
        SymBassCost = spell.BassCost;
        SymTempoCost = spell.TempoCost;
        SymTrebleCost = spell.TrebleCost;
        SymManaCost = spell.ManaCost;
        SymActionType = spell.ActionType;
        SymRollFormula = spell.RollFormula;
        SymRollDamageType = spell.RollDamageType;
        SymDurationRounds = spell.BuffDurationRounds;
        SymMechanic = spell.Mechanic;
        SymEffect = spell.Effect;
        IsSymphonyEditorOpen = true;
        OnPropertyChanged(nameof(SymphonyEditorTitle));
        OnPropertyChanged(nameof(SymphonySaveButtonText));
    }

    private void SaveSymphonyEditor()
    {
        string cleanName = string.IsNullOrWhiteSpace(SymName) ? "Custom Symphony Spell" : SymName.Trim();
        string cleanFormula = string.IsNullOrWhiteSpace(SymRollFormula)
            ? string.Empty
            : DiceExpressionParser.Parse(SymRollFormula).NormalizedFormula;

        if (_editingSymphonySpellId != null)
        {
            var existing = _symphonySpells.FirstOrDefault(s => s.Id == _editingSymphonySpellId);
            if (existing != null)
            {
                existing.Name = cleanName;
                existing.Tier = SymTier;
                existing.TierTitle = SymphonySpell.GetTierTitle(SymTier);
                existing.BassCost = SymBassCost;
                existing.TempoCost = SymTempoCost;
                existing.TrebleCost = SymTrebleCost;
                existing.ManaCost = SymManaCost;
                existing.ActionType = SymActionType;
                existing.RollFormula = cleanFormula;
                existing.RollDamageType = string.IsNullOrWhiteSpace(SymRollDamageType) ? "Thunder" : SymRollDamageType.Trim();
                existing.BuffDurationRounds = SymDurationRounds;
                existing.Mechanic = SymMechanic;
                existing.Effect = SymEffect.Trim();
                _engine.AddLog(LogCategory.Info, $"Updated Battle Symphony spell: {existing.Name} ({existing.NoteCostSummary}, {existing.ManaCost}M).");
            }
        }
        else
        {
            var created = new SymphonySpell
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = cleanName,
                Tier = SymTier,
                TierTitle = SymphonySpell.GetTierTitle(SymTier),
                BassCost = SymBassCost,
                TempoCost = SymTempoCost,
                TrebleCost = SymTrebleCost,
                ManaCost = SymManaCost,
                ActionType = SymActionType,
                RollFormula = cleanFormula,
                RollDamageType = string.IsNullOrWhiteSpace(SymRollDamageType) ? "Thunder" : SymRollDamageType.Trim(),
                BuffDurationRounds = SymDurationRounds,
                Mechanic = SymMechanic,
                Effect = SymEffect.Trim()
            };
            _symphonySpells.Add(created);
            _engine.AddLog(LogCategory.Info, $"Added Battle Symphony spell: {created.Name} ({created.NoteCostSummary}, {created.ManaCost}M).");
        }

        _symphonyService.Save(_symphonySpells);
        IsSymphonyEditorOpen = false;
        RefreshAll();
    }

    private void RefreshSkills()
    {
        SkillRows.Clear();
        string q = _skillSearchText.Trim();
        foreach (var sk in _engine.Skills)
        {
            if (!string.IsNullOrEmpty(q) &&
                !sk.Name.Contains(q, StringComparison.OrdinalIgnoreCase) &&
                !sk.Ability.ToString().Contains(q, StringComparison.OrdinalIgnoreCase) &&
                !sk.Proficiency.ToString().Contains(q, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            int mod = _engine.GetAbilityModifier(sk.Ability);
            SkillRows.Add(new SkillRowViewModel(this, sk, mod));
        }

        OnPropertyChanged(nameof(SkillsSummaryLabel));
        OnPropertyChanged(nameof(SkillsProficientCount));
        OnPropertyChanged(nameof(SkillsExpertiseCount));
    }

    private void RefreshSpellbook()
    {
        FilteredSymphonySpells.Clear();
        string query = _spellSearchText.Trim();

        foreach (var spell in _symphonySpells.OrderBy(s => s.Tier))
        {
            bool canCast = _engine.CanCastSymphonySpell(spell);
            if (_selectedTierFilter == -1 && !canCast) continue;
            if (_selectedTierFilter > 0 && spell.Tier != _selectedTierFilter) continue;
            if (_selectedNoteFilter == "Bass" && spell.BassCost == 0) continue;
            if (_selectedNoteFilter == "Tempo" && spell.TempoCost == 0) continue;
            if (_selectedNoteFilter == "Treble" && spell.TrebleCost == 0) continue;

            if (!string.IsNullOrEmpty(query) &&
                !spell.Name.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !spell.Effect.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !spell.NoteCostSummary.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var captured = spell;
            FilteredSymphonySpells.Add(new SymphonySpellItemViewModel
            {
                Spell = captured,
                CanCastNow = canCast,
                CastCommand = new RelayCommand(() =>
                {
                    bool ok = _engine.CastSymphonySpell(captured);
                    if (ok && captured.Mechanic == SymphonySpellMechanic.GrandSolo)
                    {
                        SelectedTabIndex = 0;
                    }
                    RefreshAll();
                }),
                EditCommand = new RelayCommand(() => LoadSymphonySpellIntoEditor(captured)),
                DuplicateCommand = new RelayCommand(() =>
                {
                    var copy = captured.Clone();
                    copy.Id = Guid.NewGuid().ToString("N");
                    copy.Name = $"{captured.Name} (Copy)";
                    _symphonySpells.Add(copy);
                    _symphonyService.Save(_symphonySpells);
                    RefreshAll();
                }),
                DeleteCommand = new RelayCommand(() =>
                {
                    if (!_confirmAction("Delete Battle Symphony Spell", $"Are you sure you want to delete '{captured.Name}' from Battle Symphony?"))
                        return;

                    _symphonySpells.RemoveAll(s => s.Id == captured.Id);
                    if (_editingSymphonySpellId == captured.Id)
                    {
                        IsSymphonyEditorOpen = false;
                        _editingSymphonySpellId = null;
                    }
                    _symphonyService.Save(_symphonySpells);
                    _engine.AddLog(LogCategory.Info, $"Deleted Battle Symphony spell: {captured.Name}.");
                    RefreshAll();
                })
            });
        }

        OnPropertyChanged(nameof(CastableSpellsCountLabel));
        OnPropertyChanged(nameof(TotalSymphonySpellsCount));
    }
}
