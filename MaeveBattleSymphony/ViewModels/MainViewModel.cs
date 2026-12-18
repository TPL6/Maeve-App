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

    public string CategoryBadge => Ability.Category.ToString().ToUpperInvariant();
    public string ManaTag => Ability.ManaCost > 0 ? $"{Ability.ManaCost}M" : "0M";
    public bool HasManaCost => Ability.ManaCost > 0;
}

public sealed class SymphonySpellItemViewModel : ObservableObject
{
    public required SymphonySpell Spell { get; init; }
    public bool CanCastNow { get; set; }
    public required ICommand CastCommand { get; init; }

    public string ActionBadge => Spell.ActionType == "Main Action" ? "MAIN ACTION" : "BONUS";
    public string ManaBadge => $"{Spell.ManaCost}M";
    public bool HasRollFormula => !string.IsNullOrWhiteSpace(Spell.RollFormula);
}

public sealed class MainViewModel : ObservableObject
{
    private readonly CombatEngine _engine;
    private readonly AbilityLibraryService _libraryService;
    private readonly List<CustomAbility> _abilities = [];
    private readonly HashSet<Guid> _expandedAbilityIds = [];

    private Guid _selectedVolleyAbilityId;
    private int _selectedTabIndex;
    private int _customAttackCount = 5;

    // Battle Symphony filters
    private int _selectedTierFilter;
    private string _selectedNoteFilter = "All";
    private string _spellSearchText = string.Empty;

    // Attack/Spell Creator form fields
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

    public MainViewModel() : this(new CombatEngine(), new AbilityLibraryService())
    {
    }

    public MainViewModel(CombatEngine engine, AbilityLibraryService libraryService)
    {
        _engine = engine;
        _libraryService = libraryService;

        _abilities.AddRange(_libraryService.LoadOrCreateDefaults());
        _selectedVolleyAbilityId = _abilities.FirstOrDefault()?.Id ?? Guid.Empty;

        // Turn / Rest / Vitals commands
        NextTurnCommand = new RelayCommand(() => { _engine.EndTurnAndAdvance(); RefreshAll(); });
        ResetCombatCommand = new RelayCommand(() => { _engine.ResetCombat(); RefreshAll(); });
        ShortRestCommand = new RelayCommand(() => { _engine.TakeShortRest(); RefreshAll(); });
        LongRestCommand = new RelayCommand(() => { _engine.TakeLongRest(); RefreshAll(); });
        RollDodgeCommand = new RelayCommand(() => { _engine.RollDodgeCheck(); RefreshAll(); });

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

        ToggleActionUsedCommand = new RelayCommand(() => { _engine.ActionUsed = !_engine.ActionUsed; RefreshAll(); });
        ToggleBonusUsedCommand = new RelayCommand(() => { _engine.BonusActionUsed = !_engine.BonusActionUsed; RefreshAll(); });
        ToggleReactionUsedCommand = new RelayCommand(() => { _engine.ReactionUsed = !_engine.ReactionUsed; RefreshAll(); });

        // Composer's Ear Note Bank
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

        // Visual Buff Flauta Stackers (+ / - free visual, and Cast w/ Note + 1M)
        AddTempoStackVisualCommand = new RelayCommand(() => { _engine.CastBuffFlauta(NoteType.Tempo, requireNoteAndMana: false); RefreshAll(); });
        RemoveTempoStackVisualCommand = new RelayCommand(() => { _engine.RemoveFlautaStack(NoteType.Tempo); RefreshAll(); });
        CastTempoStackCommand = new RelayCommand(() => { _engine.CastBuffFlauta(NoteType.Tempo, requireNoteAndMana: true); RefreshAll(); });

        AddTrebleStackVisualCommand = new RelayCommand(() => { _engine.CastBuffFlauta(NoteType.Treble, requireNoteAndMana: false); RefreshAll(); });
        RemoveTrebleStackVisualCommand = new RelayCommand(() => { _engine.RemoveFlautaStack(NoteType.Treble); RefreshAll(); });
        CastTrebleStackCommand = new RelayCommand(() => { _engine.CastBuffFlauta(NoteType.Treble, requireNoteAndMana: true); RefreshAll(); });

        AddBassStackVisualCommand = new RelayCommand(() => { _engine.CastBuffFlauta(NoteType.Bass, requireNoteAndMana: false); RefreshAll(); });
        RemoveBassStackVisualCommand = new RelayCommand(() => { _engine.RemoveFlautaStack(NoteType.Bass); RefreshAll(); });
        CastBassStackCommand = new RelayCommand(() => { _engine.CastBuffFlauta(NoteType.Bass, requireNoteAndMana: true); RefreshAll(); });

        AdjustManualExtraAttacksCommand = new RelayCommand(p =>
        {
            if (int.TryParse(p?.ToString(), out int d))
            {
                _engine.AdjustManualExtraAttacks(d);
                RefreshAll();
            }
        });

        // Quagmire & Grand Solo & Quick Buff Chips
        ToggleQuagmireVisualCommand = new RelayCommand(() =>
        {
            if (_engine.QuagmireActive) _engine.DropResonantQuagmire();
            else _engine.CastResonantQuagmire(spendCost: false);
            RefreshAll();
        });
        CastQuagmireCommand = new RelayCommand(() => { _engine.CastResonantQuagmire(spendCost: true); RefreshAll(); });
        MaintainQuagmireCommand = new RelayCommand(() => { _engine.MaintainResonantQuagmire(); RefreshAll(); });

        ToggleGrandSoloVisualCommand = new RelayCommand(() => { _engine.TriggerGrandSolo(requireCost: false); RefreshAll(); });
        TriggerGrandSoloCommand = new RelayCommand(() => { _engine.TriggerGrandSolo(requireCost: true); RefreshAll(); });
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
            if (p is ActiveBuff b)
            {
                _engine.RemoveBuffById(b.Id);
                RefreshAll();
            }
        });

        // Spy Flute & Multi-Attack Volley Launcher
        ReloadFluteCommand = new RelayCommand(() => { _engine.ReloadSpyFlute(spendMana: true); RefreshAll(); });
        ApplyHarmonicSiphonCommand = new RelayCommand(() => { _engine.ApplyHarmonicSiphon(); RefreshAll(); });

        RollCurrentVolleyCommand = new RelayCommand(() =>
        {
            var ab = GetSelectedVolleyAbility();
            if (ab != null) _engine.RollCustomAbility(ab, overrideAttackCount: _engine.EffectiveDartsPerAction, ignoreAmmo: false);
            RefreshAll();
        });

        RollGrandSoloBarrageCommand = new RelayCommand(() =>
        {
            var ab = GetSelectedVolleyAbility();
            if (ab != null)
            {
                int total = _engine.PreviewGrandSoloThreeTurnDarts;
                _engine.RollCustomAbility(ab, overrideAttackCount: total, ignoreAmmo: false, isGrandSoloMultiTurnBarrage: true);
            }
            RefreshAll();
        });

        RollCustomCountCommand = new RelayCommand(p =>
        {
            var ab = GetSelectedVolleyAbility();
            if (ab == null) return;
            int count = p != null && int.TryParse(p.ToString(), out int preset) ? preset : _customAttackCount;
            bool isMultiTurn = count >= _engine.EffectiveDartsPerAction * 2 && _engine.EffectiveDartsPerAction >= 3;
            _engine.RollCustomAbility(ab, overrideAttackCount: count, ignoreAmmo: true, isGrandSoloMultiTurnBarrage: isMultiTurn);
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

        // Creator / Editor commands
        OpenNewAbilityCreatorCommand = new RelayCommand(() =>
        {
            LoadNewAbilityIntoEditor();
            SelectedTabIndex = 2; // Creator tab
        });

        SaveEditorAbilityCommand = new RelayCommand(SaveEditorAbility);
        CancelEditorCommand = new RelayCommand(() =>
        {
            LoadNewAbilityIntoEditor();
            SelectedTabIndex = 0;
        });
        ResetLibraryDefaultsCommand = new RelayCommand(() =>
        {
            _abilities.Clear();
            _abilities.AddRange(AbilityLibraryService.CreateDefaultMaeveAbilities());
            _libraryService.Save(_abilities);
            _selectedVolleyAbilityId = _abilities.FirstOrDefault()?.Id ?? Guid.Empty;
            _engine.AddLog(LogCategory.Info, "Restored default Maeve attacks & spells library.");
            RefreshAll();
        });

        // Battle Symphony Filters & Cost Rule
        SetTierFilterCommand = new RelayCommand(p => { if (int.TryParse(p?.ToString(), out int t)) SelectedTierFilter = t; });
        SetNoteFilterCommand = new RelayCommand(p => { if (p is string n) SelectedNoteFilter = n; });
        ToggleQuagmirePresetCommand = new RelayCommand(() =>
        {
            _engine.QuagmirePreset = _engine.QuagmirePreset == QuagmireCostPreset.OfficialDmGuide
                ? QuagmireCostPreset.ComboSheetLegacy
                : QuagmireCostPreset.OfficialDmGuide;
            _engine.AddLog(LogCategory.Info, $"Quagmire cost rule switched to {QuagmirePresetLabel}.");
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

    // === COLLECTIONS ===
    public ObservableCollection<NoteSlotItem> NoteSlots { get; } = [];
    public ObservableCollection<AmmoChamberItem> AmmoChambers { get; } = [];
    public ObservableCollection<StackPipItem> TempoPips { get; } = [];
    public ObservableCollection<StackPipItem> TreblePips { get; } = [];
    public ObservableCollection<StackPipItem> BassPips { get; } = [];
    public ObservableCollection<AbilityRowViewModel> AbilityRows { get; } = [];
    public ObservableCollection<AttackRollSquare> RollSquares { get; } = [];
    public ObservableCollection<ActiveBuff> ActiveBuffs { get; } = [];
    public ObservableCollection<string> ActiveDrawbacks { get; } = [];
    public ObservableCollection<SymphonySpellItemViewModel> FilteredSymphonySpells { get; } = [];
    public ObservableCollection<CombatLogEntry> CombatLog { get; } = [];

    // Combo options for Creator dropdowns
    public AbilityCategory[] CategoryOptions { get; } = Enum.GetValues<AbilityCategory>();
    public RollMode[] RollModeOptions { get; } = Enum.GetValues<RollMode>();
    public CriticalRule[] CritRuleOptions { get; } = Enum.GetValues<CriticalRule>();
    public string[] ActionTypeOptions { get; } = ["Action", "Bonus Action", "Reaction", "Free"];
    public string[] SaveAbilityOptions { get; } = ["CON", "DEX", "STR", "WIS", "INT", "CHA"];

    // === COMMANDS ===
    public ICommand NextTurnCommand { get; }
    public ICommand ResetCombatCommand { get; }
    public ICommand ShortRestCommand { get; }
    public ICommand LongRestCommand { get; }
    public ICommand RollDodgeCommand { get; }
    public ICommand AdjustHpCommand { get; }
    public ICommand AdjustManaCommand { get; }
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
    public ICommand AdjustManualExtraAttacksCommand { get; }
    public ICommand ToggleQuagmireVisualCommand { get; }
    public ICommand CastQuagmireCommand { get; }
    public ICommand MaintainQuagmireCommand { get; }
    public ICommand ToggleGrandSoloVisualCommand { get; }
    public ICommand TriggerGrandSoloCommand { get; }
    public ICommand DetonateGrandSoloCommand { get; }
    public ICommand ToggleQuickBuffCommand { get; }
    public ICommand RemoveBuffCommand { get; }
    public ICommand ReloadFluteCommand { get; }
    public ICommand ApplyHarmonicSiphonCommand { get; }
    public ICommand RollCurrentVolleyCommand { get; }
    public ICommand RollGrandSoloBarrageCommand { get; }
    public ICommand RollCustomCountCommand { get; }
    public ICommand DismissRollSquareCommand { get; }
    public ICommand ClearRollSquaresCommand { get; }
    public ICommand OpenNewAbilityCreatorCommand { get; }
    public ICommand SaveEditorAbilityCommand { get; }
    public ICommand CancelEditorCommand { get; }
    public ICommand ResetLibraryDefaultsCommand { get; }
    public ICommand SetTierFilterCommand { get; }
    public ICommand SetNoteFilterCommand { get; }
    public ICommand ToggleQuagmirePresetCommand { get; }
    public ICommand ClearLogCommand { get; }
    public ICommand CopyLogCommand { get; }

    // === BOUND PROPERTIES ===
    public int SelectedTabIndex
    {
        get => _selectedTabIndex;
        set => SetProperty(ref _selectedTabIndex, value);
    }

    public int CustomAttackCount
    {
        get => _customAttackCount;
        set => SetProperty(ref _customAttackCount, Math.Clamp(value, 1, 30));
    }

    public int MaxHp
    {
        get => _engine.MaxHp;
        set { _engine.MaxHp = Math.Max(1, value); if (_engine.CurrentHp > _engine.MaxHp) _engine.CurrentHp = _engine.MaxHp; RefreshAll(); }
    }

    public int CurrentHp
    {
        get => _engine.CurrentHp;
        set { _engine.CurrentHp = Math.Clamp(value, 0, _engine.MaxHp); RefreshAll(); }
    }

    public int MaxMana
    {
        get => _engine.MaxMana;
        set { _engine.MaxMana = Math.Max(1, value); if (_engine.CurrentMana > _engine.MaxMana) _engine.CurrentMana = _engine.MaxMana; RefreshAll(); }
    }

    public int CurrentMana
    {
        get => _engine.CurrentMana;
        set { _engine.CurrentMana = Math.Clamp(value, -50, _engine.MaxMana); RefreshAll(); }
    }

    public int BaseSpeed
    {
        get => _engine.BaseSpeed;
        set { _engine.BaseSpeed = Math.Clamp(value, 5, 120); RefreshAll(); }
    }

    public int BaseDodgeBonus
    {
        get => _engine.BaseDodgeBonus;
        set { _engine.BaseDodgeBonus = Math.Clamp(value, -5, 30); RefreshAll(); }
    }

    public int AttackModifier
    {
        get => _engine.AttackModifier;
        set { _engine.AttackModifier = Math.Clamp(value, -5, 30); RefreshAll(); }
    }

    public int SpellSaveDc
    {
        get => _engine.SpellSaveDc;
        set { _engine.SpellSaveDc = Math.Clamp(value, 5, 40); RefreshAll(); }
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

    // === CREATOR / EDITOR PROPERTIES ===
    public string EditorHeaderTitle => _editingAbilityId.HasValue
        ? $"EDITING: {EditorName}"
        : "CREATE NEW ATTACK OR SPELL";

    public string EditorSaveButtonText => _editingAbilityId.HasValue
        ? "Save Changes"
        : "+ Add to Maeve's Sheet";

    public string EditorName
    {
        get => _editorName;
        set { if (SetProperty(ref _editorName, value)) OnPropertyChanged(nameof(EditorHeaderTitle)); }
    }

    public AbilityCategory EditorCategory
    {
        get => _editorCategory;
        set => SetProperty(ref _editorCategory, value);
    }

    public RollMode EditorRollMode
    {
        get => _editorRollMode;
        set => SetProperty(ref _editorRollMode, value);
    }

    public int EditorAttackBonus
    {
        get => _editorAttackBonus;
        set => SetProperty(ref _editorAttackBonus, Math.Clamp(value, -10, 40));
    }

    public int EditorSaveDc
    {
        get => _editorSaveDc;
        set => SetProperty(ref _editorSaveDc, Math.Clamp(value, 5, 40));
    }

    public string EditorSaveAbility
    {
        get => _editorSaveAbility;
        set => SetProperty(ref _editorSaveAbility, value);
    }

    public string EditorDamageFormula
    {
        get => _editorDamageFormula;
        set
        {
            if (SetProperty(ref _editorDamageFormula, value))
                OnPropertyChanged(nameof(EditorFormulaPreview));
        }
    }

    public string EditorDamageType
    {
        get => _editorDamageType;
        set => SetProperty(ref _editorDamageType, value);
    }

    public int EditorCritMinRoll
    {
        get => _editorCritMinRoll;
        set => SetProperty(ref _editorCritMinRoll, Math.Clamp(value, 2, 20));
    }

    public CriticalRule EditorCritRule
    {
        get => _editorCritRule;
        set => SetProperty(ref _editorCritRule, value);
    }

    public string EditorRange
    {
        get => _editorRange;
        set => SetProperty(ref _editorRange, value);
    }

    public int EditorManaCost
    {
        get => _editorManaCost;
        set => SetProperty(ref _editorManaCost, Math.Clamp(value, 0, 250));
    }

    public string EditorActionType
    {
        get => _editorActionType;
        set => SetProperty(ref _editorActionType, value);
    }

    public bool EditorScalesWithFlautaBuffs
    {
        get => _editorScalesWithFlautaBuffs;
        set => SetProperty(ref _editorScalesWithFlautaBuffs, value);
    }

    public bool EditorUsesSpyFluteAmmo
    {
        get => _editorUsesSpyFluteAmmo;
        set => SetProperty(ref _editorUsesSpyFluteAmmo, value);
    }

    public bool EditorExtraAttacksHalfBaseDice
    {
        get => _editorExtraAttacksHalfBaseDice;
        set => SetProperty(ref _editorExtraAttacksHalfBaseDice, value);
    }

    public string EditorDescription
    {
        get => _editorDescription;
        set => SetProperty(ref _editorDescription, value);
    }

    public string EditorFormulaPreview
    {
        get
        {
            var parsed = DiceExpressionParser.Parse(_editorDamageFormula);
            return $"Parsed: {parsed.NormalizedFormula} ({parsed.TotalDiceCount} dice) · Avg {parsed.ExpectedAverage:F1} · Fracture Max Crit {parsed.MaxPossible}";
        }
    }

    public string LibraryStoragePath => _libraryService.StoragePath;

    // === DERIVED HUD & STATUS PROPERTIES ===
    public string TurnBannerLabel => _engine.TurnBannerLabel;
    public bool IsGrandSoloActive => _engine.IsGrandSoloActive;
    public bool ShowGrandSoloBanner => _engine.IsGrandSoloActive || _engine.GrandSoloBankedDamage > 0;
    public int GrandSoloTurnNumber => _engine.GrandSoloTurnNumber;
    public int GrandSoloBankedDamage => _engine.GrandSoloBankedDamage;
    public int GrandSoloBankedDarts => _engine.GrandSoloBankedDarts;
    public int GrandSoloBankedDice => _engine.GrandSoloBankedDice;
    public int GrandSoloBankedCrits => _engine.GrandSoloBankedCrits;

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
    public int ManualExtraAttacks => _engine.ManualExtraAttacks;
    public int ExtraAttacksCount => _engine.ExtraAttacksCount;
    public int EffectiveDartsPerAction => _engine.EffectiveDartsPerAction;
    public int ExtraThunderDicePerDart => _engine.ExtraThunderDicePerDart;

    public string TempoBuffSummary => $"+{ActiveTempoStacks * 2} Extra Attacks (50% base)";
    public string TrebleBuffSummary => $"+{ActiveTrebleStacks * 4}d6 Thunder / hit";
    public string BassBuffSummary => ActiveBassStacks > 0 ? $"STUNNED ON ({ActiveBassStacks} stack)" : "Inactive (Lvl 5 Stun)";

    public bool QuagmireActive => _engine.QuagmireActive;
    public int QuagmireCastCost => _engine.QuagmireCastCost;
    public int QuagmireMaintenanceCost => _engine.QuagmireMaintenanceCost;
    public string QuagmireToggleLabel => _engine.QuagmireActive ? $"ACTIVE · Rd {_engine.QuagmireRoundsActive}" : "OFF";
    public string QuagmirePresetLabel => _engine.QuagmirePreset == QuagmireCostPreset.OfficialDmGuide
        ? "DM Guide (21M / 2M)"
        : "Combo Sheet (30M / 5M)";

    public bool HasSharpNote => _engine.HasSharpNote;
    public bool HasFlashStep => _engine.HasFlashStep;
    public bool HasQuickStep => _engine.HasQuickStep;
    public bool HasAccelerando => _engine.HasAccelerando;
    public bool HasTheFortress => _engine.HasTheFortress;

    public int TotalNotesBanked => _engine.Notes.Count;
    public int TempoCount => _engine.TempoCount;
    public bool CanTriggerGrandSoloWithNotes => _engine.TempoCount >= 5;
    public bool BassTriggerUsed => _engine.BassTriggerUsed;
    public bool TempoTriggerUsed => _engine.TempoTriggerUsed;
    public bool TrebleTriggerUsed => _engine.TrebleTriggerUsed;

    public string LastComposerRollBanner => _engine.LastComposerRoll.HasValue && _engine.LastComposerNote.HasValue
        ? $"Last 1d6: {_engine.LastComposerRoll.Value} → {_engine.LastComposerNote.Value}"
        : "Roll 1d6 (1-2 Bass · 3-4 Tempo · 5-6 Treble)";

    // Volley Launcher Live Readouts
    public string SelectedVolleyAbilityName => GetSelectedVolleyAbility()?.Name ?? "Spy Flute Dart";
    public string VolleyButtonLabel => $"⚡ Roll {EffectiveDartsPerAction} Attacks ({_engine.PreviewVolleyTotalDice}d6)";
    public string GrandSoloBarrageButtonLabel =>
        $"★ Grand Solo 3×{EffectiveDartsPerAction} = {_engine.PreviewGrandSoloThreeTurnDarts} Attacks ({_engine.PreviewGrandSoloThreeTurnDice}d6)";
    public string VolleyMathPreview =>
        $"1st: {_engine.PreviewPrimaryDartDice}d6  |  Extra ×{Math.Max(0, EffectiveDartsPerAction - 1)}: {_engine.PreviewExtraDartDice}d6  ·  Avg {_engine.PreviewVolleyAverageDamage:F0} · Max {_engine.PreviewVolleyMaxDamage}  (3-Turn Max: {_engine.PreviewGrandSoloThreeTurnDice * 6})";

    // Roll Squares Summary Header
    public bool HasRollSquares => RollSquares.Count > 0;
    public string RollBatchTitle => _engine.LastRollBatch == null
        ? "Click any attack's die button or roll a multi-attack volley to see each Roll & Damage square here."
        : $"{_engine.LastRollBatch.SourceName}  ·  {_engine.LastRollBatch.AttackCount} Roll(s)  ·  {_engine.LastRollBatch.TotalDice} Dice";

    public int RollBatchTotalDamage => _engine.LastRollBatch?.TotalDamage ?? 0;
    public int RollBatchTotalThunder => _engine.LastRollBatch?.TotalThunder ?? 0;
    public int RollBatchCrits => _engine.LastRollBatch?.CritsCount ?? 0;
    public int RollBatchSiphonHeal => _engine.LastRollBatch?.HarmonicSiphonHeal ?? 0;

    public string HarmonicSiphonButtonText
    {
        get
        {
            if (!_engine.QuagmireActive) return "♥ Siphon (Zone Off)";
            if (_engine.HarmonicSiphonUsedThisTurn) return "♥ Siphon Used";
            if (_engine.LastEligibleSiphonHeal > 0) return $"♥ Siphon +{_engine.LastEligibleSiphonHeal} HP";
            int avg = (int)Math.Floor(_engine.ExtraThunderDicePerDart * 3.5 / 2.0);
            return avg > 0 ? $"♥ Siphon ~+{avg} HP" : "♥ Siphon";
        }
    }

    public bool CanApplyHarmonicSiphon => _engine.QuagmireActive && !_engine.HarmonicSiphonUsedThisTurn;
    public string CastableSpellsCountLabel =>
        $"{BattleSymphonyCatalog.AllSpells.Count(s => _engine.CanCastSymphonySpell(s))} of {BattleSymphonyCatalog.AllSpells.Count} castable with current notes";

    public string BuffFlautaBreakdown => MaeveSpellCatalog.BuffFlautaCostBreakdown;
    public string[] BuffFlautaDrawbacks => MaeveSpellCatalog.BuffFlautaDrawbacks;
    public string QuagmireBreakdown => MaeveSpellCatalog.QuagmireCostBreakdown;
    public string[] QuagmireEffects => MaeveSpellCatalog.QuagmireEffects;
    public string[] QuagmireDrawbacks => MaeveSpellCatalog.QuagmireDrawbacks;

    // === INTERNAL HELPERS ===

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
        SelectedTabIndex = 2;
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
                _engine.AddLog(LogCategory.Info, $"Updated ability: {existing.Name} ({existing.DamageFormula}).");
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
            _engine.AddLog(LogCategory.Info, $"Added new {created.Category}: {created.Name} ({created.DamageFormula}).");
        }

        _libraryService.Save(_abilities);
        LoadNewAbilityIntoEditor();
        SelectedTabIndex = 0;
        RefreshAll();
    }

    public void RefreshAll()
    {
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

        // Visual Buff Stack Pips (4 pips each)
        FillPips(TempoPips, _engine.ActiveTempoStacks, 4);
        FillPips(TreblePips, _engine.ActiveTrebleStacks, 4);
        FillPips(BassPips, _engine.ActiveBassStacks, 3);

        // Expandable Attacks & Spells Rows
        AbilityRows.Clear();
        foreach (var ab in _abilities)
        {
            var captured = ab;
            string effDmg = ab.DamageFormula;
            if (ab.ScalesWithFlautaBuffs && _engine.ExtraThunderDicePerDart > 0)
            {
                effDmg = $"{ab.DamageFormula} + {_engine.ExtraThunderDicePerDart}d6⚡";
            }

            string effCrit = ab.CritLabel;
            if (ab.ScalesWithFlautaBuffs && _engine.IsGrandSoloActive)
            {
                effCrit = "18–20 (Max · Adv)";
            }

            bool showVolley = ab.ScalesWithFlautaBuffs && _engine.EffectiveDartsPerAction > 1;
            var row = new AbilityRowViewModel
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
                    _engine.RollCustomAbility(captured, overrideAttackCount: 1, ignoreAmmo: false);
                    RefreshAll();
                }),
                RollVolleyCommand = new RelayCommand(() =>
                {
                    _selectedVolleyAbilityId = captured.Id;
                    _engine.RollCustomAbility(captured, overrideAttackCount: _engine.EffectiveDartsPerAction, ignoreAmmo: false);
                    RefreshAll();
                }),
                ToggleExpandCommand = new RelayCommand(() =>
                {
                    if (!_expandedAbilityIds.Add(captured.Id))
                        _expandedAbilityIds.Remove(captured.Id);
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
                    _abilities.RemoveAll(a => a.Id == captured.Id);
                    if (_selectedVolleyAbilityId == captured.Id)
                        _selectedVolleyAbilityId = _abilities.FirstOrDefault()?.Id ?? Guid.Empty;
                    _libraryService.Save(_abilities);
                    RefreshAll();
                })
            };
            AbilityRows.Add(row);
        }

        // Roll Squares
        RollSquares.Clear();
        foreach (var sq in _engine.RollSquares) RollSquares.Add(sq);

        // Active Buffs, Drawbacks, Combat Log
        ActiveBuffs.Clear();
        foreach (var b in _engine.ActiveBuffs) ActiveBuffs.Add(b);

        ActiveDrawbacks.Clear();
        foreach (var d in _engine.ActiveDrawbacks) ActiveDrawbacks.Add(d);

        CombatLog.Clear();
        foreach (var entry in _engine.CombatLog) CombatLog.Add(entry);

        RefreshSpellbook();
        OnPropertyChanged(string.Empty);
    }

    private static void FillPips(ObservableCollection<StackPipItem> target, int count, int totalSlots)
    {
        target.Clear();
        int slots = Math.Max(totalSlots, count);
        for (int i = 1; i <= slots; i++)
            target.Add(new StackPipItem { Index = i, IsActive = i <= count });
    }

    private void RefreshSpellbook()
    {
        FilteredSymphonySpells.Clear();
        string query = _spellSearchText.Trim();

        foreach (var spell in BattleSymphonyCatalog.AllSpells)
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
                    _engine.CastSymphonySpell(captured);
                    RefreshAll();
                })
            });
        }

        OnPropertyChanged(nameof(CastableSpellsCountLabel));
    }
}
