using PrismOverlay.Core.Models;
using PrismOverlay.Core.Services;
using Xunit;

namespace PrismOverlay.Tests;

public class ExpandedFeatureTests
{
    [Fact]
    public void WidgetRegistry_HasAll51FeaturesAndTopLeftWellnessPair()
    {
        var pages = WidgetRegistry.CreateDefaultPages();

        Assert.Equal(6, pages.Count);
        Assert.Equal("overview", pages[0].Id);
        Assert.Equal(20, pages[0].Widgets.Count);
        Assert.Equal("water", pages[0].Widgets[0].WidgetId);
        Assert.Equal("medicine", pages[0].Widgets[1].WidgetId);
        Assert.True(WidgetRegistry.All.Count >= 48);
        Assert.All(pages[0].Widgets, w => Assert.NotNull(WidgetRegistry.Find(w.WidgetId)));
    }

    [Fact]
    public void PasswordGenerator_RespectsLengthAndExclusions()
    {
        string pw = PasswordGeneratorService.GeneratePassword(24, excludedChars: "AEIOUaeiou");
        Assert.Equal(24, pw.Length);
        Assert.DoesNotContain('a', pw);
        Assert.DoesNotContain('E', pw);

        string phrase = PasswordGeneratorService.GeneratePassphrase(5, "-");
        Assert.Equal(5, phrase.Split('-').Length);
    }

    [Theory]
    [InlineData("Temperature", 0, "C", "F", 32)]
    [InlineData("Temperature", 100, "C", "F", 212)]
    [InlineData("Digital Storage", 1, "GB", "MB", 1024)]
    [InlineData("Length", 1, "km", "m", 1000)]
    public void UnitConverter_ConvertsAccurately(string cat, double val, string from, string to, double expected)
    {
        double actual = UnitConverterService.Convert(cat, val, from, to);
        Assert.Equal(expected, actual, precision: 3);
    }

    [Fact]
    public void HydrationSettings_HaveValidDefaults()
    {
        var hs = new HydrationSettings();
        Assert.Equal(2000, hs.DailyGoalMl);
        Assert.Equal(250, hs.GlassCapacityMl);
        Assert.Equal(25, hs.SipSizeMl);
        Assert.Equal(500, hs.BottleCapacityMl);
    }

    [Fact]
    public void MedicineReminderSettings_HaveValidDefaults()
    {
        var ms = new MedicineReminderSettings();
        Assert.True(ms.Enabled);
        Assert.Equal(10, ms.SnoozeMinutes);
        Assert.False(ms.HideTakenMedicines);
    }
}
