using System.IO;
using System.Text.Json;
using MaeveBattleSymphony.Models;

namespace MaeveBattleSymphony.Services;

public sealed class AbilityLibraryService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _filePath;

    public AbilityLibraryService(string? customPath = null)
    {
        if (!string.IsNullOrWhiteSpace(customPath))
        {
            _filePath = customPath;
        }
        else
        {
            string baseDir = AppContext.BaseDirectory;
            _filePath = Path.Combine(baseDir, "maeve_library.json");
        }
    }

    public string StoragePath => _filePath;

    public List<CustomAbility> LoadOrCreateDefaults()
    {
        try
        {
            if (File.Exists(_filePath))
            {
                string json = File.ReadAllText(_filePath);
                var loaded = JsonSerializer.Deserialize<List<CustomAbility>>(json, JsonOptions);
                if (loaded is { Count: > 0 })
                {
                    return loaded;
                }
            }
        }
        catch
        {
            // Fall back to clean defaults if file is unreadable
        }

        var defaults = CreateDefaultMaeveAbilities();
        Save(defaults);
        return defaults;
    }

    public void Save(IEnumerable<CustomAbility> abilities)
    {
        try
        {
            string? dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
            string json = JsonSerializer.Serialize(abilities.ToList(), JsonOptions);
            File.WriteAllText(_filePath, json);
        }
        catch
        {
            // Keep running cleanly even in read-only locations
        }
    }

    public static List<CustomAbility> CreateDefaultMaeveAbilities() =>
    [
        new CustomAbility
        {
            Name = "Spy Flute Dart",
            Category = AbilityCategory.Attack,
            RollMode = RollMode.AttackRoll,
            AttackBonus = 8,
            DamageFormula = "4d6",
            DamageType = "Piercing",
            CritMinRoll = 20,
            CritRule = CriticalRule.FractureMaxDice,
            Range = "60 ft",
            ManaCost = 0,
            ActionType = "Action",
            ScalesWithFlautaBuffs = true,
            UsesSpyFluteAmmo = true,
            ExtraAttacksHalfBaseDice = true,
            Description = "Maeve's signature Spy Flute dart (8-dart magazine). Automatically scales with active Buff Flauta stacks (Treble +4d6 Thunder, Tempo +2 Extra Attacks @ 50% base dice, Bass Stun), Resonant Quagmire (+2d6 Thunder & 50% Siphon), and Grand Solo (Advantage + Crit 18–20 Max Dice)."
        },
        new CustomAbility
        {
            Name = "Resonant Quagmire",
            Category = AbilityCategory.Spell,
            RollMode = RollMode.SavingThrow,
            SaveDc = 20,
            SaveAbility = "CON",
            DamageFormula = "2d6",
            DamageType = "Thunder",
            CritMinRoll = 20,
            CritRule = CriticalRule.FractureMaxDice,
            Range = "25 ft radius (Self)",
            ManaCost = 21,
            ActionType = "Action",
            ScalesWithFlautaBuffs = false,
            UsesSpyFluteAmmo = false,
            Description = "Level 7 Lingering Zone (Upkeep: 2M). Difficult terrain + Slowness on failed CON DC 20 save; Maeve gains +10 ft speed, +1 Dodge, +2d6 Thunder on hits inside zone, and 50% Thunder Harmonic Siphon (1/turn)."
        },
        new CustomAbility
        {
            Name = "Crescendo Bolt",
            Category = AbilityCategory.Spell,
            RollMode = RollMode.AttackRoll,
            AttackBonus = 8,
            DamageFormula = "3d6",
            DamageType = "Thunder",
            CritMinRoll = 20,
            CritRule = CriticalRule.FractureMaxDice,
            Range = "60 ft (Jumps 3d6→5d6→7d6)",
            ManaCost = 6,
            ActionType = "Bonus Action",
            ScalesWithFlautaBuffs = false,
            UsesSpyFluteAmmo = false,
            Description = "Battle Symphony Tier 3 (2 Treble + 1 Tempo). Hits Target A for 3d6 Thunder, jumps to B (5d6), then C (7d6)."
        },
        new CustomAbility
        {
            Name = "Death Whistle",
            Category = AbilityCategory.Spell,
            RollMode = RollMode.AttackRoll,
            AttackBonus = 8,
            DamageFormula = "6d8",
            DamageType = "Psychic",
            CritMinRoll = 20,
            CritRule = CriticalRule.FractureMaxDice,
            Range = "60 ft",
            ManaCost = 15,
            ActionType = "Bonus Action",
            ScalesWithFlautaBuffs = false,
            UsesSpyFluteAmmo = false,
            Description = "Battle Symphony Tier 4 (4 Treble). Deals 6d8 Psychic; target at <=50% HP falls Incapacitated for 1 rd, else Deafened + Disadv. on next attack."
        },
        new CustomAbility
        {
            Name = "World's End Chord",
            Category = AbilityCategory.Spell,
            RollMode = RollMode.AutoHit,
            DamageFormula = "6d10+6d10",
            DamageType = "Thunder + Force",
            CritMinRoll = 20,
            CritRule = CriticalRule.FractureMaxDice,
            Range = "120 ft × 15 ft Line",
            ManaCost = 30,
            ActionType = "Action",
            ScalesWithFlautaBuffs = false,
            UsesSpyFluteAmmo = false,
            Description = "Battle Symphony Tier 5 (5 Treble). 6d10 Thunder + 6d10 Force in a massive line; survivors automatically suffer Dismemberment."
        }
    ];
}
