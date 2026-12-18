using MaeveBattleSymphony.Models;

namespace MaeveBattleSymphony.Services;

public sealed record DiceRollResult(int Count, int Sides, IReadOnlyList<int> Rolls, bool Maximized)
{
    public int Total => Rolls.Sum();
    public string Formula => $"{Count}d{Sides}";
    public string Detail => Maximized
        ? $"{Formula} MAX → {Total}"
        : $"{Formula} [{string.Join(", ", Rolls)}] = {Total}";
}

public sealed class DiceService
{
    private readonly Random _random;

    public DiceService(int? seed = null)
    {
        _random = seed.HasValue ? new Random(seed.Value) : Random.Shared;
    }

    public int RollDie(int sides)
    {
        if (sides < 2) return 1;
        return _random.Next(1, sides + 1);
    }

    public DiceRollResult RollDice(int count, int sides, bool maximize = false)
    {
        if (count <= 0)
        {
            return new DiceRollResult(0, sides, Array.Empty<int>(), maximize);
        }

        var rolls = new int[count];
        for (int i = 0; i < count; i++)
        {
            rolls[i] = maximize ? sides : RollDie(sides);
        }

        return new DiceRollResult(count, sides, rolls, maximize);
    }

    public (int Roll, NoteType Note) RollComposersEar()
    {
        int roll = RollDie(6);
        NoteType note = roll switch
        {
            <= 2 => NoteType.Bass,
            <= 4 => NoteType.Tempo,
            _ => NoteType.Treble
        };
        return (roll, note);
    }

    public (int Roll1, int? Roll2, int Chosen) RollD20(bool advantage = false, bool disadvantage = false)
    {
        int r1 = RollDie(20);
        if (advantage && !disadvantage)
        {
            int r2 = RollDie(20);
            return (r1, r2, Math.Max(r1, r2));
        }

        if (disadvantage && !advantage)
        {
            int r2 = RollDie(20);
            return (r1, r2, Math.Min(r1, r2));
        }

        return (r1, null, r1);
    }
}
