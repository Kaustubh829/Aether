using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;

namespace PrismOverlay.Core.Services;

/// <summary>
/// Safe mathematical expression evaluator (no arbitrary code execution).
/// Supports +, -, *, /, %, parentheses, ^ (power), and sqrt().
/// </summary>
public static partial class SafeCalculator
{
    public static (bool Success, string Result) Evaluate(string expression)
    {
        if (string.IsNullOrWhiteSpace(expression))
            return (false, "0");

        try
        {
            string expr = expression.Trim()
                .Replace("×", "*")
                .Replace("÷", "/")
                .Replace("−", "-");

            // Reject anything other than digits, operators, spaces, parens, dot, and sqrt
            if (!AllowedCharsRegex().IsMatch(expr.Replace("sqrt", "", StringComparison.OrdinalIgnoreCase)))
            {
                return (false, "Invalid expression");
            }

            // Evaluate sqrt(x) calls iteratively
            expr = SqrtRegex().Replace(expr, m =>
            {
                var inner = EvaluateBasic(m.Groups[1].Value);
                return Math.Sqrt(inner).ToString(CultureInfo.InvariantCulture);
            });

            // Evaluate a^b powers
            expr = PowerRegex().Replace(expr, m =>
            {
                double a = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                double b = double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                return Math.Pow(a, b).ToString(CultureInfo.InvariantCulture);
            });

            double val = EvaluateBasic(expr);
            if (double.IsNaN(val) || double.IsInfinity(val))
                return (false, "Math error");

            return (true, val.ToString("G12", CultureInfo.InvariantCulture));
        }
        catch
        {
            return (false, "Error");
        }
    }

    private static double EvaluateBasic(string expr)
    {
        using var dt = new DataTable();
        object? res = dt.Compute(expr, null);
        return Convert.ToDouble(res, CultureInfo.InvariantCulture);
    }

    [GeneratedRegex(@"^[0-9+\-*/%().\s\^]+$")]
    private static partial Regex AllowedCharsRegex();

    [GeneratedRegex(@"sqrt\(([^()]+)\)", RegexOptions.IgnoreCase)]
    private static partial Regex SqrtRegex();

    [GeneratedRegex(@"(\d+(?:\.\d+)?)\s*\^\s*(\d+(?:\.\d+)?)")]
    private static partial Regex PowerRegex();
}
