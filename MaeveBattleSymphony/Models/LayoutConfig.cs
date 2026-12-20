namespace MaeveBattleSymphony.Models;

public static class LeftWidgetKeys
{
    public const string LifeArmor = "LifeArmor";
    public const string Mana = "Mana";
    public const string StatsSaves = "StatsSaves";
    public const string CombatActions = "CombatActions";
    public const string SpyFluteAmmo = "SpyFluteAmmo";
    public const string ComposersEar = "ComposersEar";

    public static readonly string[] DefaultOrder =
    [
        LifeArmor,
        Mana,
        StatsSaves,
        CombatActions,
        SpyFluteAmmo,
        ComposersEar
    ];

    public static string GetDisplayName(string key) => key switch
    {
        LifeArmor => "Life (HP) & Armor",
        Mana => "Mana & Force of Will",
        StatsSaves => "Stats, Mods & Saving Throws",
        CombatActions => "Combat Stats & Actions",
        SpyFluteAmmo => "Spy Flute Ammo",
        ComposersEar => "Composer's Ear (5-Note Bank)",
        _ => key
    };
}

public sealed class LayoutConfig
{
    public double LeftColumnWidth { get; set; } = 355;
    public double AttacksColumnWidth { get; set; } = 385;
    public double RollSquareWidth { get; set; } = 200;
    public List<string> LeftWidgetOrder { get; set; } = [.. LeftWidgetKeys.DefaultOrder];
    public List<string> HiddenLeftWidgets { get; set; } = [];
    public CharacterProfile Profile { get; set; } = new();

    public void EnsureComplete()
    {
        foreach (string key in LeftWidgetKeys.DefaultOrder)
        {
            if (!LeftWidgetOrder.Contains(key))
                LeftWidgetOrder.Add(key);
        }

        LeftWidgetOrder.RemoveAll(k => !LeftWidgetKeys.DefaultOrder.Contains(k));
        LeftColumnWidth = Math.Clamp(LeftColumnWidth, 280, 560);
        AttacksColumnWidth = Math.Clamp(AttacksColumnWidth, 300, 580);
        RollSquareWidth = Math.Clamp(RollSquareWidth, 175, 270);

        Profile ??= new CharacterProfile();
        if (Profile.Stats == null || Profile.Stats.Count != 6)
            Profile.Stats = CharacterProfile.CreateDefaultStats();
        if (Profile.Skills == null || Profile.Skills.Count == 0)
            Profile.Skills = CharacterProfile.CreateDefaultSkills();
    }
}
