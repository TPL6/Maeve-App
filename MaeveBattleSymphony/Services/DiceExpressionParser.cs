using System.Text.RegularExpressions;
using MaeveBattleSymphony.Models;

namespace MaeveBattleSymphony.Services;

public sealed record ParsedDiceExpression(
    IReadOnlyList<(int Count, int Sides)> Terms,
    int FlatBonus,
    string NormalizedFormula)
{
    public int TotalDiceCount => Terms.Sum(t => Math.Abs(t.Count));

    public double ExpectedAverage =>
        Terms.Sum(t => t.Count * (t.Sides + 1) / 2.0) + FlatBonus;

    public int MaxPossible =>
        Terms.Sum(t => t.Count > 0 ? t.Count * t.Sides : t.Count) + FlatBonus;
}

public sealed record ExpressionRollOutcome(
    int Total,
    int DiceCount,
    string NormalizedFormula,
    string Breakdown);

public static partial class DiceExpressionParser
{
    [GeneratedRegex(@"([+-]?\s*\d*d\d+|[+-]?\s*\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex TokenRegex();

    public static ParsedDiceExpression Parse(string? formula)
    {
        if (string.IsNullOrWhiteSpace(formula))
        {
            return new ParsedDiceExpression([(1, 6)], 0, "1d6");
        }

        string cleaned = formula.Replace(" ", string.Empty);
        var matches = TokenRegex().Matches(cleaned);
        var terms = new List<(int Count, int Sides)>();
        int flat = 0;

        foreach (Match m in matches)
        {
            string tok = m.Value;
            int dIndex = tok.IndexOf('d', StringComparison.OrdinalIgnoreCase);
            if (dIndex >= 0)
            {
                string countPart = tok[..dIndex];
                string sidesPart = tok[(dIndex + 1)..];

                int count = countPart switch
                {
                    "" or "+" => 1,
                    "-" => -1,
                    _ => int.TryParse(countPart, out int c) ? c : 1
                };
                int sides = int.TryParse(sidesPart, out int s) ? Math.Clamp(s, 2, 1000) : 6;
                count = Math.Clamp(count, -200, 200);
                terms.Add((count, sides));
            }
            else if (int.TryParse(tok, out int num))
            {
                flat += num;
            }
        }

        if (terms.Count == 0 && flat == 0)
        {
            terms.Add((1, 6));
        }

        return new ParsedDiceExpression(terms, flat, FormatFormula(terms, flat));
    }

    public static ParsedDiceExpression ScaleDiceCount(ParsedDiceExpression expr, double factor)
    {
        var scaledTerms = expr.Terms.Select(t =>
        {
            int newCount = t.Count > 0
                ? Math.Max(1, (int)Math.Floor(t.Count * factor))
                : t.Count;
            return (newCount, t.Sides);
        }).ToList();

        return new ParsedDiceExpression(scaledTerms, expr.FlatBonus, FormatFormula(scaledTerms, expr.FlatBonus));
    }

    public static ExpressionRollOutcome Roll(
        DiceService dice,
        ParsedDiceExpression expr,
        bool isCrit,
        CriticalRule critRule)
    {
        bool maximize = isCrit && critRule == CriticalRule.FractureMaxDice;
        int totalDiceSum = 0;
        int diceCount = 0;
        var parts = new List<string>();

        foreach (var (count, sides) in expr.Terms)
        {
            int absCount = Math.Abs(count);
            int sign = count < 0 ? -1 : 1;
            var rolled = dice.RollDice(absCount, sides, maximize);
            totalDiceSum += sign * rolled.Total;
            diceCount += absCount;
            parts.Add($"{(sign < 0 ? "-" : "")}{absCount}d{sides}:{rolled.Total}");
        }

        int subtotal = totalDiceSum + expr.FlatBonus;
        if (expr.FlatBonus != 0)
        {
            parts.Add(expr.FlatBonus > 0 ? $"+{expr.FlatBonus}" : expr.FlatBonus.ToString());
        }

        int finalTotal = subtotal;
        if (isCrit)
        {
            finalTotal = critRule switch
            {
                CriticalRule.MultiplierX2 => subtotal * 2,
                CriticalRule.MultiplierX3 => subtotal * 3,
                _ => subtotal
            };
        }

        finalTotal = Math.Max(0, finalTotal);
        string breakdown = string.Join(" ", parts);
        if (isCrit && critRule == CriticalRule.MultiplierX2) breakdown += " (×2)";
        if (isCrit && critRule == CriticalRule.MultiplierX3) breakdown += " (×3)";

        return new ExpressionRollOutcome(finalTotal, diceCount, expr.NormalizedFormula, breakdown);
    }

    private static string FormatFormula(IReadOnlyList<(int Count, int Sides)> terms, int flat)
    {
        var parts = new List<string>();
        foreach (var (c, s) in terms)
        {
            if (parts.Count == 0)
                parts.Add($"{c}d{s}");
            else
                parts.Add(c >= 0 ? $"+{c}d{s}" : $"{c}d{s}");
        }

        if (flat != 0)
        {
            if (parts.Count == 0) parts.Add(flat.ToString());
            else parts.Add(flat > 0 ? $"+{flat}" : flat.ToString());
        }

        return parts.Count == 0 ? "0" : string.Join("", parts);
    }
}
