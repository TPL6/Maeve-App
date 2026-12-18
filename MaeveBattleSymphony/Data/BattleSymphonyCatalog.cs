using MaeveBattleSymphony.Models;

namespace MaeveBattleSymphony.Data;

public static class BattleSymphonyCatalog
{
    public static IReadOnlyList<SymphonySpell> AllSpells { get; } =
    [
        // === TIER 1: THE SOLOS (1 Note, 1 Mana, Bonus Action) ===
        new SymphonySpell
        {
            Id = "resonance-shield",
            Name = "Resonance Shield",
            Tier = 1,
            TierTitle = "Tier 1 · The Solos",
            BassCost = 1,
            ManaCost = 1,
            ActionType = "Bonus Action",
            RollFormula = "1d4 Thunder backlash",
            RollDiceCount = 1,
            RollDieSides = 4,
            RollDamageType = "Thunder",
            Mechanic = SymphonySpellMechanic.ResonanceShield,
            Effect = "Your next Block Roll gains +3, and if you block or partially mitigate an attack, the attacker takes 1d4 Thunder backlash."
        },
        new SymphonySpell
        {
            Id = "quick-step",
            Name = "Quick Step",
            Tier = 1,
            TierTitle = "Tier 1 · The Solos",
            TempoCost = 1,
            ManaCost = 1,
            ActionType = "Bonus Action",
            Mechanic = SymphonySpellMechanic.QuickStep,
            Effect = "Gain +10 ft movement and +1 to Dodge rolls for 1 round."
        },
        new SymphonySpell
        {
            Id = "sharp-note",
            Name = "Sharp Note",
            Tier = 1,
            TierTitle = "Tier 1 · The Solos",
            TrebleCost = 1,
            ManaCost = 1,
            ActionType = "Bonus Action",
            RollFormula = "+1d6 Thunder",
            RollDiceCount = 1,
            RollDieSides = 6,
            RollDamageType = "Thunder",
            Mechanic = SymphonySpellMechanic.SharpNote,
            Effect = "Your next attack or offensive spell deals +1d6 Thunder damage and forces the target to choose between Block or Dodge (no Counterattack)."
        },

        // === TIER 2: THE DUETS (2 Notes, 2 Mana, Bonus Action) ===
        new SymphonySpell
        {
            Id = "sub-pulse",
            Name = "Sub-Pulse",
            Tier = 2,
            TierTitle = "Tier 2 · The Duets",
            BassCost = 2,
            ManaCost = 2,
            ActionType = "Bonus Action",
            Effect = "Target must make a STR check. Fail: Pushed 10 ft & Prone."
        },
        new SymphonySpell
        {
            Id = "flash-step",
            Name = "Flash Step",
            Tier = 2,
            TierTitle = "Tier 2 · The Duets",
            TempoCost = 2,
            ManaCost = 2,
            ActionType = "Bonus Action",
            Mechanic = SymphonySpellMechanic.FlashStep,
            Effect = "Teleport 15 ft and your next attack this turn has +2 to hit."
        },
        new SymphonySpell
        {
            Id = "screech",
            Name = "Screech",
            Tier = 2,
            TierTitle = "Tier 2 · The Duets",
            TrebleCost = 2,
            ManaCost = 2,
            ActionType = "Bonus Action",
            RollFormula = "2d6 Thunder (DEX half)",
            RollDiceCount = 2,
            RollDieSides = 6,
            RollDamageType = "Thunder",
            Effect = "15 ft Cone. Creatures make a DEX saving throw, take 2d6 Thunder damage (half if successful) and are Deafened for 1 round on a failed save."
        },
        new SymphonySpell
        {
            Id = "syncopation",
            Name = "Syncopation",
            Tier = 2,
            TierTitle = "Tier 2 · The Duets",
            BassCost = 1,
            TempoCost = 1,
            ManaCost = 2,
            ActionType = "Bonus Action",
            Effect = "Target within 30 ft has Disadvantage on its next attack roll and suffers -3 to its next Reaction roll this round."
        },
        new SymphonySpell
        {
            Id = "sonic-boom",
            Name = "Sonic Boom",
            Tier = 2,
            TierTitle = "Tier 2 · The Duets",
            TempoCost = 1,
            TrebleCost = 1,
            ManaCost = 2,
            ActionType = "Bonus Action",
            RollFormula = "2d6 Thunder pass-by",
            RollDiceCount = 2,
            RollDieSides = 6,
            RollDamageType = "Thunder",
            Effect = "Dash action. You can move through enemy spaces. Any enemy you pass within 5 ft of takes 2d6 Thunder damage."
        },
        new SymphonySpell
        {
            Id = "thump",
            Name = "Thump",
            Tier = 2,
            TierTitle = "Tier 2 · The Duets",
            BassCost = 1,
            TrebleCost = 1,
            ManaCost = 2,
            ActionType = "Bonus Action",
            RollFormula = "2d6 Thunder",
            RollDiceCount = 2,
            RollDieSides = 6,
            RollDamageType = "Thunder",
            Effect = "Single target takes 2d6 Thunder damage and has its Reactions disabled until the end of its next turn."
        },

        // === TIER 3: THE TRIOS (3 Notes, 6 Mana, Bonus Action) ===
        new SymphonySpell
        {
            Id = "solid-sound",
            Name = "Solid Sound",
            Tier = 3,
            TierTitle = "Tier 3 · The Trios",
            BassCost = 3,
            ManaCost = 6,
            ActionType = "Bonus Action",
            Mechanic = SymphonySpellMechanic.SolidSound,
            Effect = "Raise a 15 ft wide, 10 ft high sonic barrier for 3 rounds that blocks movement and projectiles."
        },
        new SymphonySpell
        {
            Id = "accelerando",
            Name = "Accelerando",
            Tier = 3,
            TierTitle = "Tier 3 · The Trios",
            TempoCost = 3,
            ManaCost = 6,
            ActionType = "Bonus Action",
            Mechanic = SymphonySpellMechanic.Accelerando,
            Effect = "Gain +2 Extra Attacks at 40% damage and +15 ft movement speed."
        },
        new SymphonySpell
        {
            Id = "shatter",
            Name = "Shatter",
            Tier = 3,
            TierTitle = "Tier 3 · The Trios",
            TrebleCost = 3,
            ManaCost = 6,
            ActionType = "Bonus Action",
            RollFormula = "4d6 Thunder (DEX half)",
            RollDiceCount = 4,
            RollDieSides = 6,
            RollDamageType = "Thunder",
            Effect = "15 ft radius burst dealing 4d6 Thunder damage (DEX save for half) and Slowness for 1 round on a failed save."
        },
        new SymphonySpell
        {
            Id = "gravity-well",
            Name = "Gravity Well",
            Tier = 3,
            TierTitle = "Tier 3 · The Trios",
            BassCost = 2,
            TempoCost = 1,
            ManaCost = 6,
            ActionType = "Bonus Action",
            Mechanic = SymphonySpellMechanic.GravityWell,
            Effect = "15 ft radius zone for 2 rounds; enemies inside have half speed, cannot take Reactions, and ranged projectiles entering the zone lose 2d6 damage."
        },
        new SymphonySpell
        {
            Id = "bell-tolls",
            Name = "Bell Tolls",
            Tier = 3,
            TierTitle = "Tier 3 · The Trios",
            BassCost = 2,
            TrebleCost = 1,
            ManaCost = 6,
            ActionType = "Bonus Action",
            RollFormula = "4d6 Force (CON Stun)",
            RollDiceCount = 4,
            RollDieSides = 6,
            RollDamageType = "Force",
            Effect = "Strike one target for 4d6 Force damage; on a failed CON save, they are Stunned until the end of their next turn."
        },
        new SymphonySpell
        {
            Id = "rewind",
            Name = "Rewind",
            Tier = 3,
            TierTitle = "Tier 3 · The Trios",
            TempoCost = 2,
            BassCost = 1,
            ManaCost = 6,
            ActionType = "Bonus Action",
            RollFormula = "Heal 5d6 HP",
            RollDiceCount = 5,
            RollDieSides = 6,
            RollDamageType = "Heal",
            Mechanic = SymphonySpellMechanic.Rewind,
            Effect = "Revert your body's condition to a previous state. Instantly heal yourself for 5d6 HP, revert your position to where you started your turn, and undo the status effect received."
        },
        new SymphonySpell
        {
            Id = "vibrating-edge",
            Name = "Vibrating Edge",
            Tier = 3,
            TierTitle = "Tier 3 · The Trios",
            TempoCost = 2,
            TrebleCost = 1,
            ManaCost = 6,
            ActionType = "Bonus Action",
            RollFormula = "3d6 Thunder Resonant",
            RollDiceCount = 3,
            RollDieSides = 6,
            RollDamageType = "Thunder",
            Effect = "Make 2 attacks against one target with Advantage; if both hit, the target becomes Resonant (takes 3d6 Thunder damage at the start of its next turn)."
        },
        new SymphonySpell
        {
            Id = "implosion",
            Name = "Implosion",
            Tier = 3,
            TierTitle = "Tier 3 · The Trios",
            TrebleCost = 2,
            BassCost = 1,
            ManaCost = 6,
            ActionType = "Bonus Action",
            RollFormula = "3d6 Thunder + 1d6 splash",
            RollDiceCount = 3,
            RollDieSides = 6,
            RollDamageType = "Thunder",
            Mechanic = SymphonySpellMechanic.Implosion,
            Effect = "Hit one target for 3d6 Thunder damage; for 2 rounds, whenever they take damage, creatures within 5 ft of them take 1d6 Thunder shockwave damage."
        },
        new SymphonySpell
        {
            Id = "crescendo",
            Name = "Crescendo",
            Tier = 3,
            TierTitle = "Tier 3 · The Trios",
            TrebleCost = 2,
            TempoCost = 1,
            ManaCost = 6,
            ActionType = "Bonus Action",
            RollFormula = "3d6 → 5d6 → 7d6 Thunder",
            RollDiceCount = 3,
            RollDieSides = 6,
            RollDamageType = "Thunder",
            Effect = "Fire a bolt at Target A (3d6 Thunder). If it hits, it jumps to Target B (5d6 Thunder). If that hits, it jumps to Target C (7d6 Thunder)."
        },
        new SymphonySpell
        {
            Id = "discord",
            Name = "Discord",
            Tier = 3,
            TierTitle = "Tier 3 · The Trios",
            BassCost = 1,
            TempoCost = 1,
            TrebleCost = 1,
            ManaCost = 6,
            ActionType = "Bonus Action",
            RollFormula = "1d20 Harmonic Surge",
            Mechanic = SymphonySpellMechanic.Discord,
            Effect = "Roll 1d20 for an unpredictable harmonic surge: 1 = Self-shock (2d6 Thunder, 10 ft); 2–8 = Enemies in 20 ft lose Reactions; 9–15 = You + 1 ally (15 ft) teleport 20 ft & +2 next Dodge; 16–19 = 4d6 Thunder (20 ft, DEX half) + drop held items (CON save); 20 = 25 ft Symphony of Chaos for 2 rounds (move 10 ft when missed, enemies half speed & -2 Reactions)."
        },

        // === TIER 4: THE QUARTET (4 Notes, 15 Mana, Bonus Action) ===
        new SymphonySpell
        {
            Id = "the-fortress",
            Name = "The Fortress",
            Tier = 4,
            TierTitle = "Tier 4 · The Quartet",
            BassCost = 4,
            ManaCost = 15,
            ActionType = "Bonus Action",
            RollFormula = "4d10 Force crush",
            RollDiceCount = 4,
            RollDieSides = 10,
            RollDamageType = "Force",
            Mechanic = SymphonySpellMechanic.TheFortress,
            Effect = "For 2 rounds, gain +30% damage reduction (every damage type), immunity to Prone and forced movement, and deal 4d10 Force damage (STR save for half) to creatures you shove/crush through."
        },
        new SymphonySpell
        {
            Id = "borrowed-time",
            Name = "Borrowed Time",
            Tier = 4,
            TierTitle = "Tier 4 · The Quartet",
            TempoCost = 4,
            ManaCost = 15,
            ActionType = "Bonus Action",
            Mechanic = SymphonySpellMechanic.BorrowedTime,
            Effect = "Take 1 extra full turn immediately after your current turn; at the end of that extra turn, you phase out of reality until the start of your next turn (cannot be targeted or act while phased, avoiding damage/conditions)."
        },
        new SymphonySpell
        {
            Id = "death-whistle",
            Name = "Death Whistle",
            Tier = 4,
            TierTitle = "Tier 4 · The Quartet",
            TrebleCost = 4,
            ManaCost = 15,
            ActionType = "Bonus Action",
            RollFormula = "6d8 Psychic",
            RollDiceCount = 6,
            RollDieSides = 8,
            RollDamageType = "Psychic",
            Effect = "Target one creature within 60 ft for 6d8 Psychic damage; if at or below 50% HP after the hit, they fall Incapacitated for 1 round, otherwise they are Deafened and suffer Disadvantage on their next attack roll."
        },

        // === TIER 5: THE GRAND FINALE (5 Notes, 30 Mana, Main Action) ===
        new SymphonySpell
        {
            Id = "singularity",
            Name = "Singularity",
            Tier = 5,
            TierTitle = "Tier 5 · The Grand Finale",
            BassCost = 5,
            ManaCost = 30,
            ActionType = "Main Action",
            RollFormula = "10d10 Force (STR DC 18)",
            RollDiceCount = 10,
            RollDieSides = 10,
            RollDamageType = "Force",
            Mechanic = SymphonySpellMechanic.Singularity,
            Effect = "Compress all sound into a point of infinite density for 2 turns within 60 ft. Creatures within 40 ft make a STR save (DC 18) or are pulled 20 ft toward center. Ending turn within 10 ft takes 10d10 Force damage. Structures collapse instantly."
        },
        new SymphonySpell
        {
            Id = "grand-solo",
            Name = "Grand Solo",
            Tier = 5,
            TierTitle = "Tier 5 · The Grand Finale",
            TempoCost = 5,
            ManaCost = 30,
            ActionType = "Main Action",
            RollFormula = "3 Frozen Turns · Adv · Crit 18–20",
            Mechanic = SymphonySpellMechanic.GrandSolo,
            Effect = "Time halts for everyone else. Take 3 immediate turns in a row; attacks do not end the spell. All damage dealt is banked. Enemies are Paralyzed and cannot React. Your attacks have Advantage and Critical Hit on 18–20 (max dice on crit). When extra turns end, time resumes and all banked damage detonates at once."
        },
        new SymphonySpell
        {
            Id = "worlds-end-chord",
            Name = "World's End Chord",
            Tier = 5,
            TierTitle = "Tier 5 · The Grand Finale",
            TrebleCost = 5,
            ManaCost = 30,
            ActionType = "Main Action",
            RollFormula = "6d10 Thunder + 6d10 Force",
            RollDiceCount = 6,
            RollDieSides = 10,
            RollDamageType = "Thunder",
            SecondaryDiceCount = 6,
            SecondaryDieSides = 10,
            SecondaryDamageType = "Force",
            Mechanic = SymphonySpellMechanic.WorldsEndChord,
            Effect = "120 ft long, 15 ft wide line of pure destruction dealing 6d10 Thunder + 6d10 Force. Survivors automatically suffer a Dismemberment effect (DM chooses limb). Stone, metal, and wood in the path turn to dust."
        }
    ];

    public static string DescribeDiscordRoll(int d20, int rolledDamage = 0) => d20 switch
    {
        1 => $"[1 — Self-Shock!] You and all creatures within 10 ft take {rolledDamage} (2d6) Thunder damage!",
        >= 2 and <= 8 => $"[{d20} — Tempo Disrupt] Enemies within 20 ft lose Reactions this round.",
        >= 9 and <= 15 => $"[{d20} — Phase Shift] You and 1 ally within 15 ft teleport 20 ft and gain +2 to your next Dodge roll.",
        >= 16 and <= 19 => $"[{d20} — Harmonic Blast] Enemies within 20 ft take {rolledDamage} (4d6) Thunder damage (DEX save for half) and drop held items on a failed CON save.",
        20 => "[20 — SYMPHONY OF CHAOS!] 25 ft zone for 2 rounds: move 10 ft whenever an enemy misses you; enemies inside suffer half speed and -2 to Reaction rolls!",
        _ => $"[{d20}] Discord harmonic surge."
    };
}
