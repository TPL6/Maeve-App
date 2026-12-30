using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MaeveBattleSymphony;
using MaeveBattleSymphony.Data;
using MaeveBattleSymphony.Models;
using MaeveBattleSymphony.Services;
using MaeveBattleSymphony.ViewModels;

if (args.Length >= 1 && args[0] == "--smoke-ui")
{
    string outDir = args.Length >= 2 ? args[1] : Path.Combine(Path.GetTempPath(), "maeve_ui_smoke");
    Directory.CreateDirectory(outDir);
    int uiExit = 0;

    var sta = new Thread(() =>
    {
        var bindingErrors = new List<string>();
        var listener = new CaptureTraceListener(bindingErrors);
        PresentationTraceSources.DataBindingSource.Listeners.Add(listener);
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error | SourceLevels.Warning;

        try
        {
            var app = new App();
            app.InitializeComponent();

            string tempLib = Path.Combine(outDir, "smoke_lib.json");
            string tempLayout = Path.Combine(outDir, "smoke_layout.json");
            string tempSym = Path.Combine(outDir, "smoke_symphony.json");
            if (File.Exists(tempLib)) File.Delete(tempLib);
            if (File.Exists(tempLayout)) File.Delete(tempLayout);
            if (File.Exists(tempSym)) File.Delete(tempSym);

            var engine = new CombatEngine(new DiceService(77));
            var vm = new MainViewModel(engine, new AbilityLibraryService(tempLib), new LayoutPersistenceService(tempLayout), new SymphonyLibraryService(tempSym));

            // Stagger 3 Tempo buffs + 2 Treble buffs across turns so per-stack durations differ (#1: 2t, #2: 3t, #3: 4t)!
            vm.ToggleQuagmireVisualCommand.Execute(null);
            vm.AddTrebleStackVisualCommand.Execute(null); // T1
            vm.AddTempoStackVisualCommand.Execute(null);  // T1
            vm.NextTurnCommand.Execute(null);             // -> T2
            vm.AddTrebleStackVisualCommand.Execute(null); // T2
            vm.AddTempoStackVisualCommand.Execute(null);  // T2
            vm.NextTurnCommand.Execute(null);             // -> T3
            vm.AddTempoStackVisualCommand.Execute(null);  // T3
            vm.NextTurnCommand.Execute(null);             // -> T4: Tempo #1=2t, #2=3t, #3=4t!

            // Bank 5 Tempo notes and cast Grand Solo legitimately from Battle Symphony!
            vm.CurrentMana = 60;
            for (int i = 0; i < 5; i++) vm.AddTempoNoteCommand.Execute(null);
            var gsSpell = BattleSymphonyCatalog.AllSpells.First(s => s.Mechanic == SymphonySpellMechanic.GrandSolo);
            engine.CastSymphonySpell(gsSpell);
            vm.RefreshAll();

            // Play Solo Turn 1 (Cyan): Reload (Bonus) -> Fire 3 darts (to fit all 3 turns visibly!)
            var dart = AbilityLibraryService.CreateDefaultMaeveAbilities().First(a => a.Name == "Spy Flute Dart");
            engine.RollCustomAbility(dart, overrideFullCount: 1, overrideHalfCount: 2); // 3 Cyan T1 squares
            vm.NextTurnCommand.Execute(null); // -> Solo Turn 2 (Magenta)
            vm.ReloadFluteCommand.Execute(null); // Uses Bonus Action!
            engine.RollCustomAbility(dart, overrideFullCount: 1, overrideHalfCount: 2); // 3 Magenta T2 squares
            vm.NextTurnCommand.Execute(null); // -> Solo Turn 3 (Amber)
            vm.ReloadFluteCommand.Execute(null); // Uses Bonus Action!
            engine.RollCustomAbility(dart, overrideFullCount: 1, overrideHalfCount: 2); // 3 Amber T3 squares
            vm.RefreshAll();

            var window = new MainWindow { DataContext = vm };
            window.ShowInTaskbar = false;
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = -32000;
            window.Top = -32000;
            window.Width = 1520;
            window.Height = 940;
            window.Show();
            window.UpdateLayout();

            void Capture(string fileName)
            {
                window.UpdateLayout();
                var rtb = new RenderTargetBitmap(1520, 940, 96, 96, PixelFormats.Pbgra32);
                rtb.Render(window);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(rtb));
                using var fs = File.Create(Path.Combine(outDir, fileName));
                encoder.Save(fs);
            }

            Capture("v4_tab1_grand_solo_3turns.png");

            // Capture Temporary Armor types (Custom + PR boost) with add form open!
            vm.NewTempArmorName = "Fire Ward";
            vm.NewTempArmorKind = TemporaryArmorKind.Custom;
            vm.NewTempArmorPercent = 50;
            vm.NewTempArmorTurns = 3;
            vm.AddTempArmorCommand.Execute(null);
            vm.NewTempArmorName = "Stone Skin";
            vm.NewTempArmorKind = TemporaryArmorKind.PR;
            vm.NewTempArmorPercent = 20;
            vm.NewTempArmorTurns = 2;
            vm.AddTempArmorCommand.Execute(null);
            vm.NewTempArmorName = "Arcane Shell";
            vm.NewTempArmorKind = TemporaryArmorKind.All;
            vm.NewTempArmorPercent = 15;
            vm.NewTempArmorTurns = 0;
            vm.AddTempArmorCommand.Execute(null);
            vm.IsTempArmorFormOpen = true;
            Capture("v11_temp_armor.png");
            vm.IsTempArmorFormOpen = false;

            // Turn on Edit Layout mode & move Mana down so we verify editable UI visually too!
            vm.ToggleEditLayoutCommand.Execute(null);
            var manaWidget = vm.VisibleLeftWidgets.First(w => w.WidgetKey == LeftWidgetKeys.Mana);
            manaWidget.MoveDownCommand.Execute(null);
            manaWidget = vm.VisibleLeftWidgets.First(w => w.WidgetKey == LeftWidgetKeys.Mana);
            manaWidget.MoveDownCommand.Execute(null);
            Capture("v4_tab1_edit_layout.png");

            // Capture Skills tab with a Stealth Expertise roll!
            vm.SelectedTabIndex = 1;
            var stealthRow = vm.SkillRows.First(s => s.Name == "Stealth");
            stealthRow.RollSkillCommand.Execute(null);
            Capture("v5_tab2_skills.png");

            // Also capture Battle Symphony tab with inline rule editor open on Shatter!
            vm.ToggleEditLayoutCommand.Execute(null);
            vm.SelectedTabIndex = 2;
            var shatterRow = vm.FilteredSymphonySpells.First(s => s.Spell.Id == "shatter");
            shatterRow.EditCommand.Execute(null);
            Capture("v4_tab2_symphony_editor.png");

            window.Close();

            Console.WriteLine($"UI Smoke Test complete. Screenshots saved to: {outDir}");
            Console.WriteLine($"WPF DataBinding Warnings/Errors: {bindingErrors.Count}");
            foreach (var err in bindingErrors)
                Console.WriteLine("  [BINDING] " + err);

            if (bindingErrors.Count > 0) uiExit = 2;
        }
        catch (Exception ex)
        {
            Console.WriteLine("[UI SMOKE FAIL] " + ex);
            uiExit = 1;
        }
    });

    sta.SetApartmentState(ApartmentState.STA);
    sta.Start();
    sta.Join();
    return uiExit;
}

int passed = 0;
int failed = 0;

void Assert(bool condition, string name, string detail = "")
{
    if (condition) { passed++; Console.WriteLine($"[PASS] {name}"); }
    else { failed++; Console.WriteLine($"[FAIL] {name} {(string.IsNullOrEmpty(detail) ? "" : $"— {detail}")}"); }
}

// 1. Battle Symphony Catalog & Bass 4-Bar Fix
Assert(BattleSymphonyCatalog.AllSpells.Count == 25, "Battle Symphony has all 25 spells");
string testLib = Path.Combine(Path.GetTempPath(), $"maeve_lib_{Guid.NewGuid():N}.json");
string testLayout = Path.Combine(Path.GetTempPath(), $"maeve_layout_{Guid.NewGuid():N}.json");
string testSym = Path.Combine(Path.GetTempPath(), $"maeve_sym_{Guid.NewGuid():N}.json");
try
{
    var engine = new CombatEngine(new DiceService(42));
    var vm = new MainViewModel(engine, new AbilityLibraryService(testLib), new LayoutPersistenceService(testLayout), new SymphonyLibraryService(testSym));
    Assert(vm.TempoPips.Count == 4 && vm.TreblePips.Count == 4 && vm.BassPips.Count == 4,
        "Bass, Tempo, and Treble Buffs all show 4 visual bars (bug fixed!)");

    // 2. Per-stack 4-turn Flute Buff Durations (3 staggered Tempo stacks!)
    engine.CastBuffFlauta(NoteType.Tempo, requireNoteAndMana: false); // Cast T1
    engine.EndTurnAndAdvance(); // -> T2 (#1 still 4t, cast turn didn't tick)
    engine.CastBuffFlauta(NoteType.Tempo, requireNoteAndMana: false); // Cast T2 (#2)
    engine.EndTurnAndAdvance(); // -> T3 (#1=3t, #2=4t)
    engine.CastBuffFlauta(NoteType.Tempo, requireNoteAndMana: false); // Cast T3 (#3)
    engine.EndTurnAndAdvance(); // -> T4 (#1=2t, #2=3t, #3=4t)

    var tStacks = engine.TempoStacks;
    Assert(tStacks.Count == 3 && tStacks[0].RemainingRounds == 2 && tStacks[1].RemainingRounds == 3 && tStacks[2].RemainingRounds == 4,
        "3 staggered Tempo buffs track exact individual turns (#1: 2t, #2: 3t, #3: 4t)",
        string.Join(", ", tStacks.Select(s => $"#{s.StackNumber}:{s.RemainingRounds}t")));
    Assert(engine.LastTurnTransitionBanner.Contains("#1: 2t") && engine.LastTurnTransitionBanner.Contains("#2: 3t"),
        "Turn-change banner reports individual stack durations");

    // 3. Grand Solo is cast as a Battle Symphony spell -> 3 separate turns, real ammo, Bonus Action reload!
    engine.ResetCombat();
    engine.CastResonantQuagmire(spendCost: false);
    engine.CastBuffFlauta(NoteType.Treble, requireNoteAndMana: false);
    engine.CastBuffFlauta(NoteType.Treble, requireNoteAndMana: false);
    engine.CastBuffFlauta(NoteType.Tempo, requireNoteAndMana: false);
    engine.CastBuffFlauta(NoteType.Tempo, requireNoteAndMana: false);
    for (int i = 0; i < 5; i++) engine.AddNote(NoteType.Tempo);
    var grandSoloSpell = BattleSymphonyCatalog.AllSpells.First(s => s.Mechanic == SymphonySpellMechanic.GrandSolo);
    Assert(engine.CastSymphonySpell(grandSoloSpell), "Cast Grand Solo via Battle Symphony (5 Tempo, 30M)");
    Assert(engine.IsGrandSoloActive && engine.GrandSoloTurnNumber == 1, "Grand Solo starts on Solo Turn 1/3");

    var fluteDart = AbilityLibraryService.CreateDefaultMaeveAbilities().First(a => a.Name == "Spy Flute Dart");
    engine.SpyFluteAmmo = 3; // Only 3 darts loaded!
    // Reload requires Bonus Action -> refills 8/8 and spends Bonus Action!
    Assert(engine.ReloadSpyFlute(spendManaAndBonus: true) && engine.SpyFluteAmmo == 8 && engine.BonusActionUsed,
        "Solo Turn 1: Reload Spy Flute uses Bonus Action & refills 8/8 darts");
    Assert(!engine.ReloadSpyFlute(spendManaAndBonus: true),
        "Reload blocked when Bonus Action is already spent this turn");

    var t1Shots = engine.RollCustomAbility(fluteDart); // Fires 5 darts (1 Full + 4 Extra 50%)
    Assert(t1Shots != null && t1Shots.Count == 5 && engine.SpyFluteAmmo == 3,
        "Solo Turn 1: Fired 5 darts, Spy Flute ammo dropped 8 -> 3");
    Assert(!t1Shots![0].IsHalfDamageExtra && t1Shots.Skip(1).All(s => s.IsHalfDamageExtra),
        "Shot #1 tagged 100% FULL, Shots #2-5 tagged 50% BASE");
    Assert(t1Shots.All(s => s.GrandSoloTurnNumber == 1),
        "Solo Turn 1 squares tagged GrandSoloTurnNumber = 1 (Cyan)");

    // Advance to Solo Turn 2 -> Bonus Action refreshes -> Reload -> Fire 5 darts -> Squares APPEND with Turn 2 (Magenta)!
    engine.EndTurnAndAdvance();
    Assert(engine.GrandSoloTurnNumber == 2 && !engine.BonusActionUsed, "Solo Turn 2/3 refreshed Bonus Action");
    Assert(engine.ReloadSpyFlute(spendManaAndBonus: true) && engine.SpyFluteAmmo == 8, "Solo Turn 2: Reload back to 8/8");
    var t2Shots = engine.RollCustomAbility(fluteDart);
    Assert(t2Shots != null && t2Shots.All(s => s.GrandSoloTurnNumber == 2) && engine.RollSquares.Count == 10,
        "Solo Turn 2 appended 5 Magenta squares alongside Solo Turn 1 (10 total)");

    // 4. Deleting a missed Roll Square dynamically subtracts from ALL totals (Board + Grand Solo Banked + Turn 1!)
    int totalBeforeDelete = engine.BoardTotalDamage;
    int bankedBeforeDelete = engine.GrandSoloBankedDamage;
    int t1BeforeDelete = engine.GrandSoloTurn1Damage;
    var missedSquare = engine.RollSquares[2]; // A Solo T1 square
    Assert(engine.RemoveRollSquareById(missedSquare.Id), "Deleted missed attack square");
    Assert(engine.BoardTotalDamage == totalBeforeDelete - missedSquare.DamageValue,
        "Deleting missed square subtracted from BoardTotalDamage");
    Assert(engine.GrandSoloBankedDamage == bankedBeforeDelete - missedSquare.DamageValue,
        "Deleting missed square subtracted from GrandSoloBankedDamage");
    Assert(engine.GrandSoloTurn1Damage == t1BeforeDelete - missedSquare.DamageValue,
        "Deleting missed square subtracted from Solo Turn 1 total");

    // 5. Stats, Modifiers, Proficiency & Saving Throws
    engine.ProficiencyBonus = 4;
    var chaStat = engine.AbilityStats.First(s => s.Kind == AbilityStatKind.CHA);
    chaStat.Score = 20;
    chaStat.SaveProficient = true;
    Assert(chaStat.Modifier == 5 && chaStat.GetSaveBonus(engine.ProficiencyBonus) == 9,
        "CHA 20 (+5 Mod) + Proficiency (+4) = +9 Saving Throw");
    var strStat = engine.AbilityStats.First(s => s.Kind == AbilityStatKind.STR);
    strStat.Score = 10;
    strStat.SaveProficient = false;
    Assert(strStat.Modifier == 0 && strStat.GetSaveBonus(engine.ProficiencyBonus) == 0,
        "Non-proficient STR 10 Save = +0");
    var saveRoll = engine.RollSavingThrow(AbilityStatKind.CHA);
    Assert(saveRoll.RollCaption == "SAVE" && saveRoll.Title.Contains("CHA"), "CHA Saving Throw rolls onto board");

    // 6. Armor PR / ER / MR % Reduction & The Fortress 75% Cap
    engine.ResetCombat();
    engine.CurrentHp = 90;
    engine.PhysicalReductionPercent = 20;
    int took = engine.ApplyIncomingDamage(50, "PR");
    Assert(took == 40 && engine.CurrentHp == 50, "PR 20% reduces 50 incoming dmg to 40 (HP 90 -> 50)");
    engine.PhysicalReductionPercent = 55;
    engine.ToggleQuickBuff(ActiveBuffKind.TheFortress); // +30% -> capped at 75%!
    Assert(engine.EffectivePR == 75, "55% PR + 30% The Fortress caps cleanly at 75%");

    // 7. Editable Visual Layout Persistence (Reorder Mana below SpyFluteAmmo + Resize Column!)
    vm.RefreshAll();
    vm.LeftColumnWidth = 420;
    vm.RollSquareWidth = 230;
    var manaHost = vm.VisibleLeftWidgets.First(w => w.WidgetKey == LeftWidgetKeys.Mana);
    manaHost.MoveDownCommand.Execute(null); // Swap past Stats
    var reloadedLayout = new LayoutPersistenceService(testLayout).LoadOrCreateDefault();
    Assert(Math.Abs(reloadedLayout.LeftColumnWidth - 420) < 0.1 && Math.Abs(reloadedLayout.RollSquareWidth - 230) < 0.1,
        "Editable column & roll square widths persist cleanly to JSON");
    Assert(reloadedLayout.LeftWidgetOrder.IndexOf(LeftWidgetKeys.Mana) > reloadedLayout.LeftWidgetOrder.IndexOf(LeftWidgetKeys.StatsSaves),
        "Reordered left-panel widget order persists cleanly to JSON");

    // 8. Editable Battle Symphony Rules + Persistence + Dynamic Casting
    var shatterItem = vm.FilteredSymphonySpells.First(s => s.Spell.Id == "shatter");
    shatterItem.EditCommand.Execute(null);
    vm.SymManaCost = 4;
    vm.SymTrebleCost = 2;
    vm.SymRollFormula = "6d6";
    vm.SymEffect = "Patched Shatter: 6d6 Thunder for 2 Treble & 4 Mana!";
    vm.SaveSymphonySpellCommand.Execute(null);

    var reloadedSym = new SymphonyLibraryService(testSym).LoadOrCreateDefaults();
    var patchedShatter = reloadedSym.First(s => s.Id == "shatter");
    Assert(patchedShatter.ManaCost == 4 && patchedShatter.TrebleCost == 2 && patchedShatter.RollFormula == "6d6",
        "Edited Battle Symphony spell saved & reloaded from maeve_symphony.json");

    // Cast edited Shatter and confirm it uses the new 2 Treble, 4 Mana, and 6d6 dice!
    engine.ResetCombat();
    engine.CurrentMana = 20;
    engine.AddNote(NoteType.Treble);
    engine.AddNote(NoteType.Treble);
    Assert(engine.CastSymphonySpell(patchedShatter), "Cast edited Shatter with new 2-Treble cost");
    Assert(engine.CurrentMana == 16 && engine.RollSquares[0].TotalDiceRolled == 6,
        "Edited Shatter deducted 4 Mana and rolled 6d6 dynamically");

    // Add a brand new custom Battle Symphony spell and verify count becomes 26
    vm.OpenNewSymphonySpellCommand.Execute(null);
    vm.SymName = "Harmonic Nova";
    vm.SymTier = 4;
    vm.SymBassCost = 2;
    vm.SymTrebleCost = 2;
    vm.SymManaCost = 12;
    vm.SymRollFormula = "8d6";
    vm.SymRollDamageType = "Thunder";
    vm.SymEffect = "Custom DM homebrew chord.";
    vm.SaveSymphonySpellCommand.Execute(null);
    Assert(vm.TotalSymphonySpellsCount == 26, "Created new custom Battle Symphony spell (26 total)");

    // 9. Delete confirmation dialog prevents accidental Battle Symphony deletion!
    bool allowDelete = false;
    var safeVm = new MainViewModel(
        new CombatEngine(new DiceService(42)),
        new AbilityLibraryService(testLib),
        new LayoutPersistenceService(testLayout),
        new SymphonyLibraryService(testSym),
        (_, _) => allowDelete);

    int beforeCount = safeVm.TotalSymphonySpellsCount;
    var novaItem = safeVm.FilteredSymphonySpells.First(s => s.Spell.Name == "Harmonic Nova");
    novaItem.DeleteCommand.Execute(null); // User clicks "No"
    Assert(safeVm.TotalSymphonySpellsCount == beforeCount, "Clicking 'No' on delete confirmation keeps Battle Symphony spell safe");

    allowDelete = true;
    novaItem = safeVm.FilteredSymphonySpells.First(s => s.Spell.Name == "Harmonic Nova");
    novaItem.DeleteCommand.Execute(null); // User clicks "Yes"
    Assert(safeVm.TotalSymphonySpellsCount == beforeCount - 1, "Clicking 'Yes' on delete confirmation removes Battle Symphony spell");

    // 10. Editable 18-Skill Table (Proficiency No/Yes/Expertise + Direct Bonus Editing + JSON Persistence + Rolling)
    string skillLayoutPath = Path.Combine(Path.GetTempPath(), $"maeve_skills_{Guid.NewGuid():N}.json");
    try
    {
        var skillEngine = new CombatEngine(new DiceService(99));
        var skillVm = new MainViewModel(skillEngine, new AbilityLibraryService(testLib), new LayoutPersistenceService(skillLayoutPath), new SymphonyLibraryService(testSym), (_, _) => true);

        Assert(skillVm.SkillRows.Count == 18, "Skills table has all 18 skills");
        var stealth = skillVm.SkillRows.First(s => s.Name == "Stealth");
        var intimidation = skillVm.SkillRows.First(s => s.Name == "Intimidation");
        var athletics = skillVm.SkillRows.First(s => s.Name == "Athletics");
        Assert(stealth.BonusText == "+12" && stealth.Proficiency == SkillProficiencyLevel.Expertise,
            "Default Stealth matches sheet (+12, Expertise = DEX +4 + 2×4)", stealth.BonusText);
        Assert(intimidation.BonusText == "+9" && intimidation.Proficiency == SkillProficiencyLevel.Yes,
            "Default Intimidation matches sheet (+9, Yes = CHA +5 + 4)", intimidation.BonusText);
        Assert(athletics.BonusText == "-1" && athletics.Proficiency == SkillProficiencyLevel.No,
            "Default Athletics matches sheet (-1, No = STR -1)", athletics.BonusText);

        // Edit Proficiency (Acrobatics: No -> Yes -> +8) and direct Bonus (+15 -> stores +7 custom bonus)
        var acro = skillVm.SkillRows.First(s => s.Name == "Acrobatics");
        acro.Proficiency = SkillProficiencyLevel.Yes;
        acro = skillVm.SkillRows.First(s => s.Name == "Acrobatics");
        Assert(acro.BonusText == "+8", "Changing Acrobatics to Yes updates bonus to +8", acro.BonusText);
        acro.BonusText = "+15";
        acro = skillVm.SkillRows.First(s => s.Name == "Acrobatics");
        Assert(acro.BonusText == "+15" && acro.HasExtraBonus, "Directly editing Acrobatics bonus to +15 works cleanly");

        // Reload from JSON and verify persistence
        var reloadedSkills = new LayoutPersistenceService(skillLayoutPath).LoadOrCreateDefault();
        var savedAcro = reloadedSkills.Profile.Skills.First(s => s.Name == "Acrobatics");
        Assert(savedAcro.Proficiency == SkillProficiencyLevel.Yes && savedAcro.ExtraBonus == 7,
            "Edited Skill proficiency & custom bonus persisted to maeve_layout.json");

        // Roll Stealth skill check
        stealth = skillVm.SkillRows.First(s => s.Name == "Stealth");
        stealth.RollSkillCommand.Execute(null);
        Assert(skillVm.HasLastSkillRoll && skillVm.LastSkillRoll!.Title.Contains("Stealth") && skillVm.LastSkillRoll.RollCaption == "SKILL",
            "Rolling Stealth produces live Skill roll square");

        // 11. End Battle resets turn to 1 and clears notes & combat buffs, while preserving HP, Mana, and Ammo!
        skillEngine.CurrentHp = 43;
        skillEngine.CurrentMana = 17;
        skillEngine.SpyFluteAmmo = 5;
        skillEngine.AddNote(NoteType.Tempo);
        skillEngine.AddNote(NoteType.Treble);
        skillEngine.CastResonantQuagmire(spendCost: false);
        skillEngine.CastBuffFlauta(NoteType.Tempo, requireNoteAndMana: false);
        skillEngine.EndTurnAndAdvance();
        skillEngine.EndTurnAndAdvance(); // Turn 3
        Assert(skillEngine.CurrentTurn == 3 && skillEngine.Notes.Count == 2 && skillEngine.ActiveBuffs.Count > 0,
            "Pre-EndBattle state has Turn 3, 2 Notes, active buffs");

        skillVm.EndBattleCommand.Execute(null);
        Assert(skillEngine.CurrentTurn == 1 && skillEngine.Notes.Count == 0 && skillEngine.ActiveBuffs.Count == 0 && !skillEngine.QuagmireActive,
            "End Battle resets Turn to 1 and clears all Notes & combat buffs");
        Assert(skillEngine.CurrentHp == 43 && skillEngine.CurrentMana == 17 && skillEngine.SpyFluteAmmo == 5,
            "End Battle preserves current HP (43), Mana (17), and Spy Flute Ammo (5)");

        // 12. Separated Damage Types on Attack Squares, Multi-Type Spells (World's End Chord) & Live Board Summary Subtraction
        skillEngine.ResetCombat();
        skillEngine.CastResonantQuagmire(spendCost: false);
        skillEngine.CastBuffFlauta(NoteType.Treble, requireNoteAndMana: false);
        skillEngine.CastBuffFlauta(NoteType.Treble, requireNoteAndMana: false);
        skillEngine.CastBuffFlauta(NoteType.Tempo, requireNoteAndMana: false);
        var spyDart = AbilityLibraryService.CreateDefaultMaeveAbilities().First(a => a.Name == "Spy Flute Dart");
        var rolledDarts = skillEngine.RollCustomAbility(spyDart);
        Assert(rolledDarts != null && rolledDarts.Count == 3, "Rolled 3 buffed Spy Flute darts");
        var firstHit = rolledDarts!.First(s => !s.IsCriticalFail);
        Assert(firstHit.DamageBreakdown.Count == 2 &&
               firstHit.DamageBreakdown.Any(p => p.NormalizedType == "Piercing" && p.Amount > 0) &&
               firstHit.DamageBreakdown.Any(p => p.NormalizedType == "Thunder" && p.Amount > 0),
            "Spy Flute Dart separates Piercing and Thunder damage on each roll square");
        Assert(firstHit.DamageBreakdown.Sum(p => p.Amount) == firstHit.DamageValue,
            "Sum of separated damage types equals square's total DamageValue");

        // Board totals separate Piercing (PR) and Thunder (ER) and subtract cleanly when removing a missed dart
        int piercingBefore = skillEngine.BoardDamageByType.First(p => p.NormalizedType == "Piercing").Amount;
        int thunderBefore = skillEngine.BoardDamageByType.First(p => p.NormalizedType == "Thunder").Amount;
        int dartPiercing = firstHit.DamageBreakdown.First(p => p.NormalizedType == "Piercing").Amount;
        int dartThunder = firstHit.DamageBreakdown.First(p => p.NormalizedType == "Thunder").Amount;
        skillEngine.RemoveRollSquareById(firstHit.Id);
        int piercingAfter = skillEngine.BoardDamageByType.FirstOrDefault(p => p.NormalizedType == "Piercing")?.Amount ?? 0;
        int thunderAfter = skillEngine.BoardDamageByType.FirstOrDefault(p => p.NormalizedType == "Thunder")?.Amount ?? 0;
        Assert(piercingAfter == piercingBefore - dartPiercing && thunderAfter == thunderBefore - dartThunder,
            "Deleting a missed dart subtracts exact Piercing and Thunder amounts from BoardDamageByType");

        // World's End Chord rolls 6d10 Thunder + 6d10 Force independently as two separated types!
        skillEngine.ResetCombat();
        skillEngine.CurrentMana = 60;
        for (int i = 0; i < 5; i++) skillEngine.AddNote(NoteType.Treble);
        var worldsEnd = BattleSymphonyCatalog.AllSpells.First(s => s.Mechanic == SymphonySpellMechanic.WorldsEndChord);
        Assert(skillEngine.CastSymphonySpell(worldsEnd), "Cast World's End Chord (5 Treble, 30M)");
        var weSq = skillEngine.RollSquares[0];
        Assert(weSq.DamageBreakdown.Count == 2 &&
               weSq.DamageBreakdown.Any(p => p.NormalizedType == "Thunder" && p.Amount >= 6) &&
               weSq.DamageBreakdown.Any(p => p.NormalizedType == "Force" && p.Amount >= 6) &&
               weSq.DamageBreakdown.Sum(p => p.Amount) == weSq.DamageValue,
            "World's End Chord separates Thunder (ER) and Force (MR) damage independently");

        // 13. Temporary Armor Types (Custom + PR/ER/MR/All boosts, 75% cap, Custom Hit Mitigation, Turn Expiry, End Battle Clear)
        skillEngine.ResetCombat();
        skillEngine.CurrentHp = 90;
        skillEngine.PhysicalReductionPercent = 15;
        skillEngine.ElementalReductionPercent = 10;
        skillEngine.MagicalReductionPercent = 10;

        skillVm.NewTempArmorName = "Stone Skin";
        skillVm.NewTempArmorKind = TemporaryArmorKind.PR;
        skillVm.NewTempArmorPercent = 25;
        skillVm.NewTempArmorTurns = 2;
        skillVm.AddTempArmorCommand.Execute(null);

        skillVm.NewTempArmorName = "Aura Guard";
        skillVm.NewTempArmorKind = TemporaryArmorKind.All;
        skillVm.NewTempArmorPercent = 10;
        skillVm.NewTempArmorTurns = 0; // infinite until removed or End Battle
        skillVm.AddTempArmorCommand.Execute(null);

        Assert(skillEngine.EffectivePR == 50 && skillEngine.EffectiveER == 20 && skillEngine.EffectiveMR == 20,
            "Temporary PR (+25%) and All (+10%) boost Effective PR/ER/MR accurately (50/20/20)",
            $"PR={skillEngine.EffectivePR}, ER={skillEngine.EffectiveER}, MR={skillEngine.EffectiveMR}");

        int prTook = skillEngine.ApplyIncomingDamage(40, "PR");
        Assert(prTook == 20 && skillEngine.CurrentHp == 70, "Incoming PR hit uses temporary PR boost (40 dmg - 50% = 20)");

        // Custom standalone temporary armor type (Fire Ward 50%, 1 turn) + 100% Immunity check
        var fireWard = skillEngine.AddTemporaryArmor("Fire Ward", TemporaryArmorKind.Custom, 50, durationRounds: 1);
        skillVm.RefreshAll();
        var fireWardVm = skillVm.TemporaryArmors.First(a => a.ArmorId == fireWard.Id);
        skillVm.IncomingHitDamage = 30;
        fireWardVm.ApplyHitCommand.Execute(null);
        Assert(skillEngine.CurrentHp == 55, "Custom Fire Ward (50%) reduces 30 incoming hit to 15 (HP 70 -> 55)", $"HP={skillEngine.CurrentHp}");

        var frostImmune = skillEngine.AddTemporaryArmor("Frost Immunity", TemporaryArmorKind.Custom, 100, durationRounds: 0);
        int immuneTook = skillEngine.ApplyIncomingDamageByTemporaryArmor(frostImmune.Id, 60);
        Assert(immuneTook == 0 && skillEngine.CurrentHp == 55, "100% Custom temporary armor blocks all damage (0 dmg taken)");

        // Turn progression: cast turn doesn't tick, next turn expires 1-turn Fire Ward & decrements 2-turn Stone Skin, keeps ∞ Aura Guard!
        skillEngine.EndTurnAndAdvance(); // Cast turn clears JustAddedThisTurn (Fire Ward 1t, Stone Skin 2t)
        Assert(skillEngine.TemporaryArmors.Any(a => a.Name == "Fire Ward") && skillEngine.TemporaryArmors.Any(a => a.Name == "Stone Skin"),
            "Fracture cast-turn rule preserves newly added timed temporary armors on first turn advance");
        skillEngine.EndTurnAndAdvance(); // Fire Ward expires (1->0), Stone Skin ticks (2->1)
        Assert(!skillEngine.TemporaryArmors.Any(a => a.Name == "Fire Ward") &&
               skillEngine.TemporaryArmors.First(a => a.Name == "Stone Skin").RemainingRounds == 1 &&
               skillEngine.TemporaryArmors.Any(a => a.Name == "Aura Guard"),
            "1-turn Fire Ward expired on schedule while Stone Skin ticked to 1t and ∞ Aura Guard remained");

        // End Battle clears all temporary armor while preserving base PR/ER/MR and HP!
        skillVm.EndBattleCommand.Execute(null);
        Assert(skillEngine.TemporaryArmors.Count == 0 && skillEngine.PhysicalReductionPercent == 15 && skillEngine.EffectivePR == 15 && skillEngine.CurrentHp == 55,
            "End Battle clears temporary armor types while keeping permanent PR/ER/MR and current HP intact");
    }
    finally
    {
        if (File.Exists(skillLayoutPath)) File.Delete(skillLayoutPath);
    }
}
finally
{
    if (File.Exists(testLib)) File.Delete(testLib);
    if (File.Exists(testLayout)) File.Delete(testLayout);
    if (File.Exists(testSym)) File.Delete(testSym);
}

Console.WriteLine();
Console.WriteLine($"=== TEST SUMMARY: {passed} passed, {failed} failed ===");
return failed == 0 ? 0 : 1;

sealed class CaptureTraceListener(List<string> sink) : TraceListener
{
    public override void Write(string? message) { if (!string.IsNullOrWhiteSpace(message)) sink.Add(message); }
    public override void WriteLine(string? message) { if (!string.IsNullOrWhiteSpace(message)) sink.Add(message); }
}
