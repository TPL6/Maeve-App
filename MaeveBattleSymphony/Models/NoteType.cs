namespace MaeveBattleSymphony.Models;

public enum NoteType
{
    Bass,
    Tempo,
    Treble
}

public sealed class BankedNote
{
    public Guid Id { get; } = Guid.NewGuid();
    public NoteType Type { get; }
    public string Source { get; }

    public BankedNote(NoteType type, string source = "Composer's Ear")
    {
        Type = type;
        Source = source;
    }

    public string Name => Type.ToString();
    public string ShortCode => Type switch
    {
        NoteType.Bass => "B",
        NoteType.Tempo => "T",
        NoteType.Treble => "Tr",
        _ => "?"
    };

    public string Glyph => Type switch
    {
        NoteType.Bass => "◆",
        NoteType.Tempo => "»",
        NoteType.Treble => "⚡",
        _ => "•"
    };
}

public static class NoteTypeExtensions
{
    public static string GetThemeDescription(this NoteType note) => note switch
    {
        NoteType.Bass => "1-2 · Force, Gravity, Stability",
        NoteType.Tempo => "3-4 · Time, Speed, Precision",
        NoteType.Treble => "5-6 · Power, Vibration, Destruction",
        _ => string.Empty
    };

    public static string GetTriggerDescription(this NoteType note) => note switch
    {
        NoteType.Bass => "Defend an attack or take 0 damage for 1 round",
        NoteType.Tempo => "Move 25+ ft in a single turn",
        NoteType.Treble => "Successfully damage an enemy (1/turn)",
        _ => string.Empty
    };
}
