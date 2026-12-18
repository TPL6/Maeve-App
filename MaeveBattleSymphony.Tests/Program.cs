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

            string tempLib = Path.Combine(outDir, "smoke_library.json");
            if (File.Exists(tempLib)) File.Delete(tempLib);
            var engine = new CombatEngine(new DiceService(77));
            var lib = new AbilityLibraryService(tempLib);
            var vm = new MainViewModel(engine, lib);

            // Set up a rich live combat state: 2x Tempo, 2x Treble, Quagmire ON, Grand Solo ON, roll 15 darts (186d6)!
            vm.AddTempoStackVisualCommand.Execute(null);
            vm.AddTempoStackVisualCommand.Execute(null);
            vm.AddTrebleStackVisualCommand.Execute(null);
            vm.AddTrebleStackVisualCommand.Execute(null);
            vm.ToggleQuagmireVisualCommand.Execute(null);
            vm.ToggleGrandSoloVisualCommand.Execute(null);
            vm.AddTempoNoteCommand.Execute(null);
            vm.AddTrebleNoteCommand.Execute(null);
            vm.AddBassNoteCommand.Execute(null);
            vm.RollGrandSoloBarrageCommand.Execute(null);

            // Expand first attack row so user sees the expanded controls too, or keep compact like screenshot
            var window = new MainWindow { DataContext = vm };
            window.ShowInTaskbar = false;
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = -32000;
            window.Top = -32000;
            window.Width = 1480;
            window.Height = 920;
            window.Show();
            window.UpdateLayout();

            void Capture(string fileName)
            {
                window.UpdateLayout();
                var rtb = new RenderTargetBitmap(1480, 920, 96, 96, PixelFormats.Pbgra32);
                rtb.Render(window);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(rtb));
                using var fs = File.Create(Path.Combine(outDir, fileName));
                encoder.Save(fs);
            }

            vm.SelectedTabIndex = 0;
            Capture("v3_tab1_combat_hub_15darts.png");

            vm.SelectedTabIndex = 1;
            Capture("v3_tab2_battle_symphony.png");

            vm.SelectedTabIndex = 2;
            Capture("v3_tab3_creator.png");

            vm.SelectedTabIndex = 3;
            Capture("v3_tab4_log_rules.png");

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
    if (condition)
    {
        passed++;
        Console.WriteLine($"[PASS] {name}");
    }
    else
    {
        failed++;
        Console.WriteLine($"[FAIL] {name} {(string.IsNullOrEmpty(detail) ? "" : $"— {detail}")}");
    }
}

// 1. Battle Symphony Catalog Completeness
Assert(BattleSymphonyCatalog.AllSpells.Count == 25, "Battle Symphony has all 25 spells");
Assert(BattleSymphonyCatalog.AllSpells.Count(s => s.Tier == 1) == 3, "Tier 1 Solos = 3");
Assert(BattleSymphonyCatalog.AllSpells.Count(s => s.Tier == 2) == 6, "Tier 2 Duets = 6");
Assert(BattleSymphonyCatalog.AllSpells.Count(s => s.Tier == 3) == 10, "Tier 3 Trios = 10");
Assert(BattleSymphonyCatalog.AllSpells.Count(s => s.Tier == 4) == 3, "Tier 4 Quartet = 3");
Assert(BattleSymphonyCatalog.AllSpells.Count(s => s.Tier == 5) == 3, "Tier 5 Finale = 3");

// 2. Flexible Dice Expression Parser
var p1 = DiceExpressionParser.Parse("4d6");
Assert(p1.TotalDiceCount == 4 && p1.MaxPossible == 24 && Math.Abs(p1.ExpectedAverage - 14.0) < 0.01, "Parser: 4d6 avg 14, max 24");
var p2 = DiceExpressionParser.Parse("6d10 + 6d10 + 5");
Assert(p2.TotalDiceCount == 12 && p2.FlatBonus == 5 && p2.MaxPossible == 125, "Parser: 6d10+6d10+5 max 125");
var pHalf = DiceExpressionParser.ScaleDiceCount(p1, 0.5);
Assert(pHalf.TotalDiceCount == 2 && pHalf.NormalizedFormula == "2d6", "Parser: 50% scale of 4d6 -> 2d6");
var critMax = DiceExpressionParser.Roll(new DiceService(1), p1, isCrit: true, CriticalRule.FractureMaxDice);
Assert(critMax.Total == 24, "Fracture Crit Max Dice: 4d6 crit = 24");
var critX2 = DiceExpressionParser.Roll(new DiceService(1), new ParsedDiceExpression([(1, 6)], 4, "1d6+4"), isCrit: true, CriticalRule.MultiplierX2);
Assert(critX2.Total >= 10 && critX2.Total <= 20 && critX2.Total % 2 == 0, "Multiplier x2 Crit works cleanly");

// 3. Visual Buff Flauta Stackers & Extra Attacks
var engine = new CombatEngine(new DiceService(42));
Assert(engine.EffectiveDartsPerAction == 1, "Base attacks per turn = 1");
engine.CastBuffFlauta(NoteType.Tempo, requireNoteAndMana: false);
Assert(engine.ActiveTempoStacks == 1 && engine.EffectiveDartsPerAction == 3, "1× Tempo Buff visual stack → 3 attacks");
engine.CastBuffFlauta(NoteType.Tempo, requireNoteAndMana: false);
Assert(engine.ActiveTempoStacks == 2 && engine.EffectiveDartsPerAction == 5, "2× Tempo Buff visual stack → 5 attacks");
engine.AdjustManualExtraAttacks(1);
Assert(engine.EffectiveDartsPerAction == 6, "Manual +1 Extra Attack → 6 attacks");
engine.AdjustManualExtraAttacks(-1);
Assert(engine.EffectiveDartsPerAction == 5, "Manual -1 Extra Attack → back to 5 attacks");

engine.CastBuffFlauta(NoteType.Treble, requireNoteAndMana: false);
engine.CastBuffFlauta(NoteType.Treble, requireNoteAndMana: false);
engine.CastResonantQuagmire(spendCost: false);
Assert(engine.ExtraThunderDicePerDart == 10, "2× Treble (+8d6) + Quagmire (+2d6) = 10d6 Thunder/dart");
Assert(engine.PreviewVolleyTotalDice == 62, "5-dart volley = 14d6 + 4×12d6 = 62d6");
Assert(engine.PreviewGrandSoloThreeTurnDarts == 15 && engine.PreviewGrandSoloThreeTurnDice == 186,
    "3-Turn Grand Solo preview = 15 darts / 186d6");
Assert(engine.PreviewGrandSoloThreeTurnDice * 6 == 1116, "186d6 Max Damage = 1,116");

// 4. 1-Click 15-Dart Grand Solo Barrage produces 15 individual Roll Squares totaling 186d6!
var fluteDart = AbilityLibraryService.CreateDefaultMaeveAbilities().First(a => a.Name == "Spy Flute Dart");
engine.TriggerGrandSolo(requireCost: false);
var barrage = engine.RollCustomAbility(fluteDart, overrideAttackCount: 15, ignoreAmmo: false, isGrandSoloMultiTurnBarrage: true);
Assert(barrage != null && barrage.AttackCount == 15, "Grand Solo Barrage produced 15 individual Roll Squares");
Assert(barrage!.TotalDice == 186, "Grand Solo Barrage rolled exact 186d6 (3×14d6 + 12×12d6)",
    $"Got {barrage.TotalDice}d6");
Assert(engine.RollSquares.Count == 15, "Engine holds all 15 AttackRollSquare items for UI grid");
Assert(engine.GrandSoloBankedDamage == barrage.TotalDamage && engine.GrandSoloBankedDarts == 15,
    "All 15 darts banked into Grand Solo pool");
int detonated = engine.DetonateGrandSolo();
Assert(detonated == barrage.TotalDamage && detonated > 0, $"Detonated {detonated} dmg from 15 darts!");

// 5. Custom Attack & Spell Creator + JSON Persistence Roundtrip
string tempJson = Path.Combine(Path.GetTempPath(), $"maeve_test_lib_{Guid.NewGuid():N}.json");
try
{
    var lib = new AbilityLibraryService(tempJson);
    var vm = new MainViewModel(new CombatEngine(new DiceService(9)), lib);
    int initialCount = vm.AbilityRows.Count;

    vm.EditorName = "Nome Ataque";
    vm.EditorCategory = AbilityCategory.Attack;
    vm.EditorRollMode = RollMode.AttackRoll;
    vm.EditorAttackBonus = 9;
    vm.EditorDamageFormula = "4d6+3";
    vm.EditorDamageType = "Thunder";
    vm.EditorCritMinRoll = 19;
    vm.EditorCritRule = CriticalRule.MultiplierX1;
    vm.EditorRange = "80 ft";
    vm.EditorScalesWithFlautaBuffs = false;
    vm.SaveEditorAbilityCommand.Execute(null);

    Assert(vm.AbilityRows.Count == initialCount + 1, "Creator added custom attack without coding");
    Assert(File.Exists(tempJson), "Library auto-saved to JSON file");

    // Reload from disk in a fresh service instance
    var reloaded = new AbilityLibraryService(tempJson).LoadOrCreateDefaults();
    var saved = reloaded.FirstOrDefault(a => a.Name == "Nome Ataque");
    Assert(saved != null && saved.DamageFormula == "4d6+3" && saved.AttackBonus == 9 && saved.Range == "80 ft" && saved.CritMinRoll == 19,
        "JSON persistence preserved custom attack fields cleanly");

    // Roll custom attack and verify square
    var customRow = vm.AbilityRows.First(r => r.Ability.Name == "Nome Ataque");
    customRow.RollOneCommand.Execute(null);
    Assert(vm.RollSquares.Count == 1 && vm.RollSquares[0].Title == "Nome Ataque" && vm.RollSquares[0].DamageValue > 0,
        "Rolling custom attack produced its dedicated Roll & Damage Square");
}
finally
{
    if (File.Exists(tempJson)) File.Delete(tempJson);
}

// 6. Force of Will & Rewind rule check
engine.ResetCombat();
engine.CurrentHp = 50;
engine.CurrentMana = 30;
engine.UseHpForMana = true;
engine.AddNote(NoteType.Tempo);
engine.AddNote(NoteType.Tempo);
engine.AddNote(NoteType.Bass);
Assert(engine.CastSymphonySpell(BattleSymphonyCatalog.AllSpells.First(s => s.Id == "rewind")), "Cast Rewind");
Assert(engine.CurrentMana == 24 && engine.CurrentHp > 50, "Rewind obeys Force of Will no-HP-self-heal rule");

Console.WriteLine();
Console.WriteLine($"=== TEST SUMMARY: {passed} passed, {failed} failed ===");
return failed == 0 ? 0 : 1;

sealed class CaptureTraceListener(List<string> sink) : TraceListener
{
    public override void Write(string? message)
    {
        if (!string.IsNullOrWhiteSpace(message)) sink.Add(message);
    }

    public override void WriteLine(string? message)
    {
        if (!string.IsNullOrWhiteSpace(message)) sink.Add(message);
    }
}
