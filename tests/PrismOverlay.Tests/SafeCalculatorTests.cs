using PrismOverlay.Core.Services;
using Xunit;

namespace PrismOverlay.Tests;

public class SafeCalculatorTests
{
    [Theory]
    [InlineData("2 + 3 * 4", "14")]
    [InlineData("(10 + 5) * 2", "30")]
    [InlineData("sqrt(144)", "12")]
    [InlineData("2 ^ 10", "1024")]
    public void Evaluate_ValidExpressions_ReturnsExpectedResult(string expr, string expected)
    {
        var (ok, res) = SafeCalculator.Evaluate(expr);
        Assert.True(ok);
        Assert.Equal(expected, res);
    }

    [Fact]
    public void Evaluate_InvalidCharacters_ReturnsError()
    {
        var (ok, _) = SafeCalculator.Evaluate("System.Diagnostics.Process.Start()");
        Assert.False(ok);
    }
}
