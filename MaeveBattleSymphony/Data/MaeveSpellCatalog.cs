namespace MaeveBattleSymphony.Data;

public enum QuagmireCostPreset
{
    OfficialDmGuide, // 21 Mana cast, 2 Mana maintenance (Fracture DM Guide Spells tab)
    ComboSheetLegacy // 30 Mana cast, 5 Mana maintenance (User's Turn-by-Turn Combo note)
}

public static class MaeveSpellCatalog
{
    public const string BuffFlautaTitle = "Buff Flauta com Notas";
    public const int BuffFlautaManaCost = 1;
    public const int BuffFlautaDurationRounds = 4;
    public const int BuffFlautaLevel = 5;

    public const string BuffFlautaCostBreakdown =
        "Base Lvl 5: 15 Mana → Signature Discount (-20%): 12 Mana → Drawbacks: Spend Note (-2), Cannot Block/Counter (-5), -10 ft Speed (-2), Disadv. STR (-2) = 1 Mana.";

    public static readonly string[] BuffFlautaDrawbacks =
    [
        "Minor (-2 Mana): Must spend the corresponding Note to activate",
        "Minor (-2 Mana): Movement speed reduced by 10 ft while active",
        "Minor (-2 Mana): Disadvantage on Strength checks while active",
        "Moderate (-5 Mana): Cannot Block or Counterattack this round (Dodge-only)"
    ];

    public const string QuagmireTitle = "Resonant Quagmire";
    public const int QuagmireLevel = 7;
    public const int QuagmireRadiusFeet = 25;
    public const int QuagmireSaveDc = 20;
    public const int QuagmireBaseDurationRounds = 3;

    public static int GetQuagmireCastCost(QuagmireCostPreset preset) =>
        preset == QuagmireCostPreset.OfficialDmGuide ? 21 : 30;

    public static int GetQuagmireMaintenanceCost(QuagmireCostPreset preset) =>
        preset == QuagmireCostPreset.OfficialDmGuide ? 2 : 5;

    public const string QuagmireCostBreakdown =
        "Control Lvl 7 Zone (28) + Movement Buff Lvl 1 (1) + Resonant Amp +2d6 Thunder (3) + Harmonic Siphon 50% Lifesteal (10) = 42 Gross → -20% Signature (-8) = 34 → 5 Drawbacks (-2, -2, -2, -2, -5) = 21 Mana (Maint: 2 Mana).";

    public static readonly string[] QuagmireEffects =
    [
        "Shaking Difficult Terrain (Enemies): 25-ft radius is difficult terrain; start of spell & enemy turns require CON Save (DC 20) or suffer Slowness (half speed, Disadv. Dodge, no Bonus Actions).",
        "Phase-Locked Stride (Self): Ignore difficult terrain & Slowness inside your zone; gain +10 ft movement speed and +1 to Dodge rolls.",
        "Resonant Amplification: Hitting a creature inside the 25-ft zone with a Thunder attack deals +2d6 bonus Thunder damage.",
        "Harmonic Siphon (1/Turn): Regain HP equal to 50% of total Thunder damage dealt to a creature inside the zone (rounded down, including the +2d6 bonus)."
    ];

    public static readonly string[] QuagmireDrawbacks =
    [
        "Minor (-2 Mana) Grounded Anchor: Must stand on a solid surface (no airborne/underwater/vacuum)",
        "Minor (-2 Mana) Sensory Bleed: Disadvantage on hearing-based Perception checks outside 25 ft",
        "Minor (-2 Mana) Disadvantage on Strength checks while active",
        "Minor (-2 Mana) Self-Centered Anchor: Zone is centered on Maeve / follows her",
        "Moderate (-5 Mana) Cannot Block or Counterattack this round (Dodge-only)"
    ];
}
